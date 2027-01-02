using System;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.SimUi;

namespace WebArtWork.CoffeeShop
{
	/// <summary>How guests can order. The owner switches each on or off. The numbers are bits in saves: never change them.</summary>
	[Flags]
	public enum ServiceOption
	{
		PhoneOrders = 1, OrderForTime = 2, TableOrders = 4, Reservations = 8, TakeAway = 16, CallWaiter = 32, Suggest = 64,
	}

	/// <summary>
	/// The ways to order besides the queue: from the phone, for a time, with the QR code on a table, with a waiter who was called.
	/// The guests of the team use them only in the numbers here; the player as a guest uses them for real.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>How long a drink from the phone takes: it is started so many minutes before the time the guest asked for.</summary>
		public const int MakeMinutes = 5;
		/// <summary>Minutes until somebody stands at the table: with a waiter, and when the till has to be left for it.</summary>
		public const int WaiterMinutes = 1, OthersMinutes = 4;
		/// <summary>How long a guest waits for an order that is late, and at the till while they think.</summary>
		const int LatePatience = 25, ThinkingPatience = 180;
		const double SuggestionWorks = 0.7;

		/// <summary>How much more often dessert is ordered: at the tables of a waiter, and by everybody who is asked.</summary>
		double _waiterFactor = 1, _suggested = 1;

		static bool NeedsProgram(ServiceOption option) =>
			(option & (ServiceOption.PhoneOrders | ServiceOption.OrderForTime | ServiceOption.TableOrders | ServiceOption.Reservations | ServiceOption.CallWaiter)) != 0;

		/// <summary>The switch of the owner alone.</summary>
		public bool IsOn(ServiceOption option) => (State.ServiceOff & (int)option) == 0;

		/// <summary>Guests can really use it now.</summary>
		public bool Offers(ServiceOption option)
		{
			if (!IsOn(option) || WhyNotOffer(option) != null) return false;
			return option != ServiceOption.OrderForTime || IsOn(ServiceOption.PhoneOrders);
		}

		/// <summary>Null when the shop has what this needs.</summary>
		public string WhyNotOffer(ServiceOption option)
		{
			if (NeedsProgram(option) && !HasSoftware(SoftwareIds.OnlineOrders)) return "It needs a plan with online orders";
			var table = option == ServiceOption.TableOrders || option == ServiceOption.Reservations || option == ServiceOption.CallWaiter;
			return table && CurrentInterior != null && Seats == 0 ? "There are no tables here" : null;
		}

		public void SetOffer(ServiceOption option, bool on)
		{
			State.ServiceOff = on ? State.ServiceOff & ~(int)option : State.ServiceOff | (int)option;
			_ratesReady = false;
		}

		/// <summary>There is always a way without a table: a shop without seats sells only to go.</summary>
		public bool SellsToGo => Seats == 0 || IsOn(ServiceOption.TakeAway);
		public bool HasFreeSeat => State.SeatsBusy < Seats;
		public bool WaiterIsHere => Here(RoleIds.Waiter) > 0;

		double ServiceDemand(bool now, Location location)
		{
			var more = 1.0;
			if (HasSoftware(SoftwareIds.OnlineOrders))
			{
				if (IsOn(ServiceOption.PhoneOrders)) more += IsOn(ServiceOption.OrderForTime) ? 0.04 : 0.03;
				// A table that is kept is worth something only when somebody looks after it.
				if (location.Room > 0 && IsOn(ServiceOption.Reservations)) more += 0.03 * Math.Min(1, now ? Skill(RoleIds.Waiter, true) : Planned(RoleIds.Waiter));
			}
			if (location.Room > 0 && !IsOn(ServiceOption.TakeAway)) more *= 0.85;
			return more;
		}

		void WorkOutService()
		{
			_suggested = IsOn(ServiceOption.Suggest) ? 1 : 0.9;
			_waiterFactor = WaiterFactor(Skill(RoleIds.Waiter, true));
		}

		double WaiterFactor(double skill)
		{
			if (skill <= 0) return 1;
			var program = HasSoftware(SoftwareIds.OnlineOrders);
			return 1 + skill * (0.35 + (program && IsOn(ServiceOption.TableOrders) ? 0.10 : 0) + (program && IsOn(ServiceOption.CallWaiter) ? 0.10 : 0));
		}

		/// <summary>For the orders of goods: seven of ten desserts are eaten at a table.</summary>
		double ServiceDesserts => (IsOn(ServiceOption.Suggest) ? 1 : 0.9) * (Seats > 0 ? 0.3 + 0.7 * WaiterFactor(Math.Min(1, Planned(RoleIds.Waiter))) : 1);

		// ---- The player as a guest ----

		/// <summary>Who is served next. The player who has not said what they want lets the next one go first; -1 when nobody else is there.</summary>
		int NextInLine()
		{
			var at = MyOrder != null ? 1 : 0;
			var waiter = State.Line[at];
			if (!IsVisitor(waiter) || Visit.Drink != null) return at;
			if (!Visit.Asked)
			{
				Visit.AskedAt = State.Tick;
				waiter.Patience = (int)(State.Tick - waiter.Since) + ThinkingPatience;
			}
			return at + 1 < State.Line.Count ? at + 1 : -1;
		}

		/// <summary>The player tells the cashier what they want. False when it is not their turn.</summary>
		public bool OrderAtCounter(string drinkId, Snack snack, bool takeAway)
		{
			var drink = DrinkOf(drinkId);
			if (drink == null || Visit == null || Visit.State != VisitState.Waiting || !Visit.Asked) return false;
			(Visit.Drink, Visit.Snack, Visit.TakeAway) = (drink, snack, takeAway);
			TellThePrice();
			return true;
		}

		/// <summary>The player sits down first and orders at the table. False when every table is taken.</summary>
		public bool SitDown()
		{
			EndVisit();
			if (!DoorsAreOpen || !HasFreeSeat || !(Offers(ServiceOption.TableOrders) || Offers(ServiceOption.CallWaiter))) return false;
			State.SeatsBusy++;
			Visit = new Visit { Way = VisitWay.Table, State = VisitState.Seated, Reserved = true, Since = State.Tick, ReadyAt = State.Tick, Patience = LatePatience };
			return true;
		}

		/// <summary>An order from the phone for so many minutes later, or from the table where the player sits. It never stands in the queue.</summary>
		public bool OrderByPhone(string drinkId, Snack snack, bool takeAway, int minutes = 0)
		{
			var drink = DrinkOf(drinkId);
			if (drink == null || !DoorsAreOpen) return false;
			if (Visit == null || Visit.State != VisitState.Seated)
			{
				if (!Offers(ServiceOption.PhoneOrders) || (minutes > 0 && !Offers(ServiceOption.OrderForTime))) return false;
				EndVisit();
				Visit = new Visit { Way = VisitWay.Phone, TakeAway = takeAway, Patience = LatePatience };
				if (!takeAway && Offers(ServiceOption.Reservations) && HasFreeSeat)
				{
					Visit.Reserved = true;
					State.SeatsBusy++;
				}
			}
			(Visit.Drink, Visit.Snack) = (drink, snack);
			TellThePrice();
			Visit.Since = State.Tick;
			Visit.ReadyAt = State.Tick + Math.Max(MakeMinutes, minutes);
			Visit.State = VisitState.Making;
			return true;
		}

		void TellThePrice() => (Visit.DrinkPrice, Visit.SnackPrice) = (DrinkPriceNow(Visit.Drink.Id), Visit.Snack == Snack.None ? 0 : SnackPriceNow(Visit.Snack));

		/// <summary>Somebody comes to the table; an order that is not ready yet is made next.</summary>
		public bool CallWaiter()
		{
			if (Visit == null || !Offers(ServiceOption.CallWaiter) || WaiterComes) return false;
			Visit.WaiterAt = State.Tick + (WaiterIsHere ? WaiterMinutes : OthersMinutes);
			if (Visit.State == VisitState.Making && Visit.Way == VisitWay.Table) Visit.ReadyAt = Math.Min(Visit.ReadyAt, Visit.WaiterAt);
			return true;
		}

		/// <summary>The waiter was called and is on the way.</summary>
		public bool WaiterComes => Visit != null && Visit.WaiterAt > State.Tick;

		/// <summary>One minute of an order that is not in the queue.</summary>
		void VisitorsOrder(IBusinessListener listener)
		{
			var s = State;
			if (Visit.State == VisitState.Making)
			{
				if (s.Tick > Visit.ReadyAt + Visit.Patience)
				{
					Counted();
					Lose(1);
					VisitEnds(VisitState.Left);
					listener?.CustomerLost();
					return;
				}
				if (s.ServicePart < 1 || s.Tick < Visit.ReadyAt - MakeMinutes) return;
				s.ServicePart -= 1;
				_wanted = Array.IndexOf(AllDrinks, Visit.Drink);
				var order = NextOrder(_teamOrder, out _);
				_wanted = -1;
				Counted();
				if (order == null)
				{
					Lose(1);
					VisitEnds(VisitState.SoldOut);
					listener?.CustomerLost();
					return;
				}
				PayAsVisitor(order, listener);
				if (Visit.Way != VisitWay.Table)
				{
					VisitorHasIt(Late);
					return;
				}
				Visit.State = VisitState.Carried;
				_carriedAt = s.Tick + (WaiterIsHere ? WaiterMinutes : OthersMinutes);
			}
			else if (Visit.State == VisitState.Carried && s.Tick >= _carriedAt) VisitorHasIt(Late);
		}

		/// <summary>The minute the cup from the counter is on the table.</summary>
		long _carriedAt;

		double Late => Clamp((State.Tick - Visit.ReadyAt) / (double)Visit.Patience, 0, 1);

		/// <summary>Closing time, for a guest who does not stand in the queue.</summary>
		void VisitorGoesHome()
		{
			if (!VisitGoesOn || Visit.State == VisitState.Waiting) return;
			if (Visit.State == VisitState.Carried) VisitorHasIt(Late);
			else VisitEnds(VisitState.Left);
		}

		// ---- The player at the till ----

		/// <summary>What this guest would take if somebody asked. Their words say it, so the player can hear it.</summary>
		void WhatSuits(Order order)
		{
			order.Suits = Snack.None;
			if (order.Food != Snack.None || order.Kind == GuestKind.Hurry) return;
			var luck = Chance.Of(State.CustomerNumber, 212);
			if (luck < 0.45) order.Suits = Snack.Dessert;
			else if (luck < 0.8 && _sandwichTaste > 0) order.Suits = Snack.Sandwich;
		}

		/// <summary>The player offers something more to the guest at the till or at a table. True when the guest takes it: it is on the bill then.</summary>
		public bool Suggest(Snack snack)
		{
			var order = MyOrder ?? TableOrder;
			if (order == null || snack == Snack.None || snack != order.Suits || order.Food != Snack.None || !IsOn(ServiceOption.Suggest)) return false;
			if (Chance.Of(State.CustomerNumber, 211) >= SuggestionWorks || !HasSnack(snack)) return false;
			AddFood(order, snack);
			return true;
		}

		int HourNow => Math.Min(OpenHours - 1, TickOfDay / HourTicks);

		/// <summary>What the till asks for a drink in this hour.</summary>
		public int DrinkPriceNow(string id) => PriceNow(OnMenu(id), HourNow);
		public int SnackPriceNow(Snack snack) => SnackPriceNow(SnackLine(snack), HourNow);

		/// <summary>Anything on the menu, also what the player added.</summary>
		public int PriceNow(string id) => IsDrink(id) ? DrinkPriceNow(id) : SnackPriceNow(OnMenu(id), HourNow);
		public bool IsDrink(string id) => DrinkOf(id) != null;

		/// <summary>It is on the menu and on the display.</summary>
		public bool HasSnack(Snack snack)
		{
			if (!_ratesReady) WorkOutRates(HourNow);
			if (snack == Snack.Dish) return _chef > 0 && _dishTaste > 0 && Seats > 0 && Lacks(Catalog.DishRecipe, false) < 0;
			return snack == Snack.Dessert ? _dessertTaste > 0 && LacksDesserts() < 0 : snack == Snack.Sandwich && _sandwichTaste > 0 && _shelves[Sandwiches].Has(1 + Reserved(Sandwiches));
		}

		// ---- The player as a waiter ----

		/// <summary>One plate can be cooked from what is there.</summary>
		public bool CanCook => Lacks(Catalog.DishRecipe, false) < 0;

		/// <summary>How the guest of the bar ordered. Whoever comes back every day stands in the queue.</summary>
		void WhereFrom(Order order)
		{
			var luck = Chance.Of(State.CustomerNumber, 213);
			if (order.Regular != null) return;
			if (luck < 0.25 && Offers(ServiceOption.PhoneOrders)) order.Way = VisitWay.Phone;
			else if (luck >= 0.25 && luck < 0.55 && order.WantsToStay && Offers(ServiceOption.TableOrders)) order.Way = VisitWay.Table;
		}

		/// <summary>What the guests at a table want now; only for a player who works as a waiter or a chef.</summary>
		public Order TableOrder { get; private set; }

		void TakeTable()
		{
			if (TableOrder != null || State.SeatsBusy == 0) return;
			var cooks = ShiftRole == RoleIds.Chef;
			if (cooks && !CanCook) return;
			var order = NextOrder(out _);
			// The plate and the drink take milk from the same shelf.
			if (order == null || cooks && Lacks(Catalog.DishRecipe, false, order.Drink, order.PlantMilk) >= 0) return;
			TableOrder = order;
			if (cooks) AddFood(TableOrder, Snack.Dish);
			else WhatSuits(TableOrder);
		}

		/// <summary>Another order of a guest who sits here already. The bar makes it, so the queue waits for it.</summary>
		Sale SellAtTable()
		{
			var order = TableOrder;
			TableOrder = null;
			WantsOrder = false;
			order.WantsToStay = false;
			State.Today.Arrived++;
			State.Total.Arrived++;
			State.HourArrived++;
			State.ServicePart -= 1;
			return Complete(order, false, OwnerId);
		}
	}
}

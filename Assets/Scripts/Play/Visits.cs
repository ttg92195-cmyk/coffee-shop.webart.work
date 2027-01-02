using System.Collections.Generic;
using System.Linq;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The owner walks through the shop. There is nothing to do by hand: the tablet says how the business is.</summary>
	public sealed class OwnerJob : RoleJob
	{
		long _tick = -1;

		public OwnerJob(Business business, int seed) : base(business, seed) { }

		protected override bool WasShown => true;

		protected override void Plan()
		{
			if (_tick == Business.State.Tick && Waiting != "") return;
			_tick = Business.State.Tick;
			Waiting = Texts.It(Panels.Advice(Business));
		}
	}

	/// <summary>The player as a guest: orders in the queue, from the phone or at a table, drinks and says what it was like.</summary>
	public sealed class ClientJob : RoleJob
	{
		static readonly int[] Times = { 0, 10, 20, 30 };

		readonly List<Drink> _menu = new List<Drink>();
		readonly List<VisitWay> _ways = new List<VisitWay>();
		readonly List<Snack> _snacks = new List<Snack>();
		JobStep _wayStep, _join, _sit, _howStep, _drinkStep, _snackStep, _timeStep, _whereStep, _order, _take;
		Drink _drink;
		Snack _snack;
		int _answer, _minutes, _drinkPrice, _snackPrice;
		/// <summary>The prices as the guest saw or heard them, in the order of the answers.</summary>
		int[] _drinkPrices, _snackPrices;
		bool _over, _toGo;

		public ClientJob(Business business, int seed) : base(business, seed)
		{
			StepDone += OnDone;
		}

		/// <summary>The player stands in the queue now.</summary>
		public event Action Joined;
		/// <summary>Whether the drink stands on the counter already; without a scene it always does.</summary>
		public Func<bool> IsHanded;
		/// <summary>Whether the player is on the street; without a scene always.</summary>
		public Func<bool> IsOutside;
		public Visit LastVisit { get; private set; }
		/// <summary>A visit is over, a good or a bad one.</summary>
		public event Action<Visit> Over;
		/// <summary>Finds a free table and keeps it; without a scene it is always the first.</summary>
		public Func<int> FreeTable;
		/// <summary>The number of the player's table.</summary>
		public int Table { get; private set; }
		/// <summary>The way this visit goes; it can be chosen before the visit begins.</summary>
		public VisitWay Way { get; private set; }

		protected override bool WasShown => true;
		protected override bool Lost => _over;

		public override void Update(double seconds)
		{
			var visit = Business.Visit;
			if (visit != null && (visit.State == VisitState.Left || visit.State == VisitState.SoldOut)) End(visit);
			// The doors shut before anything was ordered: there is nothing to choose any more.
			else if (visit == null && Steps.Count > 0 && !Running && !Business.DoorsAreOpen) _over = true;
			base.Update(seconds);
		}

		void End(Visit visit)
		{
			LastVisit = visit;
			_over = true;
			Business.EndVisit();
			Over?.Invoke(visit);
		}

		protected override void Plan()
		{
			_over = false;
			_wayStep = _join = _sit = _howStep = _drinkStep = _snackStep = _timeStep = _whereStep = _order = _take = null;
			if (!Business.DoorsAreOpen)
			{
				Waiting = Texts.It(IsOutside != null && !IsOutside() ? "The shop closes. I go out and wait in front of the door." : Business.IsNight ? "Night. The first guests come at 08:00." : "The doors are closed now. Guests have to wait outside.");
				return;
			}
			_ways.Clear();
			if (!Business.QueueIsFull) _ways.Add(VisitWay.Queue);
			if (Business.Offers(ServiceOption.PhoneOrders)) _ways.Add(VisitWay.Phone);
			if (Business.HasFreeSeat && (Business.Offers(ServiceOption.TableOrders) || Business.Offers(ServiceOption.CallWaiter))) _ways.Add(VisitWay.Table);
			if (_ways.Count == 0)
			{
				Waiting = Texts.It("The queue is too long. Other guests turn around at the door now, and so do you.");
				return;
			}
			Note = Texts.It("You are a guest today");
			_menu.Clear();
			_menu.AddRange(Business.DrinksOnBoard);
			_wayStep = Choose(Spot.Phone, Texts.It("Choose how to order"), Texts.It("Order"), Texts.It("I would like a coffee. How shall I order it?"), _ways.Select(WayName).ToArray());
			_wayStep.Tip = Texts.It("The owner decides which ways there are: in the settings of the service.");
		}

		static string WayName(VisitWay way) => Texts.It(way == VisitWay.Queue ? "Stand in the queue, at the till" : way == VisitWay.Phone ? "Order from the phone, without the queue" : "Sit down at a table first");

		void OnDone(JobStep step)
		{
			if (step == null) return;
			if (step == _wayStep) Go(_ways[_answer]);
			else if (step == _join)
			{
				if (Business.StartVisit()) Joined?.Invoke();
				else _over = true;
			}
			else if (step == _sit) _over = !Business.SitDown();
			else if (step == _howStep || (step == _drinkStep && _drinkStep.Kind == StepKind.Watch)) AtTheTable(step == _howStep && _answer == 0);
			else if (step == _drinkStep) (_drink, _drinkPrice) = (_menu[_answer], _drinkPrices[_answer]);
			else if (step == _snackStep) (_snack, _snackPrice) = (_snacks[_answer], _snackPrices[_answer]);
			else if (step == _timeStep) _minutes = Times[_answer];
			else if (step == _whereStep) _toGo = _answer == 1;
			else if (step == _take && !_toGo) FindTable();
			if (step == _order && !_over) Send();
			else FillTheCart();
			foreach (var other in Steps)
				if (other.Spot == Spot.Table) other.Index = Table;
		}

		/// <summary>Keeps a table in the room: only for a guest who is going to sit there.</summary>
		void FindTable() => Table = Business.Seats > 0 ? FreeTable?.Invoke() ?? 0 : 0;

		void Go(VisitWay way)
		{
			Way = way;
			(_snack, _snackPrice) = (Snack.None, 0);
			_minutes = 0;
			Table = 0;
			if (way == VisitWay.Table) FindTable();
			// Without a choice there is only one of the two.
			_toGo = Business.Seats == 0;
			switch (way)
			{
				case VisitWay.Queue:
					_join = Add(StepKind.Do, Spot.Queue, Texts.It("Stand in the queue"));
					_join.Tip = Texts.It("At the end of the queue, like everybody else.");
					Watch(Spot.Queue, Texts.It("Wait for your turn"), () => Business.Visit?.Asked == true).Tip = Texts.It("Look around: this is what your guests see while they wait.");
					Order(Spot.Queue, true, false);
					_order = Add(StepKind.Wait, Spot.Queue, Texts.It("Pay by card"), Timings.Card, Item.Phone, ShopSound.Good);
					_order.Tip = Texts.It("Hold your phone to the card reader.");
					break;
				case VisitWay.Phone:
					Order(Spot.Phone, false, true);
					PayInTheApp();
					break;
				default:
					_sit = Add(StepKind.Do, Spot.Table, Texts.It("Sit down at a table"));
					_sit.Tip = Texts.It("The card with the QR code stands on every table.");
					var (code, call) = (Business.Offers(ServiceOption.TableOrders), Business.Offers(ServiceOption.CallWaiter));
					if (code && call)
					{
						_howStep = Choose(Spot.Table, Texts.It("Order at the table"), Texts.It("Your table"), Texts.It("How do you order here?"), Texts.It("Scan the QR code"), Texts.It("Call the waiter"));
						_howStep.Opens = true;
						_howStep.Tip = Texts.It("Scan the QR code, or call the waiter with the phone.");
					}
					else
					{
						_howStep = Choose(Spot.Table, Texts.It("Order at the table"), Texts.It("Your table"), Texts.It("How do you order here?"), Texts.It(code ? "Scan the QR code" : "Call the waiter"));
						_howStep.Opens = true;
						_howStep.Tip = Texts.It("The owner decides which ways there are: in the settings of the service.");
					}
					break;
			}
		}

		void AtTheTable(bool code)
		{
			var speaks = _howStep == null;
			if (!speaks && !(code && Business.Offers(ServiceOption.TableOrders)))
			{
				_howStep = null;
				Business.CallWaiter();
				_drinkStep = Watch(Spot.Table, Texts.It("Wait for the waiter"), () => !Business.WaiterComes);
				_drinkStep.Tip = Texts.It("With a waiter in the shop it takes a minute. Without one somebody has to leave the till.");
				return;
			}
			_howStep = null;
			Order(speaks ? Spot.Table : Spot.Phone, speaks, false);
			PayInTheApp();
		}

		/// <summary>The last page of the order on the phone: what is in it, and one button.</summary>
		void PayInTheApp()
		{
			_order = Choose(Spot.Phone, Texts.It("Pay in the phone and send the order"), Texts.It("Your order"), "", "");
			_order.Sound = ShopSound.Good;
			Asked(_order, null, "The bar sees it at once. You do not need to stand in the queue.");
		}

		/// <summary>What is chosen so far stands under each page of the phone.</summary>
		void FillTheCart()
		{
			if (_order == null || !_order.InApp || _drink == null) return;
			var lines = new List<string> { Texts.It("{0}, {1}", Business.NameOf(_drink), UiKit.Money(_drinkPrice)) };
			if (_snack != Snack.None)
			{
				lines.Add(Texts.It("{0}, {1}", Texts.It(NameOf(_snack)), UiKit.Money(_snackPrice)));
			}
			if (_minutes > 0) lines.Add(Texts.It("In {0} minutes", _minutes));
			if (Way == VisitWay.Table) lines.Add(Texts.It("Table {0}", Table + 1));
			else if (_whereStep != null && Step == _order) lines.Add(Texts.It(_toGo ? "To go" : "Here"));
			foreach (var step in Steps)
				if (step.InApp && step != _order) step.Cart = string.Join("\n", lines);
			_order.Question.Text = string.Join("\n", lines);
			_order.Question.Options = new[] { Texts.It("Pay {0}", UiKit.Money(_drinkPrice + _snackPrice)) };
		}

		static string NameOf(Snack snack) => snack == Snack.Dessert ? "Dessert" : snack == Snack.Sandwich ? "Sandwich" : "Hot dish";

		/// <summary>The questions of an order. Somebody asks them, or the page of the shop on the phone does.</summary>
		void Order(Spot spot, bool spoken, bool time)
		{
			var hello = Texts.It("Hello! What would you like?");
			_drinkPrices = _menu.Select(d => Business.PriceNow(d.Id)).ToArray();
			_drinkStep = Choose(spot, Texts.It(spoken ? "Say what you would like" : "Choose from the menu"), Texts.It("Menu"), spoken ? hello : Texts.It("Choose what you would like."), _menu.Select((d, i) => spoken ? Texts.It("{0}, {1}", Business.NameOf(d), UiKit.Money(_drinkPrices[i])) : Business.NameOf(d)).ToArray());
			if (!spoken) _drinkStep.Prices = _drinkPrices.Select(p => UiKit.Money(p)).ToArray();
			Asked(_drinkStep, spoken ? hello : null, "This is the real menu with the prices of today.");
			_snacks.Clear();
			_snacks.Add(Snack.None);
			if (Business.HasSnack(Snack.Dessert)) _snacks.Add(Snack.Dessert);
			if (Business.HasSnack(Snack.Sandwich)) _snacks.Add(Snack.Sandwich);
			if ((Way == VisitWay.Table || Business.SellsToGo == false) && Business.HasSnack(Snack.Dish)) _snacks.Add(Snack.Dish);
			_snackPrices = _snacks.Select(s => s == Snack.None ? 0 : Business.SnackPriceNow(s)).ToArray();
			_snackStep = null;
			// The team asks only when the owner wants it; the phone shows it always.
			if (_snacks.Count > 1 && (!spoken || Business.IsOn(ServiceOption.Suggest)))
			{
				var more = Texts.It("Would you like something with it?");
				_snackStep = Choose(spot, Texts.It("Something with it?"), Texts.It("Something with it?"), more, _snacks.Select(s => Texts.It(s == Snack.None ? "No, thank you." : s == Snack.Dessert ? "A dessert" : s == Snack.Sandwich ? "A sandwich" : "Something hot from the kitchen")).ToArray());
				if (!spoken) _snackStep.Prices = _snackPrices.Select(p => p == 0 ? "" : UiKit.Money(p)).ToArray();
				Asked(_snackStep, spoken ? more : null, "Say no if you do not want it. Good service asks once.");
			}
			_timeStep = null;
			if (time && Business.Offers(ServiceOption.OrderForTime))
			{
				_timeStep = Choose(spot, Texts.It("Choose the time"), Texts.It("When?"), Texts.It("When would you like to take it?"), Times.Select(m => m == 0 ? Texts.It("As soon as possible") : Texts.It("In {0} minutes", m)).ToArray());
				Asked(_timeStep, null, "It is made just before that time, so it is still hot.");
			}
			_whereStep = null;
			if (Way == VisitWay.Table || !Business.SellsToGo || Business.Seats == 0) return;
			var where = Texts.It("Here or to go?");
			var keeps = Way == VisitWay.Phone && Business.Offers(ServiceOption.Reservations) && Business.HasFreeSeat;
			_whereStep = Choose(spot, Texts.It("Here or to go?"), Texts.It("Here or to go?"), where, Texts.It(keeps ? "Here, keep a table for me" : "Here, at a table"), Texts.It("To go, in one package"));
			Asked(_whereStep, spoken ? where : null, "To go it is packed. Here it comes in a real cup.");
		}

		static void Asked(JobStep step, string says, string tip)
		{
			step.Opens = true;
			step.Says = says;
			step.InApp = says == null;
			step.Tip = Texts.It(tip);
		}

		void Send()
		{
			if (!(Way == VisitWay.Queue ? Business.OrderAtCounter(_drink.Id, _snack, _toGo) : Business.OrderByPhone(_drink.Id, _snack, _toGo, _minutes)))
			{
				_over = true;
				return;
			}
			// The menu said how much, and some minutes have passed since.
			(Business.Visit.DrinkPrice, Business.Visit.SnackPrice) = (_drinkPrice, _snackPrice);
			if (Way == VisitWay.Phone && Business.Visit.Reserved) FindTable();
			Func<bool> ready = () => Business.Visit?.State == VisitState.Served && (Way != VisitWay.Queue || IsHanded == null || IsHanded());
			if (Way == VisitWay.Table) Watch(Spot.Table, Texts.It("Wait at your table"), ready).Tip = Texts.It("Your order comes to the table. The phone can call the waiter.");
			else
			{
				var from = Way == VisitWay.Queue ? Spot.Pickup : Spot.Shelf;
				Watch(from, Way == VisitWay.Queue ? Texts.It("Wait for your drink") : Texts.It("Your order is ready at {0}", Clock(Business.Visit.ReadyAt)), ready).Tip = Texts.It("The phone says when it is ready.");
				_take = Add(StepKind.Do, from, Texts.It(Way == VisitWay.Queue ? "Take your drink" : "Take your order from the shelf"));
				_take.Tip = Texts.It(Way == VisitWay.Queue ? "It is ready at the counter." : "The shelf for orders is at the bar. Nobody has to wait there.");
			}
			if (_toGo) Add(StepKind.Do, Spot.Exit, Texts.It("Leave with your order"), Item.Coffee).Tip = Texts.It("It is packed. Have a nice day!");
			else Add(StepKind.Wait, Spot.Table, Texts.It("Drink it"), Timings.Drink, Item.Coffee, ShopSound.Click).Tip = Texts.It("Find a table. Is it clean? Is it cosy?");
		}

		/// <summary>The time on the wall at a minute of the business.</summary>
		static string Clock(long tick)
		{
			return UiKit.Clock(Business.OpeningHour + tick % Business.DayTicks / (double)Business.HourTicks);
		}

		protected override void OnAnswer(int option, bool right) => _answer = option;

		protected override bool Finish(double quality, Skill skill, bool shown)
		{
			var visit = Business.Visit;
			if (visit == null) return false;
			LastVisit = visit;
			Business.EndVisit();
			Report(new WorkResult { RoleId = RoleIds.Client, Quality = (visit.Stars - 1) / 4.0, Visit = visit });
			Over?.Invoke(visit);
			return true;
		}
	}
}

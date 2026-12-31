using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Stock;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The goods of the shop. Money goes to the supplier when the goods come and is counted as a cost when they are used, stolen
	/// or thrown away, so cash and profit are two different things. The orders for the next days are made at closing time by
	/// themselves: the owner orders a little too much, a purchasing manager and stock control do it better.
	/// The numbers 200 to 209 of <see cref="Chance"/> belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>One of so many guests wants plant milk.</summary>
		public const double PlantMilkShare = 0.10;
		/// <summary>What they wanted is sold out: this part takes something else, the others leave.</summary>
		const double TakesAnother = 0.5;
		/// <summary>The kitchen always keeps enough for this many desserts, so the player can bake.</summary>
		const int BakingReserve = 26;
		/// <summary>And so many plates, where guests can sit down.</summary>
		const int CookingReserve = 6;
		/// <summary>With less money than this only what is really needed is ordered.</summary>
		const double TightCash = 4000;
		/// <summary>Fresh goods for this long are safe, also when one delivery is late.</summary>
		const double SafeDays = 2.4;
		/// <summary>An owner who guesses orders for longer than fresh goods last.</summary>
		const double Guess = 1.12;
		/// <summary>What a purchasing manager gets on top of the price of the makers.</summary>
		const double ManagerDeal = 0.06;

		static readonly int Milk = Catalog.GoodsAt(GoodsIds.Milk);
		static readonly int PlantMilk = Catalog.GoodsAt(GoodsIds.PlantMilk);
		static readonly int ReadyDesserts = Catalog.GoodsAt(GoodsIds.Desserts);
		static readonly int Sandwiches = Catalog.GoodsAt(GoodsIds.Sandwiches);

		readonly Shelf[] _shelves = new Shelf[Catalog.Ingredients.Count];
		readonly double[] _perGuest = new double[Catalog.Ingredients.Count];
		long _nextDelivery = long.MaxValue;

		// ---- Reading ----

		/// <summary>What all goods in the shop had cost.</summary>
		public double StockValue
		{
			get
			{
				var value = State.FreshDessertsValue;
				foreach (var shelf in _shelves) value += shelf.Value();
				return value;
			}
		}

		/// <summary>What the business has: money and goods.</summary>
		public double Worth => State.Cash + State.Drawer.Money + State.CardMoney + StockValue - Owed;

		/// <summary>In the smallest unit.</summary>
		public long Left(string id) => _shelves[Catalog.GoodsAt(id)].Left();

		/// <summary>What is ordered and has not come yet.</summary>
		public long Ordered(string id)
		{
			long amount = 0;
			foreach (var delivery in State.Deliveries)
				foreach (var line in delivery.Lines)
					if (line.Id == id) amount += line.Amount;
			return amount;
		}

		/// <summary>The next delivery that brings it; null when nothing is ordered.</summary>
		public Delivery NextDelivery(string id)
		{
			Delivery next = null;
			foreach (var delivery in State.Deliveries)
				if ((next == null || delivery.At < next.At) && delivery.Lines.Exists(l => l.Id == id)) next = delivery;
			return next;
		}

		/// <summary>What the guests of a normal day use.</summary>
		public double UsedPerDay(string id)
		{
			WorkOutNeeds();
			return _perGuest[Catalog.GoodsAt(id)] * GuestsOn(1);
		}

		/// <summary>There is not enough for the guests who still come today.</summary>
		public bool RunsOutToday(string id)
		{
			if (!State.Open || IsNight) return false;
			WorkOutNeeds();
			var need = _perGuest[Catalog.GoodsAt(id)] * GuestsOn(Day);
			return need > 0 && Left(id) < need * (OpenTicks - TickOfDay) / OpenTicks * 0.9;
		}

		/// <summary>Goods below the rule they are ordered by, the shortest first.</summary>
		public List<Ingredient> RunsLow()
		{
			var low = new List<Ingredient>();
			foreach (var goods in Catalog.Ingredients)
			{
				var used = UsedPerDay(goods.Id);
				if (used > 0 && (RunsOutToday(goods.Id) || Left(goods.Id) < used * RuleOf(goods.Id).Level)) low.Add(goods);
			}
			low.Sort((a, b) => (Left(a.Id) / UsedPerDay(a.Id)).CompareTo(Left(b.Id) / UsedPerDay(b.Id)));
			return low;
		}

		public bool SomethingRunsOut
		{
			get
			{
				foreach (var goods in Catalog.Ingredients)
					if (RunsOutToday(goods.Id)) return true;
				return false;
			}
		}

		/// <summary>The rule goods are ordered by now: the player's own, or the one worked out for them.</summary>
		public OrderRule RuleOf(string id)
		{
			if (State.OrderRules.TryGetValue(id, out var rule)) return rule;
			var goods = Catalog.Ingredients[Catalog.GoodsAt(id)];
			var (level, days) = GoodRule(goods, false, false);
			return new OrderRule { Level = Math.Max(1, (int)Math.Round(level)), Days = Math.Max(1, (int)Math.Round(days)) };
		}

		// ---- The player's decisions ----

		public const int MostOrderDays = 30;

		/// <summary>Nobody orders more than can be used before it goes bad.</summary>
		public static int MostDaysOf(string id)
		{
			var days = Catalog.Ingredients[Catalog.GoodsAt(id)].Days;
			return days == 0 ? MostOrderDays : Math.Min(MostOrderDays, days);
		}

		/// <summary>Order when less than <paramref name="level"/> days are left, for <paramref name="days"/> days.</summary>
		public void SetOrderRule(string id, int level, int days)
		{
			var most = MostDaysOf(id);
			level = Math.Max(1, Math.Min(most, level));
			State.OrderRules[id] = new OrderRule { Level = level, Days = Math.Max(level, Math.Min(most, days)) };
		}

		/// <summary>Back to the order that is worked out by itself.</summary>
		public void OrderAutomatically(string id) => State.OrderRules.Remove(id);

		/// <summary>Who brings the goods while no purchasing manager chooses.</summary>
		public bool ChooseSupplier(string id)
		{
			var supplier = Catalog.Supplier(id);
			if (supplier == null || supplier.Days == 0) return false;
			State.SupplierId = id;
			return true;
		}

		/// <summary>One pack, or what the guests of a day use, by courier within the hour.</summary>
		public long ExpressAmount(string id) => Packs.For(Math.Max(1, (long)UsedPerDay(id)), Catalog.Ingredients[Catalog.GoodsAt(id)].Pack);

		public double ExpressPrice(string id) => ExpressAmount(id) * GoodsPrice(Catalog.GoodsAt(id)) * Catalog.Supplier(SupplierIds.Express).Price;

		public string WhyNotOrderNow(string id)
		{
			if (!State.Open) return "Open the shop first";
			foreach (var delivery in State.Deliveries)
				if (delivery.SupplierId == SupplierIds.Express && delivery.Lines.Exists(l => l.Id == id)) return "On the way";
			return State.Cash < ExpressPrice(id) ? "Not enough money" : null;
		}

		public string OrderNow(string id)
		{
			var problem = WhyNotOrderNow(id);
			if (problem != null) return problem;
			var express = Catalog.Supplier(SupplierIds.Express);
			var goods = Catalog.Ingredients[Catalog.GoodsAt(id)];
			Send(express, new List<DeliveryLine> { new DeliveryLine { Id = id, Amount = ExpressAmount(id), Price = GoodsPrice(Catalog.GoodsAt(id)) * express.Price } });
			return null;
		}

		// ---- What an order needs ----

		void SetUpShelves()
		{
			for (var i = 0; i < _shelves.Length; i++)
			{
				var id = Catalog.Ingredients[i].Id;
				_shelves[i] = State.Stock.Find(s => s.Id == id);
				if (_shelves[i] != null) continue;
				State.Stock.Add(_shelves[i] = new Shelf { Id = id });
				// A save from before these goods: the pastry cook goes on at once.
				if (State.LastDeliveryId == 0) continue;
				foreach (var part in Catalog.DessertRecipe)
					if (part.Goods == i) _shelves[i].Put(part.Amount * BakingReserve, Catalog.Ingredients[i].UnitPrice, Day + Catalog.Ingredients[i].Days - 1);
			}
			FindNextDelivery();
		}

		static bool NeedsMilk(Drink drink)
		{
			foreach (var part in drink.Recipe)
				if (part.Goods == Milk) return true;
			return false;
		}

		static int GoodsOf(Part part, bool plantMilk) => plantMilk && part.Goods == Milk ? PlantMilk : part.Goods;

		/// <summary>The order in the hands of the player, from the queue or from a table.</summary>
		Order Held => MyOrder ?? TableOrder;

		static long AmountIn(Part[] recipe, bool plantMilk, int goods)
		{
			long amount = 0;
			foreach (var part in recipe)
				if (GoodsOf(part, plantMilk) == goods) amount += part.Amount;
			return amount;
		}

		/// <summary>What the guest of the player gets is not for the others.</summary>
		long Reserved(int goods)
		{
			var held = Held;
			if (held == null) return 0;
			var amount = AmountIn(held.Drink.Recipe, held.PlantMilk, goods);
			if (held.Sandwich && goods == Sandwiches) amount++;
			if (held.Dish) amount += AmountIn(Catalog.DishRecipe, false, goods);
			if (!held.Dessert || State.FreshDesserts > 0) return amount;
			if (goods == ReadyDesserts) amount++;
			else if (_cook) amount += AmountIn(Catalog.DessertRecipe, false, goods);
			return amount;
		}

		long Free(int goods) => Math.Max(0, _shelves[goods].Left() - Reserved(goods));

		/// <summary>The first thing that is missing for a recipe; -1 when everything is there. <paramref name="with"/>: a drink that is made for the same guest.</summary>
		int Lacks(Part[] recipe, bool plantMilk, Drink with = null, bool withPlantMilk = false)
		{
			foreach (var part in recipe)
			{
				var goods = GoodsOf(part, plantMilk);
				var needs = part.Amount + Reserved(goods);
				if (with != null) needs += AmountIn(with.Recipe, withPlantMilk, goods);
				if (!_shelves[goods].Has(needs)) return goods;
			}
			return -1;
		}

		int LacksDesserts(Drink with = null, bool withPlantMilk = false)
		{
			if (State.FreshDesserts > (Held?.Dessert == true ? 1 : 0)) return -1;
			if (_shelves[ReadyDesserts].Has(1 + Reserved(ReadyDesserts))) return -1;
			return _cook ? Lacks(Catalog.DessertRecipe, false, with, withPlantMilk) : ReadyDesserts;
		}

		/// <summary>Something on the menu that can be made now; -1 when there is nothing.</summary>
		int Another(long number, bool noMilk)
		{
			var count = AllDrinks.Length;
			var first = (int)(Chance.Of(number, 203) * count);
			for (var i = 0; i < count; i++)
			{
				var at = (first + i) % count;
				if (_menu[at].On && CanMake(AllDrinks[at]) && !(noMilk && NeedsMilk(AllDrinks[at])) && Lacks(AllDrinks[at].Recipe, false) < 0) return at;
			}
			return -1;
		}

		double Use(Part[] recipe, bool plantMilk)
		{
			var value = 0.0;
			foreach (var part in recipe) value += _shelves[GoodsOf(part, plantMilk)].Take(part.Amount);
			return value;
		}

		/// <summary>One dessert leaves the display: made by the player first, then bought, then from the pastry cook.</summary>
		double TakeDessert()
		{
			var s = State;
			if (s.FreshDesserts > 0)
			{
				var value = s.FreshDessertsValue / s.FreshDesserts;
				if (--s.FreshDesserts == 0) s.FreshDessertsValue = 0;
				else s.FreshDessertsValue -= value;
				return value;
			}
			return _shelves[ReadyDesserts].Has(1) ? _shelves[ReadyDesserts].Take(1) : Use(Catalog.DessertRecipe, false);
		}

		/// <summary>Desserts the player can bake from what is there.</summary>
		public int CanBake
		{
			get
			{
				var most = long.MaxValue;
				foreach (var part in Catalog.DessertRecipe) most = Math.Min(most, Free(part.Goods) / part.Amount);
				return (int)most;
			}
		}

		/// <summary>Desserts that a guest can see. The pastry cook fills the display as long as there is something to bake from.</summary>
		public int DessertsOnDisplay => State.FreshDesserts + (int)_shelves[ReadyDesserts].Left() + (Best(RoleIds.PastryCook) > 0 ? CanBake : 0);

		void Bake(int desserts)
		{
			for (var i = 0; i < desserts; i++) State.FreshDessertsValue += Use(Catalog.DessertRecipe, false);
			State.FreshDesserts += desserts;
		}

		/// <summary>Somebody asked for it in vain: stock control writes it down once a day.</summary>
		void SoldOut(int goods)
		{
			var shelf = _shelves[goods];
			if (shelf.EmptyDay == Day) return;
			shelf.EmptyDay = Day;
			if (HasSoftware(SoftwareIds.Stock)) State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Stock, Kind = ActivityIds.RanOut, Negative = true, ItemId = shelf.Id });
		}

		void LeaveWithout(Waiter waiter, int goods, IBusinessListener listener)
		{
			Lose(1);
			State.Today.Missed++;
			State.Total.Missed++;
			Review review = null;
			if (IsVisitor(waiter)) VisitEnds(VisitState.SoldOut);
			else if (Chance.Of(waiter.Number, 204) < 0.3)
			{
				OneOf(RoleIds.Purchasing, waiter.Number, out var id, out var name);
				review = Write(2, goods == Milk || goods == PlantMilk ? ReasonIds.NoMilk : ReasonIds.SoldOut, id, name, RoleIds.Purchasing, listener);
			}
			Disappointed(waiter.Number, 0.12, listener);
			listener?.CustomerLeft(false, review);
		}

		// ---- Orders ----

		/// <summary>What one guest uses on average.</summary>
		void WorkOutNeeds()
		{
			_guestsWanted = Demand(false);
			_guestsServed = ServedPerHour * OpenHours * 0.95;
			Array.Clear(_perGuest, 0, _perGuest.Length);
			if (!MenuIsReady) WorkOutMenu();
			for (var i = 0; i < AllDrinks.Length; i++)
				foreach (var part in AllDrinks[i].Recipe)
				{
					var amount = part.Amount * _drinkShares[i];
					if (part.Goods == Milk)
					{
						_perGuest[Milk] += amount * (1 - PlantMilkShare);
						_perGuest[PlantMilk] += amount * PlantMilkShare;
					}
					else _perGuest[part.Goods] += amount;
				}
			// About two of three guests sit down, and those take a dessert more often.
			var desserts = DessertShare * (1 + 0.8 * Best(RoleIds.PastryCook)) * _dessertTaste * ServiceDesserts;
			var dishes = Seats == 0 ? 0 : DishShare * SeatedShare * SnackTaste(Snack.Dish, false) * Math.Min(1, Planned(RoleIds.Chef));
			if (dishes > 0)
				foreach (var part in Catalog.DishRecipe) _perGuest[part.Goods] += part.Amount * dishes;
			// Also before the first ones have come.
			_perGuest[Sandwiches] += SandwichShare * SnackTaste(Snack.Sandwich, false);
			if (Best(RoleIds.PastryCook) == 0) _perGuest[ReadyDesserts] += desserts;
			else foreach (var part in Catalog.DessertRecipe) _perGuest[part.Goods] += part.Amount * desserts;
		}

		/// <summary>Guests who want to come on a working day and at the weekend, and the most the team can serve. Orders ask for them many times.</summary>
		double _guestsWanted, _guestsServed;

		double GuestsWanted(long day) => day < State.ReadyDay ? 0 : _guestsWanted * StreetOn(_location, day);

		/// <summary>Guests expected on a day, after <see cref="WorkOutNeeds"/>: who wants to come, but not more than the team can serve.</summary>
		double GuestsOn(long day) => Math.Min(GuestsWanted(day), _guestsServed);

		double Need(int goods, long from, double days)
		{
			var guests = 0.0;
			for (; days > 0; days--, from++) guests += GuestsOn(from) * Math.Min(1, days);
			return guests * _perGuest[goods];
		}

		/// <summary>When to order and for how many days. Fresh goods are ordered every day; who guesses takes too much.</summary>
		(double Level, double Days) GoodRule(Ingredient goods, bool exact, bool tight)
		{
			if (!goods.Fresh) return tight ? (2, 3) : (2, 5);
			var guess = exact || tight ? 0 : (Planned(RoleIds.Purchasing) > 0 ? 0.93 : Planned(RoleIds.Manager) > 0 ? 0.97 : 1) * (HasSoftware(SoftwareIds.Stock) ? 0.35 : 1);
			var days = SafeDays + Math.Max(0, goods.Days * Guess - SafeDays) * guess;
			return (days, days);
		}

		/// <summary>What has to be ordered so that the shelf is full on the morning the goods come.</summary>
		List<DeliveryLine> Missing(Supplier supplier, double price, bool exact)
		{
			WorkOutNeeds();
			var lines = new List<DeliveryLine>();
			var tight = FreeCash < TightCash;
			// Days before the goods come have to be covered too.
			var from = Day + (IsNight ? 1 : 0);
			var wait = Math.Max(0, Day + supplier.Days - from);
			for (var i = 0; i < _shelves.Length; i++)
			{
				var goods = Catalog.Ingredients[i];
				var (level, days) = GoodRule(goods, exact, tight);
				if (State.OrderRules.TryGetValue(goods.Id, out var rule)) (level, days) = (rule.Level, rule.Days);
				else if (exact && !goods.Fresh) level = days;
				double least = 0;
				foreach (var part in Catalog.DessertRecipe)
					if (part.Goods == i && i != Milk) least = part.Amount * BakingReserve;
				if (Seats > 0)
					foreach (var part in Catalog.DishRecipe)
						if (part.Goods == i && i != Milk) least = Math.Max(least, part.Amount * CookingReserve);
				var have = _shelves[i].Left() + Ordered(goods.Id);
				// What the player baked is sold first.
				if (i == ReadyDesserts) have += State.FreshDesserts;
				if (have >= Math.Max(least * 0.7, Need(i, from, level + wait))) continue;
				var amount = Packs.For((long)Math.Ceiling(Math.Max(least, Need(i, from, days + wait))) - have, goods.Pack);
				if (amount > 0) lines.Add(new DeliveryLine { Id = goods.Id, Amount = amount, Price = GoodsPrice(i) * price });
			}
			return lines;
		}

		/// <summary>At closing time, for the next days.</summary>
		void OrderGoods()
		{
			var skill = Math.Min(1, Planned(RoleIds.Purchasing));
			var supplier = Catalog.Supplier(skill > 0 ? SupplierIds.Maker : State.SupplierId) ?? Catalog.Supplier(SupplierIds.Wholesale);
			// A specialist needs the numbers of the program for the best price. A manager who orders between other things gets a part of it.
			var deal = 1 - ManagerDeal * Math.Max(skill * (HasSoftware(SoftwareIds.Stock) ? 1 : 0.85), 0.2 * Math.Min(1, Planned(RoleIds.Manager)));
			var lines = Missing(supplier, supplier.Price * deal, false);
			if (Total(lines) < supplier.Smallest)
			{
				// Too little for the makers: the wholesale brings it, and sooner.
				supplier = Catalog.Supplier(SupplierIds.Wholesale);
				lines = Missing(supplier, supplier.Price * deal, false);
			}
			Send(supplier, lines);
		}

		/// <summary>The player counted the stock and ordered what is missing. A good offer makes it cheaper.</summary>
		double OrderByHand(double quality)
		{
			var supplier = Catalog.Supplier(SupplierIds.Wholesale);
			var lines = Missing(supplier, supplier.Price * (1 - HandDiscount * quality), true);
			Send(supplier, lines);
			RecordNormal(SoftwareIds.Stock, ActivityIds.StockCount, 0, 0);
			return Total(lines);
		}

		static double Total(List<DeliveryLine> lines)
		{
			var total = 0.0;
			foreach (var line in lines) total += line.Amount * line.Price;
			return total;
		}

		void Send(Supplier supplier, List<DeliveryLine> lines)
		{
			if (lines.Count == 0) return;
			var morning = (Day - 1 + Math.Max(1, supplier.Days)) * DayTicks;
			var at = supplier.Days == 0 && !IsNight && TickOfDay + HourTicks < OpenTicks ? State.Tick + HourTicks : morning;
			State.Deliveries.Add(new Delivery { Id = ++State.LastDeliveryId, SupplierId = supplier.Id, At = at, Lines = lines });
			FindNextDelivery();
		}

		void FindNextDelivery()
		{
			_nextDelivery = long.MaxValue;
			foreach (var delivery in State.Deliveries) _nextDelivery = Math.Min(_nextDelivery, delivery.At);
		}

		/// <summary>The first goods come at once: when the shop opens, or in the first minute of a save without a stock. So do new ones when an empty shop opens again.</summary>
		void FirstStock()
		{
			if (State.LastDeliveryId > 0 && (State.Deliveries.Count > 0 || Another(0, false) >= 0)) return;
			var supplier = Catalog.Supplier(SupplierIds.Wholesale);
			Receive(new Delivery { Id = ++State.LastDeliveryId, SupplierId = supplier.Id, At = State.Tick, Lines = Missing(supplier, supplier.Price, true) }, null);
		}

		void Deliveries(IBusinessListener listener)
		{
			var s = State;
			for (var i = 0; i < s.Deliveries.Count; i++)
			{
				var delivery = s.Deliveries[i];
				if (delivery.At > s.Tick) continue;
				var supplier = Catalog.Supplier(delivery.SupplierId) ?? Catalog.Supplier(SupplierIds.Wholesale);
				var arrival = delivery.Judge(supplier, Chance.Of(delivery.Id, 205));
				if (arrival == Arrival.Late)
				{
					delivery.Late = true;
					delivery.At += DayTicks;
					continue;
				}
				s.Deliveries.RemoveAt(i--);
				var missing = 0.0;
				if (arrival == Arrival.Short)
				{
					var part = 0.1 + 0.2 * Chance.Of(delivery.Id, 206);
					foreach (var line in delivery.Lines)
					{
						var less = (long)(line.Amount * part);
						line.Amount -= less;
						missing += less * line.Price;
					}
					missing = Math.Floor(missing);
				}
				Receive(delivery, listener);
				// Everything was paid for, but not everything came.
				if (missing >= 1) Fail(ActivityIds.ShortDelivery, missing, 1, null, listener);
			}
			FindNextDelivery();
		}

		void Receive(Delivery delivery, IBusinessListener listener)
		{
			foreach (var line in delivery.Lines)
			{
				var at = Catalog.GoodsAt(line.Id);
				var days = Catalog.Ingredients[at].Days;
				_shelves[at].Put(line.Amount, line.Price, days == 0 ? 0 : Day + days - 1);
			}
			var total = delivery.Total();
			State.Cash -= total;
			if (HasSoftware(SoftwareIds.Stock)) State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Stock, Kind = ActivityIds.Delivery, Money = -Math.Round(total), ItemId = delivery.SupplierId });
			listener?.Delivered(delivery);
		}

		/// <summary>At closing time what is out of date goes to the bin.</summary>
		void ThrowAway()
		{
			var (sum, most) = (0.0, 0.0);
			string worst = null;
			foreach (var shelf in _shelves)
			{
				var value = shelf.Expire(Day, out _);
				sum += value;
				if (value <= most) continue;
				most = value;
				worst = shelf.Id;
			}
			if (worst == null) return;
			Book(ref State.Today.Waste, ref State.Total.Waste, sum);
			if (HasSoftware(SoftwareIds.Stock)) State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Stock, Kind = ActivityIds.WrittenOff, Negative = true, Money = -Math.Round(sum), ItemId = worst });
		}
	}
}

using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Till;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of what the programs record. They go into the save and later into real software: never rename them.</summary>
	public static class ActivityIds
	{
		// Failures.
		public const string Unpaid = "unpaid", Refund = "refund", ShortChange = "short-change", TillTheft = "till-theft", FakeMoney = "fake-money";
		public const string DessertTheft = "dessert-theft", Spoiled = "spoiled", ShortDelivery = "short-delivery", Broken = "broken";
		// Equipment. Breaking down is negative, but not a failure: machines wear out.
		public const string ServiceDone = "service-done", BrokeDown = "broke-down", Repaired = "repaired";
		// Regular guests, by the loyalty program. The last one is negative, but no failure.
		// The owner.
		public const string GoalReached = "goal-reached", PlanChanged = "plan-changed", PlanStopped = "plan-stopped", WorksDone = "works-done";
		public const string GuestJoined = "guest-joined", PointsUsed = "points-used", GuestLost = "guest-lost";
		// The world outside.
		public const string PowerCut = "power-cut", NoWater = "no-water", Blogger = "blogger", Inspection = "inspection", BeansJump = "beans-jump";
		public const string Chargeback = "chargeback", Late = "late", NotCollected = "not-collected", CardAbuse = "card-abuse";
		// The normal day.
		public const string DaySales = "day-sales", DaySupplies = "day-supplies", DayTaxes = "day-taxes", DayWages = "day-wages", Returned = "returned";
		// Goods. The last two are negative, but no failures: food goes bad in every shop.
		public const string Delivery = "delivery", StockCount = "stock-count", WrittenOff = "written-off", RanOut = "ran-out";
		// The team. Overtime and a resignation are negative.
		public const string ShiftWorked = "shift-worked", Overtime = "overtime", Sick = "sick", Resigned = "resigned", WagesPaid = "wages-paid";
		// Bills. The last two are negative.
		public const string BillPaid = "bill-paid", TaxPaid = "tax-paid", ReportFiled = "report-filed", LatePayment = "late-payment", Fine = "fine";
		// The till. The last one is negative when money is missing: it is the sum of what other failures took, so it is not one itself.
		public const string ShiftOpened = "shift-opened", ShiftClosed = "shift-closed", CashDifference = "cash-difference";
	}

	/// <summary>Where the money of a failure is taken from.</summary>
	public enum MoneyFrom
	{
		Bank,
		/// <summary>Cash that is missing in the evening.</summary>
		Drawer,
		/// <summary>The same way as the guest paid.</summary>
		Receipt,
		/// <summary>It never came in, or it was goods.</summary>
		Nowhere,
	}

	/// <summary>What can go wrong, which program notices it, and what the owner can do then.</summary>
	public sealed class Failure
	{
		public string Id;
		/// <summary>The program that records it. Without the program the money is simply gone.</summary>
		public string App;
		/// <summary>How likely the owner gets money back by asking for it, and how much of it.</summary>
		public double Luck, Part;
		/// <summary>It is about somebody's work: the owner can talk to them.</summary>
		public bool Talk;
		/// <summary>Goods are gone, not money.</summary>
		public bool Goods => From == MoneyFrom.Nowhere && Id != ActivityIds.Unpaid;
		public MoneyFrom From;

		public static readonly IReadOnlyList<Failure> All = new[]
		{
			new Failure { Id = ActivityIds.Unpaid, From = MoneyFrom.Nowhere, App = SoftwareIds.Pos, Luck = 0.35, Part = 1 },
			new Failure { Id = ActivityIds.Refund, From = MoneyFrom.Receipt, App = SoftwareIds.Pos, Talk = true },
			new Failure { Id = ActivityIds.ShortChange, From = MoneyFrom.Drawer, App = SoftwareIds.Pos, Talk = true },
			new Failure { Id = ActivityIds.TillTheft, From = MoneyFrom.Drawer, App = SoftwareIds.Accounting, Luck = 0.4, Part = 0.7 },
			new Failure { Id = ActivityIds.FakeMoney, From = MoneyFrom.Drawer, App = SoftwareIds.Accounting },
			new Failure { Id = ActivityIds.Chargeback, From = MoneyFrom.Receipt, App = SoftwareIds.Accounting, Luck = 0.6, Part = 1 },
			new Failure { Id = ActivityIds.DessertTheft, App = SoftwareIds.Stock, From = MoneyFrom.Nowhere },
			new Failure { Id = ActivityIds.Spoiled, App = SoftwareIds.Stock, From = MoneyFrom.Nowhere },
			new Failure { Id = ActivityIds.ShortDelivery, App = SoftwareIds.Stock, Luck = 0.9, Part = 1 },
			new Failure { Id = ActivityIds.Broken, App = SoftwareIds.Stock },
			new Failure { Id = ActivityIds.Late, App = SoftwareIds.Shifts, Talk = true },
			new Failure { Id = ActivityIds.NotCollected, App = SoftwareIds.OnlineOrders, Luck = 0.6, Part = 0.5 },
			new Failure { Id = ActivityIds.CardAbuse, App = SoftwareIds.Loyalty },
		};

		public static Failure Of(string id)
		{
			foreach (var failure in All)
				if (failure.Id == id) return failure;
			return null;
		}
	}

	public enum FailureAnswer { None, Claim, Talk }

	/// <summary>
	/// What goes wrong in a real shop: guests who do not pay, theft, spoiled milk, a wrong banknote. It always costs money. The
	/// program of that part of the business records it as a negative activity; without the program the owner only sees that
	/// money is missing. Like everything here it follows from the numbers of guests and days, never from a random generator.
	/// </summary>
	public sealed partial class Business
	{
		// One of so many orders goes wrong when an average person works; owners who do everything alone miss more.
		const double UnpaidChance = 0.014;
		const double RefundChance = 0.010;
		const double ShortChangeChance = 0.007;
		const double CardAbuseChance = 0.007;
		const double OwnerCare = 1.6;
		/// <summary>The player in a shift sees the guest, but some still run.</summary>
		const double UnpaidByHand = 0.02;
		/// <summary>A drink made worse than this is given back.</summary>
		public const double RefundQuality = 0.4;

		/// <summary>What can happen once a day, and how likely.</summary>
		static readonly (string Id, double Chance)[] OfTheDay =
		{
			(ActivityIds.TillTheft, 0.05), (ActivityIds.FakeMoney, 0.06), (ActivityIds.Chargeback, 0.08), (ActivityIds.DessertTheft, 0.20),
			(ActivityIds.Spoiled, 0.22), (ActivityIds.Broken, 0.18), (ActivityIds.Late, 0.05), (ActivityIds.NotCollected, 0.35),
		};
		readonly int[] _failureTicks = new int[OfTheDay.Length];
		long _failureDay;
		int _nextFailure = int.MaxValue;

		double _unpaidChance, _refundChance, _changeChance, _abuseChance;

		/// <summary>1 for an average person; more for a careless one, less for a good one or after a talk.</summary>
		double Care(string roleId)
		{
			var sum = 0.0;
			var count = 0;
			foreach (var employee in State.Team)
			{
				if (!employee.Here || employee.RoleId != roleId) continue;
				sum += CareOf(employee);
				count++;
			}
			return count == 0 ? OwnerCare : sum / count;
		}

		double CareOf(Employee employee) => (1.7 - employee.Skill) / 0.7 * Carelessness(employee) * (Day - employee.TalkedDay < TalkDays ? 0.6 : 1);

		/// <summary>Somebody who watches over everything: a manager, or the player who works in the shop.</summary>
		double Watch => Skill(RoleIds.Manager, true) > 0 || (ShiftRole == RoleIds.Manager && !_attention.Idle) ? 0.7 : ShiftRole != null && !_attention.Idle ? 0.85 : 1;

		void WorkOutFailures()
		{
			var watch = Watch;
			_unpaidChance = UnpaidChance * Care(RoleIds.Cashier) * watch;
			var counted = Day - State.CountedDay <= 1 ? CountedCare : 1;
			// It can only happen with cash.
			_changeChance = ShortChangeChance / (1 - Catalog.CardShare) * Care(RoleIds.Cashier) * watch * counted;
			_refundChance = RefundChance * Care(RoleIds.Barista) * watch;
			_abuseChance = HasSoftware(SoftwareIds.Loyalty) ? CardAbuseChance * watch : 0;
		}

		// ---- With a guest ----

		/// <summary>The team serves a guest, and sometimes it goes wrong.</summary>
		void ServeByTeam(Order order, Waiter waiter, IBusinessListener listener)
		{
			var number = State.CustomerNumber;
			// Somebody with a name does not run away.
			var unpaid = _guest == null && Chance.Of(number, 101) < _unpaidChance;
			OneOf(RoleIds.Cashier, number, out var person, out _);
			var sale = Complete(order, unpaid, person);
			sale.Refund = !unpaid && order.Amount > 0 && Chance.Of(number, 102) < _refundChance;
			listener?.CustomerServed(sale);
			if (unpaid) Fail(ActivityIds.Unpaid, order.Amount, 1, RoleIds.Cashier, listener, LastReceipt);
			else if (sale.Refund) GiveBack(order, number, listener);
			else
			{
				if (!order.Card && Chance.Of(number, 103) < _changeChance) Fail(ActivityIds.ShortChange, 20 + 10 * (int)(Chance.Of(number, 104) * 9), 1, RoleIds.Cashier, listener, LastReceipt);
				if (_guest == null && Chance.Of(number, 105) < _abuseChance) Fail(ActivityIds.CardAbuse, order.Price, 1, null, listener, LastReceipt);
				Praise(waiter, listener);
			}
			var (annoyed, coffee) = (waiter.Annoyed(State.Tick), CoffeeOfTeam);
			if (_guest != null)
			{
				OneOf(RoleIds.Barista, _guest.Id + Day, out var barista, out _);
				Visited(_guest, order, annoyed, coffee, sale.Refund, barista, listener);
			}
			else if (!unpaid && !sale.Refund) MayComeAgain(order, annoyed, coffee, listener);
			_spareWaiter = waiter;
		}

		void GiveBack(Order order, long number, IBusinessListener listener)
		{
			var activity = Fail(ActivityIds.Refund, order.Amount, 1, RoleIds.Barista, listener, LastReceipt);
			if (Chance.Of(number, 106) < 0.5) Write(Chance.Of(number, 107) < 0.5 ? 1 : 2, ReasonIds.BadCoffee, activity.PersonId, activity.PersonName, RoleIds.Barista, listener);
		}

		/// <summary>What went wrong with the guest the player served; null when nothing did.</summary>
		Activity FailByHand(Order order, double quality, ref Sale sale)
		{
			var number = State.Total.Served;
			if (sale.Unpaid) return FailOfPlayer(ActivityIds.Unpaid, order.Amount);
			if (ShiftRole == RoleIds.Barista && quality < RefundQuality && order.Amount > 0)
			{
				sale.Refund = true;
				return FailOfPlayer(ActivityIds.Refund, order.Amount);
			}
			return ShiftRole == RoleIds.Cashier && !order.Card && quality < 0.5 ? FailOfPlayer(ActivityIds.ShortChange, 20 + 10 * (int)(Chance.Of(number, 109) * 4)) : null;
		}

		Activity FailOfPlayer(string id, double money) => Record(Failure.Of(id), money, 1, OwnerId, null, ShiftRole, null, LastReceipt);

		// ---- Once a day ----

		/// <summary>When each of these things would happen today. Only the day decides about the time; how likely it is depends on the shop at that minute.</summary>
		void PlanFailures(int tick)
		{
			if (_failureDay != Day)
			{
				_failureDay = Day;
				for (var i = 0; i < OfTheDay.Length; i++) _failureTicks[i] = 90 + (int)(Chance.Of(Day, 120 + (ulong)i) * (OpenTicks - 120));
			}
			_nextFailure = int.MaxValue;
			foreach (var at in _failureTicks)
				if (at >= tick) _nextFailure = Math.Min(_nextFailure, at);
		}

		void FailuresOfTheDay(int tick, IBusinessListener listener)
		{
			for (var i = 0; i < OfTheDay.Length; i++)
				if (_failureTicks[i] == tick) MayFail(OfTheDay[i].Id, OfTheDay[i].Chance, Chance.Of(Day, 140 + (ulong)i), Chance.Of(Day, 160 + (ulong)i), listener);
			PlanFailures(tick + 1);
		}

		void MayFail(string id, double chance, double roll, double size, IBusinessListener listener)
		{
			var s = State;
			// Behind closed doors nobody steals, pays or drops a cup. Milk still gets old.
			if (Moving && id != ActivityIds.Spoiled && id != ActivityIds.Chargeback) return;
			chance *= Watch;
			// A thief waits until nobody looks.
			var asleep = _idle.Count > 0 || (ShiftRole != null && _attention.Idle);
			switch (id)
			{
				case ActivityIds.TillTheft:
					// Only cash can be taken: a part of what lies in the drawer.
					var stolen = Math.Floor(s.Drawer.Money * (0.15 + 0.3 * size));
					if (roll < chance * (asleep ? 4 : 1) * (HasSoftware(SoftwareIds.Accounting) ? 0.5 : 1) && stolen >= 50) FailAsleep(id, stolen, 1, listener);
					break;
				case ActivityIds.DessertTheft:
					// What is counted every evening is taken less often.
					if (roll >= chance * (asleep ? 3 : 1) * (HasSoftware(SoftwareIds.Stock) ? 0.6 : 1)) break;
					var cakes = 1 + (int)(size * 3);
					var (taken, worth) = (0, 0.0);
					for (; taken < cakes && LacksDesserts() < 0; taken++) worth += TakeDessert();
					if (taken > 0) FailAsleep(id, worth, taken, listener);
					break;
				case ActivityIds.FakeMoney:
					var note = size < 0.7 ? 200 : 500;
					if (roll < chance * Care(RoleIds.Cashier) && s.Drawer.Money - s.Drawer.Float >= note) Fail(id, note, 1, RoleIds.Cashier, listener);
					break;
				case ActivityIds.Chargeback:
					if (roll >= chance) break;
					var receipt = CardReceipt(size);
					if (receipt != null) Fail(id, receipt.Total, 1, null, listener, receipt);
					break;
				case ActivityIds.Spoiled:
					var milk = 2 + (int)(size * 5);
					var litres = (int)Math.Min(milk, Free(Milk) / 1000);
					if (litres > 0 && roll < chance * (s.SupplyMinutes > 0 ? 0.4 : Care(RoleIds.Purchasing)) * (HasSoftware(SoftwareIds.Stock) ? 0.6 : 1) * (_models[2] == FirstModel(EquipmentKinds.Fridge) ? 1 : 0.5)) Fail(id, _shelves[Milk].Take(litres * 1000), litres, RoleIds.Purchasing, listener);
					break;
				case ActivityIds.Broken:
					var cups = 1 + (int)(size * 5);
					if (roll < chance) Fail(id, cups * 35, cups, null, listener);
					break;
				case ActivityIds.Late:
					var here = s.Team.FindAll(e => e.Here && e.Contract != Contract.Outsourced);
					if (here.Count == 0) break;
					var late = here[(int)(size * here.Count)];
					if (roll < chance * here.Count * CareOf(late) * (HasSoftware(SoftwareIds.Shifts) ? 0.7 : 1)) Record(Failure.Of(id), Math.Round(late.DayWage * 0.15), 1, late.Id, late.Name, late.RoleId, listener);
					break;
				case ActivityIds.NotCollected:
					if (HasSoftware(SoftwareIds.OnlineOrders) && roll < chance) Fail(id, Math.Round(90 + 160 * size), 1, null, listener);
					break;
			}
		}

		// ---- Counting and recording ----

		/// <summary>It happened because somebody did not look; when everybody worked it is nobody's fault.</summary>
		void FailAsleep(string id, double money, int count, IBusinessListener listener)
		{
			if (_idle.Count > 0) Record(Failure.Of(id), money, count, _idle[0].Id, _idle[0].Name, _idle[0].RoleId, listener);
			else if (ShiftRole != null && _attention.Idle) Record(Failure.Of(id), money, count, OwnerId, null, ShiftRole, listener);
			else Record(Failure.Of(id), money, count, null, null, null, listener);
		}

		Activity Fail(string id, double money, int count, string role, IBusinessListener listener, Receipt receipt = null)
		{
			string person = null, name = null;
			if (role != null) OneOf(role, State.Total.Served + State.Tick, out person, out name);
			return Record(Failure.Of(id), money, count, person, name, role, listener, receipt);
		}

		Activity Record(Failure failure, double money, int count, string personId, string personName, string roleId, IBusinessListener listener, Receipt receipt = null)
		{
			var s = State;
			Book(ref s.Today.Losses, ref s.Total.Losses, money);
			Take(failure.From, money, receipt);
			s.Today.Failures++;
			s.Total.Failures++;
			var activity = new Activity { Tick = s.Tick, App = failure.App, Kind = failure.Id, Negative = true, Money = -money, Count = count, PersonId = personId, PersonName = personName, RoleId = roleId, ItemId = receipt?.Number.ToString() };
			var recorded = HasSoftware(failure.App);
			if (recorded) s.Journal.Add(activity);
			else s.Unexplained[failure.App] = MissingFor(failure.App) + money;
			listener?.Failed(activity, recorded);
			return activity;
		}

		/// <summary>At closing time each program writes down the normal day.</summary>
		void RecordDay(Ledger day)
		{
			RecordNormal(SoftwareIds.Pos, ActivityIds.DaySales, day.Sales, (int)day.Served);
			RecordNormal(SoftwareIds.Stock, ActivityIds.DaySupplies, -day.Ingredients, 0);
			RecordNormal(SoftwareIds.Accounting, ActivityIds.DayTaxes, -day.Taxes - day.SocialTax, 0);
			if (PeopleHere > 0) RecordNormal(SoftwareIds.Shifts, ActivityIds.DayWages, -day.Wages, PeopleHere);
		}

		void RecordNormal(string app, string kind, double money, int count)
		{
			if (HasSoftware(app)) State.Journal.Add(new Activity { Tick = State.Tick, App = app, Kind = kind, Money = Math.Round(money), Count = count });
		}

		// ---- The owner ----

		/// <summary>Money that disappeared where no program looks.</summary>
		public double MissingFor(string app) => State.Unexplained.TryGetValue(app, out var money) ? money : 0;

		/// <summary>The plan of the CRM that would explain the missing money; null when nothing is missing or it has none.</summary>
		public Plan BlindSpot(out double missing)
		{
			missing = 0;
			foreach (var pair in State.Unexplained) missing += pair.Value;
			return missing > 0 ? Program.PlanWith(new List<string>(State.Unexplained.Keys).ToArray()) : null;
		}

		/// <summary>What the owner can still do about a failure.</summary>
		public FailureAnswer AnswerTo(Activity activity)
		{
			var failure = Failure.Of(activity.Kind);
			if (failure == null || activity.Handled) return FailureAnswer.None;
			if (failure.Luck > 0) return FailureAnswer.Claim;
			return failure.Talk && State.Team.Exists(e => e.Id == activity.PersonId) ? FailureAnswer.Talk : FailureAnswer.None;
		}

		/// <summary>Asks for the money back, or talks to the person. False when there is nothing to do.</summary>
		public bool Handle(long activityId, out double returned)
		{
			returned = 0;
			var activity = State.Journal.Find(activityId);
			if (activity == null) return false;
			switch (AnswerTo(activity))
			{
				case FailureAnswer.Talk:
					activity.Handled = true;
					return Talk(activity.PersonId);
				case FailureAnswer.Claim:
					activity.Handled = true;
					var failure = Failure.Of(activity.Kind);
					if (Chance.Of(activity.Id, 181) >= failure.Luck) return true;
					returned = Math.Round(-activity.Money * failure.Part);
					Book(ref State.Today.Losses, ref State.Total.Losses, -returned);
					State.Cash += returned;
					State.Journal.Add(new Activity { Tick = State.Tick, App = activity.App, Kind = ActivityIds.Returned, Money = returned, About = activity.Id });
					return true;
				default: return false;
			}
		}
	}
}

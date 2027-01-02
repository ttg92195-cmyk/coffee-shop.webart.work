using System;
using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using ITKamianets.Engine.Stock;

namespace WebArtWork.CoffeeShop
{
	/// <summary>One customer paid and got the order.</summary>
	public struct Sale
	{
		public string Drink;
		public bool Dessert;
		public bool Sandwich;
		public bool Dish;
		public bool StaysInside;
		public double Amount;
		/// <summary>Took the order and ran.</summary>
		public bool Unpaid;
		/// <summary>The drink was bad and the money went back.</summary>
		public bool Refund;
		/// <summary>Paid by card, not in cash.</summary>
		public bool Card;
		/// <summary>The guest is the player.</summary>
		public bool Visitor;
	}

	/// <summary>What happens in the shop minute by minute. Only the live shop listens; nobody does while time away is calculated.</summary>
	public interface IBusinessListener
	{
		void CustomerJoined();
		void CustomerLost();
		void CustomerServed(Sale sale);
		/// <summary>Somebody in the queue lost patience. <paramref name="mine"/>: it was the guest of the player. The review is null when they wrote nothing.</summary>
		void CustomerLeft(bool mine, Review review);
		void ReviewWritten(Review review);
		void Posted(SocialPost post);
		/// <summary>Something went wrong and cost money. <paramref name="recorded"/>: a program wrote it down.</summary>
		void Failed(Activity activity, bool recorded);
		/// <summary>A supplier brought goods.</summary>
		void Delivered(Delivery delivery);
		void DayEnded(Ledger day);
		/// <summary>Something outside: no power, a blogger, an inspection.</summary>
		void Happened(Activity activity);
		void ShopClosed(string reason);
	}

	/// <summary>
	/// The rules of the business, with no Unity in them. Time moves in game minutes through <see cref="Advance"/>, and the
	/// result never depends on how the time was cut into pieces: a night away gives exactly what the same night with the
	/// game open gives. Nothing here is random; what looks random is worked out from the customer and day numbers.
	/// </summary>
	public sealed partial class Business
	{
		public const int OpeningHour = 8;
		public const int OpenHours = 12;
		public const int HourTicks = 60;
		public const int OpenTicks = OpenHours * HourTicks;
		/// <summary>The night is short: 12 hours pass in 30 ticks.</summary>
		public const int NightTicks = 30;
		public const int DayTicks = OpenTicks + NightTicks;
		/// <summary>One game minute is one real second.</summary>
		public const double TickMs = BusinessClock.TickMs;

		/// <summary>The same numbers as one clock: it works out days, hours and shifts.</summary>
		public static readonly BusinessClock Clock = new BusinessClock(OpeningHour, OpenHours, NightTicks, 2, HourTicks);

		public const int QueueLimit = 8;
		public const int BigTeam = 5;
		const double StayTicks = 35;
		const double Overdraft = -5000;
		const int DaysKept = 60;

		public BusinessState State { get; }

		// Worked out from the state at the start of an hour, or after the player changed something.
		bool _ratesReady;
		double _stayNow = StayTicks;
		bool _arrivalsReady;
		double _arrivalsPerTick;
		double _servicePerTick;
		double _wagesPerHour;
		double _taxRate;
		double _dessertFactor;
		bool _cook;
		/// <summary>How well somebody cooks now; 0 when the kitchen is empty.</summary>
		double _chef;
		int _seats;

		public Business(BusinessState state)
		{
			State = state ?? throw new ArgumentNullException(nameof(state));
			// A save from before guests had patience knows only how many wait.
			while (state.Line.Count < state.Queue) state.Line.Add(new Waiter { Number = state.Line.Count, Since = state.Tick, Patience = MostPatience });
			SetUpPlan();
			SetUpShelves();
			SetUpMenu();
			SetUpLocation();
			SetUpEquipment();
			SetUpBrand();
			// A save from before there was a plan.
			if (Employed > Taxes2026.Group2People) state.TaxGroup = 3;
			if (state.PlannedWeek < 0 && state.Team.Count > 0) PlanWeek();
			LookAtTeam();
		}

		// ---- Reading ----

		public long Day => Clock.DayAt(State.Tick);
		int TickOfDay => Clock.TickOfDay(State.Tick);
		public bool IsNight => TickOfDay >= OpenTicks;

		/// <summary>The time on the shop's clock, in hours from 0 to 24.</summary>
		public double ClockHours => Clock.HoursAt(State.Tick);

		public bool HasSoftware(string id)
		{
			// Asked many times in every hour of a long time away: quicker than Contains.
			var parts = State.Software;
			for (var i = 0; i < parts.Count; i++)
				if (parts[i] == id) return true;
			return false;
		}
		public Interior CurrentInterior => InteriorOf(State.InteriorId);
		public bool CanOpen => CurrentInterior != null && ProgramPlan != null && (State.OpeningPaid || Spendable >= 0);

		public int Count(string roleId)
		{
			var count = 0;
			foreach (var employee in State.Team)
				if (employee.RoleId == roleId) count++;
			return count;
		}

		/// <summary>The skill of everybody in the role who is at work; <paramref name="now"/> leaves out who is on a pause.</summary>
		double Skill(string roleId, bool now)
		{
			var sum = 0.0;
			foreach (var employee in State.Team)
				if (employee.Here && employee.RoleId == roleId && !(now && IsIdle(employee))) sum += Able(employee);
			return sum;
		}

		/// <summary>Customers the team can serve in an hour. Missing baristas and cashiers are covered by the owner, more slowly.</summary>
		public double ServedPerHour
		{
			get
			{
				// The average of the week: mornings and evenings have different people.
				var sum = 0.0;
				for (var slot = 0; slot < WeekSlots; slot++)
				{
					var people = 0;
					foreach (var employee in State.Team)
						if ((employee.Week >> slot & 1) != 0 && employee.Contract != Contract.Outsourced) people++;
					sum += Capacity(PlannedIn(RoleIds.Barista, slot), PlannedIn(RoleIds.Cashier, slot), PlannedIn(RoleIds.Manager, slot), people);
				}
				return sum / WeekSlots;
			}
		}

		/// <summary>While somebody is on a pause nobody jumps in: the queue simply stands.</summary>
		double CapacityNow() => Capacity(Here(RoleIds.Barista) == 0 ? 0 : Math.Max(1e-9, Skill(RoleIds.Barista, true)), Here(RoleIds.Cashier) == 0 ? 0 : Math.Max(1e-9, Skill(RoleIds.Cashier, true)), Skill(RoleIds.Manager, true), PeopleHere);

		/// <summary>From the skill in each place; 0 means nobody is planned there and the owner does it.</summary>
		double Capacity(double baristas, double cashiers, double manager, int people)
		{
			if (!CanSell) return 0;
			if (!MenuIsReady) WorkOutMenu();
			double capacity;
			if (baristas == 0 && cashiers == 0) capacity = 5.8 * Alone(_baristaSpeed * _tillSpeed) / _effort;
			else capacity = Math.Min((baristas == 0 ? 7 : baristas * 11) * _baristaSpeed / _effort, (cashiers == 0 ? 10 : cashiers * 22) * _tillSpeed);
			// A small team arranges itself; a big one without a manager gets in its own way.
			if (manager > 0) capacity *= 1 + 0.10 * manager;
			else if (people >= BigTeam) capacity *= 0.70;
			// The owner is in the other shop, and nobody was told to stand in.
			if (State.Alone && manager <= 0) capacity *= baristas == 0 || cashiers == 0 ? 0.5 : 0.92;
			// More people do not make the machine quicker.
			return _machineCups > 0 ? Math.Min(capacity, _machineCups) : capacity;
		}

		/// <summary>One person who does everything waits less for machines, but a broken till hurts all the same.</summary>
		static double Alone(double speed) => speed > 1 ? 1 + (speed - 1) * 0.3 : speed;

		/// <summary>Customers who want to come in on an average day with the business as it is now.</summary>
		public double CustomersPerDay => Demand(false);

		double Demand(bool now) => Demand(now, _location);

		double Demand(bool now, Location location)
		{
			var customers = 72 * location.People * (1 + location.Talk * RatingPart * ((State.Rating - 1) / 4 * 1.5 - 0.5));
			if (location == _location) customers *= RivalFactor();
			customers *= CurrentInterior?.Appeal ?? 1;
			customers *= MenuDemand(location);
			if (!now) customers *= HappyDay(location);
			customers *= 1 + 0.35 * (now ? Skill(RoleIds.Marketing, true) : Planned(RoleIds.Marketing));
			customers *= FollowersFactor * PopularityFactor * BuzzFactor;
			if (HasSoftware(SoftwareIds.Loyalty)) customers *= 1 + 0.03 * location.Talk;
			customers *= ServiceDemand(now, location);
			return customers;
		}

		/// <summary>An average day of the week as it is planned.</summary>
		public double WagesPerDay
		{
			get
			{
				var sum = 0.0;
				foreach (var employee in State.Team)
					if (employee.StartDay <= Day) sum += WageOf(employee) * Bits(employee.Week) / WeekSlots;
				return sum;
			}
		}

		public double FixedCostsPerDay => _location.Rent + Catalog.DayPower + _morePower + EquipmentPerDay + WagesPerDay + SoftwarePerDay;

		const string KeepForOpening = "Keep the money for the opening";

		/// <summary>Why the shop closed by itself; {0} is the day.</summary>
		public const string OutOfMoney = "The shop ran out of money on {0} and closed. Cut the costs and open again: working alone always pays the rent.";

		// ---- The player's decisions. Each returns null when done, or why it cannot be done. ----

		/// <summary>Where the player looks for people.</summary>
		public HiringSoftware PeopleFrom => SoftwareLibrary.Find(SoftwareLibrary.Hiring, State.HiringSoftware);

		/// <summary>From now on rooms are drawn, or people are looked for, with this one. A CRM is chosen with one of its plans.</summary>
		public void Prefer(GameSoftware software)
		{
			if (software is InteriorSoftware) State.InteriorSoftware = software.Id;
			if (software is HiringSoftware) State.HiringSoftware = software.Id;
		}

		/// <summary>Three people who would take the job. The same day always shows the same ones; somebody new comes for each one who was hired.
		/// Each service has its own people: <paramref name="from"/> is the one of the player when it is not given.</summary>
		public List<Employee> Candidates(string roleId, HiringSoftware from = null)
		{
			from = from ?? PeopleFrom;
			var role = Catalog.Role(roleId);
			var list = new List<Employee>();
			if (role == null || !from.Knows(roleId)) return list;
			// The first service keeps the people that old saves know.
			var first = from == SoftwareLibrary.Hiring[0];
			var own = first ? 0 : Chance.Hash(from.Id);
			var mark = first ? "" : "-" + from.Id;
			for (var i = 0; list.Count < 3 && i < 12; i++)
			{
				var seed = Chance.Mix(Chance.Hash(roleId) + (State.Branch ? 977UL : 0) + own + (ulong)Day * 31 + (ulong)i * 7919);
				var candidate = new Employee
				{
					Id = roleId + "-" + Day + "-" + i + mark,
					RoleId = roleId,
					StartDay = i == 0 && Count(roleId) == 0 ? Day : Day + 1 + (long)(Chance.Unit(Chance.Mix(seed + 5)) * 5),
					Name = FreeName(Chance.Hash(roleId) + (State.Branch ? 11UL : 0) + own + (ulong)Day * 5 + (ulong)i * 7, list),
					Skill = Math.Round(0.80 + 0.45 * Chance.Unit(seed), 2),
					// The page of one shop is not a whole job, and neither are its desserts.
					Contract = roleId == RoleIds.Marketing || roleId == RoleIds.PastryCook ? Contract.HalfTime : Contract.FullTime,
				};
				// Better people ask for more, but some are a bargain.
				var ask = role.DayWage * (0.35 + 0.65 * candidate.Skill) * (0.92 + 0.16 * Chance.Unit(Chance.Mix(seed)));
				candidate.DayWage = (int)(Math.Round(ask / 10) * 10);
				if (!State.Team.Exists(e => e.Id == candidate.Id)) list.Add(candidate);
			}
			return list;
		}

		/// <summary>A first name nobody on the team or among the other candidates has.</summary>
		string FreeName(ulong start, List<Employee> others)
		{
			var names = Catalog.FirstNames;
			for (var i = 0; i < names.Length; i++)
			{
				var name = names[(int)((start + (ulong)i) % (ulong)names.Length)];
				if (!State.Team.Exists(e => e.Name == name) && !others.Exists(e => e.Name == name)) return name;
			}
			return names[(int)(start % (ulong)names.Length)];
		}

		public string WhyNotHire(string roleId)
		{
			var role = Catalog.Role(roleId);
			if (role == null) return "Unknown role";
			if (Count(roleId) >= TeamLimit(role)) return "No free place";
			if (roleId == RoleIds.Chef && CurrentInterior != null && Seats == 0) return "There are no tables here";
			if (State.TaxGroup == 2 && Employed >= Taxes2026.Group2People) return PeopleOfGroup2;
			return State.Cash <= 0 ? "Not enough money" : null;
		}

		public string Hire(Employee candidate)
		{
			var problem = WhyNotHire(candidate.RoleId);
			if (problem != null) return problem;
			if (State.Team.Exists(e => e.Id == candidate.Id)) return "Already hired";
			TakeOn(candidate);
			if (candidate.RoleId == RoleIds.Chef && Count(RoleIds.Chef) == 1) OpenTheKitchen();
			LookAtTeam();
			_ratesReady = false;
			return null;
		}

		public bool LetGo(string employeeId)
		{
			if (State.Team.RemoveAll(e => e.Id == employeeId) == 0) return false;
			State.Reviews.Forget(employeeId);
			if (!State.OwnPlan) PlanWeek();
			LookAtTeam();
			_ratesReady = false;
			return true;
		}

		public bool OpenShop()
		{
			if (State.Open || !CanOpen) return false;
			PayOpening();
			State.Open = true;
			State.ClosedReason = null;
			_ratesReady = false;
			LookAtTeam();
			FirstStock();
			if (State.Page.Published == 0) News(SocialTexts.Opened, "Sign");
			return true;
		}

		/// <summary>The owner is in the other shop now, or came back.</summary>
		internal void SetAlone(bool alone)
		{
			State.Alone = alone;
			_ratesReady = false;
		}

		/// <summary>Closes the shop: time in the business stands still, nothing is earned and nothing is paid.</summary>
		public void CloseShop()
		{
			State.Open = false;
			State.Queue = 0;
			State.Line.Clear();
			State.SeatsBusy = 0;
			EndShift();
			LookAtTeam();
		}

		// ---- Time ----

		/// <summary>
		/// Calculates the business up to a moment in real time, whether that is one frame or half a year. Returns the
		/// milliseconds that passed. A clock turned back earns nothing and loses nothing.
		/// </summary>
		public long AdvanceTo(long nowMs, IBusinessListener listener = null)
		{
			if (State.CalculatedToMs <= 0 || nowMs < State.CalculatedToMs || !State.Open)
			{
				State.CalculatedToMs = nowMs;
				return 0;
			}
			var passed = nowMs - State.CalculatedToMs;
			var ticks = (long)(passed / TickMs);
			State.CalculatedToMs += (long)(ticks * TickMs);
			Advance(ticks, listener);
			return passed;
		}

		/// <summary>Moves the business on by game minutes. Stops early if the shop runs out of money.</summary>
		/// <returns>The minutes that counted: fewer when the shop closed by itself.</returns>
		public long Advance(long ticks, IBusinessListener listener = null)
		{
			var all = ticks;
			while (ticks > 0 && State.Open)
			{
				// Nothing happens at night.
				var night = TickOfDay;
				if (night >= OpenTicks)
				{
					var rest = Math.Min(ticks, DayTicks - night);
					State.Tick += rest;
					ticks -= rest;
					continue;
				}
				var quiet = QuietMinutes(night, ticks);
				if (quiet > 0)
				{
					ticks -= quiet;
					continue;
				}
				Step(night, listener);
				ticks--;
			}
			return all - ticks;
		}

		/// <summary>
		/// Minutes in which nobody comes, waits or works by hand, and nothing is planned. The same sums as in <see cref="Step"/>, in the
		/// same order, without asking every minute what could happen. Returns how many minutes passed; 0 when something happens now.
		/// </summary>
		int QuietMinutes(int tick, long most)
		{
			var s = State;
			if (s.Queue > 0 || !_dayReady || !_ratesReady || !_arrivalsReady || ShiftRole != null || WantsOrder || VisitGoesOn || (s.SupplyMinutes | s.BookMinutes) != 0) return 0;
			var inHour = tick % HourTicks;
			// The first and the last minute of an hour have their own work.
			if (inHour == 0) return 0;
			var end = tick - inHour + HourTicks - 1;
			end = Math.Min(end, Math.Min(Math.Min(_nextChange, _nextFailure), _nextRegular));
			if (tick <= PostTick) end = Math.Min(end, PostTick);
			end = (int)Math.Min(end, Math.Min(tick + most, tick + (_nextDelivery - s.Tick)));
			var (arrivals, service, leave, seats) = (s.ArrivalPart, s.ServicePart, s.LeavePart, s.SeatsBusy);
			var (perTick, work, stay) = (_arrivalsPerTick, _servicePerTick, _stayNow);
			var at = tick;
			while (at < end)
			{
				var next = arrivals + perTick;
				if (next >= 1) break;
				arrivals = next;
				service += work;
				if (service > 1) service = 1;
				if (seats > 0)
				{
					leave += seats / stay;
					while (leave >= 1 && seats > 0)
					{
						leave -= 1;
						seats--;
					}
				}
				at++;
			}
			if (at == tick) return 0;
			(s.ArrivalPart, s.ServicePart, s.LeavePart, s.SeatsBusy) = (arrivals, service, leave, seats);
			s.Tick += at - tick;
			return at - tick;
		}

		/// <summary>The first minute of a day, or the first one after the game was loaded.</summary>
		bool _dayReady;

		void Step(int tick, IBusinessListener listener)
		{
			var s = State;

			if ((tick == 0 || !_dayReady) && s.StaffDay != Day) StaffMorning(listener);
			if (tick == 0 || !_dayReady) WorksMorning(listener);
			if (!_ratesReady || tick % HourTicks == 0 || tick >= _nextChange) WorkOutRates(tick / HourTicks);
			else if (!_arrivalsReady) WorkOutArrivals(tick / HourTicks);

			if (tick == 0 || !_dayReady)
			{
				if (s.TillDay != Day) OpenTill();
				if (s.BillsDay != Day)
				{
					BillsMorning(listener);
					if (!s.Open) return;
					RivalsMorning();
					EquipmentMorning(listener);
					OutsideMorning(listener);
				}
				if (s.RegularsDay != Day)
				{
					s.RegularsDay = Day;
					RegularsMorning(listener);
					WorkOutArrivals(tick / HourTicks);
				}
				PlanRegulars(tick);
				if (s.LastDeliveryId == 0) FirstStock();
				if (_failureDay != Day) PlanFailures(tick);
				_dayReady = true;
			}
			// The morning may have changed the plan: this hour already belongs to the new one.
			if (!_ratesReady) WorkOutRates(tick / HourTicks);
			if (s.Tick >= _nextDelivery) Deliveries(listener);
			if (tick == PostTick) PostsOfTheDay(listener);
			if (tick >= _nextFailure) FailuresOfTheDay(tick, listener);

			if (tick % HourTicks == 0)
			{
				CostsOfTheHour();
				OutsideHour(tick / HourTicks, listener);
			}

			s.ArrivalPart += _arrivalsPerTick;
			while (s.ArrivalPart >= 1)
			{
				s.ArrivalPart -= 1;
				Arrive(0, listener);
			}
			if (tick >= _nextRegular) RegularsCome(tick, listener);

			if (WantsOrder) TakeOrder(listener);

			// Work does not pile up while nobody waits: at most one order can be ready in advance.
			s.ServicePart = TeamServes ? s.ServicePart + _servicePerTick : Math.Min(1, s.ServicePart + _servicePerTick);
			// An order from the phone does not stand in the queue.
			if (VisitGoesOn) VisitorsOrder(listener);
			while (s.ServicePart >= 1 && TeamServes)
			{
				var at = NextInLine();
				if (at < 0)
				{
					s.ServicePart = 1;
					break;
				}
				s.ServicePart -= 1;
				var waiter = TakeAt(at);
				_guest = RegularOf(waiter.Number);
				var visitor = IsVisitor(waiter);
				_wanted = visitor ? Array.IndexOf(AllDrinks, Visit.Drink) : -1;
				var order = NextOrder(_teamOrder, out var missing);
				_wanted = -1;
				if (order == null) LeaveWithout(waiter, missing, listener);
				else if (visitor)
				{
					PayAsVisitor(order, listener);
					// Time to think at the till is not waiting.
					VisitorHasIt(Math.Min(1, ((Visit.Asked ? Visit.AskedAt : s.Tick) - Visit.Since) / (double)Visit.Patience));
				}
				else ServeByTeam(order, waiter, listener);
				_guest = null;
			}
			if (s.Queue > 0) LosePatience(listener);
			if (ShiftRole != null) Neglect(listener);

			var kept = SeatOfVisitor;
			if (s.SeatsBusy > kept)
			{
				s.LeavePart += (s.SeatsBusy - kept) / _stayNow;
				while (s.LeavePart >= 1 && s.SeatsBusy > kept)
				{
					s.LeavePart -= 1;
					s.SeatsBusy--;
				}
			}

			if ((s.SupplyMinutes | s.BookMinutes) != 0) UseMinutes();
			s.Tick++;
			if ((tick + 1) % HourTicks == 0) EndHour();
			if (tick == OpenTicks - 1) EndDay(listener);
		}

		/// <summary>Somebody comes in and queues, or sees the queue and goes. The number of a stranger is the next one; a regular brings their own.</summary>
		void Arrive(long number, IBusinessListener listener)
		{
			var s = State;
			s.Today.Arrived++;
			s.Total.Arrived++;
			s.HourArrived++;
			if (number == 0) number = s.Total.Arrived;
			if (s.Queue < QueueLimit)
			{
				Join(number);
				listener?.CustomerJoined();
				return;
			}
			Lose(1);
			listener?.CustomerLost();
			_guest = RegularOf(number);
			Complain(number, true, listener);
			_guest = null;
			Disappointed(number, 0.10, listener);
		}

		/// <summary>Counted at the start of an hour: what changes in between costs something from the next one.</summary>
		void CostsOfTheHour()
		{
			var s = State;
			// People get their money twice a month.
			Book(ref s.Today.Wages, ref s.Total.Wages, _wagesPerHour);
			s.WagesOwed += _wagesPerHour;
			GrowBills();
		}

		void Lose(int count)
		{
			State.Today.Lost += count;
			State.Total.Lost += count;
			State.HourLost += count;
		}

		/// <summary>A cost on the day it belongs to. It is paid at another time: goods before, wages and bills later.</summary>
		static void Book(ref double today, ref double total, double amount)
		{
			today += amount;
			total += amount;
		}

		void WorkOutArrivals(int hour)
		{
			var dayMood = 0.88 + 0.24 * Chance.Unit(Chance.Mix((ulong)Day * 104729));
			var demand = Demand(true);
			CountStrangers(demand);
			_arrivalsPerTick = Moving ? 0 : _strangers * demand * OutsideGuests * dayMood * StreetOn(_location, Day) * _location.Hours[hour] / OpenTicks;
			if (State.HappyHour && IsHappy(hour)) _arrivalsPerTick *= HappyGuests;
			_arrivalsReady = true;
		}

		void WorkOutRates(int hour)
		{
			var s = State;
			LookAtTeam();
			WorkOutSupply(hour);
			WorkOutArrivals(hour);
			_servicePerTick = CapacityNow() / HourTicks;
			var (wages, social) = (0.0, 0.0);
			var half = HalfShift;
			foreach (var employee in s.Team)
				if (employee.Here)
				{
					var wage = WageOf(employee, half);
					wages += wage;
					if (employee.Contract != Contract.Outsourced) social += wage;
				}
			_wagesPerHour = wages / OpenHours;
			_socialPerHour = social * Taxes2026.WageSocial / OpenHours;
			WorkOutBills();

			var cook = Here(RoleIds.PastryCook) > 0 ? Skill(RoleIds.PastryCook, true) : Best(RoleIds.PastryCook);
			_dessertFactor = (cook > 0 ? (1 + 0.8 * cook) * _ovenTaste : 1) * _displayTaste;
			_cook = Best(RoleIds.PastryCook) > 0;
			_chef = Math.Min(1.2, Skill(RoleIds.Chef, true));
			WorkOutService();
			_seats = Seats + (TerraceIsOpen ? _location.Terrace : 0);
			_stayNow = _stayTicks * WeatherStay;
			WorkOutFailures();
			CheckGoodsOfMenu();
			if (!MenuIsReady) WorkOutMenu();
			_ratesReady = true;
		}

		/// <summary>What the next guest wants. Worked out from the guest's number, so it is the same however time was cut. Null when it is
		/// sold out and they do not want anything else.</summary>
		Order NextOrder(out int missing) => NextOrder(new Order(), out missing);

		/// <summary>Guests of the team are served at once, so all of them share one order.</summary>
		readonly Order _teamOrder = new Order();

		Order NextOrder(Order order, out int missing)
		{
			missing = -1;
			var s = State;
			if (!_ratesReady) WorkOutRates(TickOfDay / HourTicks);
			var luck = Chance.Mix((ulong)(++s.CustomerNumber) * 2654435761);
			var hour = Math.Min(OpenHours - 1, TickOfDay / HourTicks);
			var usual = _guest == null ? -1 : Favourite(_guest, hour);
			var line = _wanted >= 0 ? _wanted : usual >= 0 ? usual : ChooseDrink(Chance.Unit(luck), hour);
			var drink = AllDrinks[line];
			var plant = _wanted < 0 && _guest == null && NeedsMilk(drink) && Chance.Of(s.CustomerNumber, 201) < PlantMilkShare;
			var lacks = Lacks(drink.Recipe, plant);
			if (lacks >= 0)
			{
				SoldOut(missing = lacks);
				line = _wanted < 0 && Chance.Of(s.CustomerNumber, 202) < TakesAnother ? Another(s.CustomerNumber, plant) : -1;
				if (line < 0) return null;
				drink = AllDrinks[line];
				plant = false;
			}
			order.Kind = KindOf(s.CustomerNumber);
			var stays = order.Kind != GuestKind.Hurry && s.SeatsBusy < _seats;
			if (_wanted >= 0) stays = !Visit.TakeAway && !Visit.Reserved && s.SeatsBusy < _seats;
			// Whoever eats a meal takes nothing sweet with it.
			var dish = _wanted >= 0 ? Visit.Snack == Snack.Dish : stays && _chef > 0 && _dishTaste > 0 && Chance.Of(s.CustomerNumber, 242) < DishShare * _chef * _dishTaste * DishHours[hour];
			if (dish && (lacks = Lacks(Catalog.DishRecipe, false, drink, plant)) >= 0)
			{
				SoldOut(lacks);
				dish = false;
			}
			var chance = (stays ? 0.30 * _waiterFactor : 0.12) * _suggested * _dessertFactor * (s.FreshDesserts > 0 ? FreshDessertsFactor : 1) * _dessertTaste * DessertHours[hour];
			var dessert = _wanted >= 0 ? Visit.Snack == Snack.Dessert : !dish && Chance.Unit(Chance.Mix(luck + 2)) < chance;
			if (dessert && (lacks = LacksDesserts(drink, plant)) >= 0)
			{
				SoldOut(lacks);
				dessert = false;
			}
			var sandwich = _wanted >= 0 ? Visit.Snack == Snack.Sandwich : !dish && !dessert && _sandwichTaste > 0 && Chance.Of(s.CustomerNumber, 240) < SandwichShare * _sandwichTaste * SandwichHours[hour];
			if (sandwich && !_shelves[Sandwiches].Has(1 + Reserved(Sandwiches)))
			{
				SoldOut(Sandwiches);
				sandwich = false;
			}
			order.Drink = drink;
			order.PlantMilk = plant;
			order.Card = _supply != Supply.Candles && Chance.Of(s.CustomerNumber, 210) < Catalog.CardShare;
			order.Dessert = dessert;
			order.WantsToStay = stays;
			order.Sandwich = sandwich;
			order.Dish = dish;
			// Who ordered with the phone pays what the button said, also when a happy hour is over by now.
			var told = _wanted >= 0 && Visit.DrinkPrice > 0;
			order.Price = told ? Visit.DrinkPrice : PriceNow(_menu[line], hour);
			// A guest who was told the price gets exactly that one.
			var snack = order.Food == Snack.None ? null : _wanted >= 0 ? SnackLine(order.Food) : SnackLine(order.Food, Chance.Of(s.CustomerNumber, 241));
			order.SnackId = snack?.Id;
			order.SnackPrice = snack == null ? 0 : told ? Visit.SnackPrice : SnackPriceNow(snack, hour);
			order.Amount = order.Price + order.SnackPrice;
			order.FullPrice = (int)order.Price;
			order.Regular = _guest;
			if (_guest != null) UseCard(_guest, order);
			return order;
		}

		Sale Complete(Order order, bool unpaid, string personId)
		{
			var s = State;
			if (!_ratesReady) WorkOutRates(TickOfDay / HourTicks);
			// Who does not pay does not sit down either.
			var stays = order.WantsToStay && !unpaid && s.SeatsBusy < _seats;
			if (stays) s.SeatsBusy++;

			var amount = order.Amount;
			var ingredients = Use(order.Drink.Recipe, order.PlantMilk) + (order.Dessert ? TakeDessert() : order.Sandwich ? _shelves[Sandwiches].Take(1) : order.Dish ? Use(Catalog.DishRecipe, false) : 0);

			Ring(order, unpaid, stays, personId);
			Book(ref s.Today.Ingredients, ref s.Total.Ingredients, ingredients);
			if (!unpaid) TaxSale(amount);
			s.Today.Served++;
			s.Total.Served++;
			s.HourServed++;
			return new Sale { Drink = order.Drink.Name, Dessert = order.Dessert, Sandwich = order.Sandwich, Dish = order.Dish, StaysInside = stays, Amount = amount, Unpaid = unpaid, Card = order.Card };
		}

		void EndHour()
		{
			var s = State;
			// The owner wipes the tables too, but cannot keep up with a full shop.
			s.Cleanliness = Clamp(s.Cleanliness - s.HourServed * 0.004 + 0.02 + _washing + 0.10 * Skill(RoleIds.Cleaner, true) + 0.03 * Skill(RoleIds.Waiter, true), 0.2, 1);

			if (s.HourServed + s.HourLost > 0)
			{
				var served = s.HourServed / (double)(s.HourServed + s.HourLost);
				var baristas = Here(RoleIds.Barista);
				var coffee = baristas > 0 ? Clamp((Skill(RoleIds.Barista, false) / baristas - 0.6) / 0.65, 0, 1) : 0.4;
				coffee = Clamp(coffee + _coffeeQuality, 0, 1);
				var score = 0.50 * served * served + 0.20 * s.Cleanliness + 0.15 * (CurrentInterior?.Comfort ?? 0) + 0.15 * coffee;
				var target = 1 + 4 * score;
				s.Rating = Clamp(s.Rating + (target - s.Rating) * 0.02, 1, 5);
			}
			s.HourArrived = s.HourServed = s.HourLost = 0;
			_ratesReady = false;
		}

		void EndDay(IBusinessListener listener)
		{
			var s = State;
			VisitorGoesHome();
			TableOrder = null;
			// Whoever still waits at closing time goes home without coffee.
			foreach (var waiter in s.Line)
			{
				if (IsVisitor(waiter)) VisitEnds(VisitState.Left);
				Disappointed(waiter.Number, 0.05, listener);
			}
			Lose(s.Queue);
			s.HourLost = 0;
			s.Queue = 0;
			s.Line.Clear();
			MyOrder = null;
			s.SeatsBusy = 0;
			s.ArrivalPart = s.ServicePart = s.LeavePart = 0;
			s.Cleanliness = Math.Min(1, s.Cleanliness + 0.10);

			ThrowAway();
			Counting = false;
			WorkOutSupply(OpenHours);
			BrandEvening();

			var day = s.Today;
			day.Day = s.Tick / DayTicks + 1;
			s.Days.Add(day);
			if (s.Days.Count > DaysKept) s.Days.RemoveAt(0);
			s.Today = new Ledger();
			RecordDay(day);
			CloseTill(day);
			EquipmentEvening(day);
			OrderGoods();
			StaffEvening(day, listener);
			GoalsOfTheDay(listener);
			day.Round();
			listener?.DayEnded(day);

			// Goods are money too: a big delivery alone never closes the shop.
			if (Worth + (s.Loan?.Left ?? 0) < Overdraft && day.Profit < 0 && ProfitOfTheWeek < 0)
			{
				CloseByItself(CanSell ? OutOfMoney : NothingToSellAt, day.Day, listener);
			}
		}

		/// <summary>One bad day happens: rain, a holiday, no power. A bad week is something else.</summary>
		double ProfitOfTheWeek
		{
			get
			{
				var sum = 0.0;
				for (var i = Math.Max(0, State.Days.Count - 7); i < State.Days.Count; i++) sum += State.Days[i].Profit;
				return sum;
			}
		}

		void CloseByItself(string reason, long day, IBusinessListener listener)
		{
			State.Open = false;
			State.ClosedReason = string.Format(reason, day);
			listener?.ShopClosed(State.ClosedReason);
		}

		static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
	}
}

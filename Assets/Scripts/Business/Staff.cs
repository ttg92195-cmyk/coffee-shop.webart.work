using ITKamianets.Engine.Business;
using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The team as people: a week plan, overtime, mood, growth, sick days and people who leave. A day has a morning and an
	/// evening. Baristas and cashiers work one or both of them, the others come for a working day of eight hours. Without the
	/// player the plan is made every Monday, somebody steps in for the sick, and who leaves is replaced.
	/// Random numbers 220 to 229 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>Seven days with a morning and an evening.</summary>
		public const int WeekSlots = 14;
		public const int HalfTicks = OpenTicks / 2;
		/// <summary>The law of Ukraine: 40 hours a week, and each hour above it is paid twice (Labour Code, articles 50 and 106).</summary>
		public const double NormalHours = 40;
		const double HalfHours = 6, DayHours = 8;
		/// <summary>With a shift planner people go home when it is quiet, so a normal week is no overtime.</summary>
		const double PlannedHalfHours = 5.7;
		/// <summary>What one barista or cashier works in a week that was planned by itself.</summary>
		const int HalvesOfAWeek = 7;
		const int DaysOfAWeek = 5;
		const int PayEvery = 15;
		public const double GoodMood = 0.7;
		const double BadMood = 0.36;
		const int Notice = 14;
		/// <summary>So many days have to pass before somebody else leaves.</summary>
		const int OneLeavesIn = 30;
		public const double BestSkill = 1.25;
		const int FirstDays = 5;

		/// <summary>The team changes at the change of the shift.</summary>
		int SlotNow => WeekPlan.Slot(WeekdayOf(Day), Clock.ShiftAt(State.Tick), Clock.Shifts);
		long Week => (Day - 1 + WeekdayOf(1)) / 7;

		static readonly string[] InHalves = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(Catalog.Roles, r => r.FirstDay), r => r.Id));

		public static bool WorksInHalves(string roleId)
		{
			foreach (var id in InHalves)
				if (id == roleId) return true;
			return false;
		}

		/// <summary>In the shop at this moment by the plan.</summary>
		public bool IsHere(Employee employee) => employee.Here;

		/// <summary>People of the role who are at work now. <see cref="Count"/> also counts who is at home.</summary>
		public int Here(string roleId)
		{
			var count = 0;
			foreach (var employee in State.Team)
				if (employee.Here && employee.RoleId == roleId) count++;
			return count;
		}

		public int PeopleHere
		{
			get
			{
				var count = 0;
				foreach (var employee in State.Team)
					if (employee.Here && employee.Contract != Contract.Outsourced) count++;
				return count;
			}
		}

		bool CanWork(Employee employee, long day) => employee.StartDay <= day && employee.SickUntil < day && (employee.LeavingDay == 0 || day <= employee.LeavingDay);

		void SeeWhoIsHere()
		{
			var slot = SlotNow;
			foreach (var employee in State.Team)
			{
				var here = (employee.Week >> slot & 1) != 0 && CanWork(employee, Day);
				if (here == employee.Here) continue;
				employee.Here = here;
				// People come and go: the shop has to show it.
				IdleVersion++;
			}
		}

		/// <summary>The shifts of the week in which nobody of the role is planned: the owner works then.</summary>
		public int EmptyShifts(string roleId)
		{
			var empty = 0;
			for (var slot = 0; slot < WeekSlots; slot++)
				if (PlannedIn(roleId, slot) <= 0) empty++;
			return empty;
		}

		const double HalfTimeEffect = 0.65, HalfTimeEnough = 0.90, OutsideEffect = 0.60;

		/// <summary>New people are slower in their first days, and who comes for half a day or from outside does less.</summary>
		static double Able(Employee employee)
		{
			var skill = employee.HiredDay >= 0 && employee.DaysWorked < FirstDays && employee.Contract != Contract.Outsourced ? employee.Skill * (0.8 + 0.04 * employee.DaysWorked) : employee.Skill;
			return employee.Contract == Contract.FullTime ? skill : skill * (employee.Contract == Contract.Outsourced ? OutsideEffect : employee.RoleId == RoleIds.Marketing || employee.RoleId == RoleIds.PastryCook ? HalfTimeEnough : HalfTimeEffect);
		}

		/// <summary>The skill of the role over a whole week, as it is planned.</summary>
		double Planned(string roleId)
		{
			var sum = 0.0;
			foreach (var employee in State.Team)
				if (employee.RoleId == roleId) sum += Able(employee) * Bits(employee.Week) / WeekSlots;
			return sum;
		}

		double PlannedIn(string roleId, int slot)
		{
			var sum = 0.0;
			foreach (var employee in State.Team)
				if (employee.RoleId == roleId && (employee.Week >> slot & 1) != 0) sum += Able(employee);
			return sum;
		}

		static int Bits(int mask)
		{
			var count = 0;
			for (; mask != 0; mask &= mask - 1) count++;
			return count;
		}

		static int DaysIn(int mask)
		{
			var days = 0;
			for (var day = 0; day < 7; day++)
				if ((mask >> day * 2 & 3) != 0) days++;
			return days;
		}

		/// <summary>Hours of this week by the plan.</summary>
		public double HoursOf(Employee employee) => HoursOf(employee, HalfShift);

		/// <summary>Hours of one half of a day; the program plans them without a gap.</summary>
		double HalfShift => HasSoftware(SoftwareIds.Shifts) ? PlannedHalfHours : HalfHours;

		static double HoursOf(Employee employee, double half) => WorksInHalves(employee.RoleId) ? Bits(employee.Week) * half : employee.Contract == Contract.Outsourced ? 0 : DaysIn(employee.Week) * (employee.Contract == Contract.HalfTime ? DayHours / 2 : DayHours);

		public double OvertimeOf(Employee employee) => Math.Max(0, HoursOf(employee) - NormalHours);

		/// <summary>What this person costs in a full open day, with the overtime of the week spread over it.</summary>
		double WageOf(Employee employee) => WageOf(employee, HalfShift);

		static double WageOf(Employee employee, double half)
		{
			if (employee.Contract == Contract.Outsourced) return Catalog.Role(employee.RoleId).Outside;
			var wage = employee.Contract == Contract.HalfTime ? employee.DayWage / 2.0 : employee.DayWage;
			var hours = HoursOf(employee, half);
			return hours <= NormalHours ? wage : wage * (1 + (hours - NormalHours) / hours);
		}

		// ---- The plan ----

		/// <summary>The player changed the plan by hand: it is repeated every week until it is planned by itself again.</summary>
		public bool OwnPlan => State.OwnPlan;

		/// <summary>Puts somebody into a shift of the week, or takes them out.</summary>
		public bool SetShift(string employeeId, int slot, bool works)
		{
			var employee = State.Team.Find(e => e.Id == employeeId);
			if (employee == null || slot < 0 || slot >= WeekSlots) return false;
			State.OwnPlan = true;
			var bits = WorksInHalves(employee.RoleId) ? 1 << slot : 3 << slot / 2 * 2;
			employee.Shifts = works ? employee.Shifts | bits : employee.Shifts & ~bits;
			employee.Week = employee.Shifts;
			TeamChanged();
			return true;
		}

		public void PlanByItself()
		{
			State.OwnPlan = false;
			PlanWeek();
			TeamChanged();
		}

		void TeamChanged()
		{
			LookAtTeam();
			_ratesReady = false;
		}

		readonly List<Employee> _planned = new List<Employee>();

		void PlanWeek()
		{
			if (!State.OwnPlan)
				foreach (var role in Catalog.Roles) PlanRole(role);
			foreach (var employee in State.Team) employee.Week = employee.Shifts;
			for (var i = 0; i < State.Team.Count; i++)
				if (State.Team[i].SickUntil >= Day) StepIn(State.Team[i]);
		}

		/// <summary>
		/// Two people share the week: each is alone on two days, both come on the other three, and each has two days off. One
		/// person takes the weekend and three mornings. The owner does what is left.
		/// </summary>
		void PlanRole(Role role)
		{
			_planned.Clear();
			foreach (var employee in State.Team)
			{
				if (employee.RoleId != role.Id || employee.LeavingDay != 0) continue;
				// A company from outside works every day.
				if (employee.Contract == Contract.Outsourced) employee.Shifts = (1 << WeekSlots) - 1;
				else _planned.Add(employee);
			}
			// Who leaves keeps their shifts until the last day; a new person takes their place.
			for (var i = 0; i < _planned.Count; i++)
			{
				var turn = i / 2 * 2;
				var mask = 0;
				if (role.FirstDay)
				{
					var alone = i % 2 == 0 && i == _planned.Count - 1;
					if (alone)
						// Saturday, Sunday and the mornings of Monday, Tuesday and Friday.
						mask = 3 << 10 | 3 << 12 | 1 | 1 << 2 | 1 << 8;
					else
						for (var day = 0; day < 7; day++)
						{
							var at = (day + turn) % 7;
							if (day < 2) mask |= i % 2 == 0 ? 0 : 3 << at * 2;
							else if (day < 4) mask |= i % 2 == 0 ? 3 << at * 2 : 0;
							else mask |= 1 << at * 2 + i % 2;
						}
				}
				else if (i % 2 == 0)
					// Monday and Tuesday are the quiet days.
					for (var day = 2; day < 7; day++) mask |= 3 << day * 2;
				else mask = 3 | 3 << 2;
				_planned[i].Shifts = mask;
			}
		}

		/// <summary>A free colleague takes the shifts of somebody who is ill, but nobody works more than two shifts above the normal week.</summary>
		void StepIn(Employee sick)
		{
			var halves = WorksInHalves(sick.RoleId);
			for (var slot = SlotNow / 2 * 2; slot < WeekSlots; slot++)
			{
				if ((sick.Week >> slot & 1) == 0 || Day + slot / 2 - WeekdayOf(Day) > sick.SickUntil) continue;
				sick.Week &= ~(1 << slot);
				Employee best = null;
				foreach (var other in State.Team)
				{
					if (other == sick || other.RoleId != sick.RoleId || (other.Week >> slot & 1) != 0 || !CanWork(other, Day + slot / 2 - WeekdayOf(Day))) continue;
					if (Bits(other.Week) >= (halves ? HalvesOfAWeek + 2 : (DaysOfAWeek + 1) * 2)) continue;
					if (best == null || Bits(other.Week) < Bits(best.Week)) best = other;
				}
				if (best != null) best.Week |= 1 << slot;
			}
		}

		// ---- Every morning ----

		static long NumberOf(Employee employee, long day) => (long)Chance.Hash(employee.Id) * 4001 + day;

		void StaffMorning(IBusinessListener listener)
		{
			var s = State;
			var first = s.StaffDay == 0;
			s.StaffDay = Day;
			if (first || s.PlannedWeek != Week)
			{
				s.PlannedWeek = Week;
				PlanWeek();
			}
			for (var i = 0; i < s.Team.Count; i++)
			{
				var employee = s.Team[i];
				if (employee.Contract == Contract.Outsourced || !CanWork(employee, Day) || (employee.Week >> WeekdayOf(Day) * 2 & 3) == 0) continue;
				// Tired people are ill more often.
				if (Chance.Of(NumberOf(employee, Day), 220) >= 0.008 * (1.7 - employee.Mood)) continue;
				employee.SickUntil = Day + 1 + (int)(Chance.Of(NumberOf(employee, Day), 221) * 4);
				RecordStaff(ActivityIds.Sick, employee, 0, (int)(employee.SickUntil - Day + 1), false);
				StepIn(employee);
			}
			TeamChanged();
		}

		// ---- Every evening ----

		void StaffEvening(Ledger day, IBusinessListener listener)
		{
			var s = State;
			var guests = day.Served + day.Lost;
			var lost = guests == 0 ? 0 : day.Lost / (double)guests;
			var manager = Here(RoleIds.Manager) > 0;
			var worked = 0;
			var today = WeekdayOf(Day) * 2;
			foreach (var employee in s.Team)
			{
				if (employee.StartDay > Day || employee.Contract == Contract.Outsourced) continue;
				employee.Mood = Clamp(employee.Mood + (MoodWanted(employee, lost, manager) - employee.Mood) * 0.045, 0, 1);
				if (CanWork(employee, Day) && (employee.Week >> today & 3) != 0)
				{
					worked++;
					employee.DaysWorked++;
					// The better somebody is, the slower they still grow.
					employee.Skill = Math.Min(BestSkill, employee.Skill + 0.0009 * (manager ? 1.5 : 1) * Math.Max(0, BestSkill - employee.Skill) / 0.3);
				}
				if (WantsRaise(employee))
				{
					if (employee.AskedDay == 0) employee.AskedDay = Day;
					else if (s.CareForTeam && Day - employee.AskedDay >= 14) GiveRaise(employee);
				}
				else employee.AskedDay = 0;
			}
			if (worked > 0) RecordNormal(SoftwareIds.Shifts, ActivityIds.ShiftWorked, 0, worked);
			WhoLeaves();
			if (WeekdayOf(Day) == 6)
				foreach (var employee in s.Team)
				{
					var hours = OvertimeOf(employee);
					if (hours >= 1 && employee.StartDay <= Day) RecordStaff(ActivityIds.Overtime, employee, -Math.Max(0, WageOf(employee) - employee.DayWage) * Bits(employee.Week) / 2, (int)Math.Round(hours), true);
				}
			if (Day % PayEvery == 0 || s.WagesLate) PayWages();
		}

		double MoodWanted(Employee employee, double lost, bool manager)
		{
			var hours = HoursOf(employee);
			var wanted = 0.70 + (manager && employee.RoleId != RoleIds.Manager ? 0.10 : 0);
			wanted += Clamp(employee.DayWage / (double)FairWage(employee) - 1, -0.15, 0.10);
			wanted -= Math.Max(0, hours - 42) / 6 * 0.13;
			if (DaysIn(employee.Week) == 7) wanted -= 0.12;
			wanted -= Math.Min(0.20, lost * 0.5);
			if (Day - employee.TalkedDay < TalkDays) wanted += 0.08;
			if (employee.AskedDay > 0 && Day - employee.AskedDay > 14) wanted -= 0.12;
			return wanted;
		}

		/// <summary>1 in a normal mood, more when somebody is unhappy: more pauses and more mistakes.</summary>
		static double Carelessness(Employee employee) => Math.Max(0.8, 1 + (GoodMood - employee.Mood) * 1.2);

		/// <summary>A tired or unhappy person: it can be seen.</summary>
		public static bool LooksTired(Employee employee) => employee.Mood < 0.45;

		void WhoLeaves()
		{
			var s = State;
			for (var i = s.Team.Count - 1; i >= 0; i--)
			{
				var employee = s.Team[i];
				if (employee.LeavingDay > 0 && employee.LeavingDay <= Day)
				{
					s.Team.RemoveAt(i);
					s.Reviews.Forget(employee.Id);
					PlanWeek();
				}
				else if (employee.LeavingDay == 0 && employee.Contract != Contract.Outsourced && employee.Mood < BadMood && Day - s.LastLeaver >= OneLeavesIn && Chance.Of(NumberOf(employee, Day), 222) < 0.08)
				{
					employee.LeavingDay = Day + Notice;
					s.LastLeaver = Day;
					RecordStaff(ActivityIds.Resigned, employee, 0, Notice, true);
					if (s.CareForTeam) Replace(employee);
				}
			}
		}

		/// <summary>The best person who looks for a job now starts on the day after the old one leaves.</summary>
		void Replace(Employee old)
		{
			Employee best = null;
			foreach (var candidate in Candidates(old.RoleId))
				if (best == null || candidate.Skill > best.Skill) best = candidate;
			if (best == null) return;
			best.StartDay = old.LeavingDay + 1;
			best.Contract = old.Contract;
			TakeOn(best);
		}

		void TakeOn(Employee employee)
		{
			// Nobody takes a pause in the first hour.
			employee.AwakeHour = HourNumber;
			employee.HiredDay = Day;
			State.Team.Add(employee);
			if (State.OwnPlan) PlanNewcomer(employee);
			else PlanWeek();
		}

		/// <summary>In a plan made by hand a new person gets a normal week and the rest stays as it is.</summary>
		void PlanNewcomer(Employee employee)
		{
			employee.Shifts = WorksInHalves(employee.RoleId) ? 3 << 10 | 3 << 12 | 1 | 1 << 2 | 1 << 8 : 0x3FF0;
			employee.Week = employee.Shifts;
		}

		// ---- Money ----

		/// <summary>What people of this skill normally ask for.</summary>
		public static int FairWage(Employee employee)
		{
			var role = Catalog.Role(employee.RoleId);
			return role == null ? Math.Max(1, employee.DayWage) : (int)(Math.Round(role.DayWage * (0.35 + 0.65 * employee.Skill) / 10) * 10);
		}

		/// <summary>Somebody grew and is paid a tenth less than others of this skill.</summary>
		public static bool WantsRaise(Employee employee) => employee.Contract != Contract.Outsourced && employee.DayWage < FairWage(employee) * 0.90;

		public bool Raise(string employeeId)
		{
			var employee = State.Team.Find(e => e.Id == employeeId);
			if (employee == null || !WantsRaise(employee)) return false;
			GiveRaise(employee);
			_ratesReady = false;
			return true;
		}

		static void GiveRaise(Employee employee)
		{
			employee.DayWage = FairWage(employee);
			employee.AskedDay = 0;
			employee.Mood = Math.Min(1, employee.Mood + 0.10);
		}

		/// <summary>The day the wages are paid next.</summary>
		public long NextPayDay => (Day + PayEvery - 1) / PayEvery * PayEvery;

		void PayWages()
		{
			var money = State.WagesOwed;
			if (money <= 0) return;
			if (State.Cash < money)
			{
				// Everybody waits for the money, every day a little less patiently.
				if (!State.WagesLate) RecordBill(ActivityIds.LatePayment, WagesPayment, 0, true);
				State.WagesLate = true;
				foreach (var employee in State.Team) employee.Mood = Math.Max(0, employee.Mood - 0.08);
				// They get what is there. Waiting for the whole sum would only make the debt grow.
				if (State.Cash <= 0) return;
				State.WagesOwed -= State.Cash;
				RecordNormal(SoftwareIds.Shifts, ActivityIds.WagesPaid, -State.Cash, State.Team.Count);
				State.Cash = 0;
				return;
			}
			State.WagesLate = false;
			State.WagesOwed = 0;
			State.Cash -= money;
			RecordNormal(SoftwareIds.Shifts, ActivityIds.WagesPaid, -money, State.Team.Count);
		}

		void RecordStaff(string kind, Employee employee, double money, int count, bool negative)
		{
			if (!HasSoftware(SoftwareIds.Shifts)) return;
			State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Shifts, Kind = kind, Negative = negative, Money = Math.Round(money), Count = count, PersonId = employee.Id, PersonName = employee.Name, RoleId = employee.RoleId });
		}

		/// <summary>Raises after two weeks, and a new person for everybody who leaves.</summary>
		public void SetCareForTeam(bool on) => State.CareForTeam = on;

		/// <summary>The player taught somebody: the least skilled person who is here learns.</summary>
		public Employee Teach(double quality)
		{
			Employee best = null;
			foreach (var employee in State.Team)
				if (employee.Here && employee.RoleId != RoleIds.Manager && (best == null || employee.Skill < best.Skill)) best = employee;
			if (best == null || quality < 0.5) return null;
			best.Skill = Math.Min(BestSkill, best.Skill + 0.006 * quality);
			best.Mood = Math.Min(1, best.Mood + 0.03 * quality);
			_ratesReady = false;
			return best;
		}

		/// <summary>Baristas needed tomorrow in the busiest hour, and how many guests come then.</summary>
		public int BaristasNeeded(out int guests)
		{
			WorkOutNeeds();
			var tomorrow = Day + 1;
			guests = Math.Max(1, (int)Math.Round(GuestsWanted(tomorrow) * _location.Hours[1] / OpenHours));
			return Math.Max(1, (int)Math.Ceiling(guests / 11.0));
		}

		/// <summary>People who share the places so that they are never empty. Work at a desk waits for the next day, so one person is enough.</summary>
		public static int TeamLimit(Role role) => role.Id == RoleIds.Accountant || role.Id == RoleIds.Marketing || role.Id == RoleIds.Purchasing ? role.Limit : role.Limit * 2;
	}
}

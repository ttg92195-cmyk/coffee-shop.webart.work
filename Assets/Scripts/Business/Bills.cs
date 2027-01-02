using ITKamianets.Engine.Business;
using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of the bills. They go into the save: never rename them.</summary>
	public static class BillIds
	{
		public const string Rent = "rent", Power = "power", Software = "software", Tax = "tax", Social = "social", Fine = "fine", Equipment = "equipment", Loan = "loan", Partner = "partner";
	}

	/// <summary>Something that has to be paid until a day.</summary>
	public sealed class Bill
	{
		public string Kind;
		public double Amount;
		/// <summary>The first day it is paid by itself, and the last day without a fine.</summary>
		public long Due;
		/// <summary>It was late and got more expensive.</summary>
		public bool Late;
	}

	/// <summary>Money that will move on a day: below zero it has to be paid.</summary>
	public struct Payment
	{
		public string Kind;
		public long Day;
		public double Amount;
		public bool Late;
		/// <summary>Not the final sum: the month is not over.</summary>
		public bool Guess;
	}

	/// <summary>
	/// Costs of a month are paid in the next one: rent, electricity, taxes. They count as a cost on the day they
	/// belong to, so profit and cash are different things. A month has 30 days and a year 12 months. The laws are those of
	/// Ukraine for 2026, in <see cref="Taxes2026"/>. Random numbers 230 to 239 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		public const int MonthDays = 30;
		public const int YearDays = 360;
		/// <summary>Rent that is not paid for so long closes the shop.</summary>
		const int RentPatience = 30;
		/// <summary>The landlord wants a part more, once.</summary>
		const double LateRent = 0.10;
		/// <summary>Sales in this part of the limit are a reason to warn.</summary>
		const double NearLimit = 0.9;
		/// <summary>So much of the sales never reaches the tax office when nobody looks after the papers.</summary>
		const double UntaxedShare = 0.040;

		/// <summary>Why the shop closed by itself; {0} is the day.</summary>
		public const string NoRent = "The rent was not paid for 30 days, and the landlord closed the shop on {0}. Cut the costs and open again.";

		double _rentPerHour, _softwarePerHour, _powerPerHour, _taxPerHour, _socialPerHour, _untaxedChance;

		/// <summary>Costs of this month that have no bill yet.</summary>
		double Growing => State.UntaxedSales * Taxes2026.UntaxedFine + State.InterestOwed + (State.Loan?.Left ?? 0) + State.EquipmentOwed + State.RentOwed + State.PowerOwed + State.SoftwareOwed + State.TaxOwed + State.SocialOwed;

		/// <summary>Everything the shop owes: wages, bills, and the costs of this month.</summary>
		public double Owed
		{
			get
			{
				var sum = State.WagesOwed + Growing;
				foreach (var bill in State.Bills) sum += bill.Amount;
				return sum;
			}
		}

		/// <summary>Cash that would be left after paying everything but the loan.</summary>
		public double OwnMoney => State.Cash - Owed + (State.Loan?.Left ?? 0);

		/// <summary>Cash that is not promised to anybody in the next days.</summary>
		double FreeCash
		{
			get
			{
				var free = State.Cash - State.WagesOwed;
				foreach (var bill in State.Bills)
					if (bill.Due <= Day + 5) free -= bill.Amount;
				return free;
			}
		}

		public bool HasLateBill => State.Bills.Exists(b => b.Late);

		/// <summary>The best person of a role who is not ill: some work waits over a day off. 0 without anybody.</summary>
		double Best(string roleId)
		{
			var best = 0.0;
			foreach (var employee in State.Team)
				if (employee.RoleId == roleId && employee.Week != 0 && CanWork(employee, Day)) best = Math.Max(best, Able(employee));
			return best;
		}

		/// <summary>At the start of an hour: what each minute adds to the bills.</summary>
		void WorkOutBills()
		{
			var s = State;
			_rentPerHour = _location.Rent / OpenHours;
			_softwarePerHour = SoftwarePerDay / OpenHours;
			_powerPerHour = (Catalog.DayPower + _morePower) / OpenHours;
			_taxPerHour = _taxOfDay / OpenHours;
			_interestPerHour = s.Loan == null ? 0 : s.Loan.Left * s.Loan.Rate / YearDays / OpenHours;
			_taxRate = s.TaxGroup == 2 ? 0 : Taxes2026.Group3Tax + Taxes2026.Group3Levy;
			_untaxedChance = UntaxedShare * (HasSoftware(SoftwareIds.Accounting) ? 0.6 : 1) * (1 - 0.9 * Math.Min(1, Best(RoleIds.Accountant)));
			if (s.BookMinutes > 0) _untaxedChance *= BooksFactor;
		}

		void GrowBills()
		{
			var s = State;
			Book(ref s.Today.Rent, ref s.Total.Rent, _rentPerHour);
			s.RentOwed += _rentPerHour;
			Book(ref s.Today.Software, ref s.Total.Software, _softwarePerHour);
			s.SoftwareOwed += _softwarePerHour;
			Book(ref s.Today.Utilities, ref s.Total.Utilities, _powerPerHour);
			s.PowerOwed += _powerPerHour;
			Book(ref s.Today.Taxes, ref s.Total.Taxes, _taxPerHour);
			s.TaxOwed += _taxPerHour;
			Book(ref s.Today.SocialTax, ref s.Total.SocialTax, _socialPerHour);
			s.SocialOwed += _socialPerHour;
			PayForEquipment(_equipmentPerHour);
			Book(ref s.Today.Finance, ref s.Total.Finance, _interestPerHour);
			s.InterestOwed += _interestPerHour;
		}

		/// <summary>The part of a sale that the state wants.</summary>
		void TaxSale(double amount)
		{
			var s = State;
			// Above the limit of the group the tax is 15%.
			var rate = s.YearSales + s.OtherSales > Taxes2026.LimitOf(s.TaxGroup) ? Taxes2026.OverLimit : _taxRate;
			s.YearSales += amount;
			if (rate <= 0) return;
			Book(ref s.Today.Taxes, ref s.Total.Taxes, amount * rate);
			s.TaxOwed += amount * rate;
		}

		/// <summary>After the till was opened: a new month sends its bills, and what is due is paid.</summary>
		void BillsMorning(IBusinessListener listener)
		{
			var s = State;
			s.BillsDay = Day;
			var month = MonthNumber(Day);
			if (s.BilledMonth < 0) (s.BilledMonth, s.OwedFrom) = (month, Day);
			else if (month > s.BilledMonth)
			{
				s.BilledMonth = month;
				Send(BillIds.Rent, ref s.RentOwed, 5);
				Send(BillIds.Power, ref s.PowerOwed, 10);
				Send(BillIds.Equipment, ref s.EquipmentOwed, 12);
				FinanceOfTheMonth(listener);
				s.OwedFrom = Day;
				Report();
				Send(BillIds.Tax, ref s.TaxOwed, 20);
				Send(BillIds.Social, ref s.SocialOwed, 20);
				if (month % 12 == 0) NewYear();
				_ratesReady = false;
			}
			PlanMorning(listener);
			// More sales than the group allows: the next one begins at once.
			if (s.TaxGroup == 2 && s.YearSales > Taxes2026.Group2Limit * NearLimit) ChooseTaxGroup(3);
			for (var i = 0; i < s.Bills.Count; i++)
				if (s.Bills[i].Due <= Day && Settle(s.Bills[i], listener)) i--;
			BeLate(listener);
		}

		void Send(string kind, ref double owed, int due)
		{
			var amount = Math.Round(owed, 2);
			// What is left of a kopiika stays for the next month.
			owed -= amount;
			if (amount > 0) State.Bills.Add(new Bill { Kind = kind, Amount = amount, Due = Day + due - 1 });
		}

		bool Settle(Bill bill, IBusinessListener listener)
		{
			if (State.Cash < bill.Amount) return false;
			State.Cash -= bill.Amount;
			State.Bills.Remove(bill);
			if (bill.Kind == BillIds.Loan) LoanPaid(bill, listener);
			RecordBill(bill.Kind == BillIds.Tax || bill.Kind == BillIds.Social ? ActivityIds.TaxPaid : ActivityIds.BillPaid, bill.Kind, -bill.Amount, false);
			return true;
		}

		/// <summary>The player pays now what is due later.</summary>
		public bool PayBill(string kind, IBusinessListener listener = null)
		{
			var bill = State.Bills.Find(b => b.Kind == kind);
			return bill != null && Settle(bill, listener);
		}

		/// <summary>The bill that has to be paid first; null when there is none.</summary>
		public Bill NextBill
		{
			get
			{
				Bill next = null;
				foreach (var bill in State.Bills)
					if (next == null || bill.Due < next.Due) next = bill;
				return next;
			}
		}

		void BeLate(IBusinessListener listener)
		{
			var s = State;
			foreach (var bill in s.Bills)
			{
				if (bill.Due > Day) continue;
				var tax = bill.Kind == BillIds.Tax || bill.Kind == BillIds.Social || bill.Kind == BillIds.Fine;
				var more = 0.0;
				if (!bill.Late)
				{
					bill.Late = true;
					more = Math.Round(bill.Amount * (tax ? Taxes2026.LateFine : bill.Kind == BillIds.Rent ? LateRent : bill.Kind == BillIds.Loan ? LateLoan : 0), 2);
					if (bill.Kind == BillIds.Loan) s.BankTrust = Math.Max(0, s.BankTrust - 0.2);
					RecordBill(ActivityIds.LatePayment, bill.Kind, -more, true);
				}
				else if (tax) more = Math.Round(bill.Amount * Taxes2026.LatePerDay, 2);
				if (more <= 0) continue;
				bill.Amount += more;
				Book(ref s.Today.Fines, ref s.Total.Fines, more);
			}
			if (!s.Bills.Exists(b => b.Kind == BillIds.Rent && Day - b.Due >= RentPatience)) return;
			CloseByItself(NoRent, Day, listener);
		}

		/// <summary>The report of the month goes to the tax office, and mistakes come back as a fine.</summary>
		void Report()
		{
			var s = State;
			var fine = 0.0;
			// Nobody who knows the dates: every second report is late.
			if (Best(RoleIds.Accountant) <= 0 && !HasSoftware(SoftwareIds.Accounting) && s.BookMinutes <= 0 && Chance.Of(s.BilledMonth, 230) < 0.5) fine += Taxes2026.LateReport;
			else RecordBill(ActivityIds.ReportFiled, null, 0, false);
			Book(ref s.Today.Fines, ref s.Total.Fines, fine);
			// These counted as a cost on the day of the sale.
			fine += s.UntaxedSales * Taxes2026.UntaxedFine;
			s.UntaxedSales = 0;
			if (fine <= 0) return;
			s.Bills.Add(new Bill { Kind = BillIds.Fine, Amount = fine, Due = Day + 9 });
			RecordBill(ActivityIds.Fine, BillIds.Fine, -fine, true);
		}

		/// <summary>A sale the tax office does not know about: it will be found at the end of the month.</summary>
		void Untaxed(double amount)
		{
			State.UntaxedSales += amount;
			Book(ref State.Today.Fines, ref State.Total.Fines, amount * Taxes2026.UntaxedFine);
		}

		void NewYear()
		{
			var s = State;
			s.LastYearSales = s.YearSales;
			s.YearSales = 0;
			// A smaller business may go back.
			if (s.TaxGroup == 3 && WhyNotGroup2() == null) ChooseTaxGroup(2);
		}

		void RecordBill(string kind, string bill, double money, bool negative)
		{
			if (HasSoftware(SoftwareIds.Accounting)) State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Accounting, Kind = kind, Negative = negative, Money = Math.Round(money), ItemId = bill });
		}

		// ---- Tax groups ----

		/// <summary>People with a work contract; outsourced ones work for their own company.</summary>
		public int Employed
		{
			get
			{
				var count = 0;
				foreach (var employee in State.Team)
					if (employee.Contract != Contract.Outsourced) count++;
				return count;
			}
		}

		string WhyNotGroup2()
		{
			if (State.HasSister) return "Two shops need tax group 3";
			if (Employed > Taxes2026.Group2People) return "Too many people";
			return State.LastYearSales > Taxes2026.Group2Limit * NearLimit || State.YearSales > 0 && State.TaxGroup == 3 ? "Only at the start of a year" : null;
		}

		/// <summary>Group 3 at any time; back to group 2 only when a year begins.</summary>
		public string ChooseTaxGroup(int group)
		{
			if (group == State.TaxGroup) return "In use";
			var problem = group == 2 ? WhyNotGroup2() : null;
			if (problem != null) return problem;
			State.TaxGroup = group;
			_ratesReady = false;
			return null;
		}

		// ---- Contracts ----

		public static bool CanChangeContract(string roleId) => !WorksInHalves(roleId);

		/// <summary>A company from outside can do this work.</summary>
		public static bool CanBeOutside(string roleId) => Catalog.Role(roleId).Outside > 0;

		/// <summary>Full time, half time, or a company from outside that does the work.</summary>
		public string SetContract(string employeeId, Contract contract)
		{
			var employee = State.Team.Find(e => e.Id == employeeId);
			if (employee == null) return "Not here";
			if (!CanChangeContract(employee.RoleId)) return "Only full time";
			if (contract == Contract.Outsourced && !CanBeOutside(employee.RoleId)) return "No company does this work";
			if (employee.Contract == Contract.Outsourced && contract != Contract.Outsourced && State.TaxGroup == 2 && Employed >= Taxes2026.Group2People) return PeopleOfGroup2;
			employee.Contract = contract;
			PlanWeek();
			TeamChanged();
			return null;
		}

		/// <summary>What somebody costs for a whole day, without overtime.</summary>
		public static double PriceOf(Employee person) => person.Contract == Contract.Outsourced ? Catalog.Role(person.RoleId).Outside : person.Contract == Contract.HalfTime ? person.DayWage / 2.0 : person.DayWage;

		const string PeopleOfGroup2 = "Tax group 2 allows 10 people";

		// ---- What the owner sees ----

		/// <summary>The first day that is in no bill yet. The first month of a shop is shorter, the one in which an old save got its dates can be longer.</summary>
		long OwedSince => State.OwedFrom > 0 ? State.OwedFrom : Day - Math.Min(DayOfMonth, Day) + 1;

		/// <summary>What has to be paid in the next 30 days, in the order of the days. Sums of this month are a guess.</summary>
		public List<Payment> NextPayments()
		{
			var s = State;
			var list = new List<Payment>();
			foreach (var bill in s.Bills) list.Add(new Payment { Kind = bill.Kind, Day = bill.Due, Amount = -bill.Amount, Late = bill.Late });
			var next = Day - DayOfMonth + 1 + DaysInMonth(Day);
			var from = OwedSince;
			var counted = Math.Max(1.0, Day - from + Math.Min(1, TickOfDay / (double)OpenTicks));
			var whole = (next - from) / counted;
			void Expect(string kind, double owed, int due)
			{
				if (owed >= 1 && next + due - 1 <= Day + MonthDays) list.Add(new Payment { Kind = kind, Day = next + due - 1, Amount = -owed * whole, Guess = true });
			}
			var renewed = PlanAfter ?? ProgramPlan;
			if (ProgramPlan != null && ProgramPlan.MonthFee > 0 && renewed.MonthFee > 0) list.Add(new Payment { Kind = BillIds.Software, Day = s.ProgramUntil, Amount = -renewed.MonthFee, Late = PlanIsLate, Guess = true });
			Expect(BillIds.Rent, s.RentOwed, 5);
			Expect(BillIds.Power, s.PowerOwed, 10);
			Expect(BillIds.Equipment, s.EquipmentOwed, 12);
			if (s.Loan != null && s.Loan.Left > 0 && next + 14 <= Day + MonthDays) list.Add(new Payment { Kind = BillIds.Loan, Day = next + 14, Amount = -Math.Min(s.Loan.Payment, s.Loan.Left * 1.02), Guess = true });
			Expect(BillIds.Tax, s.TaxOwed, 20);
			Expect(BillIds.Social, s.SocialOwed, 20);
			var wages = WagesPerDay;
			if (wages > 0)
			{
				list.Add(new Payment { Kind = WagesPayment, Day = NextPayDay, Amount = -(s.WagesOwed + wages * (NextPayDay - Day + 1)), Guess = true });
				list.Add(new Payment { Kind = WagesPayment, Day = NextPayDay + PayEvery, Amount = -wages * PayEvery, Guess = true });
			}
			list.Sort((a, b) => a.Day != b.Day ? a.Day.CompareTo(b.Day) : string.CompareOrdinal(a.Kind, b.Kind));
			return list;
		}

		public const string WagesPayment = "wages";

		/// <summary>What comes in on a normal day before wages and bills: sales without goods, fees and losses of the last week.</summary>
		public double IncomePerDay
		{
			get
			{
				var days = State.Days;
				var count = Math.Min(7, days.Count);
				if (count == 0) return 0;
				var sum = 0.0;
				for (var i = days.Count - count; i < days.Count; i++) sum += days[i].Sales - days[i].Ingredients - days[i].Waste - days[i].CardFees - days[i].Losses;
				return sum / count;
			}
		}

		/// <summary>The cash of each of the next 30 days when everything goes on like now.</summary>
		public double[] CashAhead(List<Payment> payments)
		{
			var cash = State.Cash + State.Drawer.Money + State.CardMoney;
			var income = IncomePerDay;
			var ahead = new double[MonthDays];
			for (var i = 0; i < ahead.Length; i++)
			{
				cash += income;
				foreach (var payment in payments)
					if (payment.Day == Day + i || i == 0 && payment.Day < Day) cash += payment.Amount;
				ahead[i] = cash;
			}
			return ahead;
		}
	}
}

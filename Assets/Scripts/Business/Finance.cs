using ITKamianets.Engine.Business;
using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Where the money of the start comes from. Goes into the save: never rename.</summary>
	public static class SourceIds
	{
		public const string Savings = "savings", Loan = "loan", Partner = "partner";
		public static readonly string[] All = { Savings, Loan, Partner };
	}

	/// <summary>How close the start is to a real one. Goes into the save: never rename.</summary>
	public static class LevelIds
	{
		public const string Easy = "easy", Normal = "normal", Hard = "hard";
		public static readonly string[] All = { Easy, Normal, Hard };
	}

	public static class GoalIds
	{
		public const string FirstProfit = "first-profit", NoDebts = "no-debts", MoneyBack = "money-back", Rating = "top-rating", SecondShop = "second-shop";
		public static readonly string[] All = { FirstProfit, NoDebts, MoneyBack, Rating, SecondShop };
	}

	/// <summary>The money of one kind of start.</summary>
	public struct StartMoney
	{
		public double Own;
		/// <summary>From the bank or the partner.</summary>
		public double Other;
		/// <summary>Repairs, papers and the deposit of the landlord, paid when the doors open for the first time.</summary>
		public double Opening;
		public double All => Own + Other;
	}

	public sealed class Loan
	{
		public double Amount;
		public double Left;
		/// <summary>A year, 0.07 for 7%.</summary>
		public double Rate;
		/// <summary>The same sum every month.</summary>
		public double Payment;
	}

	/// <summary>What the owner expects of a day.</summary>
	public sealed class OwnerPlan
	{
		public double Guests;
		public double Receipt;
		/// <summary>Everything that has to be paid when nobody comes.</summary>
		public double Costs;
	}

	/// <summary>
	/// The money of the owner: the start, a loan or a partner, the plan, and the goals. Interest is a cost, paying back is not.
	/// Rates follow the state program of affordable loans, 5-7-9%: 7% for equipment, 13% for goods and wages
	/// (https://minfin.com.ua/ua/credits/business/5-7-9/, read on 2026-12-28). All other numbers are game numbers.
	/// </summary>
	public sealed partial class Business
	{
		public const double GoodRate = 0.07, UsualRate = 0.13;
		public const int LoanMonths = 24;
		/// <summary>The partner gets this part of the profit of each month, and wants this much more than the money to leave.</summary>
		public const double PartnerShare = 0.30, PartnerPrice = 1.5;
		const double MostLoan = 500000;
		const double LateLoan = 0.02;
		const double LowTrustOfBank = 0.4, HighTrustOfBank = 0.7;
		public const double TopRating = 4.5;
		/// <summary>The part of a sale that goes for goods and the bank, for the break-even point.</summary>
		const double GoodsPart = 0.38;

		double _interestPerHour;

		public static StartMoney MoneyOf(string source, string level)
		{
			var hard = level == LevelIds.Hard;
			var normal = level == LevelIds.Normal;
			var start = new StartMoney { Opening = hard ? 200000 : normal ? 60000 : 0 };
			switch (source)
			{
				case SourceIds.Loan: (start.Own, start.Other) = hard ? (100000, 200000) : normal ? (50000, 100000) : (Catalog.StartingCash, 60000); break;
				case SourceIds.Partner: (start.Own, start.Other) = hard ? (100000, 180000) : normal ? (50000, 90000) : (Catalog.StartingCash, 60000); break;
				default: start.Own = hard ? 255000 : normal ? 115000 : Catalog.StartingCash; break;
			}
			return start;
		}

		// ---- The start ----

		/// <summary>Nothing was bought yet.</summary>
		public bool CanChooseStart => !State.Branch && State.Total.Served == 0 && State.OwnedInteriors.Count == 0 && State.Software.Count == 0 && State.Team.Count == 0 && State.Brand.Owned.Count == 0;

		public string ChooseStart(string source, string level)
		{
			if (!CanChooseStart) return "The shop has begun";
			if (Array.IndexOf(SourceIds.All, source) < 0 || Array.IndexOf(LevelIds.All, level) < 0) return "Unknown start";
			var money = MoneyOf(source, level);
			(State.Source, State.Level) = (source, level);
			State.Cash = State.Invested = money.All;
			State.Loan = source == SourceIds.Loan ? NewLoan(money.Other, GoodRate) : null;
			State.PartnerMoney = source == SourceIds.Partner ? money.Other : 0;
			_ratesReady = false;
			return null;
		}

		/// <summary>What still has to be paid before the doors open for the first time.</summary>
		public double OpeningCosts => State.OpeningPaid ? 0 : MoneyOf(State.Source, State.Level).Opening;

		/// <summary>Cash that is not needed for the opening.</summary>
		double Spendable => State.Cash - OpeningCosts;

		void PayOpening()
		{
			State.Cash -= OpeningCosts;
			State.OpeningPaid = true;
			if (State.Plan == null) State.Plan = Estimate();
		}

		// ---- The plan ----

		/// <summary>What the shop as it is now would do on an average day.</summary>
		public OwnerPlan Estimate()
		{
			if (!MenuIsReady) WorkOutMenu();
			var receipt = 0.0;
			for (var i = 0; i < AllDrinks.Length; i++) receipt += _drinkShares[i] * _menu[i].Price;
			foreach (var (kind, share) in SnackShares) receipt += share * SnackPriceOnMenu(kind);
			return new OwnerPlan { Guests = Math.Round(Math.Min(CustomersPerDay, ServedPerHour * OpenHours * 0.8)), Receipt = Math.Round(receipt), Costs = Math.Round(FixedCostsPerDay + _taxOfDay + FinanceOfDay) };
		}

		double _taxOfDay => (State.Branch ? 0 : Taxes2026.OwnerSocial + (State.TaxGroup == 2 ? Taxes2026.Group2Tax + Taxes2026.Group2Levy : 0)) / DaysInMonth(Day);
		double FinanceOfDay => State.Loan == null ? 0 : State.Loan.Payment / MonthDays;

		/// <summary>Before the opening the player guesses; later only a new plan from what is known.</summary>
		public string SetPlan(OwnerPlan plan)
		{
			if (State.Total.Served > 0) return "The shop has begun";
			State.Plan = new OwnerPlan { Guests = Clamp(plan.Guests, 0, 2000), Receipt = Clamp(plan.Receipt, 10, 1000), Costs = Clamp(plan.Costs, 0, 100000) };
			return null;
		}

		public void PlanAgain() => State.Plan = State.Days.Count >= 7 ? Fact() : Estimate();

		/// <summary>An average day of the last month; null before the first evening.</summary>
		public OwnerPlan Fact()
		{
			var days = State.Days;
			var count = Math.Min(MonthDays, days.Count);
			if (count == 0) return null;
			var (served, sales, costs) = (0.0, 0.0, 0.0);
			for (var i = days.Count - count; i < days.Count; i++)
			{
				var day = days[i];
				served += day.Served;
				sales += day.Sales;
				costs += day.Wages + day.Rent + day.Software + day.Taxes + day.SocialTax + day.Utilities + day.Equipment + day.Finance;
			}
			return new OwnerPlan { Guests = Math.Round(served / count), Receipt = Math.Round(sales / Math.Max(1, served)), Costs = Math.Round(costs / count) };
		}

		/// <summary>So many guests a day pay all the costs.</summary>
		public static double BreakEven(OwnerPlan plan) => Math.Ceiling(plan.Costs / (plan.Receipt * (1 - GoodsPart)));

		// ---- The loan ----

		static Loan NewLoan(double amount, double rate)
		{
			var month = rate / 12;
			return new Loan { Amount = amount, Left = amount, Rate = rate, Payment = Math.Round(amount * month / (1 - Math.Pow(1 + month, -LoanMonths)), 2) };
		}

		public double LoanRate => State.BankTrust >= HighTrustOfBank ? GoodRate : UsualRate;

		/// <summary>The most the bank gives now: it looks at the sales of the last month and at how the shop paid before.</summary>
		public double LoanLimit
		{
			get
			{
				if (State.Days.Count < MonthDays || State.BankTrust < LowTrustOfBank) return 0;
				var sales = 0.0;
				for (var i = State.Days.Count - MonthDays; i < State.Days.Count; i++) sales += State.Days[i].Sales;
				return Math.Min(MostLoan, Math.Floor(sales * State.BankTrust / 1000) * 1000);
			}
		}

		public string WhyNotLoan(double amount)
		{
			if (State.Branch) return "Ask the bank in your first shop";
			if (State.Loan != null) return "One loan at a time";
			if (State.Days.Count < MonthDays) return "The bank wants to see a month of sales";
			if (State.BankTrust < LowTrustOfBank) return "The bank does not trust you now";
			return amount <= 0 || amount > LoanLimit ? "Too much for the bank" : null;
		}

		public string TakeLoan(double amount)
		{
			var problem = WhyNotLoan(amount);
			if (problem != null) return problem;
			State.Loan = NewLoan(amount, LoanRate);
			State.Cash += amount;
			_ratesReady = false;
			return null;
		}

		/// <summary>Everything the bank wants to have back today, with the bills that are written.</summary>
		public double DebtToBank
		{
			get
			{
				if (State.Loan == null) return 0;
				var debt = State.Loan.Left + State.InterestOwed;
				foreach (var bill in State.Bills)
					if (bill.Kind == BillIds.Loan) debt += bill.Amount;
				return debt;
			}
		}

		/// <summary>Pays back everything that is left.</summary>
		public string RepayLoan(IBusinessListener listener = null)
		{
			var loan = State.Loan;
			if (loan == null) return "No loan";
			if (!State.OpeningPaid) return KeepForOpening;
			if (State.Cash < DebtToBank) return "Not enough money";
			while (PayBill(BillIds.Loan, listener)) { }
			// The last bill may have ended it.
			if (State.Loan == null) return null;
			State.Cash -= loan.Left + State.InterestOwed;
			State.InterestOwed = 0;
			EndLoan(listener);
			return null;
		}

		void EndLoan(IBusinessListener listener)
		{
			// A loan that was taken and given back the same week proves nothing.
			if (State.Loan.Left < State.Loan.Amount) State.BankTrust = Math.Min(1, State.BankTrust + 0.1);
			State.Loan = null;
			_ratesReady = false;
			CheckDebts(listener);
		}

		/// <summary>The partner takes the money and goes.</summary>
		public string BuyOut(IBusinessListener listener = null)
		{
			if (State.PartnerMoney <= 0) return "No partner";
			if (!State.OpeningPaid) return KeepForOpening;
			var price = State.PartnerMoney * PartnerPrice;
			if (State.Cash < price) return "Not enough money";
			State.Cash -= price;
			State.PartnerMoney = State.PartnerPart = 0;
			CheckDebts(listener);
			return null;
		}

		/// <summary>On the first of a month, before the bills are written: where the month that is over began.</summary>
		long OwedSinceLastBill => State.OwedFrom > 0 ? State.OwedFrom : Day - DaysInMonth(Day - 1);

		/// <summary>Once a month: the payment to the bank and the part of the partner become bills.</summary>
		void FinanceOfTheMonth(IBusinessListener listener)
		{
			var s = State;
			var (profit, count) = (0.0, (int)Math.Min(Math.Max(0, Day - OwedSinceLastBill), s.Days.Count));
			for (var i = s.Days.Count - count; i < s.Days.Count; i++) profit += s.Days[i].Profit + s.Days[i].Finance;
			if (s.PartnerMoney > 0 && profit > 0)
			{
				var share = Math.Round(profit * PartOfOthers, 2);
				Book(ref s.Today.Finance, ref s.Total.Finance, share);
				s.Bills.Add(new Bill { Kind = BillIds.Partner, Amount = share, Due = Day + 7 });
			}
			if (s.Loan != null)
			{
				var back = Math.Min(s.Loan.Left, s.Loan.Payment - s.InterestOwed);
				var amount = Math.Round(back + s.InterestOwed, 2);
				s.InterestOwed = 0;
				s.Loan.Left = Math.Round(s.Loan.Left - back, 6);
				s.Bills.Add(new Bill { Kind = BillIds.Loan, Amount = amount, Due = Day + 14 });
			}
			if (count >= MonthDays - 5 && profit > 0) Reach(GoalIds.FirstProfit, listener);
		}

		/// <summary>The bank remembers.</summary>
		void LoanPaid(Bill bill, IBusinessListener listener)
		{
			if (!bill.Late) State.BankTrust = Math.Min(1, State.BankTrust + 0.03);
			if (State.Loan != null && State.Loan.Left < 0.01 && !State.Bills.Exists(b => b.Kind == BillIds.Loan)) EndLoan(listener);
		}

		// ---- Goals ----

		/// <summary>With own savings there are no debts to pay back.</summary>
		public bool HasGoal(string id) => id != GoalIds.NoDebts || State.Source != SourceIds.Savings;
		/// <summary>The day it was reached; 0 when it was not.</summary>
		public long GoalDay(string id) => State.Goals.TryGetValue(id, out var day) ? day : 0;

		public bool Won
		{
			get
			{
				foreach (var id in GoalIds.All)
					if (HasGoal(id) && GoalDay(id) == 0) return false;
				return true;
			}
		}

		void CheckDebts(IBusinessListener listener)
		{
			if (State.Source != SourceIds.Savings && State.Loan == null && State.PartnerMoney <= 0) Reach(GoalIds.NoDebts, listener);
		}

		void GoalsOfTheDay(IBusinessListener listener)
		{
			if (State.Branch) return;
			if (State.Rating >= TopRating) Reach(GoalIds.Rating, listener);
			if (State.Total.Profit >= State.Invested) Reach(GoalIds.MoneyBack, listener);
		}

		internal void Reach(string id, IBusinessListener listener)
		{
			if (State.Branch || State.Goals.ContainsKey(id)) return;
			State.Goals[id] = Day;
			var activity = new Activity { Tick = State.Tick, App = SoftwareIds.Accounting, Kind = ActivityIds.GoalReached, ItemId = id };
			if (HasSoftware(SoftwareIds.Accounting)) State.Journal.Add(activity);
			listener?.Happened(activity);
		}
	}
}

using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The start, the plan, the loan and the goals.</summary>
	public sealed class FinanceTests
	{
		static Business NewShop(string source = SourceIds.Savings, string level = LevelIds.Easy, params string[] roles)
		{
			var business = new Business(new BusinessState());
			Assert.IsNull(business.ChooseStart(source, level));
			Assert.IsNull(business.UseInterior(InteriorIds.Cozy), source + " " + level);
			Assert.IsNull(business.ChoosePlan(PlanIds.Start), source + " " + level);
			Assert.IsTrue(business.OpenShop(), source + " " + level);
			foreach (var role in roles) Crew.Hire(business, role);
			return business;
		}

		[Test]
		public void TheEasyStart_IsTheOneOfBefore()
		{
			var chosen = NewShop();
			var before = new Business(new BusinessState());
			before.UseInterior(InteriorIds.Cozy);
			before.ChoosePlan(PlanIds.Start);
			before.OpenShop();
			// Only the plan is written at the opening.
			Assert.AreEqual(JsonConvert.SerializeObject(before.State), JsonConvert.SerializeObject(chosen.State));
		}

		[Test]
		public void TheStart_IsChosenOnce_AndTheOpeningIsKept()
		{
			var business = new Business(new BusinessState());
			Assert.IsNull(business.ChooseStart(SourceIds.Loan, LevelIds.Hard));
			Assert.IsNull(business.ChooseStart(SourceIds.Savings, LevelIds.Normal));
			Assert.IsNull(business.State.Loan);
			Assert.AreEqual(115000, business.State.Cash);
			Assert.IsNotNull(business.UseInterior(InteriorIds.Loft + "x"));
			Assert.IsNull(business.UseInterior(InteriorIds.Cozy));
			Assert.IsNotNull(business.ChooseStart(SourceIds.Savings, LevelIds.Easy));
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			var worth = business.Worth;
			Assert.IsTrue(business.OpenShop());
			Assert.AreEqual(worth - 60000, business.Worth, 0.01);
			business.CloseShop();
			Assert.IsTrue(business.OpenShop());
			Assert.AreEqual(worth - 60000, business.Worth, 0.01, "the opening is paid once");
		}

		[Test]
		public void TheLoan_IsPaidOnceAMonth_UntilItIsGone()
		{
			var business = NewShop(SourceIds.Loan, LevelIds.Easy, RoleIds.Barista, RoleIds.Cashier);
			var payment = business.State.Loan.Payment;
			var (bills, paid, interest) = (0, 0.0, 0.0);
			var had = false;
			for (var day = 0; day < 30 * 26 && business.State.Loan != null; day++)
			{
				business.State.Cash = Math.Max(business.State.Cash, 50000);
				business.Advance(Business.DayTicks);
				var bill = business.State.Bills.FindAll(b => b.Kind == BillIds.Loan);
				Assert.LessOrEqual(bill.Count, 1);
				if (bill.Count == 1 && !had)
				{
					bills++;
					paid += bill[0].Amount;
				}
				had = bill.Count == 1;
			}
			interest = business.State.Total.Finance;
			TestContext.WriteLine($"{bills} bills of {payment}, together {paid:0}, interest {interest:0}");
			Assert.IsNull(business.State.Loan);
			Assert.That(bills, Is.InRange(Business.LoanMonths, Business.LoanMonths + 1));
			Assert.AreEqual(60000 + interest, paid, 1);
			Assert.That(interest, Is.InRange(60000 * 0.05, 60000 * 0.09));
			Assert.AreEqual(0, business.State.InterestOwed, 0.01);
			Assert.Greater(business.GoalDay(GoalIds.NoDebts), 0);
			Assert.Greater(business.State.BankTrust, 0.9);
		}

		[Test]
		public void PayingBackAtOnce_CostsExactlyTheDebt()
		{
			var business = NewShop(SourceIds.Loan, LevelIds.Easy, RoleIds.Barista);
			business.State.Cash = 200000;
			business.Advance(Business.DayTicks * 40);
			var cash = business.State.Cash;
			var debt = business.DebtToBank;
			Assert.Greater(debt, 0);
			Assert.IsNull(business.RepayLoan());
			Assert.AreEqual(cash - debt, business.State.Cash, 0.01);
			Assert.IsNull(business.State.Loan);
			Assert.IsFalse(business.State.Bills.Exists(b => b.Kind == BillIds.Loan));
		}

		[Test]
		public void TheMoneyForTheOpening_CannotBeSpent()
		{
			var business = new Business(new BusinessState());
			business.ChooseStart(SourceIds.Loan, LevelIds.Hard);
			Assert.IsNotNull(business.RepayLoan());
			Assert.IsNotNull(business.BuyEquipment("machine-three"));
			business.ChooseStart(SourceIds.Partner, LevelIds.Normal);
			Assert.IsNotNull(business.BuyOut());
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			Assert.IsTrue(business.OpenShop());
		}

		[Test]
		public void TrustOfTheBank_IsNotForFree()
		{
			var business = NewShop(SourceIds.Savings, LevelIds.Easy, RoleIds.Barista);
			business.Advance(Business.DayTicks * 31);
			var trust = business.State.BankTrust;
			Assert.IsNull(business.TakeLoan(1000));
			Assert.IsNull(business.RepayLoan());
			Assert.AreEqual(trust, business.State.BankTrust);
		}

		[Test]
		public void MissedPayments_LoseTheTrustOfTheBank()
		{
			var business = NewShop(SourceIds.Loan, LevelIds.Easy, RoleIds.Barista);
			var trust = business.State.BankTrust;
			for (var day = 0; day < 100; day++)
			{
				business.State.Cash = -20000;
				business.Advance(Business.DayTicks);
			}
			TestContext.WriteLine($"trust {business.State.BankTrust:0.00}, open {business.State.Open}");
			Assert.Less(business.State.BankTrust, trust - 0.15);
			business.State.Loan = null;
			business.State.BankTrust = 0.3;
			Assert.AreEqual(0, business.LoanLimit);
			Assert.IsNotNull(business.TakeLoan(1000));
		}

		[Test]
		public void TheBank_LooksAtTheSales()
		{
			var business = NewShop(SourceIds.Savings, LevelIds.Easy, RoleIds.Barista, RoleIds.Cashier);
			Assert.IsNotNull(business.TakeLoan(10000), "no month of sales yet");
			business.Advance(Business.DayTicks * 31);
			var limit = business.LoanLimit;
			TestContext.WriteLine("limit " + limit);
			Assert.Greater(limit, 20000);
			Assert.IsNotNull(business.TakeLoan(limit + 1000));
			var cash = business.State.Cash;
			Assert.IsNull(business.TakeLoan(limit));
			Assert.AreEqual(cash + limit, business.State.Cash, 0.01);
			Assert.AreEqual(Business.UsualRate, business.State.Loan.Rate);
			Assert.IsNotNull(business.TakeLoan(1000), "one at a time");
		}

		[Test]
		public void ThePartner_GetsAPartOfTheProfit_AndCanBePaidOut()
		{
			var business = NewShop(SourceIds.Partner, LevelIds.Easy, RoleIds.Barista, RoleIds.Cashier);
			business.State.Cash = 300000;
			business.Advance(Business.DayTicks * 95);
			Assert.Greater(business.State.Total.Finance, 1000);
			Assert.IsNull(business.BuyOut());
			var finance = business.State.Total.Finance;
			business.Advance(Business.DayTicks * 40);
			Assert.AreEqual(finance, business.State.Total.Finance, 0.01);
			Assert.Greater(business.GoalDay(GoalIds.NoDebts), 0);
		}

		[Test]
		public void ThePlan_ShowsWhenTheShopPays()
		{
			Assert.AreEqual(17, Business.BreakEven(new OwnerPlan { Guests = 1, Receipt = 100, Costs = 1000 }));
			var business = NewShop();
			var plan = business.State.Plan;
			Assert.Greater(plan.Guests, 10);
			Assert.IsNull(business.Fact());
			business.Advance(Business.DayTicks * 30);
			var fact = business.Fact();
			TestContext.WriteLine($"plan {plan.Guests} x {plan.Receipt}, costs {plan.Costs}, even {Business.BreakEven(plan)}; fact {fact.Guests} x {fact.Receipt}, costs {fact.Costs}, even {Business.BreakEven(fact)}");
			Assert.AreEqual(plan.Receipt, fact.Receipt, plan.Receipt * 0.35);
			Assert.AreEqual(plan.Costs, fact.Costs, plan.Costs * 0.4);
			Assert.IsNotNull(business.SetPlan(plan), "too late to guess");
		}

		[Test]
		public void EveryStart_CanBeWon_AndNoneByWaiting()
		{
			var all = from source in SourceIds.All from level in LevelIds.All select (source, level);
			var lines = all.AsParallel().AsOrdered().Select(start =>
			{
				var waiting = NewShop(start.source, start.level);
				waiting.Advance(Business.DayTicks * 365);
				var company = Play(NewShop(start.source, start.level), out var days);
				var goals = string.Join(", ", GoalIds.All.Select(id => id + " " + company.Shops[0].GoalDay(id)));
				return (start, waiting, company, text: $"{start.source} {start.level}: {(company.Shops[0].Won ? "won" : "NOT won")} on day {days}: {goals}; waiting: {string.Join(", ", waiting.State.Goals.Select(g => g.Key + " " + g.Value))}, cash {waiting.State.Cash:0}, open {waiting.State.Open}; profits {string.Join(" and ", company.Shops.Select(b => b.State.Total.Profit.ToString("0")))}, rating {company.Shops[0].State.Rating:0.0}");
			}).ToList();
			foreach (var line in lines) TestContext.WriteLine(line.text);
			foreach (var line in lines)
			{
				Assert.IsTrue(line.company.Shops[0].Won, line.text);
				Assert.IsFalse(line.waiting.Won, line.text);
			}
		}

		/// <summary>An owner who does the sensible things, for two years at the most.</summary>
		static Company Play(Business start, out int day)
		{
			var company = new Company(start.State);
			var first = company.Current;
			var roles = new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Cleaner, RoleIds.Barista, RoleIds.Marketing };
			var next = 0;
			for (day = 1; day <= 730 && !first.Won; day++)
			{
				company.Advance(Business.DayTicks);
				if (!first.State.Open) first.OpenShop();
				var free = first.OwnMoney;
				// A new person every second week, when there is money for it.
				if (day % 14 == 0 && next < roles.Length && free > 5000)
				{
					if (roles[next] == RoleIds.Marketing) first.ChooseTaxGroup(3);
					Crew.Hire(first, roles[next++]);
				}
				if (free > 60000) first.UseInterior(InteriorIds.Garden);
				if (next > 1 && free > 25000) first.ChoosePlan(PlanIds.Pro);
				if (first.State.Loan != null && free > first.State.Loan.Left + 20000) first.RepayLoan();
				if (first.State.PartnerMoney > 0 && free > first.State.PartnerMoney * Business.PartnerPrice + 20000) first.BuyOut();
				var second = company.Other;
				if (second == null)
				{
					if (first.State.Loan != null || first.State.PartnerMoney > 0 || free < Company.PriceOf(LocationIds.Office) + 150000) continue;
					if (first.Count(RoleIds.Manager) == 0) Crew.Hire(first, RoleIds.Manager);
					company.OpenSecond(LocationIds.Office);
				}
				else
				{
					if (!second.State.Open) second.OpenShop();
					if (second.State.Team.Count > 0) continue;
					foreach (var role in new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier, RoleIds.Cashier, RoleIds.Cleaner }) Crew.Hire(second, role);
					second.ChoosePlan(PlanIds.Pro);
					second.BuyEquipment("machine-two");
				}
			}
			return company;
		}
	}
}

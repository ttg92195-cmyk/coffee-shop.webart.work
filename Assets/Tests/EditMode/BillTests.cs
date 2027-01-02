using ITKamianets.Engine.Business;
using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Journal;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class BillTests
	{
		const long Month = Business.DayTicks * Business.MonthDays;

		static Business NewShop(double cash, params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = cash });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		[Test]
		public void EachMonth_IsPaidOnce()
		{
			var business = NewShop(300000, RoleIds.Barista, RoleIds.Cashier);
			business.ChoosePlan(PlanIds.Pro);
			business.Advance(1);
			var seen = new Dictionary<long, Activity>();
			List<Activity> Paid(string kind, string bill) => seen.Values.Where(a => a.Kind == kind && a.ItemId == bill).ToList();
			for (var day = 0; day < 122; day++)
			{
				business.Advance(Business.DayTicks);
				foreach (var activity in business.State.Journal.Latest) seen[activity.Id] = activity;
				foreach (var bill in business.State.Bills.GroupBy(b => b.Kind)) Assert.AreEqual(1, bill.Count(), bill.Key);
			}
			Assert.AreEqual(3, Paid(ActivityIds.BillPaid, BillIds.Rent).Count, "Three months are over and paid");
			var rents = Paid(ActivityIds.BillPaid, BillIds.Rent).OrderBy(a => a.Tick).ToList();
			// Every month has its own number of days.
			for (var i = 0; i < rents.Count; i++)
			{
				var paid = business.DateOn(rents[i].Tick / Business.DayTicks + 1);
				var month = paid.AddMonths(-1);
				Assert.AreEqual(-Catalog.DayRent * DateTime.DaysInMonth(month.Year, month.Month), rents[i].Money, Catalog.DayRent * 0.1, month.ToString("yyyy-MM"));
			}
			Assert.AreEqual(3, Paid(ActivityIds.TaxPaid, BillIds.Tax).Count);
			Assert.AreEqual(3, Paid(ActivityIds.TaxPaid, BillIds.Social).Count);
			foreach (var bill in Paid(ActivityIds.TaxPaid, BillIds.Tax)) Assert.AreEqual(-4496.44, bill.Money, 1);
			Assert.AreEqual(4, seen.Values.Count(a => a.Kind == ActivityIds.ReportFiled));
		}

		[Test]
		public void AMonthAway_IsPaidLikeAWatchedOne()
		{
			var watched = NewShop(120000, RoleIds.Barista, RoleIds.Cashier, RoleIds.Accountant);
			watched.ChoosePlan(PlanIds.Pro);
			watched.Advance(Business.DayTicks * 28 + 395);
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Month * 2);
			for (var left = Month * 2; left > 0; left -= 7) watched.Advance(Math.Min(7, left));
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
			Assert.Greater(away.State.Total.Taxes, 0);
		}

		[Test]
		public void SmallTeam_EarnsAUsualPart()
		{
			var business = NewShop(100000, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Month * 6);
			var days = business.State.Days.Skip(business.State.Days.Count - Business.MonthDays).ToList();
			var sales = days.Sum(d => d.Sales);
			var part = days.Sum(d => d.Profit) / sales;
			TestContext.WriteLine($"{sales / days.Count:0} a day, {part:P1} stay");
			Assert.That(sales / days.Count, Is.InRange(8000, 12800), "Loyalty and shifts are in every plan with a till");
			Assert.That(part, Is.InRange(0.10, 0.20));
		}

		[Test]
		public void OwnerAlone_NeverLosesAMonth()
		{
			var business = NewShop(Catalog.StartingCash);
			business.Advance(Month);
			for (var month = 0; month < 12; month++)
			{
				business.Advance(Month);
				var days = business.State.Days.Skip(business.State.Days.Count - Business.MonthDays);
				Assert.Greater(days.Sum(d => d.Profit), 0, "Month " + month);
				Assert.IsTrue(business.State.Open);
			}
		}

		[Test]
		public void TheLimit_MovesTheShopToGroup3Once()
		{
			var business = NewShop(500000);
			business.State.YearSales = Taxes2026.Group2Limit * 0.9 - 20000;
			var changes = 0;
			var group = 2;
			for (var day = 0; day < Business.YearDays - 10; day++)
			{
				business.Advance(Business.DayTicks);
				if (business.State.TaxGroup == group) continue;
				group = business.State.TaxGroup;
				changes++;
			}
			Assert.AreEqual(3, group);
			Assert.AreEqual(1, changes);
			Assert.AreEqual("Only at the start of a year", business.ChooseTaxGroup(2));
			// In group 3 a sale costs 6%.
			var date = business.DateOn(business.Day);
			var (sales, taxes) = (business.State.YearSales, business.State.Total.Taxes);
			business.Advance(Business.DayTicks);
			Assert.AreEqual(0.06, (business.State.Total.Taxes - taxes - Taxes2026.OwnerSocial / DateTime.DaysInMonth(date.Year, date.Month)) / (business.State.YearSales - sales), 0.0001);
		}

		[Test]
		public void Group2_HasTenPeople()
		{
			var business = NewShop(500000);
			foreach (var role in Catalog.Roles)
				if (role.Id != RoleIds.Waiter && role.Id != RoleIds.Chef) Crew.Hire(business, role.Id);
			Assert.AreEqual(Taxes2026.Group2People, business.Employed);
			Assert.AreEqual("Tax group 2 allows 10 people", business.WhyNotHire(RoleIds.Barista));
			// A company from outside is not an employee.
			var accountant = business.State.Team.Find(e => e.RoleId == RoleIds.Accountant);
			Assert.IsNull(business.SetContract(accountant.Id, Contract.Outsourced));
			Assert.IsNull(business.WhyNotHire(RoleIds.Barista));
			Crew.One(business, RoleIds.Barista);
			Assert.AreEqual("Tax group 2 allows 10 people", business.SetContract(accountant.Id, Contract.FullTime));
			Assert.IsNull(business.ChooseTaxGroup(3));
			Assert.IsNull(business.SetContract(accountant.Id, Contract.FullTime));
			Assert.AreEqual("Too many people", business.ChooseTaxGroup(2));
		}

		[Test]
		public void Contracts_CostLessAndDoLess()
		{
			double Day(Contract contract, out double wages, out double social)
			{
				var business = NewShop(500000, RoleIds.Barista, RoleIds.Cashier, RoleIds.Marketing);
				var person = business.State.Team.Find(e => e.RoleId == RoleIds.Marketing);
				Assert.IsNull(business.SetContract(person.Id, contract));
				business.Advance(Business.DayTicks * 28);
				(wages, social) = (business.State.Total.Wages, business.State.Total.SocialTax);
				return business.State.Total.Arrived;
			}
			var full = Day(Contract.FullTime, out var fullWages, out var fullSocial);
			var half = Day(Contract.HalfTime, out var halfWages, out var halfSocial);
			var outside = Day(Contract.Outsourced, out var outsideWages, out var outsideSocial);
			Assert.Greater(full, half);
			Assert.Greater(full, outside);
			Assert.Greater(fullWages, halfWages);
			Assert.Greater(fullWages, outsideWages);
			Assert.Greater(fullSocial, halfSocial);
			Assert.Greater(halfSocial, outsideSocial);
			var shop = NewShop(100000, RoleIds.Barista);
			Assert.AreEqual("Only full time", shop.SetContract(shop.State.Team[0].Id, Contract.Outsourced));
			// Nobody works for nothing: there is no company for these two.
			foreach (var role in new[] { RoleIds.Waiter, RoleIds.Chef })
			{
				Crew.Hire(shop, role);
				var person = shop.State.Team[shop.State.Team.Count - 1];
				Assert.AreEqual("No company does this work", shop.SetContract(person.Id, Contract.Outsourced));
				Assert.Greater(Business.PriceOf(person), 0);
			}
		}

		[Test]
		public void ALateBill_CostsMoreAndIsPaidWhenThereIsMoney()
		{
			var business = NewShop(90000);
			business.State.Cash = 100;
			business.State.Bills.Add(new Bill { Kind = BillIds.Tax, Amount = 9000, Due = 1 });
			business.Advance(Business.DayTicks + 1);
			var bill = business.State.Bills.Single();
			Assert.IsTrue(bill.Late && business.HasLateBill);
			Assert.AreEqual(10800 * 1.001, bill.Amount, 1);
			Assert.IsFalse(business.PayBill(BillIds.Tax));
			business.State.Cash += 200000;
			Assert.IsTrue(business.PayBill(BillIds.Tax));
			Assert.AreEqual(0, business.State.Bills.Count);
			Assert.GreaterOrEqual(business.State.Total.Fines, 1810.8);
		}

		[Test]
		public void RentUnpaidForAMonth_ClosesTheShop()
		{
			var business = NewShop(100000);
			business.State.Bills.Add(new Bill { Kind = BillIds.Rent, Amount = 9000000, Due = 2, Late = true });
			business.Advance(Business.DayTicks * 31);
			Assert.IsTrue(business.State.Open);
			business.Advance(Business.DayTicks * 2);
			Assert.IsFalse(business.State.Open);
			Assert.AreEqual(string.Format(Business.NoRent, 32), business.State.ClosedReason);
		}

		[Test]
		public void GoodPapers_MeanAlmostNoFines()
		{
			double Fines(bool accountant)
			{
				var business = NewShop(200000, RoleIds.Barista, RoleIds.Cashier);
				if (accountant) Crew.Hire(business, RoleIds.Accountant);
				business.Advance(Month * 4);
				return business.State.Total.Fines / business.State.Total.Sales;
			}
			Assert.Less(Fines(true), 0.01);
			Assert.Greater(Fines(false), 0.02);
		}

		[Test]
		public void TheAccountant_PaysARealBill()
		{
			var business = NewShop(100000);
			business.State.Bills.Add(new Bill { Kind = BillIds.Power, Amount = 5000, Due = 9 });
			var cash = business.State.Cash;
			Assert.IsNull(business.StartShift(RoleIds.Accountant));
			var result = business.FinishWork(1);
			Assert.AreEqual(BillIds.Power, result.PaidBill);
			Assert.AreEqual(cash - 5000, business.State.Cash, 0.01);
			Assert.IsNull(business.FinishWork(1).PaidBill);
		}

		[Test]
		public void TheNext30Days_AreCloseToWhatHappens()
		{
			var business = NewShop(100000, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 75);
			var payments = business.NextPayments();
			foreach (var kind in new[] { BillIds.Rent, BillIds.Power, BillIds.Software, BillIds.Tax, BillIds.Social, Business.WagesPayment }) Assert.IsTrue(payments.Exists(p => p.Kind == kind), kind);
			Assert.IsTrue(payments.TrueForAll(p => p.Amount < 0 && p.Day <= business.Day + Business.MonthDays));
			var guess = business.CashAhead(payments);
			business.Advance(Business.DayTicks * 20);
			var real = business.State.Cash + business.State.Drawer.Money + business.State.CardMoney;
			TestContext.WriteLine($"expected {guess[19]:0}, real {real:0}");
			Assert.AreEqual(real, guess[19], 40000);
		}

		[Test]
		public void OldSave_GetsBillsFromNow()
		{
			var business = NewShop(300000, Catalog.Roles.Select(r => r.Id).ToArray());
			business.Advance(Business.DayTicks * 45 + 333);
			var json = JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "TaxGroup", "YearSales", "LastYearSales", "UntaxedSales", "Bills", "BillsDay", "BilledMonth", "WagesLate", "RentOwed", "PowerOwed", "SoftwareOwed", "ProgramUntil", "TaxOwed", "SocialOwed" }) Assert.IsTrue(json.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			old.Advance(1);
			Assert.AreEqual(0, old.State.Bills.Count, "The past is paid");
			old.Advance(Business.DayTicks * 40);
			Assert.IsTrue(old.State.Open);
			Assert.IsFalse(old.HasLateBill);
			Assert.Less(JsonConvert.SerializeObject(old.State).Length, 100000);
		}
	}
}

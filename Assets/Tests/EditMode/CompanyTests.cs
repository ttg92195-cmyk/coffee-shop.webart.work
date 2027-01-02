using System;
using System.Diagnostics;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>Two shops with one account.</summary>
	public sealed class CompanyTests
	{
		static Company TwoShops()
		{
			var state = new BusinessState { Cash = 900000 };
			var company = new Company(state);
			var first = company.Current;
			first.UseInterior(InteriorIds.Cozy);
			first.ChoosePlan(PlanIds.Start);
			first.OpenShop();
			first.ChooseTaxGroup(3);
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager }) Crew.Hire(first, role);
			Assert.IsNotNull(company.OpenSecond(LocationIds.Office), "no month with a profit yet");
			first.State.Goals[GoalIds.FirstProfit] = 1;
			Assert.IsNotNull(company.OpenSecond(first.State.LocationId));
			Assert.IsNull(company.OpenSecond(LocationIds.Office));
			var second = company.Other;
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager }) Crew.Hire(second, role);
			Assert.IsTrue(second.OpenShop());
			return company;
		}

		static string Json(Company company) => JsonConvert.SerializeObject(company.State);

		[Test]
		public void BothShops_GiveTheSameAwayAndWatched()
		{
			var watched = TwoShops();
			var away = TwoShops();
			const long ticks = Business.DayTicks * 8 + 77;
			for (long i = 0; i < ticks; i++) watched.Advance(1);
			long done = 0;
			var step = 1L;
			while (done < ticks)
			{
				var part = Math.Min(step, ticks - done);
				away.Advance(part);
				away = new Company(JsonConvert.DeserializeObject<CompanyState>(Json(away)));
				done += part;
				step = step * 3 + 1;
			}
			Assert.AreEqual(Json(watched), Json(away));
		}

		[Test]
		public void AtTheSameTime_OrOneAfterTheOther_IsTheSame()
		{
			var together = TwoShops();
			var parts = TwoShops();
			together.Advance(Business.DayTicks * 60);
			for (var i = 0; i < 6; i++) parts.Advance(Business.DayTicks * 10);
			Assert.AreEqual(Json(parts), Json(together));
		}

		[Test]
		public void WhenBothClose_TheTimeStopsAtTheSameMinute()
		{
			string After(int part)
			{
				var company = TwoShops();
				foreach (var shop in company.Shops)
				{
					shop.State.Cash = -500000;
					shop.State.Total.Sales = 1;
				}
				company.State.Account = -500000;
				for (var done = 0; done < Business.DayTicks * 60; done += part) company.Advance(part);
				Assert.IsFalse(company.AnyOpen);
				return Json(company);
			}
			Assert.AreEqual(After(1), After(5000));
		}

		[Test]
		public void AShopThatClosedLongAgo_IsNoNews()
		{
			var company = TwoShops();
			const long start = 1_800_000_000_000;
			company.AdvanceTo(start);
			company.Other.CloseShop();
			company.Other.State.ClosedReason = "long ago";
			var report = AwayReport.Calculate(company, start + 3600 * 1000);
			Assert.IsFalse(report.OtherClosed);
			Assert.IsNull(report.ClosedReason);
		}

		[Test]
		public void TheAccount_IsOne()
		{
			var company = TwoShops();
			company.Advance(Business.DayTicks);
			Assert.AreEqual(company.Shops[0].State.Cash, company.Shops[1].State.Cash, 0.001);
			var before = company.Cash;
			company.Advance(Business.DayTicks / 2);
			var earned = company.Shops.Sum(s => s.State.Cash - before);
			Assert.AreEqual(before + earned, company.Cash, 0.01);
			company.GoToOther();
			Assert.AreEqual(before + earned, company.Current.State.Cash, 0.01);
			company.Current.State.Cash -= 1000;
			Assert.AreEqual(before + earned - 1000, company.Cash, 0.01);
		}

		[Test]
		public void TheOwner_IsInOneShop()
		{
			var company = TwoShops();
			Assert.IsFalse(company.Current.State.Alone);
			Assert.IsTrue(company.Other.State.Alone);
			var here = company.Current;
			Assert.IsTrue(company.GoToOther());
			Assert.AreNotSame(here, company.Current);
			Assert.IsTrue(here.State.Alone);
			Assert.IsFalse(company.Current.State.Alone);
		}

		[Test]
		public void TheSecondShop_NeedsItsOwnTeam()
		{
			var company = TwoShops();
			var second = company.Other;
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Cleaner }) Crew.Hire(second, role);
			second.ChoosePlan(PlanIds.Pro);
			Assert.IsNull(second.BuyEquipment("machine-two"));
			for (var month = 0; month < 4; month++)
			{
				company.Advance(Business.DayTicks * 30);
				TestContext.WriteLine($"month {month + 1}: second {second.State.Total.Profit:0}, guests {second.CustomersPerDay:0}, rating {second.State.Rating:0.0}");
			}
			TestContext.WriteLine($"first {company.Current.State.Total.Profit:0}, second {second.State.Total.Profit:0}, served {second.State.Total.Served}, cash {company.Cash:0}");
			Assert.Greater(second.State.Days.Skip(second.State.Days.Count - 30).Sum(d => d.Profit), 10000);
			var served = second.ServedPerHour;
			foreach (var person in second.State.Team.ToList()) second.LetGo(person.Id);
			Assert.Less(second.ServedPerHour, served / 2);
		}

		[Test]
		public void AwayReport_AddsBothShops()
		{
			var company = TwoShops();
			const long start = 1_800_000_000_000;
			Assert.AreEqual(0, company.AdvanceTo(start));
			var cash = company.Cash;
			var report = AwayReport.Calculate(company, start + 3 * 3600 * 1000);
			Assert.IsNotNull(report);
			Assert.AreEqual(company.Shops.Sum(s => s.State.Total.Served), report.Result.Served);
			Assert.AreEqual(company.Other.State.Total.Served, report.Other.Served);
			Assert.AreEqual(cash, report.CashBefore, 0.01);
			Assert.AreEqual(company.Cash, report.CashAfter, 0.01);
		}

		[Test]
		public void AQuarterOfTwoShops_IsQuick()
		{
			var company = TwoShops();
			foreach (var shop in company.Shops)
			{
				foreach (var role in Catalog.Roles)
					while (shop.WhyNotHire(role.Id) == null) Crew.One(shop, role.Id);
				shop.State.Cash = 1e7;
			}
			company.State.Account = 1e7;
			var watch = Stopwatch.StartNew();
			company.Advance(365L * 86400 / 4);
			TestContext.WriteLine("A quarter of two shops took " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s");
			// Both run at the same time, so it is as long as the busier one: the office has 1.6 times the guests of the shop in AYearAway_IsQuick.
			Assert.Less(watch.Elapsed.TotalSeconds, 13);
			Assert.Less(Json(company).Length, 210000);
		}
	}
}

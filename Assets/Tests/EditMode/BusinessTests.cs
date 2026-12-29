using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class BusinessTests
	{
		static Business NewShop(string interior = InteriorIds.Cozy)
		{
			var business = new Business(new BusinessState());
			Assert.IsNull(business.BuySoftware(SoftwareIds.Pos));
			Assert.IsNull(business.UseInterior(interior));
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static void HireFullTeam(Business business)
		{
			foreach (var role in Catalog.Roles)
				while (business.WhyNotHire(role.Id) == null)
					Assert.IsNull(business.Hire(business.Candidates(role.Id)[0]));
		}

		static string Json(Business business) => JsonConvert.SerializeObject(business.State);

		[Test]
		public void Roles_AreTheOnesOfEduDb()
		{
			CollectionAssert.AreEqual(
				new[] { "Barista", "Cashier", "Manager", "Pastry cook", "Purchasing manager", "Accountant", "Marketing specialist", "Cleaner" },
				System.Linq.Enumerable.Select(Catalog.Roles, r => r.Name));
		}

		[Test]
		public void Shop_NeedsAnInteriorAndATill()
		{
			var business = new Business(new BusinessState());
			Assert.IsFalse(business.OpenShop());
			business.UseInterior(InteriorIds.Cozy);
			Assert.IsFalse(business.OpenShop());
			business.BuySoftware(SoftwareIds.Pos);
			Assert.IsTrue(business.OpenShop());
		}

		[Test]
		public void FirstPurchases_CannotMakeOpeningImpossible()
		{
			var business = new Business(new BusinessState { Cash = 45000 });
			Assert.IsNotNull(business.UseInterior(InteriorIds.Loft), "42 000 would leave too little for the till");
			Assert.IsNotNull(business.BuySoftware(SoftwareIds.OnlineOrders));
			Assert.IsNull(business.UseInterior(InteriorIds.Cozy));
			Assert.IsNull(business.BuySoftware(SoftwareIds.Pos));
			Assert.IsTrue(business.OpenShop());
		}

		[Test]
		public void TimeAway_GivesTheSameAsTimeWatched()
		{
			var watched = NewShop();
			var away = NewShop();
			HireFullTeam(watched);
			HireFullTeam(away);
			const long ticks = Business.DayTicks * 9 + 431;

			for (long i = 0; i < ticks; i++) watched.Advance(1);
			// The other one is shut and opened again at awkward moments, through its save file.
			long done = 0;
			var step = 1L;
			while (done < ticks)
			{
				var part = Math.Min(step, ticks - done);
				away.Advance(part);
				done += part;
				step = step * 3 + 7;
				away = new Business(JsonConvert.DeserializeObject<BusinessState>(Json(away)));
			}
			Assert.AreEqual(Json(watched), Json(away));
		}

		[Test]
		public void AdvanceTo_CountsRealTimeAndKeepsTheRemainder()
		{
			var business = NewShop();
			business.AdvanceTo(1_000_000);
			Assert.AreEqual(0, business.State.Tick, "the first call only sets the clock");
			for (var ms = 1_000_000; ms <= 1_010_000; ms += 16) business.AdvanceTo(ms);
			business.AdvanceTo(1_010_000);
			Assert.AreEqual(10, business.State.Tick);
		}

		[Test]
		public void AdvanceTo_AClockTurnedBackChangesNothing()
		{
			var business = NewShop();
			business.AdvanceTo(5_000_000);
			var cash = business.State.Cash;
			business.AdvanceTo(1_000_000);
			business.AdvanceTo(1_000_500);
			Assert.AreEqual(cash, business.State.Cash);
			Assert.AreEqual(0, business.State.Tick);
		}

		[Test]
		public void ClosedShop_StandsStill()
		{
			var business = NewShop();
			business.AdvanceTo(1_000_000);
			business.CloseShop();
			var cash = business.State.Cash;
			business.AdvanceTo(1_000_000 + 86_400_000);
			business.OpenShop();
			business.AdvanceTo(1_000_000 + 86_400_000 + 500);
			Assert.AreEqual(cash, business.State.Cash);
		}

		[Test]
		public void Books_Balance()
		{
			var business = NewShop();
			var start = business.State.Cash;
			HireFullTeam(business);
			business.Advance(Business.DayTicks * 20 + 100);
			var state = business.State;
			Assert.AreEqual(start + state.Total.Profit, state.Cash, 0.01);
			Assert.AreEqual(state.Total.Arrived, state.Total.Served + state.Total.Lost + state.Queue);
			Assert.AreEqual(20, state.Days.Count);
			Assert.AreEqual(1, state.Days[0].Day);
			Assert.AreEqual(20, state.Days[19].Day);
		}

		[Test]
		public void OwnerAlone_AlwaysPaysTheRent([Values(0, 1, 2)] int price, [Values(1.0, 2.5)] double rating)
		{
			var business = NewShop();
			business.State.Rating = rating;
			business.State.Cleanliness = 0.2;
			business.SetPriceLevel(price);
			var cash = business.State.Cash;
			business.Advance(Business.DayTicks * 30);
			Assert.IsTrue(business.State.Open);
			Assert.Greater(business.State.Cash, cash);
		}

		[Test]
		public void FirstHires_PayOff()
		{
			var alone = NewShop();
			var team = NewShop();
			team.Hire(team.Candidates(RoleIds.Barista)[0]);
			team.Hire(team.Candidates(RoleIds.Cashier)[0]);
			alone.Advance(Business.DayTicks * 30);
			team.Advance(Business.DayTicks * 30);
			Assert.Greater(team.State.Rating, alone.State.Rating);
			Assert.Greater(team.State.Cash, alone.State.Cash);
		}

		[Test]
		public void FullBusiness_EarnsMoreThanASmallOne()
		{
			var small = NewShop();
			var full = NewShop();
			small.State.Cash = full.State.Cash = 300000;
			full.UseInterior(InteriorIds.Garden);
			foreach (var software in Catalog.SoftwareList) full.BuySoftware(software.Id);
			HireFullTeam(full);
			small.Advance(Business.DayTicks * 40);
			full.Advance(Business.DayTicks * 40);
			Assert.Greater(full.State.Days[39].Profit, small.State.Days[39].Profit * 2);
		}

		/// <summary>Every role and program must be worth having in a grown business, or the advice in the game is a lie.</summary>
		[Test]
		public void EveryRoleAndProgram_EarnsItsKeepInAFullBusiness()
		{
			double Profit(Action<Business> without)
			{
				var business = NewShop();
				business.State.Cash = 1000000;
				business.UseInterior(InteriorIds.Garden);
				foreach (var software in Catalog.SoftwareList) business.BuySoftware(software.Id);
				HireFullTeam(business);
				without(business);
				business.Advance(Business.DayTicks * 60);
				return business.State.Total.Profit;
			}

			var all = Profit(_ => { });
			var useless = new List<string>();
			foreach (var role in Catalog.Roles)
				if (Profit(b => b.State.Team.RemoveAll(e => e.RoleId == role.Id)) >= all) useless.Add(role.Name);
			foreach (var software in Catalog.SoftwareList)
				if (!software.Required && Profit(b => b.CancelSoftware(software.Id)) >= all) useless.Add(software.Name);
			Assert.IsEmpty(useless, string.Join(", ", useless));
		}

		[Test]
		public void FullTeam_HasDifferentNames()
		{
			var business = NewShop();
			business.State.Cash = 100000;
			HireFullTeam(business);
			var names = new HashSet<string>();
			foreach (var employee in business.State.Team) Assert.IsTrue(names.Add(employee.Name), employee.Name);
		}

		[Test]
		public void TooManyWages_CloseTheShopAndItCanRecover()
		{
			var business = NewShop();
			business.State.Cash = 1000;
			business.State.Rating = 1;
			HireFullTeam(business);
			business.Advance(Business.DayTicks * 60);
			Assert.IsFalse(business.State.Open);
			Assert.IsNotNull(business.State.ClosedReason);
			var debt = business.State.Cash;

			business.State.Team.Clear();
			Assert.IsTrue(business.OpenShop());
			business.Advance(Business.DayTicks * 30);
			Assert.IsTrue(business.State.Open);
			Assert.Greater(business.State.Cash, debt);
		}

		[Test]
		public void Hiring_RespectsLimitsAndIdentity()
		{
			var business = NewShop();
			var first = business.Candidates(RoleIds.Manager);
			Assert.AreEqual(3, first.Count);
			Assert.AreEqual(first[0].Name, business.Candidates(RoleIds.Manager)[0].Name);
			Assert.IsNull(business.Hire(first[0]));
			Assert.IsNotNull(business.Hire(first[1]), "one manager is enough");
			Assert.IsTrue(business.LetGo(first[0].Id));
			Assert.IsFalse(business.LetGo(first[0].Id));
		}

		[Test]
		public void AwayReport_TellsWhatChanged()
		{
			var business = NewShop();
			const long start = 1_700_000_000_000;
			business.AdvanceTo(start);
			var before = business.State.Cash;
			var report = AwayReport.Calculate(business, start + 8 * 3600 * 1000);
			Assert.AreEqual(8, report.Away.TotalHours, 0.001);
			Assert.AreEqual(38, report.Days);
			Assert.AreEqual(before, report.CashBefore);
			Assert.AreEqual(report.CashAfter - report.CashBefore, report.Result.Profit, 0.01);
			Assert.Greater(report.Result.Served, 0);
		}

		[Test]
		public void AYearAway_IsQuick()
		{
			var business = NewShop();
			HireFullTeam(business);
			business.State.Cash = 1e7;
			var watch = System.Diagnostics.Stopwatch.StartNew();
			business.Advance(365L * 86400);
			// A year must stay quick: 20 s on a desk. CI runners are about three
			// times slower (a year measured 54 s there), so they get a 90 s budget.
			Assert.Less(watch.Elapsed.TotalSeconds,
					System.Environment.GetEnvironmentVariable("CI") != null ? 90 : 20);
			TestContext.WriteLine("A year took " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s");
		}

		[Test]
		public void Save_BringsBackTheSameBusiness()
		{
			var folder = Path.Combine(Path.GetTempPath(), "coffee-shop-test-" + Guid.NewGuid().ToString("N"));
			try
			{
				var business = NewShop();
				HireFullTeam(business);
				business.Advance(5000);
				Assert.IsTrue(new BusinessSave(folder).Write(business.State));
				var loaded = new BusinessSave(folder).LoadOrNew();
				Assert.AreEqual(Json(business), JsonConvert.SerializeObject(loaded));
			}
			finally
			{
				if (Directory.Exists(folder)) Directory.Delete(folder, true);
			}
		}
	}
}

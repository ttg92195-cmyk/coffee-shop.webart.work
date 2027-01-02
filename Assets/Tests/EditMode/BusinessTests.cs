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
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			Assert.IsNull(business.UseInterior(interior));
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static void HireFullTeam(Business business)
		{
			// More than ten people are not allowed in tax group 2.
			business.ChooseTaxGroup(3);
			foreach (var role in Catalog.Roles)
				while (business.WhyNotHire(role.Id) == null)
					Crew.One(business, role.Id);
		}

		static string Json(Business business) => JsonConvert.SerializeObject(business.State);

		[Test]
		public void Roles_AreTheOnesOfEduDbAndTheWaiter()
		{
			CollectionAssert.AreEqual(
				new[] { "Barista", "Cashier", "Manager", "Pastry cook", "Purchasing manager", "Accountant", "Marketing specialist", "Cleaner", "Waiter", "Chef" },
				System.Linq.Enumerable.Select(Catalog.Roles, r => r.Name));
		}

		[Test]
		public void Shop_NeedsAnInteriorAndAPlan()
		{
			var business = new Business(new BusinessState());
			Assert.IsFalse(business.OpenShop());
			business.UseInterior(InteriorIds.Cozy);
			Assert.IsFalse(business.OpenShop());
			business.ChoosePlan(PlanIds.Start);
			Assert.IsTrue(business.OpenShop());
		}

		[Test]
		public void ASaveWithSinglePrograms_GetsThePlanThatHasThem()
		{
			Business Old(params string[] programs) => new Business(new BusinessState { Software = new List<string>(programs) });
			Assert.AreEqual(PlanIds.Start, Old(SoftwareIds.Pos).State.ProgramPlan);
			Assert.AreEqual(PlanIds.Start, Old(SoftwareIds.Pos, SoftwareIds.Loyalty).State.ProgramPlan);
			var stock = Old(SoftwareIds.Pos, SoftwareIds.Stock);
			Assert.AreEqual(PlanIds.Pro, stock.State.ProgramPlan);
			Assert.IsTrue(stock.HasSoftware(SoftwareIds.Accounting));
			Assert.AreEqual(1290.0 / 30, stock.SoftwarePerDay, 0.001);
			Assert.IsNull(new Business(new BusinessState()).State.ProgramPlan);
		}

		[Test]
		public void FirstPurchases_CannotMakeOpeningImpossible()
		{
			var business = new Business(new BusinessState { Cash = 45000 });
			Assert.IsNull(business.UseInterior(InteriorIds.Loft));
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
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
			business.State.Cash = 300000;
			var start = business.Worth;
			HireFullTeam(business);
			business.Advance(Business.DayTicks * 40 + 100);
			var state = business.State;
			// Goods in the shop are paid for, but no cost yet.
			Assert.AreEqual(start + state.Total.Profit, state.Cash + state.Drawer.Money + state.CardMoney + business.StockValue - business.Owed, 0.01);
			Assert.AreEqual(state.Total.Arrived, state.Total.Served + state.Total.Lost + state.Queue);
			Assert.AreEqual(40, state.Days.Count);
			Assert.AreEqual(1, state.Days[0].Day);
			Assert.AreEqual(40, state.Days[39].Day);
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
			Crew.Hire(team, RoleIds.Barista);
			Crew.Hire(team, RoleIds.Cashier);
			// Nobody knows a new shop, so the first weeks only cost money.
			alone.Advance(Business.DayTicks * 60);
			team.Advance(Business.DayTicks * 60);
			Assert.Greater(team.State.Rating, alone.State.Rating);
			Assert.Greater(team.Worth, alone.Worth);
		}

		[Test]
		public void FullBusiness_EarnsMoreThanASmallOne()
		{
			var small = NewShop();
			var full = NewShop();
			small.State.Cash = full.State.Cash = 300000;
			full.UseInterior(InteriorIds.Garden);
			full.ChoosePlan(PlanIds.Pro);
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
				business.ChoosePlan(PlanIds.Pro);
				HireFullTeam(business);
				without(business);
				business.Advance(Business.DayTicks * 60);
				return business.State.Total.Profit;
			}

			var all = Profit(_ => { });
			var useless = new List<string>();
			foreach (var role in Catalog.Roles)
				if (Profit(b => b.State.Team.RemoveAll(e => e.RoleId == role.Id)) >= all) useless.Add(role.Name);
			double With(string plan) => Profit(b =>
			{
				(b.State.ProgramPlan, b.State.ProgramUntil, b.State.SoftwareOwed) = (null, 0, 0);
				Assert.IsNull(b.ChoosePlan(plan));
			});
			var start = With(PlanIds.Start);
			if (start >= all) useless.Add(PlanIds.Pro);
			if (With(PlanIds.Free) >= start) useless.Add(PlanIds.Start);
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
			var debt = business.Worth;

			business.State.Team.Clear();
			Assert.IsTrue(business.OpenShop());
			business.Advance(Business.DayTicks * 30);
			Assert.IsTrue(business.State.Open);
			Assert.Greater(business.Worth, debt);
		}

		[Test]
		public void Hiring_RespectsLimitsAndIdentity()
		{
			var business = NewShop();
			var first = business.Candidates(RoleIds.Manager);
			Assert.AreEqual(3, first.Count);
			Assert.AreEqual(first[0].Name, business.Candidates(RoleIds.Manager)[0].Name);
			Assert.IsNull(business.Hire(first[0]));
			Assert.IsNull(business.Hire(first[1]), "Two people share a place, because nobody works seven days");
			Assert.IsNotNull(business.Hire(first[2]), "Three are too many");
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
			Assert.AreEqual(report.WorthAfter - report.WorthBefore, report.Result.Profit, 0.01);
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
			Assert.Less(watch.Elapsed.TotalSeconds, UnityEngine.Application.isBatchMode ? 90 : 20);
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
				Assert.IsTrue(new BusinessSave(folder).Write(new Company(business.State).State));
				var loaded = new BusinessSave(folder).LoadOrNew().Shops[0];
				Assert.AreEqual(Json(business), JsonConvert.SerializeObject(loaded));
			}
			finally
			{
				if (Directory.Exists(folder)) Directory.Delete(folder, true);
			}
		}
	}
}

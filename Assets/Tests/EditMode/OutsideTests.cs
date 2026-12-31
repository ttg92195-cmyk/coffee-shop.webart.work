using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class OutsideTests
	{
		/// <summary>The first of December of a business that began on 1 March.</summary>
		const int December = 276;

		static Business NewShop(long day = 1, string location = LocationIds.Estate, params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 300000, LocationId = location, Tick = (day - 1) * Business.DayTicks });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Pro);
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		/// <summary>The first day from this one on that has what is looked for.</summary>
		static long Find(Business business, long from, Func<DayOutside, bool> what)
		{
			for (var day = from; day < from + 3000; day++)
				if (what(business.OutsideOn(day))) return day;
			Assert.Fail("No such day");
			return 0;
		}

		static Business OnADayWithACut(string backup, int hours = 2)
		{
			var business = NewShop();
			var day = Find(business, December, d => d.CutTo - d.CutFrom >= hours && d.CutFrom > 1);
			var shop = NewShop(day);
			shop.State.Cash = 300000;
			if (backup != null) Assert.IsNull(shop.BuyEquipment(backup));
			shop.Advance(shop.Outside.CutFrom * 60 + 30);
			Assert.IsTrue(shop.NoPowerNow);
			return shop;
		}

		[Test]
		public void AYear_HasAllSeasons()
		{
			var business = NewShop();
			double Degrees(int month) => Enumerable.Range(1, 30).Average(d => business.OutsideOn((long)(month * 30.6) + d).Degrees);
			Assert.Greater(Degrees(4), 15);
			Assert.Less(Degrees(10), 2);
			var year = Enumerable.Range(1, Business.YearDays).Select(d => business.OutsideOn(d)).ToList();
			foreach (Weather weather in Enum.GetValues(typeof(Weather))) Assert.Greater(year.Count(d => d.Weather == weather), 5, weather.ToString());
			Assert.AreEqual(0, year.Skip(60).Take(120).Count(d => d.Weather == Weather.Snow));
			var guests = year.Average(d => d.Guests);
			TestContext.WriteLine($"guests {guests:0.000}, cuts {year.Count(d => d.HasCut)}, no water {year.Count(d => d.IsDry)}, festivals {year.Count(d => d.Festival)}");
			Assert.That(guests, Is.InRange(0.95, 1.05));
			Assert.That(year.Count(d => d.HasCut), Is.InRange(20, 90));
			Assert.That(year.Count(d => d.Festival), Is.InRange(1, 12));
		}

		[Test]
		public void TheCalendar_BeginsOnMondayTheFirstOfMarch()
		{
			var business = NewShop();
			Assert.AreEqual(("01/03/2027", 0, 0), (business.Written(1), business.MonthIndex(1), business.WeekdayOf(1)));
			Assert.AreEqual(("01/04/2027", 1), (business.Written(32), business.MonthIndex(32)));
			Assert.AreEqual("Women's Day", business.OutsideOn(8).Holiday.Name);
			Assert.AreEqual("01/01/2028", business.Written(307));
			Assert.AreEqual("New Year", business.OutsideOn(307).Holiday.Name);
			Assert.AreEqual("Easter", business.OutsideOn(63).Holiday.Name, "2 May 2027");
		}

		[Test]
		public void TheSameDay_IsTheSameAfterALoad()
		{
			var business = NewShop();
			business.State.Seed = 77;
			business = new Business(business.State);
			var loaded = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(business.State)));
			for (var day = 1; day < 400; day++) Assert.AreEqual(business.OutsideOn(day), loaded.OutsideOn(day));
			Assert.IsTrue(Enumerable.Range(1, 30).Any(d => !business.OutsideOn(d).Equals(NewShop().OutsideOn(d))), "Another shop has other weather");
		}

		[Test]
		public void WithoutABackup_TheDoorsCloseForSomeHours()
		{
			var business = OnADayWithACut(null);
			Assert.AreEqual(Supply.Closed, business.SupplyNow);
			Assert.AreEqual(0, business.State.Queue);
			var served = business.State.Total.Served;
			business.Advance(20);
			Assert.AreEqual(served, business.State.Total.Served);
			business.Advance((business.Outside.CutTo - business.Outside.CutFrom) * 60 + 30);
			if (!business.IsNight) Assert.AreEqual(Supply.Normal, business.SupplyNow);
		}

		[Test]
		public void ABurner_MakesTeaAndFilterCoffeeForCash()
		{
			var business = OnADayWithACut(BackupIds.Burner);
			Assert.AreEqual(Supply.Candles, business.SupplyNow);
			var last = business.State.Receipts.LastNumber;
			business.Advance(29);
			var sold = business.State.Receipts.Latest.Where(r => r.Number > last).ToList();
			Assert.IsTrue(sold.All(r => (r.Lines[0].Id == "tea" || r.Lines[0].Id == "filter") && r.Payment != ITKamianets.Engine.Till.PaymentKind.Card));
		}

		[Test]
		public void AGenerator_RunsEverythingAndNeedsFuel()
		{
			var business = OnADayWithACut(BackupIds.Generator);
			Assert.AreEqual(Supply.Normal, business.SupplyNow);
			Assert.IsTrue(business.GeneratorRuns);
			Assert.Greater(business.State.Today.Utilities, Business.FuelPerHour);
			Assert.IsNull(business.BuyEquipment("machine-three"));
			business.Advance(60);
			if (business.NoPowerNow) Assert.AreEqual(Supply.Battery, business.SupplyNow, "Too big for a small generator");
		}

		[Test]
		public void PowerCuts_CanBeTurnedOff()
		{
			var business = NewShop();
			business.SetPowerCuts(false);
			Assert.IsFalse(Enumerable.Range(1, 360).Any(d => business.OutsideOn(d).HasCut));
			var mall = NewShop(1, LocationIds.Mall);
			Assert.IsFalse(Enumerable.Range(1, 360).Any(d => mall.OutsideOn(d).HasCut), "The shopping centre has its own generators");
		}

		[Test]
		public void AWinterWithoutABackup_IsSurvived()
		{
			foreach (var seed in new[] { 0, 1, 2, 3 })
				foreach (var roles in new[] { new string[0], new[] { RoleIds.Barista, RoleIds.Cashier } })
				{
					var shop = new Business(new BusinessState { Cash = 60000, Tick = (December - 30L) * Business.DayTicks, Seed = seed });
					shop.UseInterior(InteriorIds.Cozy);
					shop.ChoosePlan(PlanIds.Start);
					foreach (var role in roles) Crew.Hire(shop, role);
					Assert.IsTrue(shop.OpenShop());
					var before = shop.State.Total.Profit;
					shop.Advance((long)Business.DayTicks * 120);
					Assert.IsTrue(shop.State.Open, $"Seed {seed}, team {roles.Length}: {shop.State.ClosedReason}");
					TestContext.WriteLine($"seed {seed}, team {roles.Length}: {(shop.State.Total.Profit - before) / 120:0} a day");
					Assert.Greater(shop.State.Total.Profit - before, 0, $"Seed {seed}, team {roles.Length}");
				}
		}

		/// <summary>In two winters a small shop earns the price of a burner back many times, and that of a generator once.</summary>
		[Test]
		public void ABackup_PaysOff()
		{
			double Winter(string backup)
			{
				var business = NewShop(December - 30, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
				if (backup != null) Assert.IsNull(business.BuyEquipment(backup));
				business.Advance((long)Business.DayTicks * 120);
				return business.State.Total.Profit;
			}
			var none = Winter(null);
			foreach (var model in Business.Models.Where(m => m.Kind == EquipmentKinds.Backup && m.Price > 0))
			{
				var more = Winter(model.Id) - none;
				TestContext.WriteLine($"{model.Id}: {more:0} more in a winter for {model.Price}");
				Assert.Greater(more * 2, model.Price, model.Id);
			}
		}

		[Test]
		public void ATerrace_IsForWarmDryDays()
		{
			var business = NewShop();
			Assert.IsNull(business.BuyTerrace());
			Assert.AreEqual("In use", business.WhyNotTerrace());
			Assert.IsFalse(business.TerraceIsOpen, "In March");
			var warm = NewShop(Find(business, 90, d => d.Weather == Weather.Sun && d.Degrees > 18));
			var before = warm.State.Cash;
			Assert.IsNull(warm.BuyTerrace());
			Assert.AreEqual(before - Business.TerracePrice, warm.State.Cash);
			Assert.IsTrue(warm.TerraceIsOpen);
			Assert.AreEqual("No room for a terrace", NewShop(1, LocationIds.Kiosk).WhyNotTerrace());
		}

		[Test]
		public void WhatHappens_IsRecorded()
		{
			var business = NewShop(1, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			business.ChoosePlan(PlanIds.Pro);
			var kinds = new System.Collections.Generic.HashSet<string>();
			for (var day = 0; day < 720; day++)
			{
				business.Advance(Business.DayTicks);
				foreach (var activity in business.State.Journal.Latest) kinds.Add(activity.Kind);
			}
			foreach (var kind in new[] { ActivityIds.PowerCut, ActivityIds.NoWater, ActivityIds.Blogger, ActivityIds.Inspection, ActivityIds.BeansJump })
			{
				Assert.IsTrue(kinds.Contains(kind), kind);
				Assert.IsTrue(JournalTexts.Knows(kind), kind);
			}
		}

		[Test]
		public void OldSave_GetsTheWorldOutside()
		{
			var business = NewShop(1, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 5 + 100);
			var json = JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "Seed", "PowerCuts", "OutsideDay", "Terraces", "Fame", "FameUntil" }) Assert.IsTrue(json.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			Assert.IsTrue(old.State.PowerCuts);
			old.Advance(Business.DayTicks * 60);
			Assert.IsTrue(old.State.Open);
		}

		[Test]
		public void TimeAway_HasTheSameWinter()
		{
			foreach (var backup in new[] { null, BackupIds.Burner, BackupIds.Battery })
			{
				var watched = NewShop(December, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
				if (backup != null) Assert.IsNull(watched.BuyEquipment(backup));
				watched.Advance(Business.DayTicks * 3 + 77);
				var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
				away.Advance(Business.DayTicks * 40);
				for (var left = Business.DayTicks * 40L; left > 0; left -= 17)
				{
					watched.Advance(Math.Min(17, left));
					// Every now and then the game is closed and opened again.
					if (left % 13 == 0) watched = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
				}
				Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State), backup);
			}
		}
	}
}

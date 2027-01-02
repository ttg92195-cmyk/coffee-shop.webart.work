using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class EquipmentTests
	{
		static Business NewShop(double cash = 900000, string location = LocationIds.Estate, params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = cash + 100000, LocationId = location });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Pro);
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			business.State.Cash = cash;
			return business;
		}

		static int Kinds(Business business, string kind) => business.State.Journal.Latest.Count(a => a.Kind == kind);

		[Test]
		public void ANewShop_HasUsedEquipmentForFree()
		{
			var business = new Business(new BusinessState());
			Assert.AreEqual(Catalog.StartingCash, business.State.Cash);
			foreach (var kind in EquipmentKinds.All) Assert.IsFalse(business.IsBroken(kind));
			Assert.AreEqual("machine-used", business.Model(EquipmentKinds.Machine).Id);
			foreach (var location in Business.Locations) Assert.LessOrEqual(business.PowerUsed, location.Power, location.Id);
		}

		/// <summary>Where the machine is the narrow place, a better one is paid back within two years. For the owner alone it is not.</summary>
		[Test]
		public void ABetterMachine_PaysOffInABusyShop()
		{
			var team = new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Marketing };
			double After(string model, string location, params string[] roles)
			{
				var business = NewShop(900000, location, roles);
				if (model != null) Assert.IsNull(business.BuyEquipment(model), model);
				var start = business.State.Total.Profit;
				business.Advance((long)Business.DayTicks * Business.YearDays);
				return business.State.Total.Profit - start;
			}
			var used = After(null, LocationIds.Mall, team);
			foreach (var model in Business.Models.Where(m => m.Kind == EquipmentKinds.Machine && m.Id != "machine-used"))
			{
				var more = After(model.Id, LocationIds.Mall, team) - used;
				TestContext.WriteLine($"{model.Id}: {more:0} more a year for {model.Price}");
				Assert.Greater(more * 2, model.Price, model.Id);
			}
			var alone = After("machine-three", LocationIds.Estate) - After(null, LocationIds.Estate);
			TestContext.WriteLine($"alone: {alone:0}");
			Assert.Less(alone, ModelPrice("machine-three"));
		}

		static int ModelPrice(string id) => Business.ModelOf(id).Price;

		[Test]
		public void Service_ComesByItself()
		{
			var business = NewShop(900000, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			business.Advance((long)Business.DayTicks * 150);
			Assert.Greater(Kinds(business, ActivityIds.ServiceDone) + business.State.Total.Equipment, 0);
			Assert.Less(business.Owned(EquipmentKinds.Machine).Wear, 0.52);
			Assert.Greater(business.State.Total.Equipment, 2000);
			Assert.Less(business.State.Total.Equipment / 150, 150, "A small part of the costs");
		}

		[Test]
		public void PlannedService_CostsLess()
		{
			var by = NewShop();
			var planned = NewShop();
			by.Owned(EquipmentKinds.Machine).Wear = planned.Owned(EquipmentKinds.Machine).Wear = 0.55;
			Assert.IsNull(planned.CallService(EquipmentKinds.Machine));
			by.Advance(Business.DayTicks + 1);
			Assert.Less(planned.State.Total.Equipment, by.State.Total.Equipment);
			Assert.AreEqual("Not needed", planned.CallService(EquipmentKinds.Machine));
		}

		[Test]
		public void ANeglectedMachine_BreaksAndTheShopLives()
		{
			var business = NewShop(0);
			business.SetAutoService(false);
			var broken = 0;
			for (var day = 0; day < 400; day++)
			{
				business.Advance(Business.DayTicks);
				if (business.IsBroken(EquipmentKinds.Machine)) broken++;
				Assert.IsTrue(business.State.Open, "Day " + day);
			}
			Assert.Greater(broken, 1);
			Assert.Greater(business.State.Total.Profit, 0);
		}

		[Test]
		public void WithoutAMachine_ThereIsTeaAndFilterCoffee()
		{
			var business = NewShop(100000, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			business.SetOnMenu("filter", true);
			business.Advance(Business.DayTicks * 3);
			var before = business.CustomersPerDay;
			var numbers = business.State.Receipts.Latest.Last().Number;
			business.Break(EquipmentKinds.Machine);
			Assert.Less(business.CustomersPerDay, before);
			business.Advance(Business.OpenTicks);
			var after = business.State.Receipts.Latest.Where(r => r.Number > numbers).ToList();
			Assert.Greater(after.Count, 10);
			Assert.IsTrue(after.All(r => r.Lines[0].Id == "tea" || r.Lines[0].Id == "filter"));
			business.Advance(Business.DayTicks * 2);
			Assert.IsFalse(business.IsBroken(EquipmentKinds.Machine));
			Assert.IsTrue(business.State.Receipts.Latest.Last(r => r.Lines[0].Id == "latte") != null);
		}

		[Test]
		public void ThePower_LimitsTheMachines()
		{
			var kiosk = NewShop(900000, LocationIds.Kiosk);
			Assert.AreEqual("Not enough electric power", kiosk.WhyNotBuyEquipment("machine-three"));
			var estate = NewShop();
			Assert.IsNull(estate.BuyEquipment("machine-three"));
			Assert.AreEqual("Your machines need more electric power", estate.WhyNotMove(LocationIds.Kiosk));
		}

		[Test]
		public void CleaningByHand_SavesWear()
		{
			var left = NewShop(100000, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			var cleaned = NewShop(100000, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			left.Advance(Business.DayTicks);
			cleaned.Advance(Business.OpenTicks - 40);
			Assert.IsNull(cleaned.StartShift(RoleIds.Barista));
			Assert.IsTrue(cleaned.StartCleaning());
			Assert.IsTrue(cleaned.FinishWork(1).Cleaned);
			Assert.IsFalse(cleaned.StartCleaning(), "Once a day");
			cleaned.EndShift();
			cleaned.Advance(40 + Business.NightTicks);
			Assert.Less(cleaned.Owned(EquipmentKinds.Machine).Wear, left.Owned(EquipmentKinds.Machine).Wear * 0.7);
		}

		[Test]
		public void TheManager_CallsTheService()
		{
			var business = NewShop();
			business.Owned(EquipmentKinds.Grinder).Wear = 0.45;
			business.StartShift(RoleIds.Manager);
			Assert.AreEqual(EquipmentKinds.Grinder, business.NeedsService);
			business.ServiceAsked = business.NeedsService;
			Assert.AreEqual(EquipmentKinds.Grinder, business.FinishWork(1).Serviced);
			Assert.IsNull(business.NeedsService);
		}

		[Test]
		public void Bills_OfMachinesComeNextMonth()
		{
			var business = NewShop(500000);
			Assert.IsNull(business.BuyEquipment("machine-rented"));
			business.Advance((long)Business.DayTicks * 31 + 5);
			var bill = business.State.Bills.Find(b => b.Kind == BillIds.Equipment);
			Assert.AreEqual(business.State.Total.Equipment - business.State.EquipmentOwed, bill.Amount, 0.02);
			Assert.GreaterOrEqual(bill.Amount, 190 * Business.MonthDays - 0.02);
		}

		[Test]
		public void OldSave_GetsUsedMachines()
		{
			var business = NewShop(50000, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 5 + 100);
			var json = JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "Equipment", "AutoService", "EquipmentDay", "CleanedDay", "EquipmentOwed" }) Assert.IsTrue(json.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			Assert.AreEqual(EquipmentKinds.All.Length, old.State.Equipment.Count);
			Assert.IsTrue(old.State.AutoService);
			old.Advance(Business.DayTicks * 60);
			Assert.IsTrue(old.State.Open);
		}

		[Test]
		public void TimeAway_WearsTheSame()
		{
			var watched = NewShop(200000, LocationIds.Estate, RoleIds.Barista, RoleIds.Cashier);
			foreach (var kind in EquipmentKinds.All) if (kind != EquipmentKinds.Dishwasher) watched.Owned(kind).Wear = 0.9;
			watched.SetAutoService(false);
			watched.Advance(Business.DayTicks * 3 + 77);
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Business.DayTicks * 40);
			for (var left = Business.DayTicks * 40L; left > 0; left -= 17) watched.Advance(Math.Min(17, left));
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}
	}
}

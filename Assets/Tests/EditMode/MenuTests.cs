using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class MenuTests
	{
		static Business NewShop(params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			business.ChoosePlan(PlanIds.Pro);
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static readonly string[] Team = { RoleIds.Barista, RoleIds.Cashier };

		static double Profit(Action<Business> change, int days = 60, params string[] roles)
		{
			var business = NewShop(roles.Length > 0 ? roles : Team);
			change(business);
			business.Advance(Business.DayTicks * days);
			return business.State.Total.Profit;
		}

		static void Everything(Business business)
		{
			foreach (var line in business.Menu)
				if (line.Id != Business.DishLine) Assert.IsNull(business.SetOnMenu(line.Id, true));
		}

		[Test]
		public void Sales_FollowTheTaste()
		{
			var business = NewShop(Team);
			var receipts = new System.Collections.Generic.Dictionary<long, (bool Tea, long Hour)>();
			for (var i = 0; i < 7 * 24; i++)
			{
				business.Advance(Business.DayTicks / 24);
				foreach (var r in business.State.Receipts.Latest) receipts[r.Number] = (r.Lines[0].Id == "tea", r.Tick % Business.DayTicks / 60);
			}
			var all = Catalog.Drinks.Where(d => d.FromStart).ToList();
			var sold = all.Sum(d => (double)business.SoldLately(d.Id));
			var taste = all.Sum(d => d.Taste);
			foreach (var drink in all) Assert.AreEqual(drink.Taste / taste, business.SoldLately(drink.Id) / sold, 0.05, drink.Name);
			Assert.IsTrue(Catalog.Drinks.Where(d => !d.FromStart).All(d => business.SoldLately(d.Id) == 0));
			// Tea is for the evening.
			double Tea(int from, int to) => receipts.Values.Where(r => r.Hour >= from && r.Hour < to).Average(r => r.Tea ? 1.0 : 0.0);
			Assert.Greater(Tea(8, 12), Tea(0, 4));
		}

		/// <summary>The best price is somewhere in the middle: giving coffee away does not pay, and asking for anything does not either.</summary>
		[Test]
		public void NoPrice_IsBestAtTheEnds()
		{
			var factors = new[] { 0.5, 0.7, 0.85, 1.0, 1.15, 1.3, 1.6, 2.2 };
			var profits = factors.Select(f => Profit(b =>
			{
				foreach (var line in b.Menu) b.SetPrice(line.Id, (int)Math.Round(Business.UsualPrice(line.Id) * f));
			})).ToList();
			TestContext.WriteLine(string.Join(", ", factors.Zip(profits, (f, p) => $"{f}: {p / 60:0}")));
			var best = profits.IndexOf(profits.Max());
			Assert.That(factors[best], Is.InRange(0.85, 1.3));
			// The same for one drink.
			var latte = factors.Select(f => Profit(b => b.SetPrice("latte", (int)(95 * f)))).ToList();
			TestContext.WriteLine("latte " + string.Join(", ", factors.Zip(latte, (f, p) => $"{f}: {p / 60:0}")));
			Assert.That(factors[latte.IndexOf(latte.Max())], Is.InRange(0.7, 1.6));
		}

		[Test]
		public void EveryItem_IsWorthHavingSomewhere()
		{
			var usual = Profit(b => { });
			foreach (var line in NewShop().Menu.Where(l => !l.On && l.Id != Business.DishLine)) Assert.Greater(Profit(b => b.SetOnMenu(line.Id, true)), usual, line.Id);
			foreach (var line in NewShop().Menu.Where(l => l.On)) Assert.Less(Profit(b => b.SetOnMenu(line.Id, false)), usual, line.Id);
		}

		/// <summary>Drinks compete with each other. A sandwich is bought with a drink and pays in every menu, so it is not counted here.</summary>
		[Test]
		public void AboutTenThings_AreBest()
		{
			double With(int count) => Profit(b =>
			{
				foreach (var line in b.Menu.Where(l => !l.On).Take(count - 7).ToList()) b.SetOnMenu(line.Id, true);
			}, 60, RoleIds.Barista, RoleIds.Cashier, RoleIds.Marketing);
			var profits = Enumerable.Range(7, 7).Select(With).ToList();
			TestContext.WriteLine(string.Join(", ", profits.Select((p, i) => $"{i + 7}: {p / 60:0}")));
			Assert.That(7 + profits.IndexOf(profits.Max()), Is.InRange(9, 13));
		}

		[Test]
		public void ANewDrink_WaitsForItsGoods()
		{
			var business = NewShop(Team);
			Assert.IsNull(business.SetOnMenu("matcha", true));
			Assert.IsFalse(business.OnMenu("matcha").Ready);
			business.Advance(Business.OpenTicks);
			Assert.AreEqual(0, business.SoldLately("matcha"));
			Assert.AreEqual(0, business.State.Total.Missed, "Nobody was promised something");
			business.Advance(Business.DayTicks * 3);
			Assert.IsTrue(business.OnMenu("matcha").Ready);
			Assert.Greater(business.SoldLately("matcha"), 0);
		}

		[Test]
		public void SomeDrink_AlwaysStays()
		{
			var business = NewShop();
			foreach (var drink in Catalog.Drinks.Where(d => d.FromStart).Skip(1)) Assert.IsNull(business.SetOnMenu(drink.Id, false));
			Assert.AreEqual("One drink has to stay", business.SetOnMenu("espresso", false));
			business.Advance(Business.DayTicks * 3);
			Assert.IsTrue(business.State.Receipts.Latest.Skip(100).All(r => r.Lines[0].Id == "espresso"));
		}

		[Test]
		public void Orders_HaveASandwichAndTheRightSum()
		{
			var business = NewShop(Team);
			Everything(business);
			business.SetCombo(true);
			business.SetHappyHour(true);
			business.Advance(Business.DayTicks * 6);
			var receipts = business.State.Receipts.Latest;
			Assert.IsTrue(receipts.Any(r => r.Lines.Count == 2 && r.Lines[1].Id == Business.SandwichLine));
			foreach (var receipt in receipts)
			{
				Assert.AreEqual(receipt.Lines.Sum(l => l.Price), receipt.Total, 0.001);
				var happy = receipt.Tick % Business.DayTicks / 60 is var hour && hour >= Business.HappyFrom && hour < Business.HappyTo;
				var price = Business.UsualPrice(receipt.Lines[0].Id);
				Assert.AreEqual(happy ? Math.Round(price * 0.8) : price, receipt.Lines[0].Price, 0.001);
				if (receipt.Lines.Count == 2 && !happy) Assert.AreEqual(Business.UsualPrice(receipt.Lines[1].Id) * 0.9, receipt.Lines[1].Price, 0.51);
			}
		}

		[Test]
		public void Offers_BringMoreGuests()
		{
			var plain = NewShop(Team);
			var offers = NewShop(Team);
			offers.SetCombo(true);
			offers.SetHappyHour(true);
			plain.Advance(Business.DayTicks * 30);
			offers.Advance(Business.DayTicks * 30);
			int Desserts(Business b) => b.SoldLately(Business.DessertLine);
			Assert.Greater(Desserts(offers), Desserts(plain));
			Assert.Greater(offers.State.Total.Arrived, plain.State.Total.Arrived);
		}

		[Test]
		public void OldSave_KeepsItsPrices([Values(0, 1, 2)] int level)
		{
			var business = NewShop(Team);
			business.SetPriceLevel(level);
			business.Advance(Business.DayTicks * 3 + 200);
			var json = JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "Menu", "Combo", "HappyHour" }) Assert.IsTrue(json.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			CollectionAssert.AreEqual(business.Menu.Select(m => (m.Id, m.Price, m.On, m.Ready)), old.Menu.Select(m => (m.Id, m.Price, m.On, m.Ready)));
			old.Advance(Business.DayTicks * 10);
			Assert.IsTrue(old.State.Open);
		}

		[Test]
		public void TimeAway_SellsTheSameMenu()
		{
			var watched = NewShop(Team);
			Everything(watched);
			watched.SetCombo(true);
			watched.SetHappyHour(true);
			watched.SetPrice("latte", 120);
			watched.Advance(Business.DayTicks * 44 + 395);
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Business.DayTicks * 20);
			for (var left = Business.DayTicks * 20L; left > 0; left -= 11) watched.Advance(Math.Min(11, left));
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}

		[Test]
		public void ABarista_LearnsWhatIsOnTheMenu()
		{
			var business = NewShop();
			Assert.AreEqual(6, business.ToLearn(RoleIds.Barista).Count());
			business.SetOnMenu("cocoa", true);
			Assert.AreEqual(7, business.ToLearn(RoleIds.Barista).Count());
			Assert.IsTrue(business.ToLearn(RoleIds.Barista).Any(s => s.Name == "Cocoa"));
		}
	}
}

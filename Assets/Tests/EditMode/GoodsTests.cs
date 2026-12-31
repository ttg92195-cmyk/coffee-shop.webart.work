using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using ITKamianets.Engine.Stock;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>Goods, suppliers and orders: nothing appears or disappears, and the shop never needs the player to have milk.</summary>
	public sealed class GoodsTests
	{
		sealed class Watcher : IBusinessListener
		{
			public readonly List<Delivery> Deliveries = new List<Delivery>();
			public readonly Dictionary<string, long> Came = new Dictionary<string, long>();
			public readonly List<Sale> Sales = new List<Sale>();
			public int Left;
			public void CustomerJoined() { }
			public void CustomerLost() { }
			public void CustomerServed(Sale sale) => Sales.Add(sale);
			public void CustomerLeft(bool mine, Review review) => Left++;
			public void ReviewWritten(Review review) { }
			public void Posted(SocialPost post) { }
			public void Failed(Activity activity, bool recorded) { }
			public void Delivered(Delivery delivery)
			{
				Deliveries.Add(delivery);
				foreach (var line in delivery.Lines) Came[line.Id] = (Came.TryGetValue(line.Id, out var sum) ? sum : 0) + line.Amount;
			}
			public void DayEnded(Ledger day) { }
			public void Happened(Activity activity) { }
			public void ShopClosed(string reason) { }
		}

		static readonly string[] SmallTeam = { RoleIds.Barista, RoleIds.Cashier };
		static readonly string[] Everybody = Catalog.Roles.Select(r => r.Id).ToArray();

		static Business NewShop(bool allSoftware, params string[] team)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.ChoosePlan(PlanIds.Start);
			business.UseInterior(InteriorIds.Cozy);
			if (allSoftware) business.ChoosePlan(PlanIds.Pro);
			foreach (var role in team) Crew.Hire(business, role);
			business.OpenShop();
			return business;
		}

		static Business Reload(Business business) => new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(business.State)));

		static Shelf ShelfOf(Business business, string id) => business.State.Stock.Find(s => s.Id == id);

		/// <summary>The recipes start where the fixed costs were, so the balance of the game did not jump.</summary>
		[TestCase("Espresso", 14), TestCase("Americano", 15), TestCase("Cappuccino", 24), TestCase("Latte", 28), TestCase("Flat white", 30), TestCase("Tea", 9)]
		public void Recipes_CostWhatDrinksDidBefore(string name, double cost) =>
			Assert.AreEqual(cost, Catalog.Drinks.First(d => d.Name == name).Cost, cost * 0.05);

		[Test]
		public void Desserts_CostWhatTheyDidBefore()
		{
			Assert.AreEqual(38, Catalog.CostOf(Catalog.DessertRecipe), 38 * 0.05);
			Assert.AreEqual(65, Catalog.Ingredients[Catalog.GoodsAt(GoodsIds.Desserts)].Price, 65 * 0.05);
		}

		[Test]
		public void WhatCame_WasUsedThrownAwayOrIsStillThere()
		{
			foreach (var team in new[] { new string[0], SmallTeam, Everybody })
			{
				var business = NewShop(true, team);
				var bought = business.StockValue;
				var watcher = new Watcher();
				for (var day = 0; day < 60; day++)
				{
					var before = watcher.Deliveries.Count;
					business.Advance(Business.DayTicks, watcher);
					bought += watcher.Deliveries.Skip(before).Sum(d => d.Total());
				}
				var state = business.State;
				var stolen = state.Journal.Failures.Where(f => Failure.Of(f.Key)?.Goods == true).Sum(f => -f.Value.Money);
				Assert.AreEqual(bought, state.Total.Ingredients + state.Total.Waste + stolen + business.StockValue, 0.01);
				Assert.IsTrue(state.Stock.All(s => s.Batches.All(b => b.Amount > 0)));
			}
		}

		[Test]
		public void SmallTeam_SellsWithoutRunningOut()
		{
			void Check(string name, Business business, double mostWaste)
			{
				business.State.Cash = 50000;
				business.Advance(Business.DayTicks * 60);
				var total = business.State.Total;
				TestContext.WriteLine($"{name}: missed {total.Missed / (double)total.Arrived:P2}, waste {total.Waste / (total.Ingredients + total.Waste):P1} = {total.Waste / 60:0} a day, goods {total.Ingredients / 60:0} a day, stock {business.StockValue:0}, sales {total.Sales / 60:0}, profit {total.Profit / 60:0}");
				Assert.Less(total.Missed, total.Arrived * 0.02, name);
				Assert.Less(total.Waste, (total.Ingredients + total.Waste) * mostWaste, name);
			}
			Check("alone", NewShop(false), 0.20);
			Check("small team", NewShop(false, SmallTeam), 0.20);
			Check("with stock control", NewShop(true, SmallTeam), 0.12);
			Check("everybody", NewShop(true, Everybody), 0.08);
		}

		[Test]
		public void PurchasingManagerAndStockControl_ThrowAwayLess()
		{
			double Waste(bool manager, bool program)
			{
				var business = NewShop(false, manager ? new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Purchasing } : SmallTeam);
				if (program) business.ChoosePlan(PlanIds.Pro);
				business.Advance(Business.DayTicks * 60);
				return business.State.Total.Waste / business.State.Total.Served;
			}
			Assert.Less(Waste(true, false), Waste(false, false));
			Assert.Less(Waste(false, true), Waste(false, false));
			Assert.Less(Waste(true, true), Waste(true, false));
		}

		[Test]
		public void NothingIsSoldWithoutGoods()
		{
			var business = NewShop(true, SmallTeam);
			ShelfOf(business, GoodsIds.Milk).Batches.Clear();
			ShelfOf(business, GoodsIds.PlantMilk).Batches.Clear();
			ShelfOf(business, GoodsIds.Desserts).Batches.Clear();
			var watcher = new Watcher();
			business.Advance(Business.OpenTicks, watcher);
			Assert.Greater(watcher.Sales.Count, 0);
			Assert.IsTrue(watcher.Sales.All(s => !s.Dessert && (s.Drink == "Tea" || s.Drink == "Espresso" || s.Drink == "Americano")));
			Assert.Greater(business.State.Total.Missed, 0);
			Assert.GreaterOrEqual(watcher.Left, business.State.Total.Missed);
			Assert.IsTrue(business.State.Reviews.Latest.Any(r => r.Reason == ReasonIds.NoMilk));
			Assert.AreEqual(1, business.State.Journal.Latest.Count(a => a.Kind == ActivityIds.RanOut && a.ItemId == GoodsIds.Milk), "Written down once a day");
			var total = business.State.Total;
			Assert.AreEqual(total.Arrived, total.Served + total.Lost + business.State.Queue);
		}

		[Test]
		public void WithoutCups_NobodyIsServedAndTheNextMorningEverythingIsBack()
		{
			var business = NewShop(false, SmallTeam);
			ShelfOf(business, GoodsIds.Cups).Batches.Clear();
			business.Advance(Business.OpenTicks);
			Assert.AreEqual(0, business.State.Total.Served);
			business.Advance(Business.DayTicks * 2);
			Assert.Greater(business.State.Total.Served, 50);
		}

		[Test]
		public void TimeAway_UsesTheSameGoods()
		{
			var watched = NewShop(true, SmallTeam);
			var away = NewShop(true, SmallTeam);
			foreach (var business in new[] { watched, away })
			{
				business.ChooseSupplier(SupplierIds.Maker);
				business.SetOrderRule(GoodsIds.Beans, 2, 5);
			}
			const long ticks = Business.DayTicks * 25 + 317;
			for (long i = 0; i < ticks; i++) watched.Advance(1, new Watcher());
			for (long done = 0, step = 3; done < ticks; step = step * 2 + 5)
			{
				var part = Math.Min(step, ticks - done);
				away.Advance(part);
				done += part;
				away = Reload(away);
			}
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}

		[Test]
		public void OldSave_BuysItsFirstGoods()
		{
			var business = NewShop(true, SmallTeam);
			business.Advance(Business.DayTicks * 3 + 200);
			var json = JObject.FromObject(business.State);
			foreach (var name in new[] { "Stock", "Deliveries", "LastDeliveryId", "SupplierId", "OrderRules", "FreshDessertsValue" }) json.Remove(name);
			foreach (var ledger in new[] { "Today", "Total" })
				foreach (var name in new[] { "Waste", "Missed" }) ((JObject)json[ledger]).Remove(name);
			var old = new Business(json.ToObject<BusinessState>());
			var (worth, profit, arrived) = (old.Worth, old.State.Total.Profit, old.State.Total.Arrived);
			old.Advance(Business.DayTicks * 10);
			Assert.AreEqual(worth + old.State.Total.Profit - profit, old.Worth, 0.01);
			Assert.Less(old.State.Total.Missed, (old.State.Total.Arrived - arrived) * 0.02);
		}

		[Test]
		public void PoorShop_OpensAgainAndHasGoods()
		{
			var business = NewShop(false);
			business.Advance(300);
			business.CloseShop();
			foreach (var shelf in business.State.Stock) shelf.Batches.Clear();
			business.State.Cash = -4500;
			business.State.Deliveries.Clear();
			Assert.IsTrue(business.OpenShop());
			var worth = business.Worth;
			business.Advance(Business.DayTicks * 30);
			Assert.IsTrue(business.State.Open);
			Assert.Greater(business.Worth, worth);
		}

		[Test]
		public void ClosedShop_KeepsItsGoods()
		{
			var business = NewShop(false);
			business.AdvanceTo(1_000_000);
			var milk = business.Left(GoodsIds.Milk);
			business.CloseShop();
			business.AdvanceTo(1_000_000 + 30L * 86_400_000);
			Assert.AreEqual(milk, business.Left(GoodsIds.Milk));
		}

		[Test]
		public void Courier_ComesInAnHourAndCostsMore()
		{
			var business = NewShop(false, SmallTeam);
			var cash = business.State.Cash;
			Assert.IsNull(business.OrderNow(GoodsIds.Milk));
			Assert.IsNotNull(business.OrderNow(GoodsIds.Milk), "One at a time");
			Assert.AreEqual(cash, business.State.Cash, "Paid when it comes");
			var watcher = new Watcher();
			business.Advance(61, watcher);
			Assert.AreEqual(1, watcher.Deliveries.Count);
			Assert.Greater(watcher.Deliveries[0].Lines[0].Price, 0.042);
			business.State.Cash = 0;
			Assert.AreEqual("Not enough money", business.WhyNotOrderNow(GoodsIds.Milk));
		}

		[Test]
		public void Rules_OfThePlayerAreFollowed()
		{
			var business = NewShop(false, SmallTeam);
			business.SetOrderRule(GoodsIds.Beans, 5, 20);
			Assert.AreEqual(20, business.RuleOf(GoodsIds.Beans).Days);
			business.Advance(Business.DayTicks * 6);
			Assert.Greater(business.Left(GoodsIds.Beans), business.UsedPerDay(GoodsIds.Beans) * 10);
			business.SetOrderRule(GoodsIds.Beans, 0, -3);
			Assert.AreEqual(1, business.RuleOf(GoodsIds.Beans).Level, "Nobody can order nothing by mistake");
			business.OrderAutomatically(GoodsIds.Beans);
			Assert.AreEqual(5, business.RuleOf(GoodsIds.Beans).Days);
			business.SetOrderRule(GoodsIds.Milk, 2, 30);
			Assert.AreEqual(5, business.RuleOf(GoodsIds.Milk).Days, "Milk is good for five days");
			Assert.IsFalse(business.ChooseSupplier("nobody"));
		}

		[Test]
		public void HardestRules_NeverCloseTheShop([Values(1, 30)] int days, [Values(SupplierIds.Wholesale, SupplierIds.Maker)] string supplier)
		{
			var business = NewShop(false);
			business.State.Cash = 5000;
			business.ChooseSupplier(supplier);
			foreach (var goods in Catalog.Ingredients) business.SetOrderRule(goods.Id, days, days);
			business.Advance(Business.DayTicks * 60);
			Assert.IsTrue(business.State.Open);
			TestContext.WriteLine($"{days} days, {supplier}: worth {business.Worth:0}, missed {business.State.Total.Missed / (double)business.State.Total.Arrived:P1}");
		}

		[Test]
		public void Baking_NeedsRealGoods()
		{
			var business = NewShop(false);
			business.StartShift(RoleIds.PastryCook);
			var pastries = business.Left(GoodsIds.Pastries);
			var worth = business.Worth;
			Assert.AreEqual(6, business.FinishWork(1).Desserts);
			Assert.AreEqual(pastries - 6, business.Left(GoodsIds.Pastries));
			Assert.AreEqual(worth, business.Worth, 0.001, "Croissants went to the display with the same value");
			ShelfOf(business, GoodsIds.Cream).Batches.Clear();
			Assert.AreEqual(0, business.CanBake);
			Assert.AreEqual(0, business.FinishWork(1).Desserts);
		}

		[Test]
		public void OrderByHand_IsRealAndCheaper()
		{
			var business = NewShop(true, SmallTeam);
			business.Advance(400);
			business.StartShift(RoleIds.Purchasing);
			var result = business.FinishWork(1);
			Assert.Greater(result.Ordered, 0);
			var delivery = business.State.Deliveries.Last();
			foreach (var line in delivery.Lines) Assert.Less(line.Price, Catalog.Ingredients[Catalog.GoodsAt(line.Id)].UnitPrice * 0.9);
			Assert.IsTrue(business.State.Journal.Latest.Any(a => a.Kind == ActivityIds.StockCount));
			Assert.AreEqual(0, business.FinishWork(1).Ordered, "Nothing is missing any more");
		}
	}
}

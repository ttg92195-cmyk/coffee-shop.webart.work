using System.Linq;
using ITKamianets.Engine.Language;
using NUnit.Framework;
using Newtonsoft.Json;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class OwnItemTests
	{
		static Business NewShop()
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Pro);
			Crew.Hire(business, RoleIds.Barista);
			Crew.Hire(business, RoleIds.Cashier);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static string Add(Business business, string name, string like, Extra extra = Extra.None)
		{
			Assert.IsNull(business.AddItem(name, like, extra, Business.UsualPriceOf(like, extra)));
			return business.State.OwnItems.Last().Id;
		}

		[Test]
		public void OwnItems_AreSoldAndKeepTheCommonOnes()
		{
			var business = NewShop();
			var common = business.Menu.Select(m => m.Id).ToList();
			var raf = Add(business, "Lavender raf", "cappuccino", Extra.Syrup);
			var cake = Add(business, "Honey cake", Business.DessertLine);
			CollectionAssert.IsSubsetOf(common, business.Menu.Select(m => m.Id));
			Assert.Greater(business.CostOf(raf), business.CostOf("cappuccino"));
			business.Advance(Business.DayTicks * 7);
			Assert.Greater(business.SoldLately(raf), 10);
			Assert.Greater(business.SoldLately(cake), 5);
			Assert.Greater(business.SoldLately(Business.DessertLine), 5, "The common dessert is still sold");
			Assert.Greater(business.Left(GoodsIds.Syrup), 0, "Its goods are ordered");
			Say.Use(Language.Ukrainian);
			Assert.AreEqual("Lavender raf", business.ItemName(raf));
			Say.Use(Language.English);
		}

		[Test]
		public void OwnItems_AreThereAfterALoadAndTheSameAway()
		{
			var watched = NewShop();
			Add(watched, "Raf", "latte", Extra.Milk);
			Add(watched, "Panini", Business.SandwichLine);
			watched.Advance(100);
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Business.DayTicks * 3);
			for (var i = 0; i < Business.DayTicks * 3; i++) watched.Advance(1);
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}

		[Test]
		public void Names_AreCheckedAndTheMenuHasALimit()
		{
			var business = NewShop();
			Assert.IsNotNull(business.AddItem("  ", "latte", Extra.None, 90));
			Assert.IsNotNull(business.AddItem("latte", "tea", Extra.None, 90));
			Assert.IsNotNull(business.AddItem("Strange", "tea", Extra.Milk, 90), "No milk where there is none");
			Assert.IsNull(business.AddItem("<b>Raf</b>", "latte", Extra.None, 100000));
			var item = business.State.OwnItems.Single();
			Assert.AreEqual("bRaf/b", item.Name);
			Assert.AreEqual(Business.UsualPrice("latte") * 3, business.OnMenu(item.Id).Price);
			for (var i = 1; i < Business.MostOwnItems; i++) Add(business, "Item " + i, "tea");
			Assert.IsNotNull(business.AddItem("One more", "tea", Extra.None, 50));
		}

		[Test]
		public void ARemovedItem_KeepsItsNameOnReceipts()
		{
			var business = NewShop();
			var raf = Add(business, "Raf", "latte");
			business.Advance(Business.DayTicks * 2);
			Assert.Greater(business.SoldLately(raf), 0);
			Assert.IsTrue(business.RemoveItem(raf));
			Assert.IsFalse(business.Menu.Any(m => m.Id == raf));
			Assert.AreEqual("Raf", business.ItemName(raf));
			business.Advance(Business.DayTicks);
			Assert.IsNull(business.AddItem("Raf", "latte", Extra.None, 95), "The name is free again");
		}

		/// <summary>Another name for the same coffee is not a machine that prints money.</summary>
		[Test]
		public void ManyCopies_AreNotBetterThanTheCommonMenu()
		{
			double Profit(int copies)
			{
				var business = NewShop();
				for (var i = 0; i < copies; i++) Add(business, "Copy " + i, "latte");
				business.Advance(Business.DayTicks * 60);
				return business.State.Total.Profit;
			}
			var (none, few, many) = (Profit(0), Profit(3), Profit(Business.MostOwnItems));
			TestContext.WriteLine($"{none:0}, {few:0}, {many:0}");
			Assert.Less(many, none + 15000);
		}

		/// <summary>The barista makes it step by step like the common one, and the till knows it.</summary>
		[Test]
		public void AnOwnDrink_IsMadeLikeTheCommonOne()
		{
			var business = NewShop();
			var raf = Add(business, "Raf", "cappuccino", Extra.Syrup);
			foreach (var line in business.Menu.Where(m => m.Id != raf && m.On && business.IsDrink(m.Id)).ToList()) business.SetOnMenu(line.Id, false);
			Add(business, "Bun", Business.DessertLine);
			business.Advance(Business.DayTicks + 60);
			business.StartShift(RoleIds.Barista);
			var job = Jobs.Create(RoleIds.Barista, business, 3);
			for (var i = 0; i < 60 && job.Step == null; i++)
			{
				business.Advance(1);
				job.Update(0.001);
			}
			Assert.IsNotNull(job.Step);
			StringAssert.Contains("Raf", job.Note);
			Assert.AreEqual("Cappuccino", job.Skill.Name);
			Assert.IsTrue(job.Steps.Any(s => s.Text == "Add the syrup of the season"));
		}

		[Test]
		public void AName_StaysAsLongAsAReceiptHasIt()
		{
			var business = NewShop();
			var raf = Add(business, "Raf", "latte");
			business.Advance(Business.DayTicks * 2);
			Assert.IsTrue(business.State.Receipts.Latest.Exists(r => r.Lines.Exists(l => l.Id == raf)));
			// The days with the numbers of the sales are over, the receipts are still there.
			business.State.Days.Clear();
			business.State.Today.Sold?.Clear();
			business.State.Regulars.Clear();
			Assert.AreEqual(0, business.SoldLately(raf));
			Assert.IsTrue(business.RemoveItem(raf));
			Add(business, "Another", "tea");
			Assert.AreEqual("Raf", business.ItemName(raf));
		}

		[Test]
		public void ANameOfThePlayer_IsNotTranslated()
		{
			var business = NewShop();
			var card = Add(business, "Card", "latte");
			Say.Use(Language.Ukrainian);
			try
			{
				var drink = business.DrinksOnBoard.First(d => d.Id == card);
				Assert.AreNotEqual("Card", Texts.It("Card"));
				Assert.AreEqual("Card", Business.NameOf(drink));
				Assert.AreEqual("Card", VisitTexts.What(new Visit { Drink = drink }));
				StringAssert.Contains("Card", OrderJob.Words(new Order { Drink = drink }, false));
				Assert.AreEqual(Texts.It("Latte"), Business.NameOf(drink.Like));
			}
			finally
			{
				Say.Use(Language.English);
			}
		}
	}
}

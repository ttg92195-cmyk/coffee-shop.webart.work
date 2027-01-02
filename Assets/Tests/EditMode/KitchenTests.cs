using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The chef, the pastry cook, and the places where the barista leaves an order.</summary>
	public sealed class KitchenTests
	{
		static Business NewShop(params string[] team)
		{
			var business = new Business(new BusinessState());
			business.State.Cash = 1_000_000;
			business.ChoosePlan(PlanIds.Pro);
			business.UseInterior(InteriorIds.Garden);
			business.OpenShop();
			foreach (var role in team) Crew.Hire(business, role);
			return business;
		}

		static int DishesSold(Business business) => business.State.Days.Sum(d => (d.Sold ?? new List<SoldItem>()).Where(s => s.Id == Business.DishLine).Sum(s => s.Count));

		[Test]
		public void HotDishes_NeedAChef()
		{
			var (without, with) = (NewShop(RoleIds.Barista, RoleIds.Cashier), NewShop(RoleIds.Barista, RoleIds.Cashier, RoleIds.Chef));
			foreach (var business in new[] { without, with }) business.Advance(Business.DayTicks * 10);
			Assert.AreEqual(0, DishesSold(without));
			Assert.Greater(DishesSold(with), 20);
			Assert.IsFalse(without.HasSnack(Snack.Dish));
			Assert.IsTrue(with.HasSnack(Snack.Dish));
			Assert.IsNull(without.State.Menu.Find(line => line.Id == Business.DishLine && line.On));
		}

		[Test]
		public void PastryCook_WorksHalfADay()
		{
			var business = NewShop();
			Assert.IsTrue(business.Candidates(RoleIds.PastryCook).All(c => c.Contract == Contract.HalfTime));
		}

		[Test]
		public void Barista_LeavesEachOrderWhereItBelongs([Values] bool waiter)
		{
			var business = NewShop();
			if (waiter) Crew.Hire(business, RoleIds.Waiter);
			business.MarkShown(RoleIds.Barista);
			Assert.IsNull(business.StartShift(RoleIds.Barista));
			var seen = new HashSet<VisitWay>();
			var job = (BaristaJob)Jobs.Create(RoleIds.Barista, business, 5);
			object last = null;
			for (var i = 0; i < 60000 && seen.Count < 3; i++)
			{
				business.Advance(1);
				job.Update(0.001);
				var order = business.MyOrder;
				if (order == null || order == last || job.Steps.Count == 0) continue;
				last = order;
				seen.Add(order.Way);
				var end = job.Steps[job.Steps.Count - 1];
				var expected = order.Way == VisitWay.Queue ? Spot.HandOver : order.Way == VisitWay.Phone || business.WaiterIsHere ? Spot.Shelf : Spot.Table;
				Assert.AreEqual(expected, end.Spot, order.Way.ToString());
				Assert.AreEqual(end.Spot, job.To);
				if (end.Spot == Spot.Table) Assert.AreEqual(job.Table, end.Index);
			}
			Assert.AreEqual(3, seen.Count);
		}

		[Test]
		public void Barista_CutsTheCakeOnlyWithoutAPastryCook([Values] bool cook)
		{
			var business = NewShop();
			business.MarkShown(RoleIds.Barista);
			if (cook) Crew.Hire(business, RoleIds.PastryCook);
			Assert.IsNull(business.StartShift(RoleIds.Barista));
			var job = (BaristaJob)Jobs.Create(RoleIds.Barista, business, 5);
			object last = null;
			var checkedOrders = 0;
			for (var i = 0; i < 60000 && checkedOrders < 5; i++)
			{
				business.Advance(1);
				var here = business.Here(RoleIds.PastryCook) > 0;
				job.Update(0.001);
				var order = business.MyOrder;
				if (order == null || order == last || job.Steps.Count == 0) continue;
				last = order;
				Assert.AreEqual(order.Dessert && !here, job.Steps.Any(s => s.Spot == Spot.Display), "Dessert " + order.Dessert);
				if (order.Dessert && here == cook) checkedOrders++;
			}
			Assert.AreEqual(5, checkedOrders);
		}

		[Test]
		public void Chef_CooksForTheTables([Values] bool waiter)
		{
			var business = NewShop();
			if (waiter) Crew.Hire(business, RoleIds.Waiter);
			business.MarkShown(RoleIds.Chef);
			Assert.IsNull(business.StartShift(RoleIds.Chef));
			var job = (ChefJob)Jobs.Create(RoleIds.Chef, business, 5);
			for (var i = 0; i < 20000 && job.Steps.Count == 0; i++)
			{
				business.Advance(1);
				job.Update(0.001);
			}
			Assert.IsTrue(business.TableOrder.Dish);
			Assert.AreEqual(StepKind.Recipe, job.Steps[0].Kind);
			Assert.AreEqual(business.WaiterIsHere ? Spot.Shelf : Spot.Table, job.Steps[job.Steps.Count - 1].Spot);
			var eggs = business.Left(GoodsIds.Eggs);
			var result = business.FinishWork(1, job.Skill);
			Assert.IsNotNull(result.Sale);
			Assert.Less(business.Left(GoodsIds.Eggs), eggs);
		}

		[Test]
		public void Goods_AreOrderedWithoutASpecialist()
		{
			var business = NewShop(RoleIds.Barista);
			business.Advance(Business.DayTicks * 3);
			Assert.AreEqual(0, business.Count(RoleIds.Purchasing));
			var milk = business.Left(GoodsIds.Milk) + business.Ordered(GoodsIds.Milk);
			Assert.IsNull(business.OrderNow(GoodsIds.Milk));
			Assert.Greater(business.Left(GoodsIds.Milk) + business.Ordered(GoodsIds.Milk), milk);
		}

		static void Milk(Business business, long amount)
		{
			var shelf = business.State.Stock.Find(s => s.Id == GoodsIds.Milk);
			shelf.Batches.Clear();
			shelf.Put(amount, 0.04, business.Day + 5);
		}

		static long MilkIn(Order order)
		{
			var milk = Catalog.GoodsAt(GoodsIds.Milk);
			return (order.PlantMilk ? 0 : order.Drink.Recipe.Where(p => p.Goods == milk).Sum(p => (long)p.Amount)) + (order.Dish ? Catalog.DishRecipe.Where(p => p.Goods == milk).Sum(p => (long)p.Amount) : 0);
		}

		/// <summary>Enough for a latte and enough for a plate is not enough for both.</summary>
		[Test]
		public void ADrinkAndADish_ShareTheMilk()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var taken = 0;
			for (var i = 0; i < 1500; i++)
			{
				if (business.ShiftRole == null) business.StartShift(RoleIds.Chef);
				Milk(business, 350);
				business.WantsOrder = true;
				business.Advance(1);
				if (business.TableOrder == null) continue;
				taken++;
				Assert.LessOrEqual(MilkIn(business.TableOrder), 350, business.TableOrder.Drink.Name);
				business.EndShift();
			}
			Assert.Greater(taken, 20);
		}

		[Test]
		public void TheOrderOfATable_IsNotCookedForOthers()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			business.StartShift(RoleIds.Chef);
			for (var i = 0; i < 600 && (business.TableOrder == null || business.ClockHours > 14); i++)
			{
				business.WantsOrder = true;
				business.Advance(1);
			}
			var order = business.TableOrder;
			Assert.IsNotNull(order);
			var needs = MilkIn(order);
			Milk(business, needs + 200);
			for (var i = 0; i < 120; i++) business.Advance(1);
			Assert.AreSame(order, business.TableOrder);
			Assert.GreaterOrEqual(business.Left(GoodsIds.Milk), needs);
		}

		[Test]
		public void TheRecipesToLookUp_AreThoseOfTheWork()
		{
			var cards = ChefJob.Cards().ToList();
			CollectionAssert.AreEqual(ChefJob.Dishes.Select(d => Texts.It(d)), cards.Select(c => c.Name));
			Assert.AreEqual("eggs 3, butter 1", cards[0].Parts);
		}
	}
}

using System;
using System.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>Orders besides the queue, the switches of the owner, suggestions and the waiter.</summary>
	public sealed class OrderingTests
	{
		static readonly ServiceOption[] All = (ServiceOption[])Enum.GetValues(typeof(ServiceOption));

		static Business NewShop(params string[] team)
		{
			var business = new Business(new BusinessState { Cash = 1_000_000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			foreach (var role in team) Crew.Hire(business, role);
			business.OpenShop();
			for (var i = 0; i < 120; i++) business.Advance(1);
			return business;
		}

		static void Wait(Business business, Func<bool> done, int most = 200)
		{
			for (var i = 0; i < most && !done(); i++) business.Advance(1);
			Assert.IsTrue(done(), $"Still {business.Visit?.State} after {most} minutes");
		}

		[Test]
		public void Queue_AsksOnlyWhenItIsTheTurn()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			Assert.IsTrue(business.StartVisit());
			Assert.IsNull(business.Visit.Drink);
			Assert.IsFalse(business.OrderAtCounter("latte", Snack.None, true), "It is not their turn yet");
			Wait(business, () => business.Visit.Asked);
			// Thinking does not cost patience, and the others are served.
			var served = business.State.Today.Served;
			for (var i = 0; i < 30; i++) business.Advance(1);
			Assert.AreEqual(VisitState.Waiting, business.Visit.State);
			Assert.Greater(business.State.Today.Served, served);
			Assert.IsTrue(business.OrderAtCounter("latte", Snack.Dessert, true));
			Wait(business, () => business.Visit.State == VisitState.Served, 20);
			Assert.AreEqual(Snack.Dessert, business.Visit.Snack);
			Assert.Greater(business.Visit.Price, business.OnMenu("latte").Price);
		}

		[Test]
		public void Phone_IsReadyAtTheTimeWithoutAQueue()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			var arrived = business.State.Total.Arrived;
			Assert.IsTrue(business.OrderByPhone("latte", Snack.None, true, 30));
			Assert.AreEqual(-1, business.BeforeVisitor);
			var ready = business.Visit.ReadyAt;
			Assert.AreEqual(business.State.Tick + 30, ready);
			for (var i = 0; i < 20; i++) business.Advance(1);
			Assert.AreEqual(VisitState.Making, business.Visit.State, "Not too early, or it gets cold");
			Wait(business, () => business.Visit.State == VisitState.Served, 30);
			Assert.LessOrEqual(business.State.Tick, ready + 5);
			Assert.Greater(business.State.Total.Arrived, arrived);
		}

		[Test]
		public void Table_IsKeptAndServed([Values] bool waiter)
		{
			var business = waiter ? NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier, RoleIds.Waiter) : NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			// The free days of the waiter are at the beginning of the week.
			for (var i = 0; i < 3 * Business.DayTicks && waiter && !(business.WaiterIsHere && business.DoorsAreOpen && business.ClockHours > 10); i++) business.Advance(1);
			Assert.AreEqual(waiter, business.WaiterIsHere);
			var seats = business.State.SeatsBusy;
			Assert.IsTrue(business.SitDown());
			Assert.AreEqual(seats + 1, business.State.SeatsBusy);
			Assert.IsTrue(business.CallWaiter());
			Assert.IsFalse(business.CallWaiter(), "One call is enough");
			var minutes = 0;
			for (; business.WaiterComes; minutes++) business.Advance(1);
			Assert.AreEqual(waiter ? Business.WaiterMinutes : Business.OthersMinutes, minutes);
			Assert.IsTrue(business.OrderByPhone("latte", Snack.None, false));
			Assert.AreEqual(VisitWay.Table, business.Visit.Way);
			Wait(business, () => business.Visit.State == VisitState.Carried);
			Wait(business, () => business.Visit.State == VisitState.Served, 10);
		}

		[Test]
		public void Switches_CloseEachWay()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			Assert.IsTrue(All.All(business.Offers), "Everything is on in a new shop");
			foreach (var option in All)
			{
				business.SetOffer(option, false);
				Assert.IsFalse(business.Offers(option));
			}
			Assert.IsFalse(business.OrderByPhone("latte", Snack.None, true));
			Assert.IsFalse(business.SitDown());
			Assert.IsFalse(business.SellsToGo);
			var less = business.CustomersPerDay;
			foreach (var option in All) business.SetOffer(option, true);
			Assert.AreEqual(0, business.State.ServiceOff);
			Assert.Greater(business.CustomersPerDay, less);
			business.SetOffer(ServiceOption.PhoneOrders, false);
			Assert.IsFalse(business.Offers(ServiceOption.OrderForTime), "No time without a phone order");
		}

		[Test]
		public void Suggestion_SellsOnlyWhatSuits()
		{
			var business = NewShop();
			Assert.IsNull(business.StartShift(RoleIds.Cashier));
			var (asked, taken) = (0, 0);
			for (var i = 0; i < 4000 && asked < 40; i++)
			{
				business.WantsOrder = true;
				business.Advance(1);
				var order = business.MyOrder;
				if (order == null) continue;
				var had = order.Food != Snack.None;
				if (had) Assert.AreEqual(Snack.None, order.Suits);
				Assert.IsFalse(business.Suggest(order.Suits == Snack.Dessert ? Snack.Sandwich : Snack.Dessert));
				if (order.Suits != Snack.None)
				{
					asked++;
					var before = order.Amount;
					if (business.Suggest(order.Suits))
					{
						taken++;
						Assert.Greater(order.Amount, before);
					}
				}
				business.FinishWork(1);
			}
			Assert.AreEqual(40, asked);
			Assert.That(taken, Is.InRange(15, 38));
		}

		[Test]
		public void Waiter_SellsAtTheTables()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			Assert.IsNull(business.StartShift(RoleIds.Waiter));
			business.WantsOrder = true;
			for (var i = 0; i < 200 && business.TableOrder == null; i++) business.Advance(1);
			Assert.IsNotNull(business.TableOrder);
			var seats = business.State.SeatsBusy;
			var result = business.FinishWork(1);
			Assert.Greater(result.Tip, 0);
			Assert.AreEqual(seats, business.State.SeatsBusy, "They sat there already");
			Assert.IsNull(business.TableOrder);
			var kiosk = new Business(new BusinessState { Cash = 1_000_000, LocationId = LocationIds.Kiosk });
			kiosk.UseInterior(InteriorIds.Cozy);
			kiosk.ChoosePlan(PlanIds.Start);
			kiosk.OpenShop();
			Assert.AreEqual("There are no tables here", kiosk.WhyNotWork(RoleIds.Waiter));
			Assert.IsFalse(kiosk.SitDown());
			Assert.IsTrue(kiosk.SellsToGo);
		}

		[Test]
		public void Orders_AreTheSameAfterTimeAway()
		{
			Business One() => NewShop(RoleIds.Barista, RoleIds.Cashier, RoleIds.Waiter);
			var (watched, away) = (One(), One());
			foreach (var business in new[] { watched, away }) business.SetOffer(ServiceOption.TakeAway, false);
			for (var i = 0; i < 3000; i++) watched.Advance(1);
			away.Advance(3000);
			Assert.AreEqual(watched.State.Cash, away.State.Cash, 1e-6);
			Assert.AreEqual(watched.State.Total.Served, away.State.Total.Served);
		}

		/// <summary>The button on the phone said a price of the happy hour; the drink is made after it.</summary>
		[Test]
		public void ThePriceOnTheButton_IsThePriceThatIsPaid()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			business.SetHappyHour(true);
			for (var i = 0; i < Business.DayTicks && !business.IsHappyHour; i++) business.Advance(1);
			var told = 0;
			// The last minute of the happy hour.
			while (true)
			{
				told = business.PriceNow("latte");
				var copy = new Business(Newtonsoft.Json.JsonConvert.DeserializeObject<BusinessState>(Newtonsoft.Json.JsonConvert.SerializeObject(business.State)));
				copy.Advance(1);
				if (!copy.IsHappyHour) break;
				business.Advance(1);
			}
			Assert.Less(told, business.OnMenu("latte").Price);
			Assert.IsTrue(business.OrderByPhone("latte", Snack.None, true, 30));
			Wait(business, () => business.Visit.State == VisitState.Served, 60);
			Assert.IsFalse(business.IsHappyHour);
			Assert.AreEqual(told, business.Visit.Price);
		}

		[Test]
		public void TheEndOfAVisit_HasWordsForEveryOrder()
		{
			Assert.AreEqual("Nothing yet", VisitTexts.What(new Visit()), "The doors closed before the guest said anything");
			StringAssert.Contains("something hot", VisitTexts.What(new Visit { Drink = Catalog.DrinkOf("latte"), Snack = Snack.Dish }));
		}

		/// <summary>Whoever goes without an order leaves the table as it was; whoever got it sits on like the others.</summary>
		[Test]
		public void ATableNobodyUsed_IsFreeAgain()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var busy = business.State.SeatsBusy;
			Assert.IsTrue(business.SitDown());
			Assert.AreEqual(busy + 1, business.State.SeatsBusy);
			business.EndVisit();
			business.EndVisit();
			Assert.AreEqual(busy, business.State.SeatsBusy);
			Assert.IsTrue(business.OrderByPhone("latte", Snack.None, false, 30));
			Assert.AreEqual(busy + 1, business.State.SeatsBusy);
			business.EndVisit();
			Assert.AreEqual(busy, business.State.SeatsBusy);
			// In the queue there is no table to give back.
			Assert.IsTrue(business.StartVisit());
			business.EndVisit();
			Assert.AreEqual(busy, business.State.SeatsBusy);
		}

		/// <summary>Others go and come while the player sits: only the seat of the player gets free at the end.</summary>
		[Test]
		public void TheSeatOfThePlayer_IsNotGivenAwayTwice()
		{
			var business = NewShop();
			business.State.SeatsBusy = 0;
			Assert.IsTrue(business.SitDown());
			for (var i = 0; i < 300 && business.DoorsAreOpen; i++)
			{
				business.Advance(1);
				Assert.GreaterOrEqual(business.State.SeatsBusy, 1, "The player still sits there");
				// Whoever came in goes again at once: only the player is left.
				business.State.SeatsBusy = 1;
			}
			Assert.AreEqual(VisitState.Seated, business.Visit.State);
			business.State.SeatsBusy++;
			business.EndVisit();
			Assert.AreEqual(1, business.State.SeatsBusy, "The other guest");
		}
	}
}

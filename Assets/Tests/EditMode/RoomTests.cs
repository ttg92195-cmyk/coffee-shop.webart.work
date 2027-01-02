using System.Linq;
using ITKamianets.Engine.Language;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The rules for an interior from VRoom.</summary>
	public sealed class RoomTests
	{
		static RoomInterior Room(bool sells = true, int seats = 10, string project = "a") 
		{
			var room = new RoomInterior { Id = RoomInterior.IdOf(project), Name = "Room", Look = "", Seats = seats, Decor = 4, HasTill = sells, HasMachine = sells, HasStock = true, HasWorktop = true, Desks = 1 };
			room.Rate(60);
			return room;
		}

		static Business NewShop(RoomInterior room, params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 100_000, Seed = 0 });
			business.PutRoom(room);
			Assert.IsNull(business.UseInterior(room.Id));
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			foreach (var role in roles) Assert.IsNull(business.Hire(business.Candidates(role)[0]));
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		[Test]
		public void Room_IsBoughtOnceAndServesGuests()
		{
			var room = Room();
			var business = NewShop(room, RoleIds.Barista, RoleIds.Cashier);
			CollectionAssert.Contains(business.State.OwnedInteriors, room.Id);
			business.Advance(3 * Business.DayTicks);
			Assert.Greater(business.State.Total.Served, 100);
			Assert.AreSame(room, business.CurrentRoom);
		}

		/// <summary>The owner may open a room where nothing can be sold: the game does not forbid it, the business just dies.</summary>
		[Test]
		public void RoomWithoutTill_OpensEarnsNothingAndGoesBankrupt()
		{
			var business = NewShop(Room(false), RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager);
			var rating = business.State.Rating;
			Assert.IsNotNull(business.WhyNotWork(RoleIds.Barista));
			Assert.IsNull(business.WhyNotWork(RoleIds.Cleaner));
			business.Advance(7 * Business.DayTicks);
			Assert.AreEqual(0, business.State.Total.Served);
			Assert.AreEqual(0, business.State.Total.Sales);
			Assert.Greater(business.State.Total.Lost, 0);
			Assert.Less(business.State.Rating, rating);
			for (var day = 0; day < 150 && business.State.Open; day++) business.Advance(Business.DayTicks);
			Assert.IsFalse(business.State.Open, "It closes by itself");
			Say.Use(Language.Ukrainian);
			StringAssert.StartsWith("У цьому інтер’єрі", ShopTexts.Reason(business.State.ClosedReason, business));
			Say.Use(Language.English);
		}

		[Test]
		public void TimeAway_IsTheSameAsTimeWatched()
		{
			var (watched, away) = (NewShop(Room(), RoleIds.Barista), NewShop(Room(), RoleIds.Barista));
			away.Advance(2 * Business.DayTicks);
			for (var i = 0; i < 2 * Business.DayTicks; i += 7) watched.Advance(System.Math.Min(7, 2 * Business.DayTicks - i));
			Assert.AreEqual(away.State.Cash, watched.State.Cash, 0.001);
			Assert.AreEqual(away.State.Total.Served, watched.State.Total.Served);
		}

		[Test]
		public void ChangedRoom_WorksAtOnceAndCostsNothing()
		{
			var business = NewShop(Room(false), RoleIds.Barista, RoleIds.Cashier);
			business.Advance(100);
			var cash = business.State.Cash;
			business.PutRoom(Room());
			Assert.AreEqual(cash, business.State.Cash);
			Assert.AreEqual(1, business.State.Rooms.Count);
			business.Advance(Business.DayTicks);
			Assert.Greater(business.State.Total.Served, 0);
		}

		[Test]
		public void LookedAtRooms_AreForgottenBoughtOnesStay()
		{
			var business = NewShop(Room());
			business.PutRoom(Room(true, 5, "b"));
			business.PutRoom(Room(true, 6, "c"));
			CollectionAssert.AreEqual(new[] { "vroom:a", "vroom:c" }, business.State.Rooms.Select(room => room.Id));
			Assert.IsNull(RoomInterior.ProjectOf(InteriorIds.Cozy));
			Assert.AreEqual("c", RoomInterior.ProjectOf("vroom:c"));
		}

		/// <summary>The plan changed in VRoom: the shop stays in the old room until workers have built the new one.</summary>
		[Test]
		public void NewVersionOfTheRoom_IsBuiltByWorkers()
		{
			var business = NewShop(Room());
			business.State.Cash = 300000;
			business.Advance(Business.DayTicks);
			var (seats, better) = (business.Seats, Room(true, 16));
			better.Revision = business.CurrentRoom.Revision + 1;
			business.PutRoom(better, true);
			Assert.AreEqual(seats, business.Seats);
			var offer = business.OfferOf(better.Id);
			Assert.Greater(offer.Price, 0);
			Assert.Greater(offer.Days, 0);
			Assert.IsNull(business.Renovate(better.Id, true));
			Assert.AreEqual(seats, business.Seats);
			business.Advance(Business.DayTicks * offer.Days + 1);
			Assert.AreEqual(16, business.Seats);
			Assert.IsNull(business.State.ChangedRoom);
			Assert.AreEqual("In use", business.WhyNotRenovate(better.Id));
		}

		[Test]
		public void Price_FollowsWhatIsInTheRoom()
		{
			var (small, big) = (Room(true, 6), Room(true, 24));
			Assert.Greater(big.Price, small.Price);
			Assert.That(small.Price, Is.InRange(15000, 24000));
			Assert.That(big.Price, Is.InRange(42000, 65000));
			Assert.That(big.Appeal, Is.InRange(0.85, 1.35));
			Assert.That(Room(true, 0).Comfort, Is.InRange(0, 1));
		}

		[Test]
		public void Room_IsInTheSave()
		{
			var folder = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "rooms-" + System.Guid.NewGuid().ToString("N"));
			try
			{
				var business = NewShop(Room());
				new BusinessSave(folder).Write(new CompanyState { Shops = { business.State } });
				var back = new Business(new BusinessSave(folder).LoadOrNew().Shops[0]);
				Assert.AreEqual(10, back.CurrentRoom.Seats);
				Assert.IsTrue(back.CanSell);
			}
			finally { System.IO.Directory.Delete(folder, true); }
		}
	}
}

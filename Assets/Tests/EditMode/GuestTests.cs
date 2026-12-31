using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>People who come again, and why they stop.</summary>
	public sealed class GuestTests
	{
		static Business NewShop(params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			business.OpenShop();
			foreach (var role in roles) Crew.Hire(business, role);
			return business;
		}

		static Regular Add(Business business, string drink = "latte", double trust = 0.5)
		{
			var regular = new Regular { Id = ++business.State.LastRegularId, Name = Catalog.GuestNames[business.State.Regulars.Count], Drink = drink, Budget = 300, Hour = 3, Trust = trust, LastDay = business.Day };
			business.State.Regulars.Add(regular);
			return regular;
		}

		[Test]
		public void GoodService_GrowsRegularsUpToTheCap()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier, RoleIds.Cleaner);
			var before = 0;
			for (var month = 0; month < 8; month++)
			{
				business.Advance(Business.DayTicks * 30);
				TestContext.WriteLine($"month {month + 1}: {business.Regulars.Count} regulars, trust {business.Regulars.Average(r => r.Trust):0.00}, {business.RegularsPerDay:0} a day, lost {business.State.RegularsLost}");
				if (month == 0) before = business.Regulars.Count;
				Assert.LessOrEqual(business.Regulars.Count, Business.MostRegulars);
			}
			Assert.That(before, Is.InRange(3, 25));
			Assert.Greater(business.Regulars.Count, 30);
			Assert.Greater(business.Regulars.Average(r => r.Trust), 0.6);
			Assert.AreEqual(business.State.RegularsEver, business.Regulars.Count + business.State.RegularsLost);
			Assert.AreEqual(business.Regulars.Count, business.Regulars.Select(r => r.Name).Distinct().Count());
		}

		[Test]
		public void BadService_LosesThem()
		{
			// The barista has gone and the owner stands there with a dirty shop and a long queue.
			var business = NewShop();
			for (var i = 0; i < 30; i++) Add(business);
			for (var day = 0; day < 40; day++)
			{
				business.StartShift(RoleIds.Barista);
				business.State.Cleanliness = 0.2;
				for (var i = 0; i < Business.DayTicks; i++)
				{
					business.WantsOrder = true;
					business.Advance(1);
				}
			}
			TestContext.WriteLine($"left {business.Regulars.Count}, lost {business.State.RegularsLost}");
			Assert.Greater(business.State.RegularsLost, 10, "The invitations of the program hold some of them");
			Assert.IsTrue(business.State.Journal.Latest.Any(a => a.Kind == ActivityIds.GuestLost && a.Negative && a.PersonName != null) || business.State.Journal.Latest.All(a => a.Kind != ActivityIds.GuestLost));
		}

		[Test]
		public void ASoldOutFavourite_AndAPriceJumpHurt()
		{
			double After(Action<Business> change)
			{
				var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
				var regulars = Enumerable.Range(0, 20).Select(_ => Add(business)).ToList();
				foreach (var regular in regulars) regular.Paid = business.OnMenu("latte").Price;
				change(business);
				business.Advance(Business.DayTicks * 4);
				return regulars.Average(r => r.Trust);
			}
			var normal = After(_ => { });
			var gone = After(b => b.SetOnMenu("latte", false));
			var jump = After(b => b.SetPrice("latte", (int)(b.OnMenu("latte").Price * 1.4)));
			TestContext.WriteLine($"normal {normal:0.00}, not on the menu {gone:0.00}, 40% more {jump:0.00}");
			Assert.Greater(normal, 0.5);
			Assert.Less(gone, normal - 0.05);
			Assert.Less(jump, normal - 0.05);
		}

		[Test]
		public void ARegular_GetsTheFavourite()
		{
			var business = NewShop();
			var regular = Add(business, "cappuccino", 1);
			regular.Due = business.State.Tick + 5;
			business.State.RegularsDay = business.Day;
			business.StartShift(RoleIds.Barista);
			for (var i = 0; i < 300 && business.MyOrder?.Regular == null; i++)
			{
				if (business.MyOrder != null) business.FinishWork(1);
				business.WantsOrder = true;
				business.Advance(1);
			}
			Assert.AreSame(regular, business.MyOrder?.Regular);
			Assert.AreEqual("cappuccino", business.MyOrder.Drink.Id);
			Assert.IsFalse(regular.Known);
			Assert.AreEqual(5, business.State.Rating, 5);
			var visits = regular.Visits;
			business.FinishWork(1);
			Assert.IsTrue(regular.Known);
			Assert.AreEqual(visits + 1, regular.Visits);
		}

		[Test]
		public void Loyalty_InvitesWhoStaysAway()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var regular = Add(business);
			Assert.IsNull(business.Invite(regular.Id));
			Assert.IsNotNull(business.Invite(regular.Id), "Not every day");
			business.Advance(Business.DayTicks);
			var visits = regular.Visits;
			business.Advance(Business.DayTicks);
			Assert.AreEqual(visits + 1, regular.Visits);
			business.State.Software.Remove(SoftwareIds.Loyalty);
			Assert.AreEqual("Loyalty cards first", business.WhyNotInvite(regular));
		}

		[Test]
		public void TheTenthCoffee_IsFree()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			for (var i = 0; i < 10; i++) Add(business, "latte", 1).Visits = 9;
			business.Advance(Business.DayTicks);
			var free = business.State.Journal.Latest.Where(a => a.Kind == ActivityIds.PointsUsed).ToList();
			Assert.Greater(free.Count, 2);
			Assert.IsTrue(free.All(a => a.Money < 0 && !a.Negative));
		}

		[Test]
		public void Reviews_CarryTheNameOfARegular()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			for (var i = 0; i < 30; i++) Add(business, "latte", 0.9);
			var named = new List<Review>();
			for (var day = 0; day < 40; day++)
			{
				business.Advance(Business.DayTicks);
				named.AddRange(business.State.Reviews.Latest.Where(r => r.Guest != null));
			}
			Assert.IsNotEmpty(named);
			Assert.IsTrue(named.All(r => Catalog.GuestNames.Contains(r.Guest)));
		}

		[Test]
		public void Names_AreInventedAndDifferentFromTheTeam()
		{
			Assert.Greater(Catalog.GuestNames.Length, Business.MostRegulars);
			CollectionAssert.IsEmpty(Catalog.GuestNames.Intersect(Catalog.FirstNames));
			CollectionAssert.AllItemsAreUnique(Catalog.GuestNames);
			Assert.IsTrue(Catalog.GuestNames.All(n => !n.Contains(' ')), "First names only");
		}

		[Test]
		public void TimeAway_IsTheSameWithRegulars()
		{
			var watched = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var away = NewShop(RoleIds.Barista, RoleIds.Cashier);
			away.Advance(Business.DayTicks * 50 + 400);
			for (var i = 0; i < 50 * 6; i++)
			{
				watched.Advance(Business.DayTicks / 6);
				if (i % 7 == 0) watched = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			}
			watched.Advance(400);
			Assert.Greater(away.Regulars.Count, 0);
			Assert.AreEqual(JsonConvert.SerializeObject(away.State), JsonConvert.SerializeObject(watched.State));
		}

		[Test]
		public void OldSave_BeginsWithoutRegulars()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 20 + 100);
			var json = JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "Regulars", "LastRegularId", "RegularsEver", "RegularsLost", "RegularsDay" }) Assert.IsTrue(json.Remove(name), name);
			((JArray)json["Line"]).ToList().ForEach(w => w["Number"] = Math.Abs((long)w["Number"]));
			var old = new Business(json.ToObject<BusinessState>());
			Assert.AreEqual(0, old.Regulars.Count);
			old.Advance(Business.DayTicks * 30);
			Assert.IsTrue(old.State.Open);
			Assert.Greater(old.Regulars.Count, 2);
		}
	}
}

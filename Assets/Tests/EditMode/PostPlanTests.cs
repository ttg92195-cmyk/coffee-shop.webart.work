using System;
using System.Linq;
using ITKamianets.Engine.Social;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class PostPlanTests
	{
		static Business NewShop(params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Pro);
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static PostDraft Draft => new PostDraft { Subject = "Display", Text = SocialTexts.Posts[0].Right };

		[Test]
		public void TheSpecialist_PlansTheNextDays()
		{
			var business = NewShop(RoleIds.Marketing);
			business.Advance(Business.DayTicks * 3);
			Assert.That(business.State.Planned.Count, Is.InRange(2, 5));
			Assert.IsTrue(business.State.Planned.All(p => p.Day >= business.Day));
			business.SetPostsAWeek(1);
			Assert.LessOrEqual(business.State.Planned.Count, 1);
		}

		[Test]
		public void ThePlan_DoesNotRepeatItself()
		{
			var business = NewShop(RoleIds.Marketing);
			for (var day = 0; day < 30; day++)
			{
				business.Advance(Business.DayTicks);
				var texts = business.State.Planned.Select(p => p.Text).Concat(business.State.Page.Posts.Skip(business.State.Page.Posts.Count - 2).Select(p => p.Text)).ToList();
				CollectionAssert.AllItemsAreUnique(texts, "Day " + day);
			}
		}

		[Test]
		public void PlannedPosts_GoOutAlsoWithoutTheSpecialist()
		{
			var business = NewShop(RoleIds.Marketing);
			business.Advance(Business.DayTicks * 3);
			var planned = business.State.Planned.Count;
			var before = business.State.Page.Published;
			business.State.Team.Clear();
			business.Advance(Business.DayTicks * 8);
			Assert.AreEqual(before + planned, business.State.Page.Published);
			Assert.AreEqual(0, business.State.Planned.Count);
		}

		/// <summary>The rule nobody writes on the screen: a good number of posts brings more people than a post every day or none.</summary>
		[Test]
		public void AGoodNumberOfPosts_IsBetterThanTooMany()
		{
			(double Sales, double Followers) After(int posts)
			{
				var business = NewShop(RoleIds.Barista, RoleIds.Cashier, RoleIds.Marketing);
				business.State.PostsAWeek = posts;
				business.Advance(Business.DayTicks * 90);
				return (business.State.Total.Sales, business.State.Page.Followers);
			}
			var results = new[] { 1, 2, 3, 4, 5, 6, 7 }.ToDictionary(p => p, After);
			foreach (var pair in results) TestContext.WriteLine($"{pair.Key} a week: {pair.Value.Sales:0}, {pair.Value.Followers:0} followers");
			Assert.Greater(results[4].Followers, results[1].Followers);
			Assert.Greater(results[4].Followers, results[7].Followers);
			Assert.Greater(results[4].Sales, results[7].Sales);
		}

		[Test]
		public void PushingEverythingOutAtOnce_CostsFollowers()
		{
			var business = NewShop();
			business.State.Page.Followers = 1000;
			business.StartShift(RoleIds.Marketing);
			for (var i = 0; i < 9; i++)
			{
				business.Draft = Draft;
				business.FinishWork(0.8);
			}
			Assert.AreEqual(9, business.State.Planned.Count, "Before 10:00 all of them wait, each on its own day");
			Assert.AreEqual(9, business.State.Planned.Select(p => p.Day).Distinct().Count());
			while (business.State.Planned.Count > 0) business.PostNow(business.State.Planned[0]);
			Assert.Less(business.State.Page.Followers, 1000);
			Assert.Less(business.State.Buzz, 0.3);
		}

		[Test]
		public void APlannedPost_CanBeMovedAndDropped()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Marketing);
			business.Draft = Draft;
			business.FinishWork(0.8);
			var post = business.State.Planned.Single();
			var day = post.Day;
			Assert.IsTrue(business.MovePost(post, true));
			Assert.AreEqual(day + 1, post.Day);
			Assert.IsTrue(business.MovePost(post, false));
			Assert.IsFalse(business.MovePost(post, false), "Not into the past");
			business.DropPost(post);
			Assert.AreEqual(0, business.State.Planned.Count);
		}

		[Test]
		public void AWeekAway_IsPlannedLikeAWatchedOne()
		{
			var watched = NewShop(RoleIds.Barista, RoleIds.Marketing);
			watched.Advance(200);
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Business.DayTicks * 7);
			for (var i = 0; i < Business.DayTicks * 7; i++) watched.Advance(1);
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}

		/// <summary>The specialist sees also what the owner has planned for later.</summary>
		[Test]
		public void TheSpecialist_LeavesRoomForThePostsOfTheOwner()
		{
			var business = NewShop();
			business.Advance(Business.DayTicks);
			for (var day = business.Day + 4; day < business.Day + 8; day++) business.State.Planned.Add(new PlannedPost { Day = day, Text = "Our news " + day, Subject = "Display", Quality = 0.8, AuthorId = Business.OwnerId });
			var last = business.Day + 8;
			Crew.Hire(business, RoleIds.Marketing);
			var days = new System.Collections.Generic.HashSet<long>();
			while (business.Day < last)
			{
				business.Advance(Business.DayTicks);
				for (var day = 1L; day <= last; day++)
					if (business.PlannedOn(day) != null || business.PostedOn(day) != null) days.Add(day);
			}
			for (var end = 7L; end <= last; end++) Assert.LessOrEqual(days.Count(d => d > end - 7 && d <= end), SocialPage.GoodWeek, "The week to day " + end);
			Assert.IsTrue(business.State.Page.Posts.All(p => p.TooMany == 0));
		}
	}
}

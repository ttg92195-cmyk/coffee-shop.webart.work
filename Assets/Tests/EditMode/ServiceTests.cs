using ITKamianets.Engine.Journal;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>Patience, people who do nothing, the reviews about them, and the social page.</summary>
	public sealed class ServiceTests
	{
		sealed class Watcher : IBusinessListener
		{
			public int Left, MineLeft, Joined, TurnedAway;
			public readonly List<Review> Reviews = new List<Review>();
			public readonly List<SocialPost> Posts = new List<SocialPost>();
			public void CustomerJoined() => Joined++;
			public void CustomerLost() => TurnedAway++;
			public void CustomerServed(Sale sale) { }
			public void CustomerLeft(bool mine, Review review)
			{
				if (mine) MineLeft++;
				else Left++;
			}
			public void ReviewWritten(Review review) => Reviews.Add(review);
			public void Posted(SocialPost post) => Posts.Add(post);
			public void Failed(ITKamianets.Engine.Journal.Activity activity, bool recorded) { }
			public void Delivered(ITKamianets.Engine.Stock.Delivery delivery) { }
			public void DayEnded(Ledger day) { }
			public void Happened(Activity activity) { }
			public void ShopClosed(string reason) { }
		}

		static Business NewShop(params string[] team)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.ChoosePlan(PlanIds.Start);
			business.UseInterior(InteriorIds.Cozy);
			business.OpenShop();
			foreach (var role in team) Crew.Hire(business, role);
			return business;
		}

		[Test]
		public void Espresso_TakesTenSeconds()
		{
			Assert.AreEqual(10, Timings.Espresso.GoodAfter, 0.2);
			Assert.AreEqual(25, Timings.Espresso.From);
			Assert.AreEqual(30, Timings.Espresso.To);
			// No machine keeps the player longer than a guest waits.
			foreach (var time in new[] { Timings.Tea, Timings.Pancakes, Timings.Warm, Timings.CappuccinoMilk, Timings.Grind }) Assert.Less(time.GoodAfter, 15);
		}

		[Test]
		public void IdleBarista_LosesTheGuestAndGetsTheReview()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Barista);
			var watcher = new Watcher();
			for (var i = 0; i < 200 && business.MyOrder == null; i++)
			{
				business.WantsOrder = true;
				business.Advance(1, watcher);
			}
			Assert.IsNotNull(business.MyOrder);
			var (lost, rating) = (business.State.Total.Lost, business.State.Rating);
			var minutes = 0;
			while (watcher.MineLeft == 0 && minutes++ < 200) business.Advance(1, watcher);
			Assert.Less(minutes, 70, "A guest does not watch an idle barista for ever");
			Assert.IsNull(business.MyOrder);
			Assert.Greater(business.State.Total.Lost, lost);
			Assert.Less(business.State.Rating, rating);
			var review = watcher.Reviews.Find(r => r.StaffId == Business.OwnerId && r.Reason == ReasonIds.Forgotten);
			Assert.IsNotNull(review);
			Assert.AreEqual(1, review.Stars);
			Assert.AreEqual(RoleIds.Barista, review.RoleId);
		}

		[Test]
		public void WorkingBarista_KeepsTheGuestLonger()
		{
			int Minutes(bool works)
			{
				var business = NewShop();
				business.StartShift(RoleIds.Barista);
				while (business.MyOrder == null)
				{
					business.WantsOrder = true;
					business.Advance(1);
				}
				var minutes = 0;
				for (; business.MyOrder != null; minutes++)
				{
					if (works) business.PlayerWorks();
					business.Advance(1);
				}
				return minutes;
			}
			Assert.Greater(Minutes(true), Minutes(false) * 1.5);
			Assert.GreaterOrEqual(Minutes(true), Business.ServedPatience);
		}

		[Test]
		public void IdlePlayer_IsNoticedInEveryRole()
		{
			foreach (var role in Catalog.Roles)
			{
				var business = NewShop();
				business.StartShift(role.Id);
				var watcher = new Watcher();
				for (var i = 0; i < 300; i++)
				{
					business.WantsOrder = true;
					business.Advance(1, watcher);
				}
				Assert.IsTrue(watcher.Reviews.Any(r => r.StaffId == Business.OwnerId && r.RoleId == role.Id && r.Bad), role.Id);
			}
		}

		[Test]
		public void PauseOfTheTeam_MakesGuestsLeaveAndNamesThePerson()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			business.State.Rating = 4;
			var barista = business.State.Team[0];
			barista.Skill = 0.8;
			var watcher = new Watcher();
			var (idleMinutes, leftIdle, leftBusy) = (0, 0, 0);
			for (var i = 0; i < Business.DayTicks * 40; i++)
			{
				var before = watcher.Left;
				var idle = business.IsIdle(barista);
				business.Advance(1, watcher);
				if (idle) idleMinutes++;
				if (idle) leftIdle += watcher.Left - before;
				else leftBusy += watcher.Left - before;
			}
			Assert.That(idleMinutes / 40.0, Is.InRange(5, 120), "Minutes on the phone a day");
			Assert.Greater(watcher.Left, 0);
			Assert.IsTrue(watcher.Reviews.Any(r => r.Bad && r.StaffId == barista.Id && r.StaffName == barista.Name));
			Assert.AreEqual(watcher.Reviews.Count(r => r.StaffId == barista.Id), business.State.Reviews.ScoreOf(barista.Id).Count);
			TestContext.WriteLine($"idle {idleMinutes / 40.0} min a day, left {leftIdle} idle, {leftBusy} busy, good {business.State.Reviews.Good}, bad {business.State.Reviews.Bad}, rating {business.State.Rating:0.00}, served {business.State.Total.Served}, lost {business.State.Total.Lost}");
		}

		[Test]
		public void TooFewGoodPeople_IsTheFaultOfTheShop()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			foreach (var person in business.State.Team) person.Skill = 1;
			business.State.Rating = 5;
			for (var i = 0; i < Business.DayTicks * 40; i++)
			{
				var busy = business.Idle.Count == 0;
				var watcher = new Watcher();
				business.Advance(1, watcher);
				if (!busy || business.Idle.Count > 0) continue;
				Assert.IsFalse(watcher.Reviews.Any(r => (r.Reason == ReasonIds.Queue || r.Reason == ReasonIds.Wait) && r.StaffId != null && r.StaffId != Business.OwnerId));
			}
			var last = new Dictionary<string, string>();
			foreach (var review in business.State.Reviews.Latest)
			{
				if (last.TryGetValue(review.Reason, out var text)) Assert.AreNotEqual(text, SocialTexts.Of(review));
				last[review.Reason] = SocialTexts.Of(review);
			}
		}

		[Test]
		public void Talk_EndsThePauseAndMakesNewOnesRare()
		{
			var business = NewShop(RoleIds.Barista);
			var barista = business.State.Team[0];
			for (var i = 0; i < Business.DayTicks * 30 && !business.IsIdle(barista); i++) business.Advance(1);
			Assert.IsTrue(business.IsIdle(barista));
			var chance = business.PauseChance(barista);
			var version = business.IdleVersion;
			Assert.IsTrue(business.Talk(barista.Id));
			Assert.IsFalse(business.IsIdle(barista));
			Assert.AreNotEqual(version, business.IdleVersion);
			Assert.Less(business.PauseChance(barista), chance * 0.5);
			Assert.IsFalse(business.TalkHelps(barista));
			Assert.IsFalse(business.Talk("nobody"));
		}

		[Test]
		public void Manager_KeepsPeopleAtWork()
		{
			var business = NewShop(RoleIds.Barista);
			var barista = business.State.Team[0];
			var chance = business.PauseChance(barista);
			Crew.Hire(business, RoleIds.Manager);
			// Managers are free on Monday.
			Assert.AreEqual(chance, business.PauseChance(barista));
			business.Advance(Business.DayTicks * 3);
			barista.Mood = Business.GoodMood;
			Assert.Less(business.PauseChance(barista), chance);
		}

		[Test]
		public void Answer_WorksOnceAndHelps()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Cleaner);
			business.Advance(120);
			var review = business.State.Reviews.Latest.Last(r => r.Bad);
			var rating = business.State.Rating;
			Assert.IsTrue(business.Answer(review.Id));
			Assert.Greater(business.State.Rating, rating);
			Assert.IsFalse(business.Answer(review.Id));
		}

		[Test]
		public void Specialist_PostsAsOftenAsTheOwnerSaysAndFollowersGrow()
		{
			var business = NewShop(RoleIds.Marketing);
			var watcher = new Watcher();
			var followers = business.State.Page.Followers;
			business.Advance(Business.DayTicks * 20, watcher);
			Assert.That(watcher.Posts.Count, Is.InRange(10, 13));
			Assert.AreEqual(business.State.Team[0].Id, watcher.Posts[0].AuthorId);
			Assert.Greater(business.State.Page.Followers, followers + 20);
			Assert.AreEqual(1 + watcher.Posts.Count, business.State.Page.Published, "and the first post says that the shop is open");
		}

		[Test]
		public void PlayersPost_GoesToThePageWithItsPhotoAndText()
		{
			var business = NewShop();
			// A post before 10:00 waits for the time when people look.
			business.Advance(Business.DayTicks + 121);
			business.StartShift(RoleIds.Marketing);
			business.Draft = new PostDraft { Subject = "Display", Text = SocialTexts.Posts[2].Wrong1, View = new[] { 1f, 2f, 3f, 4f, 5f, 6f } };
			var post = business.FinishWork(0.3).Post;
			Assert.AreSame(post, business.State.Page.Posts.Last());
			Assert.AreEqual(SocialTexts.Posts[2].Wrong1, post.Text);
			Assert.AreEqual(6, post.View.Length);
			Assert.AreEqual(Business.OwnerId, post.AuthorId);
			Assert.IsNull(business.FinishWork(1).Post, "One draft is one post");
		}

		[Test]
		public void SaveStaysSmall()
		{
			var business = NewShop(Catalog.Roles.Select(r => r.Id).ToArray());
			business.Advance(Business.DayTicks * 400);
			// 60000 before there were receipts. The last 200 of them are about 28000: real till software needs them after a pause.
			Assert.Less(JsonConvert.SerializeObject(business.State).Length, 100000);
		}

		[Test]
		public void OldSave_WithAQueueStillAddsUp()
		{
			var business = NewShop();
			while (business.State.Queue < 3) business.Advance(1);
			var json = Newtonsoft.Json.Linq.JObject.FromObject(business.State);
			foreach (var name in new[] { "Line", "Reviews", "Page" }) json.Remove(name);
			var old = new Business(json.ToObject<BusinessState>());
			Assert.AreEqual(3, old.State.Line.Count);
			old.Advance(Business.DayTicks * 3);
			var total = old.State.Total;
			Assert.AreEqual(total.Arrived, total.Served + total.Lost + old.State.Queue);
			Assert.AreEqual(old.State.Queue, old.State.Line.Count);
			Assert.IsTrue(old.State.Reviews.Good + old.State.Reviews.Bad > 0);
		}
	}
}

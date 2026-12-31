using NUnit.Framework;

namespace ITKamianets.Engine.Social.Tests
{
	public sealed class SocialPageTests
	{
		[Test]
		public void GoodPosts_ReachMorePeopleAndBringMoreFollowers()
		{
			var good = new SocialPage();
			var bad = new SocialPage();
			var first = good.Publish(new SocialPost { Quality = 1 }, 0.5);
			var second = bad.Publish(new SocialPost { Quality = 0.2 }, 0.5);
			Assert.Greater(first.Reach, second.Reach);
			Assert.Greater(good.Followers, bad.Followers);
		}

		[Test]
		public void Likes_GrowAndNeverFall()
		{
			var post = new SocialPage().Publish(new SocialPost { Tick = 100, Quality = 1 }, 1);
			Assert.AreEqual(0, SocialPage.Likes(post, 100, 750));
			var last = 0;
			for (var now = 100; now < 6000; now += 50)
			{
				var likes = SocialPage.Likes(post, now, 750);
				Assert.GreaterOrEqual(likes, last);
				last = likes;
			}
			Assert.GreaterOrEqual(last, post.Reach - 1);
		}

		static SocialPage Weeks(int postsAWeek)
		{
			const int day = 1440;
			var page = new SocialPage { Followers = 500 };
			for (var d = 0; d < 56; d++)
			{
				if (d % 7 * postsAWeek / 7 != (d % 7 + 1) * postsAWeek / 7) page.Publish(new SocialPost { Tick = d * day + 100, Quality = 0.7 }, 0.5, page.TooMany(d * day + 100, day));
				page.EndDay(d * day + 700, day);
			}
			return page;
		}

		[Test]
		public void AWeek_HasAGoodNumberOfPosts()
		{
			Assert.Greater(Weeks(4).Followers, Weeks(1).Followers);
			Assert.Greater(Weeks(5).Followers, Weeks(7).Followers);
			Assert.Less(Weeks(7).Followers, 500, "More than people want to read");
		}

		[Test]
		public void ASilentPage_LosesPeople()
		{
			var page = new SocialPage { Followers = 500 };
			page.Publish(new SocialPost { Tick = 0, Quality = 0.7 }, 0.5);
			var after = page.Followers;
			page.EndDay(5 * 1440, 1440);
			Assert.AreEqual(after, page.Followers);
			page.EndDay(9 * 1440, 1440);
			Assert.Less(page.Followers, after);
			Assert.AreEqual(1, page.TooMany(100, 1440), "A second post on the same day");
		}

		[Test]
		public void OldPosts_AreForgottenButCounted()
		{
			var page = new SocialPage();
			for (var i = 0; i < 100; i++) page.Publish(new SocialPost { Tick = i, Quality = 0.5 }, 0.5);
			Assert.AreEqual(SocialPage.Kept, page.Posts.Count);
			Assert.AreEqual(100, page.Published);
			Assert.AreEqual(100, page.Posts[page.Posts.Count - 1].Id);
		}
	}
}

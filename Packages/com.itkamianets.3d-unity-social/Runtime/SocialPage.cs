using System;
using System.Collections.Generic;

namespace ITKamianets.Engine.Social
{
	/// <summary>One post of the business. Plain data for the save.</summary>
	public sealed class SocialPost
	{
		public long Id;
		public long Tick;
		/// <summary>The key of the text; the game translates it when it draws.</summary>
		public string Text;
		/// <summary>What the photo shows, an id of the game.</summary>
		public string Subject;
		/// <summary>Where it was taken, an id of the game (an interior, a branch).</summary>
		public string Place;
		public string AuthorId;
		public string AuthorName;
		/// <summary>0 to 1: the photo and the text together.</summary>
		public double Quality;
		/// <summary>Likes it gets in the end.</summary>
		public int Reach;
		/// <summary>How much too much it was when it came; 0 for a good moment.</summary>
		public int TooMany;
		/// <summary>The camera of the photo (x, y, z, yaw, pitch, field of view), so the game can draw it again instead of saving pictures. Null: the game chooses.</summary>
		public float[] View;
	}

	/// <summary>The page of a business in a social network: its posts, its followers, and how both grow.</summary>
	public sealed class SocialPage
	{
		public const int Kept = 30;
		/// <summary>Three to five posts a week keep people interested. What comes above tires them.</summary>
		public const int GoodWeek = 5;

		public long LastId;
		/// <summary>All posts since the start; only the latest are kept.</summary>
		public long Published;
		public double Followers = 40;
		/// <summary>Oldest first.</summary>
		public List<SocialPost> Posts = new List<SocialPost>();

		/// <summary>Posts from this moment on.</summary>
		public int PostsSince(long tick)
		{
			var count = 0;
			for (var i = Posts.Count - 1; i >= 0 && Posts[i].Tick >= tick; i--) count++;
			return count;
		}

		/// <summary>How much one more post would be too much now: those above a good week, and a second one on the same day.</summary>
		public int TooMany(long now, int dayTicks) => Math.Max(0, PostsSince(now - 7L * dayTicks + 1) + 1 - GoodWeek) + (PostsSince(now / dayTicks * dayTicks) > 0 ? 1 : 0);

		/// <summary>Once a day: people forget a page that was silent for more than a week.</summary>
		public void EndDay(long now, int dayTicks)
		{
			if (Posts.Count > 0 && now - Posts[Posts.Count - 1].Tick > 7L * dayTicks) Followers *= 0.996;
		}

		/// <summary>Adds a post. <paramref name="luck"/> is 0 to 1 and comes from the game, so it can be the same after time away.
		/// <paramref name="tooMany"/> is what <see cref="TooMany"/> says: fewer people see the post and some stop following.</summary>
		public SocialPost Publish(SocialPost post, double luck, int tooMany = 0)
		{
			post.Id = ++LastId;
			Published++;
			post.Quality = Math.Max(0, Math.Min(1, post.Quality));
			post.Reach = (int)Math.Round((12 + Followers * 0.18) * (0.3 + post.Quality) * (0.85 + 0.3 * luck) / (1 + 0.6 * tooMany));
			Posts.Add(post);
			if (Posts.Count > Kept) Posts.RemoveAt(0);
			// The bigger the page, the harder it is to find somebody new.
			post.TooMany = tooMany;
			if (tooMany <= 0) Followers += (2 + 18 * post.Quality * post.Quality) / (1 + Followers / 5000);
			else Followers *= 1 - 0.012 * Math.Min(5, tooMany);
			return post;
		}

		/// <summary>People follow or stop following for another reason, for example a review.</summary>
		public void Follow(double change) => Followers = Math.Max(0, Followers + change);

		/// <summary>Likes now: quick at first, almost all after three days.</summary>
		public static int Likes(SocialPost post, long now, int dayTicks) => (int)(post.Reach * Grown(post, now, dayTicks));

		/// <summary>One person in twelve who like it also writes something.</summary>
		public static int Comments(SocialPost post, long now, int dayTicks) => Likes(post, now, dayTicks) / 12;

		static double Grown(SocialPost post, long now, int dayTicks) => 1 - Math.Exp(-1.6 * Math.Max(0, now - post.Tick) / dayTicks);
	}
}

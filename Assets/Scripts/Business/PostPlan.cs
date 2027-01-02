using System;
using System.Collections.Generic;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A finished post that waits for its day.</summary>
	public sealed class PlannedPost
	{
		public long Day;
		public string Text, Subject, AuthorId, AuthorName;
		public float[] View;
		public double Quality;
	}

	/// <summary>
	/// Posts are made ahead and go out at 10:00 of their day. The owner says how many a week; the marketing specialist makes
	/// that many. What a post does is never written anywhere: a good one makes the shop talked about for some days, and too
	/// many tire the people who follow (the rule of the week is in <see cref="SocialPage"/>).
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>How far ahead posts are planned.</summary>
		public const int PlanDays = 10;
		public const int MostPostsAWeek = 7;
		const double BuzzGuests = 0.10, BuzzKept = 0.8;

		/// <summary>The days of the week for 1 to 7 posts, a bit for each day from Monday.</summary>
		static readonly int[] Rhythms = { 0, 1 << 4, 1 << 1 | 1 << 4, 1 | 1 << 2 | 1 << 4, 1 | 1 << 2 | 1 << 4 | 1 << 5, 31, 63, 127 };

		/// <summary>Talk about the shop because of its page: a little more people, or less when it gets on their nerves.</summary>
		double BuzzFactor => 1 + BuzzGuests * State.Buzz;

		static long DayOf(SocialPost post) => post.Tick / DayTicks + 1;

		public PlannedPost PlannedOn(long day) => State.Planned.Find(p => p.Day == day);

		/// <summary>The last post of a day; null when there was none.</summary>
		public SocialPost PostedOn(long day)
		{
			var posts = State.Page.Posts;
			for (var i = posts.Count - 1; i >= 0 && DayOf(posts[i]) >= day; i--)
				if (DayOf(posts[i]) == day) return posts[i];
			return null;
		}

		/// <summary>The first day a new post can wait for.</summary>
		long NextPostDay => TickOfDay <= PostTick ? Day : Day + 1;

		bool FreeForPost(long day) => PlannedOn(day) == null && PostedOn(day) == null;

		int PostsInWeekTo(long day)
		{
			var count = 0;
			foreach (var post in State.Page.Posts)
				if (DayOf(post) > day - 7 && DayOf(post) <= day) count++;
			foreach (var post in State.Planned)
				if (post.Day > day - 7 && post.Day <= day) count++;
			return count;
		}

		/// <summary>One more post on this day leaves every week around it with a good number of them.</summary>
		bool FitsTheWeek(long day, int most = SocialPage.GoodWeek)
		{
			for (var end = day; end < day + 7; end++)
				if (PostsInWeekTo(end) >= most) return false;
			return true;
		}

		void Plan(PostDraft draft, long day, double quality, string authorId, string authorName)
		{
			State.Planned.Add(new PlannedPost { Day = day, Text = draft.Text, Subject = draft.Subject, View = draft.View, Quality = quality, AuthorId = authorId, AuthorName = authorName });
			State.Planned.Sort((a, b) => a.Day.CompareTo(b.Day));
			PlanVersion++;
		}

		/// <summary>Changes when the plan does, so that an open screen is drawn again.</summary>
		public int PlanVersion { get; private set; }

		/// <summary>The post the player finished goes out now, or on the next day that suits. A day that is full is never pushed away by it.</summary>
		void PostOrPlan(PostDraft draft, double quality, WorkResult result)
		{
			var now = TickOfDay > PostTick;
			if (now && FreeForPost(Day) && FitsTheWeek(Day))
			{
				result.Post = Publish(draft, quality, OwnerId, null, null);
				return;
			}
			var day = 0L;
			for (var i = 0; i < PlanDays && day == 0; i++)
				if (FreeForPost(NextPostDay + i) && FitsTheWeek(NextPostDay + i)) day = NextPostDay + i;
			for (var i = 0; i < PlanDays && day == 0; i++)
				if (FreeForPost(NextPostDay + i)) day = NextPostDay + i;
			if (day == 0)
			{
				result.Post = Publish(draft, quality, OwnerId, null, null);
				return;
			}
			Plan(draft, day, quality, OwnerId, null);
			result.PostDay = day;
		}

		/// <summary>10:00: what is planned for today goes out, and the specialist prepares the next days.</summary>
		void PostsOfTheDay(IBusinessListener listener)
		{
			MakePosts();
			while (State.Planned.Count > 0 && State.Planned[0].Day <= Day) PublishPlanned(State.Planned[0], listener);
		}

		SocialPost PublishPlanned(PlannedPost post, IBusinessListener listener)
		{
			State.Planned.Remove(post);
			PlanVersion++;
			return Publish(new PostDraft { Text = post.Text, Subject = post.Subject, View = post.View }, post.Quality, post.AuthorId, post.AuthorName, listener);
		}

		void MakePosts()
		{
			// The player in this role makes the posts by hand.
			if (ShiftRole == RoleIds.Marketing) return;
			// Only an ill specialist, or one on a pause, prepares nothing; what is ready goes out all the same.
			var maker = State.Team.Find(e => e.RoleId == RoleIds.Marketing && e.Week != 0 && CanWork(e, Day) && !IsIdle(e));
			if (maker == null) return;
			var rhythm = Rhythms[Math.Max(1, Math.Min(MostPostsAWeek, State.PostsAWeek))];
			for (var day = NextPostDay; day < Day + 7; day++)
			{
				if ((rhythm >> WeekdayOf(day) & 1) == 0 || !FreeForPost(day) || !FitsTheWeek(day, State.PostsAWeek)) continue;
				var subject = Subjects[(int)(Chance.Of(day, 67) * Subjects.Length)];
				var text = FreshText(day);
				Plan(new PostDraft { Subject = subject, Text = text }, day, 0.35 + Clamp((maker.Skill - 0.8) / 0.45, 0, 1) * 0.5, maker.Id, maker.Name);
			}
		}

		/// <summary>Words that are not in the plan and not among the last posts.</summary>
		string FreshText(long day)
		{
			var (offers, everyday) = (SocialTexts.Posts, SocialTexts.Everyday);
			var count = offers.Count + everyday.Count;
			var first = (int)(Chance.Of(day, 71) * count);
			string At(int i) => i < offers.Count ? offers[i].Right : everyday[i - offers.Count];
			var posts = State.Page.Posts;
			for (var i = 0; i < count; i++)
			{
				var text = At((first + i) % count);
				if (State.Planned.Exists(p => p.Text == text)) continue;
				var used = false;
				for (var j = Math.Max(0, posts.Count - 4); j < posts.Count; j++) used |= posts[j].Text == text;
				if (!used) return text;
			}
			return At(first);
		}

		// ---- The player's decisions ----

		/// <summary>How many posts a week the specialist makes. What they had planned is planned again.</summary>
		public void SetPostsAWeek(int posts)
		{
			posts = Math.Max(1, Math.Min(MostPostsAWeek, posts));
			if (posts == State.PostsAWeek) return;
			State.PostsAWeek = posts;
			State.Planned.RemoveAll(p => p.AuthorId != OwnerId);
			PlanVersion++;
			if (State.Open) MakePosts();
		}

		/// <summary>The next free day before or after, or null when there is none.</summary>
		public long? DayFor(PlannedPost post, bool later)
		{
			for (var day = post.Day + (later ? 1 : -1); day >= NextPostDay && day < Day + PlanDays; day += later ? 1 : -1)
				if (FreeForPost(day)) return day;
			return null;
		}

		public bool MovePost(PlannedPost post, bool later)
		{
			var day = DayFor(post, later);
			if (day == null || !State.Planned.Contains(post)) return false;
			post.Day = day.Value;
			State.Planned.Sort((a, b) => a.Day.CompareTo(b.Day));
			PlanVersion++;
			return true;
		}

		public SocialPost PostNow(PlannedPost post, IBusinessListener listener = null) => State.Planned.Contains(post) ? PublishPlanned(post, listener) : null;

		public void DropPost(PlannedPost post)
		{
			if (State.Planned.Remove(post)) PlanVersion++;
		}
	}
}

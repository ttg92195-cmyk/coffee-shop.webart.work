using System;
using System.Collections.Generic;

namespace ITKamianets.Engine.Service
{
	/// <summary>What one guest wrote. Plain data for the save: the text is chosen by the game from the reason and the variant.</summary>
	public sealed class Review
	{
		public long Id;
		public long Tick;
		/// <summary>1 to 5.</summary>
		public int Stars;
		/// <summary>A stable id of the game, for example "wait".</summary>
		public string Reason;
		/// <summary>A number to choose the words and the name of the guest with.</summary>
		public int Variant;
		/// <summary>Who it is about; null when it is about the whole business.</summary>
		public string StaffId;
		/// <summary>Kept, so the review stays readable after the person left.</summary>
		public string StaffName;
		public string RoleId;
		/// <summary>The name of somebody the business knows; null for a stranger.</summary>
		public string Guest;
		public bool ShouldSerializeGuest() => Guest != null;
		public bool ShouldSerializeStaffId() => StaffId != null;
		public bool ShouldSerializeStaffName() => StaffName != null;
		public bool ShouldSerializeRoleId() => RoleId != null;
		public bool ShouldSerializeAnswered() => Answered;
		/// <summary>The owner answered it.</summary>
		public bool Answered;

		public bool Good => Stars >= 4;
		public bool Bad => Stars <= 2;
	}

	/// <summary>All reviews about one person.</summary>
	public sealed class StaffScore
	{
		public int Good;
		public int Bad;
		public int Count;
		public int Stars;

		public double Average => Count == 0 ? 0 : Stars / (double)Count;
	}

	/// <summary>The reviews of a business. Only the latest are kept as text; the score of each person counts them all.</summary>
	public sealed class ReviewBook
	{
		public const int Kept = 40;

		public long LastId;
		/// <summary>The last review the player has seen.</summary>
		public long SeenId;
		/// <summary>Oldest first.</summary>
		public List<Review> Latest = new List<Review>();
		public Dictionary<string, StaffScore> Staff = new Dictionary<string, StaffScore>();
		public int Good;
		public int Bad;

		public Review Add(Review review)
		{
			review.Id = ++LastId;
			review.Stars = Math.Max(1, Math.Min(5, review.Stars));
			Latest.Add(review);
			if (Latest.Count > Kept) Latest.RemoveAt(0);
			if (review.Good) Good++;
			if (review.Bad) Bad++;
			if (review.StaffId == null) return review;
			if (!Staff.TryGetValue(review.StaffId, out var score)) Staff[review.StaffId] = score = new StaffScore();
			score.Count++;
			score.Stars += review.Stars;
			if (review.Good) score.Good++;
			if (review.Bad) score.Bad++;
			return review;
		}

		public Review Find(long id) => Latest.Find(r => r.Id == id);

		/// <summary>Never null.</summary>
		public StaffScore ScoreOf(string staffId) => Staff.TryGetValue(staffId, out var score) ? score : new StaffScore();

		/// <summary>Somebody left: the text about them stays, the score goes, so a save never grows with people.</summary>
		public void Forget(string staffId) => Staff.Remove(staffId);

		public int Unseen => (int)Math.Min(Kept, LastId - SeenId);
		public void MarkSeen() => SeenId = LastId;
	}

	/// <summary>One thing a guest noticed, and who is behind it.</summary>
	public struct Impression
	{
		/// <summary>The reason ids of the game: what a happy and what an unhappy guest writes about.</summary>
		public string Praise, Complaint;
		/// <summary>0 to 1.</summary>
		public double Score;
		/// <summary>How much of the whole opinion it is; all weights together are 1.</summary>
		public double Weight;
	}

	public static class Opinion
	{
		/// <summary>1 to 5 stars from everything the guest noticed. <paramref name="mood"/> from -1 to 1 is the day they had: it changes less than a star.</summary>
		public static int Stars(IReadOnlyList<Impression> seen, double mood = 0)
		{
			var sum = 0.0;
			for (var i = 0; i < seen.Count; i++) sum += seen[i].Score * seen[i].Weight;
			return Math.Max(1, Math.Min(5, (int)Math.Round(1 + 4 * sum + 0.8 * mood)));
		}

		/// <summary>What the review is about: happy guests write about the best, others about the worst.</summary>
		public static int About(IReadOnlyList<Impression> seen, int stars)
		{
			var about = 0;
			for (var i = 1; i < seen.Count; i++)
				if (stars >= 4 ? seen[i].Score > seen[about].Score : seen[i].Score < seen[about].Score) about = i;
			return about;
		}
	}
}

using System;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What happened in the business while the game was shut.</summary>
	public sealed class AwayReport
	{
		public TimeSpan Away;
		public long Days;
		public Ledger Result;
		/// <summary>The part of the shop where the owner is not; null when there is only one.</summary>
		public Ledger Other;
		public double CashBefore;
		public double CashAfter;
		/// <summary>All of it: cash, the drawer, card money on its way and goods.</summary>
		public double WorthBefore;
		public double WorthAfter;
		public double RatingBefore;
		public double RatingAfter;
		public string ClosedReason;
		/// <summary>The shop where the owner is not closed, and this one did not.</summary>
		public bool OtherClosed;
		/// <summary>The last goal was reached.</summary>
		public bool Won;
		public int GoodReviews;
		public int BadReviews;

		/// <summary>Calculates the business up to <paramref name="nowMs"/> and tells what changed. Null when no time counted (closed shop, clock turned back).</summary>
		public static AwayReport Calculate(Business business, long nowMs) => Calculate(business, nowMs, now => business.AdvanceTo(now));

		/// <summary>Both shops together; the rating and the reviews are of the shop the owner is in.</summary>
		public static AwayReport Calculate(Company company, long nowMs)
		{
			var other = company.Other;
			if (other == null) return Calculate(company.Current, nowMs);
			var before = other.State.Total.Copy();
			var cash = company.Cash;
			var (here, there) = (company.Current.State.Open, other.State.Open);
			var report = Calculate(company.Current, nowMs, now => company.AdvanceTo(now));
			if (report == null) return null;
			report.Other = other.State.Total.Since(before);
			report.Result = report.Result.With(report.Other);
			(report.CashBefore, report.CashAfter) = (cash, company.Cash);
			// Only what closed now is news.
			if (!here) report.ClosedReason = null;
			report.OtherClosed = report.ClosedReason == null && there && !other.State.Open;
			return report;
		}

		static AwayReport Calculate(Business business, long nowMs, Func<long, long> advance)
		{
			var state = business.State;
			var before = state.Total.Copy();
			var cash = state.Cash;
			var worth = business.Worth;
			var rating = state.Rating;
			var tick = state.Tick;
			var (good, bad) = (state.Reviews.Good, state.Reviews.Bad);
			var passed = advance(nowMs);
			if (passed <= 0) return null;
			return new AwayReport
			{
				Away = TimeSpan.FromMilliseconds(passed),
				Days = state.Tick / Business.DayTicks - tick / Business.DayTicks,
				Result = state.Total.Since(before),
				CashBefore = cash,
				CashAfter = state.Cash,
				WorthBefore = worth,
				WorthAfter = business.Worth,
				RatingBefore = rating,
				RatingAfter = state.Rating,
				ClosedReason = state.ClosedReason,
				GoodReviews = state.Reviews.Good - good,
				BadReviews = state.Reviews.Bad - bad,
			};
		}
	}
}

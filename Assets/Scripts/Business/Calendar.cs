using System;
using System.Globalization;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Real dates. The first day of a shop is the day the player began, and from there a day of the shop is a day of the
	/// calendar: only faster. The rules count days from 1; everything the player reads is a date.
	/// </summary>
	public sealed partial class Business
	{
		static readonly DateTime Zero = new DateTime(1970, 1, 1);
		/// <summary>Monday, 1 March 2027: for a business nobody gave a date.</summary>
		const long UsualStart = 20878;

		public static long NumberOf(DateTime date) => (long)(date.Date - Zero).TotalDays;

		long FirstDate => State.StartDate == 0 ? UsualStart : State.StartDate;

		public DateTime DateOn(long day) => Zero.AddDays(FirstDate + day - 1);

		/// <summary>The date as the player reads it, for example 30/12/2026.</summary>
		public string Written(long day) => DateOn(day).ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);

		/// <summary>0 for Monday. 1 January 1970 was a Thursday.</summary>
		public int WeekdayOf(long day) => (int)((FirstDate + day + 2) % 7);

		/// <summary>Every month has its own number, so two dates can be compared.</summary>
		long MonthNumber(long day) => MonthNumber(DateOn(day));
		static long MonthNumber(DateTime date) => date.Year * 12L + date.Month - 1;

		/// <summary>0 for March: the lists of the year begin with spring.</summary>
		public int MonthIndex(long day) => MonthIndex(DateOn(day));
		static int MonthIndex(DateTime date) => (date.Month + 9) % 12;

		/// <summary>The day of the month, from 1.</summary>
		public int DayOfMonth => DateOn(Day).Day;

		int DaysInMonth(long day)
		{
			var date = DateOn(day);
			return DateTime.DaysInMonth(date.Year, date.Month);
		}

		/// <summary>Easter of the Ukrainian churches, by the old calendar.</summary>
		static DateTime EasterOf(int year)
		{
			var d = (19 * (year % 19) + 15) % 30;
			var e = (2 * (year % 4) + 4 * (year % 7) - d + 34) % 7;
			return new DateTime(year, (d + e + 114) / 31, (d + e + 114) % 31 + 1).AddDays(13);
		}

		/// <summary>The first day of a business that is at today with the day it has reached.</summary>
		public static long FirstDateOf(BusinessState state, DateTime today) => state.StartDate != 0 ? state.StartDate : NumberOf(today) - state.Tick / DayTicks;

		/// <summary>Gives a business its dates, also one from before there were any.</summary>
		public static void BeginOn(BusinessState state, long firstDate)
		{
			if (state.StartDate != 0) return;
			state.StartDate = firstDate;
			var day = state.Tick / DayTicks;
			// Months had 30 days before, counted from 0. What was billed stays billed.
			var (then, now) = (day / MonthDays, MonthNumber(Zero.AddDays(firstDate + day)));
			if (state.BilledMonth >= 0)
			{
				state.OwedFrom = state.BilledMonth * MonthDays + 1;
				state.BilledMonth += now - then;
			}
			if (state.Rivals.Count > 0) state.RivalsMonth += now - then;
		}
	}
}

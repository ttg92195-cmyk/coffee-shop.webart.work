using System;
using ITKamianets.Engine.Business;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Real dates. The first day of a shop is the day the player began, and from there a day of the shop is a day of the
	/// calendar: only faster. The rules count days from 1; everything the player reads is a date.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>Monday, 1 March 2027: for a business nobody gave a date.</summary>
		const long UsualStart = 20878;

		public static long NumberOf(DateTime date) => BusinessCalendar.NumberOf(date);

		long FirstDate => State.StartDate == 0 ? UsualStart : State.StartDate;

		public DateTime DateOn(long day) => BusinessCalendar.DateOf(FirstDate, day);

		/// <summary>The date as the player reads it, for example 30/12/2026.</summary>
		public string Written(long day) => BusinessCalendar.Written(DateOn(day));

		/// <summary>0 for Monday. 1 January 1970 was a Thursday.</summary>
		public int WeekdayOf(long day) => BusinessCalendar.WeekdayOf(FirstDate, day);

		/// <summary>Every month has its own number, so two dates can be compared.</summary>
		long MonthNumber(long day) => MonthNumber(DateOn(day));
		static long MonthNumber(DateTime date) => BusinessCalendar.MonthNumber(date);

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

		static DateTime EasterOf(int year) => BusinessCalendar.EasterOf(year);

		/// <summary>The first day of a business that is at today with the day it has reached.</summary>
		public static long FirstDateOf(BusinessState state, DateTime today) => state.StartDate != 0 ? state.StartDate : NumberOf(today) - state.Tick / DayTicks;

		/// <summary>Gives a business its dates, also one from before there were any.</summary>
		public static void BeginOn(BusinessState state, long firstDate)
		{
			if (state.StartDate != 0) return;
			state.StartDate = firstDate;
			var day = state.Tick / DayTicks;
			// Months had 30 days before, counted from 0. What was billed stays billed.
			var (then, now) = (day / MonthDays, MonthNumber(BusinessCalendar.DateOf(firstDate, day + 1)));
			if (state.BilledMonth >= 0)
			{
				state.OwedFrom = state.BilledMonth * MonthDays + 1;
				state.BilledMonth += now - then;
			}
			if (state.Rivals.Count > 0) state.RivalsMonth += now - then;
		}
	}
}

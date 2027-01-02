using ITKamianets.Engine.Language;
using ITKamianets.Engine.Street;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The words for dates, weather and what comes next.</summary>
	public static class OutsideTexts
	{
		static readonly string[] Weekdays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
		static readonly string[] Skies = { "sun", "clouds", "rain", "snow" };

		public static string Weekday(Business business, long day) => Say.It(Weekdays[business.WeekdayOf(day)]);

		public static string Sky(DayOutside day) => Say.It(Skies[(int)day.Weather]) + ", " + day.Degrees + "°";

		public static Fall FallOf(Weather weather) => weather == Weather.Rain ? Fall.Rain : weather == Weather.Snow ? Fall.Snow : Fall.Nothing;

		/// <summary>The day of the week and the weather of today.</summary>
		public static string Today(Business business) => Weekday(business, business.Day) + ": " + Sky(business.Outside);

		static string Hours(string text, int from, int to) => Say.It(text, Business.OpeningHour + from, Business.OpeningHour + to);

		/// <summary>The most important thing of today, or what comes tomorrow.</summary>
		public static string Next(Business business, out bool bad)
		{
			var today = business.Outside;
			var hour = business.ClockHours - Business.OpeningHour;
			bad = true;
			if (today.HasCut && !business.IsNight && hour < today.CutTo) return Hours("No power from {0}:00 to {1}:00", today.CutFrom, today.CutTo);
			if (today.IsDry && !business.IsNight && hour < today.DryTo) return Hours("No water from {0}:00 to {1}:00", today.DryFrom, today.DryTo);
			bad = false;
			if (today.Festival && !business.IsNight) return Say.It("Street festival today");
			if (today.Holiday != null && !business.IsNight) return Say.It(today.Holiday.Name);
			var tomorrow = business.OutsideOn(business.Day + 1);
			if (tomorrow.Festival) return Say.It("Tomorrow: {0}", Say.It("street festival"));
			if (tomorrow.Holiday != null && today.Holiday == null) return Say.It("Tomorrow: {0}", Say.It(tomorrow.Holiday.Name));
			return Say.It("Tomorrow: {0}", Sky(tomorrow));
		}
	}
}

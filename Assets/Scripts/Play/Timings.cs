using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// How long the work takes in a real coffee shop, in real seconds, and how fast the game shows it. The green part of each
	/// bar is the real good range. Work at the counter runs 2.75 times faster than real, so an espresso takes 10 seconds; tea
	/// and the oven, where a person only waits, run much faster. Sources: README, "How long things take".
	/// </summary>
	public static class Timings
	{
		const double Counter = 2.75;
		const double Minute = 60;

		// ---- Barista ----
		/// <summary>One dose of about 18 g from an electric grinder. An estimate: grinders differ a lot.</summary>
		public static readonly WorkTime Grind = new WorkTime(8, 11, 16, Counter);
		/// <summary>18 g in, 36 g out in 25 to 30 seconds.</summary>
		public static readonly WorkTime Espresso = new WorkTime(25, 30, 40, Counter);
		/// <summary>Milk needs 15 to 30 seconds to 60 or 65 degrees; more foam means more air and a longer time.</summary>
		public static readonly WorkTime FlatWhiteMilk = new WorkTime(15, 19, 36, Counter);
		public static readonly WorkTime LatteMilk = new WorkTime(20, 24, 36, Counter);
		public static readonly WorkTime CappuccinoMilk = new WorkTime(25, 30, 36, Counter);
		public static readonly WorkTime HotWater = new WorkTime(8, 11, 16, Counter);
		/// <summary>Black tea draws 3 to 5 minutes.</summary>
		public static readonly WorkTime Tea = new WorkTime(3 * Minute, 5 * Minute, 7 * Minute, 24);

		/// <summary>Whisking matcha, or stirring sugar into a lemonade: an estimate.</summary>
		public static readonly WorkTime Stir = new WorkTime(15, 25, 40, Counter);
		/// <summary>Water through a paper filter, two and a half to three and a half minutes: an estimate.</summary>
		public static readonly WorkTime Filter = new WorkTime(2.5 * Minute, 3.5 * Minute, 5 * Minute, 18);

		/// <summary>Several short rinses with cleaning powder in the evening: an estimate.</summary>
		public static readonly WorkTime Rinse = new WorkTime(40, 60, 90, 5);
		public static readonly WorkTime SteamPipe = new WorkTime(5, 9, 16, Counter);

		// ---- Cashier ----
		/// <summary>A contactless payment takes about 8 to 16 seconds with the receipt.</summary>
		public static readonly WorkTime Card = WorkTime.Of(12, Counter);

		/// <summary>Counting a drawer: an estimate.</summary>
		public static readonly WorkTime CountDrawer = WorkTime.Of(3 * Minute, 30);

		// ---- Pastry cook ----
		/// <summary>Six baked croissants from the freezer in a hot oven: an estimate.</summary>
		public static readonly WorkTime Warm = new WorkTime(5 * Minute, 7 * Minute, 10 * Minute, 45);
		/// <summary>About half a minute for each of six: an estimate.</summary>
		public static readonly WorkTime Fill = WorkTime.Of(3 * Minute, 40);
		/// <summary>Six equal pieces with a warm knife that is wiped after each cut: an estimate.</summary>
		public static readonly WorkTime Cut = new WorkTime(45, 75, 120, 8);
		/// <summary>Six glasses with two scoops each: an estimate.</summary>
		public static readonly WorkTime Scoop = WorkTime.Of(2.5 * Minute, 35);
		public static readonly WorkTime Topping = new WorkTime(12, 20, 32, Counter);

		// ---- Chef: estimates for a hot pan and a waffle iron ----
		public static readonly WorkTime Mix = WorkTime.Of(1.5 * Minute, 25);
		public static readonly WorkTime Omelette = new WorkTime(4 * Minute, 6 * Minute, 9 * Minute, 45);
		public static readonly WorkTime Pancakes = new WorkTime(8 * Minute, 11 * Minute, 16 * Minute, 80);
		public static readonly WorkTime Waffles = new WorkTime(5 * Minute, 7 * Minute, 11 * Minute, 55);

		// ---- The others: estimates of how long a person needs ----
		public static readonly WorkTime Listen = WorkTime.Of(12, Counter);
		public static readonly WorkTime SendOrder = WorkTime.Of(40, 10);
		public static readonly WorkTime TillReport = WorkTime.Of(15, Counter);
		public static readonly WorkTime Upload = WorkTime.Of(12, Counter);
		public static readonly WorkTime Mop = WorkTime.Of(30, 10);
		public static readonly WorkTime Table = WorkTime.Of(25, 10);
		/// <summary>A guest drinks one coffee.</summary>
		public static readonly WorkTime Drink = WorkTime.Of(10 * Minute, 60);
	}
}

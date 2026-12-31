namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// What a sole trader pays in Ukraine in 2026. Law and rates change every January: read the new numbers, then change them
	/// only here. Sources: https://news.dtkt.ua/simple/individual-single-tax/115165-jedinii-podatok-u-2026-roci-vibir-grupi-umovi-limiti-podatki-ta-zvitnist
	/// and https://rv.tax.gov.ua/data/material/000/840/976506/Podatkov_Zm_ni_2026_klyuchov_pokazniki_1_.pdf
	/// </summary>
	public static class Taxes2026
	{
		/// <summary>Group 2, each month: 20% of the minimum wage, and the military levy.</summary>
		public const double Group2Tax = 1729.40, Group2Levy = 864.70;
		public const double Group2Limit = 7211598;
		public const int Group2People = 10;
		/// <summary>Group 3 without VAT: a part of all sales.</summary>
		public const double Group3Tax = 0.05, Group3Levy = 0.01;
		public const double Group3Limit = 10091049;
		/// <summary>Sales above the limit of the group.</summary>
		public const double OverLimit = 0.15;
		/// <summary>The smallest social contribution of the owner, each month.</summary>
		public const double OwnerSocial = 1902.34;
		/// <summary>The social contribution an employer pays on top of wages.</summary>
		public const double WageSocial = 0.22;
		/// <summary>A tax that is late: https://fakty.com.ua/ua/ukraine/ekonomika/20260721-podatky-dlya-fop-2026-komu-ta-skilky-platyty/amp/</summary>
		public const double LateFine = 0.20, LatePerDay = 0.001;
		/// <summary>A report that is late, the first time: Tax Code, article 120.1, https://cv.tax.gov.ua/data/material/000/899/1039649/Buklet_shtraf_FOP.pdf</summary>
		public const double LateReport = 340;
		/// <summary>A sale without a receipt for the tax office costs the whole sale once more. A game number, not checked at a source.</summary>
		public const double UntaxedFine = 1;

		public static double LimitOf(int group) => group == 2 ? Group2Limit : Group3Limit;
	}
}

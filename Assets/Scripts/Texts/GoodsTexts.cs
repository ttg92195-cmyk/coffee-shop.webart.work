using System.Globalization;
using System;
using ITKamianets.Engine.Language;

namespace WebArtWork.CoffeeShop
{
	/// <summary>How amounts of goods are written: "3.5 kg", "120 pcs".</summary>
	public static class GoodsTexts
	{
		public static string Amount(string id, double amount) => Amount(Catalog.Ingredients[Catalog.GoodsAt(id)], amount);

		public static string Amount(Ingredient goods, double amount)
		{
			var units = amount / goods.PerUnit;
			return Math.Round(units, units < 10 ? 1 : 0).ToString("0.#", CultureInfo.InvariantCulture) + " " + Texts.It(goods.Unit);
		}
	}
}

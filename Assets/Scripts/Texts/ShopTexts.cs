using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The texts of this game for <see cref="Say"/>, and the ones that need its rules.</summary>
	public static class ShopTexts
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void Begin() => Say.Begin("coffee-shop", Ukrainian.Texts, SimUiTexts.Ukrainian);

		/// <summary>Why the shop closed by itself. The save keeps the English sentence with the number of the day; the player reads the date.</summary>
		public static string Reason(string saved, Business business)
		{
			var numbers = System.Text.RegularExpressions.Regex.Matches(saved ?? "", "\\d+");
			// The number of the day is the last one.
			if (numbers.Count == 0) return saved == null ? null : Texts.It(saved);
			var date = business.Written(long.Parse(numbers[numbers.Count - 1].Value));
			var text = saved.StartsWith("This interior") ? Business.NothingToSellAt : saved.StartsWith("The rent") ? Business.NoRent : Business.OutOfMoney;
			return Texts.It(text, date);
		}
	}
}

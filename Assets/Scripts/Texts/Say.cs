using System;
using System.Collections.Generic;
using ITKamianets.Engine.Core;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	public enum Language { English, Ukrainian }

	/// <summary>
	/// The language of the game. The English text is the key, so code reads as plain English and a missing translation shows
	/// English instead of nothing. <see cref="UiKit"/> translates every text it draws; use this class for texts with numbers.
	/// </summary>
	public static class Say
	{
		const string Key = "coffee-shop.language";

		public static Language Language { get; private set; }

		/// <summary>The signs in the shop listen to this; the screens are drawn again by the game.</summary>
		public static event Action Changed;

		/// <summary>Set before the scene loads to start in this language whatever the player chose (tests, photo tour).</summary>
		public static Language? Fixed;

		/// <summary>The language chosen before, or the one of the device on the first start.</summary>
		public static void Load()
		{
			if (Fixed.HasValue)
			{
				Use(Fixed.Value);
				return;
			}
			var system = Application.systemLanguage == SystemLanguage.Ukrainian ? Language.Ukrainian : Language.English;
			Use(EngineStorage.Current.GetInt(Key, (int)system) == (int)Language.Ukrainian ? Language.Ukrainian : Language.English);
		}

		/// <summary>The player's choice: used now and remembered.</summary>
		public static void Choose(Language language)
		{
			EngineStorage.Current.SetInt(Key, (int)language);
			EngineStorage.Current.Save();
			Use(language);
		}

		public static void Use(Language language)
		{
			Language = language;
			Changed?.Invoke();
		}

		public static string It(string english) =>
			Language == Language.Ukrainian && !string.IsNullOrEmpty(english) && Ukrainian.Texts.TryGetValue(english, out var text) ? text : english;

		/// <summary>A text with places for values: <c>Say.It("Day {0}", 4)</c>.</summary>
		public static string It(string english, params object[] values) => string.Format(It(english), values);

		/// <summary>Why the shop closed by itself. The save keeps the English sentence with the number of the day; the player reads the date.</summary>
		public static string Reason(string saved, Business business)
		{
			var numbers = System.Text.RegularExpressions.Regex.Matches(saved ?? "", "\\d+");
			// The number of the day is the last one.
			if (numbers.Count == 0) return saved == null ? null : It(saved);
			var date = business.Written(long.Parse(numbers[numbers.Count - 1].Value));
			var text = saved.StartsWith("This interior") ? Business.NothingToSellAt : saved.StartsWith("The rent") ? Business.NoRent : Business.OutOfMoney;
			return It(text, date);
		}
	}
}

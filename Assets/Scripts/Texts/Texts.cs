using ITKamianets.Engine.Core;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine.UI;
// The const Myanmar of this class would shadow the book class inside its own file.
using MyanmarBook = WebArtWork.CoffeeShop.Myanmar;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The language of the game, with Myanmar added on top of the engine's <see cref="Say"/>. The engine
	/// package knows only English and Ukrainian, and its code is pinned to a tag in the manifest, so this
	/// adapter rides in the game: Myanmar is the enum value two places past Ukrainian, the Myanmar book is
	/// looked up first, and a saved choice of Myanmar is re-applied after the engine loads its own key.
	/// The game code reads <c>Texts.It</c>; English and Ukrainian behave exactly like <see cref="Say.It"/>.
	/// </summary>
	public static class Texts
	{
		/// <summary>Myanmar rides two places past Ukrainian: the engine enum has only English and Ukrainian.</summary>
		public const Language Myanmar = (Language)2;

		/// <summary>The key the engine keeps the language under: <c>Say.Begin("coffee-shop")</c> + ".language".</summary>
		const string Key = "coffee-shop.language";

		/// <summary>The player reads Myanmar now.</summary>
		public static bool IsMyanmar => Say.Language == Myanmar;

		public static string It(string english)
		{
			if (!string.IsNullOrEmpty(english) && IsMyanmar && MyanmarBook.Texts.TryGetValue(english, out var text)) return text;
			return Say.It(english);
		}

		/// <summary>A text with places for values: <c>Texts.It("Day {0}", 4)</c>.</summary>
		public static string It(string english, params object[] values) => string.Format(It(english), values);

		/// <summary>Loads the language, then re-applies Myanmar: the engine keeps only English and Ukrainian, so a stored Myanmar comes back as English.</summary>
		public static void Load()
		{
			Say.Load();
			if (EngineStorage.Current.GetInt(Key, 0) == (int)Myanmar) Say.Use(Myanmar);
		}

		/// <summary>A button state whose text follows the language.</summary>
		public static void SetState(Button button, bool enabled, UiKit.Look look, string text) => UiKit.SetState(button, enabled, look, It(text));

		/// <summary>A text into a button that was built before, in the language of the player.</summary>
		public static Button Raw(Button button, string text) => UiKit.Raw(button, It(text));

		/// <summary>Seconds of a step as a clock at work shows them: "27 s", or "4:30" for minutes.</summary>
		public static string Stopwatch(double seconds, bool minutes)
		{
			var whole = (int)seconds;
			return minutes ? whole / 60 + ":" + (whole % 60).ToString("00") : It("{0} s", whole);
		}

		public static string Duration(System.TimeSpan time)
		{
			if (time.TotalDays >= 1) return It("{0} d {1} h", (int)time.TotalDays, time.Hours);
			if (time.TotalHours >= 1) return It("{0} h {1} min", (int)time.TotalHours, time.Minutes);
			return It("{0} min", System.Math.Max(1, (int)time.TotalMinutes));
		}
	}
}

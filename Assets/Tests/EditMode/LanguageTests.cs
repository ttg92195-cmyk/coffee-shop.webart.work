using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class LanguageTests
	{
		[TearDown]
		public void TearDown() => Say.Use(Language.English);

		static IEnumerable<string> CatalogTexts() =>
			Catalog.Roles.SelectMany(r => new[] { r.Name, r.Duty, r.Effect, r.Subjects })
				.Concat(Catalog.SoftwareList.SelectMany(s => new[] { s.Name, s.Does, s.Effect }))
				.Concat(Catalog.Interiors.SelectMany(i => new[] { i.Name, i.Look }))
				.Concat(Catalog.Drinks.Select(d => d.Name))
				.Concat(Learning.Skills.Select(s => s.Name))
				.Concat(Catalog.PriceNames)
				.Concat(Catalog.FirstNames)
				.Concat(SocialTexts.All())
				.Concat(JournalTexts.All());

		[Test]
		public void Ukrainian_HasEveryTextOfTheCatalog() =>
			CollectionAssert.IsEmpty(CatalogTexts().Where(t => !Ukrainian.Texts.ContainsKey(t)));

		[Test]
		public void Myanmar_HasEveryTextOfTheCatalog() =>
			CollectionAssert.IsEmpty(CatalogTexts().Where(t => !Myanmar.Texts.ContainsKey(t)));

		/// <summary>Every sentence written in the code of the screens and the rules, also those that are rarely seen.</summary>
		[Test]
		public void Ukrainian_HasEverySentenceOfTheCode()
		{
			var missing = new List<string>();
			foreach (var file in new[] { "Screens/GameScreens.cs", "Screens/Panels.cs", "Screens/UiKit.cs", "Screens/PlayScreen.cs", "Play/Jobs.cs", "Screens/PagePanel.cs", "Screens/JournalPanel.cs", "Shop/StaffView.cs", "Play/Mentor.cs", "Business/Learning.cs", "../../Packages/com.itkamianets.3d-unity-work/Runtime/WorkRun.cs" })
			{
				var code = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", file));
				foreach (Match match in Regex.Matches(code, "\"((?:[^\"\\\\\r\n]|\\\\.)*)\""))
				{
					var text = Regex.Unescape(match.Groups[1].Value);
					// Sentences and labels start with a capital letter or a value and have a space; names of objects do not.
					if (Regex.IsMatch(text, "^([A-Z]|\\{0\\}|1).*[a-z].* ") && !Ukrainian.Texts.ContainsKey(text)) missing.Add(text);
				}
			}
			// Prefixes of the names of objects, and a reason shown as the price; never on the screen.
			missing.RemoveAll(t => new[] { "Role ", "Hire ", "Software ", "Buy ", "Interior ", "Use ", "Play ", "Play as ", "Money ", "Answer ", "Talk ", "Handle activity ", "Call back", "About: Olena, barista", "Unknown role: " }.Contains(t) || t == "Not enough money");
			CollectionAssert.IsEmpty(missing);
		}

		/// <summary>The same sentences, checked against the Myanmar dictionary.</summary>
		[Test]
		public void Myanmar_HasEverySentenceOfTheCode()
		{
			var missing = new List<string>();
			foreach (var file in new[] { "Screens/GameScreens.cs", "Screens/Panels.cs", "Screens/UiKit.cs", "Screens/PlayScreen.cs", "Play/Jobs.cs", "Screens/PagePanel.cs", "Screens/JournalPanel.cs", "Shop/StaffView.cs", "Play/Mentor.cs", "Business/Learning.cs", "../../Packages/com.itkamianets.3d-unity-work/Runtime/WorkRun.cs" })
			{
				var code = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", file));
				foreach (Match match in Regex.Matches(code, "\"((?:[^\"\\\\\r\n]|\\\\.)*)\""))
				{
					var text = Regex.Unescape(match.Groups[1].Value);
					// Sentences and labels start with a capital letter or a value and have a space; names of objects do not.
					if (Regex.IsMatch(text, "^([A-Z]|\\{0\\}|1).*[a-z].* ") && !Myanmar.Texts.ContainsKey(text)) missing.Add(text);
				}
			}
			// Prefixes of the names of objects, and a reason shown as the price; never on the screen.
			missing.RemoveAll(t => new[] { "Role ", "Hire ", "Software ", "Buy ", "Interior ", "Use ", "Play ", "Play as ", "Money ", "Answer ", "Talk ", "Handle activity ", "Call back", "About: Olena, barista", "Unknown role: " }.Contains(t) || t == "Not enough money");
			CollectionAssert.IsEmpty(missing);
		}

		[Test]
		public void Ukrainian_KeepsTheValuesAndTheStyle()
		{
			foreach (var pair in Ukrainian.Texts)
			{
				var english = Regex.Matches(pair.Key, "\\{\\d\\}").Select(m => m.Value).OrderBy(v => v);
				var ukrainian = Regex.Matches(pair.Value, "\\{\\d\\}").Select(m => m.Value).OrderBy(v => v);
				CollectionAssert.AreEqual(english, ukrainian, pair.Key);
				Assert.IsFalse(pair.Value.Contains("\u2014") || pair.Value.Contains("'"), pair.Value);
			}
		}

		[Test]
		public void Myanmar_KeepsTheValuesAndTheStyle()
		{
			foreach (var pair in Myanmar.Texts)
			{
				var english = Regex.Matches(pair.Key, "\\{\\d\\}").Select(m => m.Value).OrderBy(v => v);
				var myanmar = Regex.Matches(pair.Value, "\\{\\d\\}").Select(m => m.Value).OrderBy(v => v);
				CollectionAssert.AreEqual(english, myanmar, pair.Key);
				Assert.IsFalse(pair.Value.Contains("\u2014") || pair.Value.Contains("'"), pair.Value);
			}
		}

		/// <summary>Unity's text does not shape Myanmar, so what is drawn reorders the medials in front of their letter.</summary>
		[Test]
		public void Myanmar_MedialsMoveInFrontOfTheirLetter()
		{
			// မြန်မာ: the ya-yit ြ is drawn hugging the မ on its left.
			Assert.AreEqual("\u103C\u1019\u1014\u103A\u1019\u102C", GameFont.Shape("မြန်မာ"));
			// ကျ: ya-pin moves in front too; the wa-hswe ွ of ကွ hugs the letter on the left.
			Assert.AreEqual("\u103B\u1000", GameFont.Shape("ကျ"));
			Assert.AreEqual("\u103D\u1000", GameFont.Shape("ကွ"));
			// Latin text and texts without medials stay exactly as they are.
			Assert.AreEqual("Coffee 08:00", GameFont.Shape("Coffee 08:00"));
			// The text is always shaped from the stored one: every call draws the same.
			var once = GameFont.Shape("မာကက်တင်းအမှုထမ်း");
			Assert.AreEqual(once, GameFont.Shape("မာကက်တင်းအမှုထမ်း"));
		}

		[Test]
		public void Myanmar_TextsLeaveSayShapedForDrawing()
		{
			Say.Use(Language.Myanmar);
			// "Team" = အဖွဲ့ — the wa-hswe ွ is drawn on the left of its ဖ.
			Assert.AreEqual("\u1021\u103D\u1016\u1032\u1037", Say.It("Team"));
		}

		[Test]
		public void ReasonOfClosing_IsTranslatedFromAnOldSave()
		{
			Say.Use(Language.Ukrainian);
			var text = Say.Reason("The shop ran out of money on day 12 and closed. Cut the costs and open again: working alone always pays the rent.");
			StringAssert.StartsWith("На день 12 ", text);
			Assert.IsNull(Say.Reason(null));
		}

		[Test]
		public void ReasonOfClosing_IsTranslatedToMyanmarFromAnOldSave()
		{
			Say.Use(Language.Myanmar);
			var text = Say.Reason("The shop ran out of money on day 12 and closed. Cut the costs and open again: working alone always pays the rent.");
			StringAssert.StartsWith("နေ့ 12 ", text);
			Assert.IsNull(Say.Reason(null));
		}
	}
}

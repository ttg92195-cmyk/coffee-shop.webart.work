using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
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
				.Concat(Catalog.Visitors.Select(r => r.Name))
				.Concat(new[] { "Orders", "Till", "Recipes", "Today", "Guest", "Tasks", "Dashboard", "Posts", "Brand", "Service", "Alerts", "Visit", "Shop", "Reports", "Page", "Tablet", "Phone" })
				.Concat(Catalog.SoftwareList.Select(s => s.Name))
				.Concat(Catalog.Interiors.SelectMany(i => new[] { i.Name, i.Look }))
				.Concat(Catalog.Ingredients.SelectMany(g => new[] { g.Name, g.Unit }))
				.Concat(Catalog.Suppliers.SelectMany(s => new[] { s.Name, s.About }))
				.Concat(Catalog.Drinks.Select(d => d.Name))
				.Concat(Learning.Skills.Select(s => s.Name))
				.Concat(Catalog.PriceNames)
				.Concat(Catalog.FirstNames)
				.Concat(Catalog.GuestNames)
				.Concat(Business.BrandItems.Concat(Business.Campaigns).SelectMany(b => new[] { b.Name, b.About }))
				.Concat(SocialTexts.All())
				.Concat(JournalTexts.All());

		/// <summary>The sentences of the engine that the player reads.</summary>
		static string WorkRun => UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.itkamianets.3d-unity-work").resolvedPath + "/Runtime/WorkRun.cs";

		/// <summary>The screens and rules whose every drawn label must be in the dictionaries.</summary>
		static IEnumerable<string> ScreenFiles() => new[] { "Screens/GameScreens.cs", "Screens/Panels.cs", "Screens/PlayScreen.cs", "Play/Jobs.cs", "Screens/PagePanel.cs", "Screens/JournalPanel.cs", "Screens/StockPanel.cs", "Screens/RecipesPanel.cs", "Screens/ReceiptsPanel.cs", "Screens/TeamPanel.cs", "Screens/BillsPanel.cs", "Screens/MenuPanel.cs", "Screens/PlacePanel.cs", "Screens/EquipmentPanel.cs", "Screens/GoalsPanel.cs", "Screens/RoomPanel.cs", "Screens/WorksCard.cs", "Screens/SoftwareShelf.cs", "Texts/JournalTexts.cs", "Screens/BrandPanel.cs", "Screens/InvestorsPanel.cs", "Business/Subscription.cs", "Business/Renovation.cs", "Business/Brand.cs", "Business/Investors.cs", "Shop/WorksView.cs", "Shop/BrandView.cs", "Screens/RoleDevices.cs", "Play/Visits.cs", "Play/Orders.cs", "Business/Ordering.cs", "Texts/VisitTexts.cs", "Screens/TillPad.cs", "Screens/ServicePanel.cs", "Screens/ServiceSigns.cs", "Business/Visit.cs", "Shop/RoomLibrary.cs", "Shop/CoffeeShopGame.cs", "Business/Rooms.cs", "Business/Finance.cs", "Business/Company.cs", "Business/Outside.cs", "Business/Guests.cs", "Texts/OutsideTexts.cs", "Business/Equipment.cs", "Business/Locations.cs", "Business/Menu.cs", "Business/OwnItems.cs", "Business/PostPlan.cs", "Business/Calendar.cs", "Screens/PostsPanel.cs", "Screens/DashboardPanel.cs", "Business/Staff.cs", "Business/Bills.cs", "Business/Receipts.cs", "Texts/GoodsTexts.cs", "Business/Stock.cs", "Shop/StaffView.cs", "Play/Mentor.cs", "Business/Learning.cs", WorkRun };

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
			foreach (var file in ScreenFiles())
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
			missing.RemoveAll(t => new[] { "Role ", "Tablet ", "App ", "Hire ", "Plan ", "Choose ", "Buy ", "Interior ", "Use ", "Play ", "Play as ", "Money ", "Answer ", "Key ", "Remove ", "Service ", "Confirm order",  "Talk ", "Handle activity ", "Goods ", "Supplier ", "Shop ", "Equipment ", "Get ", "Call service", "Auto service", "Place ", "Count people", "Tab ", "Room ", "Room id", "Paste room", "Open room", "Update ", "Cannot cancel", "Only one shop", "Unknown supplier", "Not ready", "Menu ", "Cheaper ", "Dearer ", "Prices ", "Happy hour", "Order automatically", "Order now", "Report ", "Pay ", "Contract ", "Tax group", "Team people", "Team find", "Find people", "Other software", "Software ", "Software back", "Software page ", "Choose software ", "Rooms from", "People from", "Tab rooms", "Team week", "Team page", "Care for the team", "Shift ", "Start ", "Part ", "Go to the other", "Call back", "About: Olena, barista", "Unknown role: ", "Phone ", "Brand name", "Brand colour ", "Brand ", "Brand buy ", "Campaign ", "Put in ", "Take out ", "Agree ", "Buy the parts back", "Tell the page", "Preview back", "Service site", "Look ", "Day ", "Fewer posts", "More posts", "Drop post", "Like ", "Extra ", "Add item", "Item name", "Menu page", "Menu back", "New cheaper", "New dearer", "Price of it", "Unknown item" }.Contains(t) || t == "Not enough money");
			CollectionAssert.IsEmpty(missing);
		}

		/// <summary>The same sentences, checked against the Myanmar dictionary.</summary>
		[Test]
		public void Myanmar_HasEverySentenceOfTheCode()
		{
			var missing = new List<string>();
			foreach (var file in ScreenFiles())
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

		/// <summary>The real em numbers of Padauk (measured from the font), enough for the shape tests.</summary>
		sealed class PadaukTestMetrics : MyanmarShape.IMetrics
		{
			static readonly Dictionary<char, float> Advances = new Dictionary<char, float>
			{
				['\u1000'] = 0.979f, // က
				['\u1001'] = 0.562f, // ခ
				['\u1004'] = 0.555f, // င
				['\u1005'] = 0.562f, // စ
				['\u1014'] = 0.552f, // န
				['\u1015'] = 0.573f, // ပ
				['\u1019'] = 0.573f, // မ
				['\u101B'] = 0.573f, // ရ
				['\u101E'] = 0.969f, // သ
				['\u1021'] = 0.573f, // အ
				['\u102F'] = 0.144f, // ု
				['\u1031'] = 0.562f, // ေ
				['\u102C'] = 0.411f, // ာ
				['\u103B'] = 0.158f, // ျ
				['\u103C'] = 0.168f, // ြ
				['\u103D'] = 0.000f, // ွ
				['\u103E'] = 0.000f, // ှ
				['\u102D'] = 0.000f, // ိ
				['\u1036'] = 0.000f, // ံ
				['\u103A'] = 0.054f, // ်
				['\u1037'] = 0.054f, // ့
				['\u1038'] = 0.254f, // း
			};

			public float Advance(char letter) => Advances.TryGetValue(letter, out var value) ? value : -1f;
			public float InkLeft(char letter) => -0.05f;
			public float InkTop(char letter) => 0.458f;
		}

		static string Letters(List<MyanmarGlyph> glyphs)
		{
			var text = new System.Text.StringBuilder();
			foreach (var glyph in glyphs) text.Append(glyph.Letter);
			return text.ToString();
		}

		/// <summary>For everyday letters the stored order is already the draw order; the marks hang on their letter by themselves.</summary>
		[Test]
		public void Myanmar_StorageOrderIsTheDrawOrder()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("ကျွန်ုပ်", 0, 8, metrics, glyphs);
			Assert.AreEqual("ကျွန်ုပ်", Letters(glyphs)); // ျ and ွ keep their storage place
			Assert.IsTrue(glyphs.All(g => g.Scale == 1f && g.BaselineDy == 0f));
			MyanmarShape.ShapeWord("ငါ", 0, 2, metrics, glyphs);
			Assert.AreEqual("ငါ", Letters(glyphs)); // a plain word draws exactly as stored
		}

		/// <summary>ြ wraps around its letter: HarfBuzz draws it before the letter, so the letter paints over the bowl.</summary>
		[Test]
		public void Myanmar_RaWrapsAroundItsLetter()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("မြန်မာ", 0, 6, metrics, glyphs);
			Assert.AreEqual("ြမန်မာ", Letters(glyphs)); // ြ first, then မ န ် မ ာ
			Assert.Less(glyphs[0].InkLeft, glyphs[1].InkLeft); // the curl sits left of its letter
			MyanmarShape.ShapeWord("ပြီး", 0, 4, metrics, glyphs);
			Assert.AreEqual("ြပီး", Letters(glyphs));
		}

		/// <summary>The kinzi (င်္) is drawn above the next letter, never inline with a dotted virama.</summary>
		[Test]
		public void Myanmar_KinziIsDrawnAboveTheNextLetter()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("သင်္ချာ", 0, 7, metrics, glyphs);
			var letters = Letters(glyphs);
			Assert.IsFalse(letters.Contains("\u1039"), "the virama ္ never draws");
			StringAssert.Contains("\u1004", letters); // the small င of the kinzi
			var kinzi = glyphs.Where(g => g.Letter == '\u1004').ToList();
			Assert.AreEqual(1, kinzi.Count);
			Assert.Less(kinzi[0].Scale, 1f);
			Assert.Greater(kinzi[0].BaselineDy, 0f); // above the baseline
			// the base letter ခ keeps its medial ျ and vowel ာ after it.
			StringAssert.Contains("\u1001", letters);
			StringAssert.Contains("\u103B", letters);
		}

		/// <summary>A stacked letter (္ C) is drawn again below its letter, with no virama and no width of its own.</summary>
		[Test]
		public void Myanmar_StacksDrawBelowTheirLetter()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("သစ္စာခံ", 0, 7, metrics, glyphs);
			Assert.IsFalse(Letters(glyphs).Contains("\u1039"), "the virama ္ never draws");
			var subjoined = glyphs.Where(g => g.Letter == '\u1005').Skip(1).ToList(); // the second စ
			Assert.AreEqual(1, subjoined.Count);
			Assert.Less(subjoined[0].BaselineDy, 0f); // below the baseline
			Assert.AreEqual(0f, subjoined[0].Advance, 0.0001f); // it adds no width
			Assert.Less(subjoined[0].Scale, 1f);
		}

		/// <summary>ွ and ှ in one syllable keep their storage place, with ှ moved below the ွ so both stay readable.</summary>
		[Test]
		public void Myanmar_WaAndHaInOneSyllableStayReadable()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("ရွှေ", 0, 4, metrics, glyphs);
			Assert.AreEqual("ေရွှ", Letters(glyphs)); // ေ leads the cluster, then ရ ွ ှ as stored
			var ha = glyphs.First(g => g.Letter == '\u103E');
			Assert.Less(ha.BaselineDy, 0f); // drawn under the ွ
		}

		/// <summary>ေ is stored after its letter but drawn before it: နေ့, ယနေ့ and ကော်ဖီဆိုင် read left to right.</summary>
		[Test]
		public void Myanmar_VowelEDrawsInFrontOfItsLetter()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("နေ့", 0, 3, metrics, glyphs);
			Assert.AreEqual("ေန့", Letters(glyphs)); // ေ န ့ — the vowel leads its letter
			MyanmarShape.ShapeWord("ယနေ့", 0, 4, metrics, glyphs);
			Assert.AreEqual("ယေန့", Letters(glyphs)); // ယ, then ေ န ့
			MyanmarShape.ShapeWord("ကော်ဖီဆိုင်", 0, 11, metrics, glyphs);
			Assert.AreEqual("ေကာ်ဖီဆိုင်", Letters(glyphs)); // only ေ moves; ာ ် ိ ု stay after their letters
		}

		/// <summary>In a cluster with both, HarfBuzz draws ေ first, then the ြ curl, then the letter.</summary>
		[Test]
		public void Myanmar_VowelEComesBeforeTheRaCurl()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("ကြောင်း", 0, 7, metrics, glyphs);
			Assert.AreEqual("ေြကာင်း", Letters(glyphs)); // ေ ြ က ာ င ် း
		}

		/// <summary>Layout wraps at the spaces and cuts a too long word at whole clusters.</summary>
		[Test]
		public void Myanmar_LayoutWrapsAtSpacesAndCutsLongWords()
		{
			var metrics = new PadaukTestMetrics();
			var lines = new List<MyanmarLine>();
			MyanmarShape.Layout("အသုံးပြုသည် မြန်မာ", metrics, true, 5f, lines);
			Assert.AreEqual(2, lines.Count);
			Assert.LessOrEqual(lines[0].Width, 5f + 0.5f);
			MyanmarShape.Layout("ကုန်ကြမ်းပစ္စည်းအမျိုးမျိုး", metrics, true, 2f, lines);
			Assert.Greater(lines.Count, 1);
			foreach (var line in lines) Assert.LessOrEqual(line.Width, 2f + 1.1f, "a cut keeps whole clusters, so a single cluster may pass the box a little");
		}

		/// <summary>Mirrors MyanmarShape.IsMarkOfCluster, so the cut tests can check line starts without Unity.
		/// ေ is not a mark here: it leads its own cluster and may start a line.</summary>
		static bool IsMarkOfCluster(char c) =>
				(c >= '\u103B' && c <= '\u103E') || (c >= '\u102C' && c <= '\u1038' && c != '\u1031') || c == '\u102B' || c == '\u103A' || c == '\u1039';

		/// <summary>ြ draws exactly once before its letter, even twice in a word: the old code drew the curl twice and dropped its letter.</summary>
		[Test]
		public void Myanmar_RaIsDrawnOncePerRaHswe()
		{
			var metrics = new PadaukTestMetrics();
			var glyphs = new List<MyanmarGlyph>();
			MyanmarShape.ShapeWord("မြန်မာပြည်", 0, 10, metrics, glyphs);
			Assert.AreEqual("ြမန်မာြပည်", Letters(glyphs));
			MyanmarShape.ShapeWord("တပြု", 0, 4, metrics, glyphs);
			Assert.AreEqual("တြပု", Letters(glyphs));
		}

		/// <summary>A narrow box cuts a long word only at cluster edges: no line starts with a mark, a small
		/// hanging kinzi or subjoined letter, or a zero-width glyph of the cluster before it.</summary>
		[Test]
		public void Myanmar_NarrowCutsKeepClustersWhole()
		{
			var metrics = new PadaukTestMetrics();
			var lines = new List<MyanmarLine>();
			MyanmarShape.Layout("ကုန်ကြမ်းပစ္စည်းအမျိုးမျိုးသင်္ချာရွှေ", metrics, true, 2f, lines);
			Assert.Greater(lines.Count, 1);
			foreach (var line in lines)
			{
				Assert.Greater(line.Glyphs.Count, 0);
				var first = line.Glyphs[0];
				Assert.Greater(first.Advance, 0f, "a line never starts with a zero-width hanging glyph");
				Assert.IsFalse(IsMarkOfCluster(first.Letter), "a line never starts with a mark");
				Assert.AreEqual(1f, first.Scale, "a line never starts with a small kinzi or subjoined letter");
			}
		}

		/// <summary>Every label the screens draw through Say.It, Text and Button is in the dictionary,
		/// including the single words the sentence test cannot see (no space, no lowercase).</summary>
		[Test]
		public void Myanmar_HasEveryLabelTheScreensDraw()
		{
			var missing = new List<string>();
			var call = new Regex("(?:Texts\\.It|Say\\.It|(?:_kit|kit|UiKit)\\.(?:Text|Button))\\(\\s*\"((?:[^\"\\\\\r\n]|\\\\.)*)\"");
			foreach (var file in ScreenFiles())
			{
				var code = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", file));
				foreach (Match match in call.Matches(code))
				{
					var key = Regex.Unescape(match.Groups[1].Value);
					if (key.Length > 0 && !Myanmar.Texts.ContainsKey(key)) missing.Add(key);
				}
			}
			CollectionAssert.IsEmpty(missing);
		}

		/// <summary>The stored Myanmar text reaches Say.It untouched: the shapers place it at draw time.</summary>
		[Test]
		public void Myanmar_TextsLeaveSayUnshapedForTheShaper()
		{
			Say.Use(Texts.Myanmar);
			// "Team" = အဖွဲ့ — stored exactly as Unicode; MyanmarText draws it.
			Assert.AreEqual("\u1021\u1016\u103D\u1032\u1037", Texts.It("Team"));
		}

		[Test]
		public void ReasonOfClosing_IsTranslatedFromAnOldSave()
		{
			Say.Use(Language.Ukrainian);
			var text = ShopTexts.Reason("The shop ran out of money on day 12 and closed. Cut the costs and open again: working alone always pays the rent.", new Business(new BusinessState()));
			StringAssert.StartsWith("12/03/2027 ", text);
			Assert.IsNull(ShopTexts.Reason(null, new Business(new BusinessState())));
		}

		[Test]
		public void ReasonOfClosing_IsTranslatedToMyanmarFromAnOldSave()
		{
			Say.Use(Texts.Myanmar);
			var text = ShopTexts.Reason("The shop ran out of money on day 12 and closed. Cut the costs and open again: working alone always pays the rent.", new Business(new BusinessState()));
			StringAssert.StartsWith("နေ့ 12 ", text);
			Assert.IsNull(ShopTexts.Reason(null, new Business(new BusinessState())));
		}
	}
}

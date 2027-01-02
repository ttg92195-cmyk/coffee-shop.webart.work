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

		[Test]
		public void Ukrainian_HasEveryTextOfTheCatalog() =>
			CollectionAssert.IsEmpty(CatalogTexts().Where(t => !Ukrainian.Texts.ContainsKey(t)));

		/// <summary>The sentences of the engine that the player reads.</summary>
		static string WorkRun => UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.itkamianets.3d-unity-work").resolvedPath + "/Runtime/WorkRun.cs";

		/// <summary>Every sentence written in the code of the screens and the rules, also those that are rarely seen.</summary>
		[Test]
		public void Ukrainian_HasEverySentenceOfTheCode()
		{
			var missing = new List<string>();
			foreach (var file in new[] { "Screens/GameScreens.cs", "Screens/Panels.cs", "Screens/PlayScreen.cs", "Play/Jobs.cs", "Screens/PagePanel.cs", "Screens/JournalPanel.cs", "Screens/StockPanel.cs", "Screens/RecipesPanel.cs", "Screens/ReceiptsPanel.cs", "Screens/TeamPanel.cs", "Screens/BillsPanel.cs", "Screens/MenuPanel.cs", "Screens/PlacePanel.cs", "Screens/EquipmentPanel.cs", "Screens/GoalsPanel.cs", "Screens/RoomPanel.cs", "Screens/WorksCard.cs", "Screens/SoftwareShelf.cs", "Texts/JournalTexts.cs", "Screens/BrandPanel.cs", "Screens/InvestorsPanel.cs", "Business/Subscription.cs", "Business/Renovation.cs", "Business/Brand.cs", "Business/Investors.cs", "Shop/WorksView.cs", "Shop/BrandView.cs", "Screens/RoleDevices.cs", "Play/Visits.cs", "Play/Orders.cs", "Business/Ordering.cs", "Texts/VisitTexts.cs", "Screens/TillPad.cs", "Screens/ServicePanel.cs", "Screens/ServiceSigns.cs", "Business/Visit.cs", "Shop/RoomLibrary.cs", "Shop/CoffeeShopGame.cs", "Business/Rooms.cs", "Business/Finance.cs", "Business/Company.cs", "Business/Outside.cs", "Business/Guests.cs", "Texts/OutsideTexts.cs", "Business/Equipment.cs", "Business/Locations.cs", "Business/Menu.cs", "Business/OwnItems.cs", "Business/PostPlan.cs", "Business/Calendar.cs", "Screens/PostsPanel.cs", "Screens/DashboardPanel.cs", "Business/Staff.cs", "Business/Bills.cs", "Business/Receipts.cs", "Texts/GoodsTexts.cs", "Business/Stock.cs", "Shop/StaffView.cs", "Play/Mentor.cs", "Business/Learning.cs", WorkRun })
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
		public void ReasonOfClosing_IsTranslatedFromAnOldSave()
		{
			Say.Use(Language.Ukrainian);
			var text = ShopTexts.Reason("The shop ran out of money on day 12 and closed. Cut the costs and open again: working alone always pays the rent.", new Business(new BusinessState()));
			StringAssert.StartsWith("12/03/2027 ", text);
			Assert.IsNull(ShopTexts.Reason(null, new Business(new BusinessState())));
		}
	}
}

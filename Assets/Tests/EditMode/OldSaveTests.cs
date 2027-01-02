using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using ITKamianets.Engine.Save;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>
	/// A business of version 0.2.0 opens in every later version, and moving code between classes and packages changes no number.
	/// <c>company-0.2.0.json</c> is a save of 0.2.0: never make it again. <c>company-after.json</c> is the same company 60 days later.
	/// When the rules are changed on purpose, make only the second one again: run the test with <c>COFFEE_SHOP_WRITE_AFTER=1</c>.
	/// </summary>
	public sealed class OldSaveTests
	{
		const int Days = 60;

		static string Folder([CallerFilePath] string file = "") => Path.Combine(Path.GetDirectoryName(file), "Saves");
		static string Old => Path.Combine(Folder(), "company-0.2.0.json");
		static string After => Path.Combine(Folder(), "company-after.json");

		static string Json(CompanyState state) => JsonConvert.SerializeObject(state, Formatting.Indented).Replace("\r\n", "\n");

		/// <summary>Through the files of the game, as it is on the device of a player.</summary>
		static CompanyState Load(string payload)
		{
			var folder = Path.Combine(Path.GetTempPath(), "coffee-shop-test-" + Guid.NewGuid().ToString("N"));
			try
			{
				Assert.AreEqual(SaveStatus.Ok, new SaveStore(BusinessSave.GameId, folder, true).Save("business", JObject.Parse(payload), 2));
				var save = new BusinessSave(folder);
				var state = save.LoadOrNew();
				Assert.IsTrue(save.CanWrite);
				return state;
			}
			finally
			{
				if (Directory.Exists(folder)) Directory.Delete(folder, true);
			}
		}

		static string Later(CompanyState state)
		{
			var company = new Company(state);
			for (var day = 0; day < Days; day++) company.Advance(Business.DayTicks);
			return Json(company.State);
		}

		[Test]
		public void SaveOf020_KeepsEverything()
		{
			var old = JObject.Parse(File.ReadAllText(Old));
			var now = JObject.Parse(Json(Load(old.ToString())));
			// A later version may add fields. It may not lose or change one.
			foreach (var value in old.Descendants().OfType<JValue>())
			{
				var kept = now.SelectToken(value.Path);
				Assert.IsNotNull(kept, value.Path + " is lost");
				Assert.IsTrue(JToken.DeepEquals(value, kept), value.Path + " was " + value + " and is " + kept);
			}
		}

		[Test]
		public void SaveOf020_GoesOnTheSame()
		{
			var later = Later(Load(File.ReadAllText(Old)));
			if (Environment.GetEnvironmentVariable("COFFEE_SHOP_WRITE_AFTER") == "1") File.WriteAllText(After, later);
			var expected = File.ReadAllText(After).Replace("\r\n", "\n").Split('\n');
			var lines = later.Split('\n');
			for (var i = 0; i < Math.Min(expected.Length, lines.Length); i++)
				Assert.AreEqual(expected[i], lines[i], "line " + (i + 1));
			Assert.AreEqual(expected.Length, lines.Length);
		}
	}
}

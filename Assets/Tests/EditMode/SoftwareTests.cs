using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System;
using ITKamianets.Engine.SimUi;
using NUnit.Framework;
using UnityEngine;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>What every software of the game has to keep to. Whoever adds one runs these first.</summary>
	public sealed class SoftwareTests
	{
		static readonly string Folder = Path.Combine(Application.dataPath, "Scripts", "Software");
		static readonly string[] Parts = Catalog.SoftwareList.Select(s => s.Id).ToArray();

		static IEnumerable<GameSoftware> All() => SoftwareLibrary.All;
		static IEnumerable<CrmSoftware> Programs() => SoftwareLibrary.Crm;

		static string FolderOf(GameSoftware software) =>
			Directory.GetDirectories(Folder).SingleOrDefault(folder => Directory.GetFiles(folder, "*.cs").Any(file => Regex.IsMatch(File.ReadAllText(file), "class " + software.GetType().Name + "\\b")));

		static bool IsUkrainian(GameSoftware software, string text) => software.Ukrainian.ContainsKey(text) || Ukrainian.Texts.ContainsKey(text);

		[Test]
		public void Library_HasEverySoftwareOnce()
		{
			var written = typeof(GameSoftware).Assembly.GetTypes().Where(type => typeof(GameSoftware).IsAssignableFrom(type) && !type.IsAbstract);
			CollectionAssert.AreEquivalent(written, All().Select(s => s.GetType()), "Add the class to SoftwareLibrary");
			CollectionAssert.AllItemsAreUnique(All().Select(s => s.Id));
			Assert.AreEqual(All().Count(), Directory.GetDirectories(Folder).Length, "One folder for each software");
		}

		[TestCaseSource(nameof(All))]
		public void Software_IsWholeAndInItsOwnFolder(GameSoftware software)
		{
			StringAssert.IsMatch("^[a-z0-9]+(-[a-z0-9]+)*$", software.Id);
			StringAssert.StartsWith("https://", software.Site);
			var folder = FolderOf(software);
			Assert.IsNotNull(folder, "The class stands in a folder of its own");
			Assert.IsTrue(File.Exists(Path.Combine(folder, "Resources", software.Logo + ".png")), "The logo is Resources/" + software.Logo + ".png in the folder of the software");
			var logo = Resources.Load<Texture2D>(software.Logo);
			Assert.AreEqual(logo.width, logo.height, "The logo is square");
			foreach (var text in new[] { software.Name, software.Kind, software.About })
			{
				Assert.IsNotEmpty(text);
				Assert.IsTrue(IsUkrainian(software, text), "Not in Ukrainian: " + text);
			}
			Assert.LessOrEqual(software.Name.Length, 20);
			Assert.LessOrEqual(software.Kind.Length, 50);
			Assert.LessOrEqual(software.About.Length, 110);
			foreach (var text in software.Ukrainian) Assert.IsFalse((text.Key + text.Value).Contains("\u2014"), text.Key);
		}

		[TestCaseSource(nameof(All))]
		public void Software_IsTranslated(GameSoftware software)
		{
			foreach (var file in Directory.GetFiles(FolderOf(software), "*.cs", SearchOption.AllDirectories))
			{
				if (file.EndsWith("Texts.cs")) continue;
				foreach (Match match in Regex.Matches(File.ReadAllText(file), "\"((?:[^\"\\\\\r\n]|\\\\.)*)\""))
				{
					var text = Regex.Unescape(match.Groups[1].Value);
					if (Regex.IsMatch(text, "^([A-Z]|\\{0\\}).*[a-z].* ")) Assert.IsTrue(IsUkrainian(software, text), "Not in Ukrainian: " + text);
				}
			}
		}

		/// <summary>The words of the game have one translation, whatever a software brings.</summary>
		[TestCaseSource(nameof(All))]
		public void Software_ChangesNoWordOfTheGame(GameSoftware software)
		{
			foreach (var text in software.Ukrainian) Assert.AreEqual(text.Value, Ukrainian.Texts[text.Key], text.Key);
		}

		/// <summary>The settings tell where the roles of the game come from. That stays true when people are found with another service.</summary>
		const string Source = "(Roles come from|Ролі взято з) EduDB: edudb\\.webart\\.work";

		/// <summary>The game asks the library. A name in its code would be wrong as soon as the player chooses another one.</summary>
		[Test]
		public void Game_NamesNoSoftware()
		{
			var names = string.Join("|", All().SelectMany(s => new[] { s.Name, s.Id }).Select(Regex.Escape));
			foreach (var file in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories))
			{
				// The photo tour is for the owner of the game, and never released.
				if (file.StartsWith(Folder) || file.EndsWith("PhotoTour.cs")) continue;
				foreach (Match match in Regex.Matches(File.ReadAllText(file), "\"(?:[^\"\\\\\r\n]|\\\\.)*\""))
					Assert.IsFalse(Regex.IsMatch(Regex.Replace(match.Value, Source, ""), "\\b(" + names + ")\\b"), Path.GetFileName(file) + ": " + match.Value);
			}
		}

		[TestCaseSource(nameof(Programs))]
		public void Crm_HasGoodPlans(CrmSoftware crm)
		{
			CollectionAssert.AllItemsAreUnique(SoftwareLibrary.Crm.SelectMany(c => c.Plans).Select(p => p.Id), "Begin the ids of the plans with the id of the software");
			Assert.That(crm.Plans.Count, Is.InRange(1, 3));
			Assert.AreEqual(0, crm.FreePlan.MonthFee, "The first plan is what is left when nobody pays");
			Assert.IsNotNull(crm.PlanWith(SoftwareIds.Pos), "One of the plans has a till");
			for (var i = 0; i < crm.Plans.Count; i++)
			{
				var plan = crm.Plans[i];
				CollectionAssert.IsSubsetOf(plan.Parts, Parts, plan.Id);
				CollectionAssert.AllItemsAreUnique(plan.Parts);
				Assert.IsTrue(IsUkrainian(crm, plan.Name) && IsUkrainian(crm, plan.Adds), "Not in Ukrainian: " + plan.Id);
				Assert.LessOrEqual(plan.Adds.Length, 80);
				if (i == 0) continue;
				Assert.Greater(plan.MonthFee, crm.Plans[i - 1].MonthFee);
				CollectionAssert.IsSubsetOf(crm.Plans[i - 1].Parts, plan.Parts, "A dearer plan has everything of the cheaper one");
			}
		}

		[TestCaseSource(nameof(Programs))]
		public void Crm_HasColoursThatCanBeRead(CrmSoftware crm)
		{
			static double Light(Color colour)
			{
				double Part(float value) => value <= 0.03928f ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
				return 0.2126 * Part(colour.r) + 0.7152 * Part(colour.g) + 0.0722 * Part(colour.b);
			}
			static double Contrast(Color a, Color b) => (Math.Max(Light(a), Light(b)) + 0.05) / (Math.Min(Light(a), Light(b)) + 0.05);
			var look = crm.Theme;
			Assert.GreaterOrEqual(Contrast(look.Primary, Color.white), 4.5, "White letters on Primary");
			Assert.GreaterOrEqual(Contrast(look.Danger, Color.white), 4.5, "White letters on Danger");
			Assert.GreaterOrEqual(Contrast(look.Ink, look.Back), 4.5, "Ink on Back");
			Assert.GreaterOrEqual(Contrast(look.PrimaryDark, look.Pale), 4.5, "PrimaryDark on Pale");
			Assert.GreaterOrEqual(Contrast(look.Muted, look.Back), 4, "Muted on Back");
		}

		[TestCaseSource(nameof(Programs))]
		public void Crm_RunsAShopOnEveryPlan(CrmSoftware crm)
		{
			foreach (var plan in crm.Plans)
			{
				var business = Shop(plan.Id);
				business.Advance(Business.DayTicks * 40);
				Assert.AreEqual(plan.Id, business.State.ProgramPlan);
				Assert.AreSame(crm, business.Program);
				CollectionAssert.AreEquivalent(plan.Parts, business.State.Software);
				Assert.Greater(business.State.Total.Served, 500, plan.Id);
			}
		}

		[Test]
		public void Interiors_KnowTheirProjects()
		{
			foreach (var software in SoftwareLibrary.Interiors)
			{
				Assert.IsNull(software.FindId(null), software.Id);
				Assert.IsNull(software.FindId("hello"), software.Id);
				Assert.IsTrue(IsUkrainian(software, software.Hint));
				foreach (var (name, project) in software.Templates)
				{
					Assert.IsTrue(IsUkrainian(software, name), name);
					if (project.Length > 0) Assert.AreEqual(project, software.FindId(project));
				}
				Assert.IsTrue(software.ReadyTemplates().TrueForAll(template => template.Project.Length > 0), "A room that cannot be opened is shown");
				var id = RoomInterior.IdOf("abc", software);
				Assert.AreEqual("abc", RoomInterior.ProjectOf(id));
				Assert.AreSame(software, RoomInterior.SoftwareOf(id));
			}
			Assert.IsNull(RoomInterior.SoftwareOf(InteriorIds.Cozy));
		}

		[Test]
		public void Hiring_HasPeople()
		{
			var business = new Business(new BusinessState());
			foreach (var service in SoftwareLibrary.Hiring) Assert.IsTrue(Catalog.Roles.Any(role => business.Candidates(role.Id, service).Count > 0), service.Id);
		}

		// ---- Choosing between two ----

		static Business Shop(string plan)
		{
			var business = new Business(new BusinessState { Cash = 1_000_000 });
			business.UseInterior(InteriorIds.Cozy);
			Assert.IsNull(business.ChoosePlan(plan));
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier }) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		[Test]
		public void AnotherCrm_BeginsWhenThePaidMonthIsOver()
		{
			using (SoftwareLibrary.With(new SampleCrm()))
			{
				var business = Shop(PlanIds.Start);
				var cash = business.State.Cash;
				Assert.IsTrue(business.PlanWaits(SampleCrm.Full), "Also a dearer one: the month here is paid");
				Assert.IsNull(business.ChoosePlan(SampleCrm.Full));
				Assert.AreEqual(cash, business.State.Cash, "Nothing to pay today");
				Assert.IsInstanceOf<WaiterCloud>(business.Program);
				business.Advance(Business.DayTicks * (Business.MonthDays + 1));
				Assert.IsInstanceOf<SampleCrm>(business.Program);
				Assert.IsTrue(business.PlanIsPaid);
				Assert.AreEqual(2000.0 / Business.MonthDays, business.SoftwarePerDay, 0.001);
				Assert.IsTrue(business.HasSoftware(SoftwareIds.Accounting));
				// Nobody pays: the free plan of the program that is used now stays, not the one of another.
				business.State.Cash = -100_000;
				for (var day = 0; day < 45 && business.State.ProgramPlan == SampleCrm.Full; day++)
				{
					business.State.Cash = Math.Min(business.State.Cash, -100_000);
					business.State.Open = true;
					business.Advance(Business.DayTicks);
				}
				Assert.AreEqual(SampleCrm.Nothing, business.State.ProgramPlan);
			}
		}

		[Test]
		public void AnotherCrm_BeginsAtOnceFromAFreePlan()
		{
			using (SoftwareLibrary.With(new SampleCrm()))
			{
				var business = Shop(PlanIds.Free);
				var cash = business.State.Cash;
				Assert.IsNull(business.ChoosePlan(SampleCrm.Full));
				Assert.IsInstanceOf<SampleCrm>(business.Program);
				Assert.AreEqual(cash - 2000, business.State.Cash, 0.01);
			}
		}

		[Test]
		public void ACrmThatLeftTheGame_LeavesAShopWithoutAPlan()
		{
			BusinessState state;
			using (SoftwareLibrary.With(new SampleCrm())) state = Shop(SampleCrm.Full).State;
			var business = new Business(state);
			Assert.IsNull(business.ProgramPlan);
			Assert.IsInstanceOf<WaiterCloud>(business.Program);
			CollectionAssert.IsEmpty(business.State.Software, "Nobody pays for its parts");
			Assert.IsFalse(business.HasSoftware(SoftwareIds.Pos));
			business.Advance(Business.DayTicks * 3);
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			Assert.IsTrue(business.HasSoftware(SoftwareIds.Pos));
		}

		[Test]
		public void APlanThatWaitedForACrmThatLeft_CanBeChosenAtOnce()
		{
			BusinessState state;
			using (SoftwareLibrary.With(new SampleCrm()))
			{
				var before = Shop(SampleCrm.Full);
				Assert.IsNull(before.ChoosePlan(PlanIds.Start));
				Assert.AreEqual(PlanIds.Start, before.State.NextPlan);
				state = before.State;
			}
			var business = new Business(state);
			Assert.IsNull(business.PlanAfter);
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			Assert.AreEqual(PlanIds.Start, business.State.ProgramPlan);
		}

		[Test]
		public void AnotherService_HasOtherPeople()
		{
			var business = new Business(new BusinessState());
			var before = business.Candidates(RoleIds.Barista).Select(p => p.Id).ToArray();
			var sample = new SampleService();
			using (SoftwareLibrary.With(sample))
			{
				business.Prefer(sample);
				Assert.AreSame(sample, business.PeopleFrom);
				var there = business.Candidates(RoleIds.Barista);
				Assert.AreEqual(3, there.Count);
				CollectionAssert.IsEmpty(there.Select(p => p.Id).Intersect(before));
				CollectionAssert.AreEqual(there.Select(p => p.Id + p.Name + p.Skill), business.Candidates(RoleIds.Barista).Select(p => p.Id + p.Name + p.Skill), "The same day shows the same people");
				CollectionAssert.IsEmpty(business.Candidates(RoleIds.Chef));
				Assert.IsNull(business.Hire(there[0]));
			}
			// The service left the game, and the person stays.
			CollectionAssert.AreEqual(before, business.Candidates(RoleIds.Barista).Select(p => p.Id));
			Assert.AreEqual(1, business.Count(RoleIds.Barista));
		}

		/// <summary>The number made from this id is zero, like the one of the first service.</summary>
		[Test]
		public void AServiceWithAnyId_HasItsOwnPeople()
		{
			var sample = new SampleService("service-521773");
			Assert.AreEqual(0UL, ITKamianets.Engine.Service.Chance.Hash(sample.Id));
			var business = new Business(new BusinessState());
			using (SoftwareLibrary.With(sample))
				CollectionAssert.IsEmpty(business.Candidates(RoleIds.Barista, sample).Select(p => p.Id).Intersect(business.Candidates(RoleIds.Barista).Select(p => p.Id)));
		}

		[Test]
		public void ARoomOfAProgramThatLeftTheGame_IsLost()
		{
			var id = RoomInterior.IdOf("abc");
			Assert.IsFalse(RoomInterior.IsLost(id));
			Assert.IsFalse(RoomInterior.IsLost(id + RoomInterior.NewMark));
			Assert.IsTrue(RoomInterior.IsLost("removed:abc"));
			Assert.IsFalse(RoomInterior.IsLost(InteriorIds.Cozy));
			Assert.IsFalse(RoomInterior.IsLost(null));
		}

		sealed class SampleCrm : CrmSoftware
		{
			public const string Nothing = "sample-crm-free", Full = "sample-crm-full";
			public override string Id => "sample-crm";
			public override string Name => "Sample CRM";
			public override string Kind => "For tests";
			public override string About => "For tests";
			public override string Site => "https://example.com";
			public override IReadOnlyDictionary<string, string> Ukrainian { get; } = new Dictionary<string, string>();
			public override CrmTheme Theme { get; } = new CrmTheme();
			public override IReadOnlyList<Plan> Plans { get; } = new[]
			{
				new Plan { Id = Nothing, Name = "Nothing", Adds = "", Parts = new string[0] },
				new Plan { Id = Full, Name = "Full", Adds = "", MonthFee = 2000, Parts = Parts },
			};
		}

		sealed class SampleService : HiringSoftware
		{
			readonly string _id;
			public SampleService(string id = "sample-jobs") => _id = id;
			public override string Id => _id;
			public override string Name => "Sample jobs";
			public override string Kind => "For tests";
			public override string About => "For tests";
			public override string Site => "https://example.com";
			public override IReadOnlyDictionary<string, string> Ukrainian { get; } = new Dictionary<string, string>();
			public override bool Knows(string roleId) => roleId != RoleIds.Chef;
		}
	}
}

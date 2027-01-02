using System;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class StaffTests
	{
		static Business NewShop(params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.UseInterior(InteriorIds.Cozy);
			Assert.IsNull(business.ChoosePlan(PlanIds.Pro));
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static readonly string[] Front = { RoleIds.Barista, RoleIds.Cashier };

		static int Halves(Employee employee)
		{
			var count = 0;
			for (var slot = 0; slot < Business.WeekSlots; slot++) count += employee.Week >> slot & 1;
			return count;
		}

		static int DaysOff(Employee employee) => Enumerable.Range(0, 7).Count(d => (employee.Week >> d * 2 & 3) == 0);

		[Test]
		public void TwoPeople_CoverTheWeekAndHaveDaysOff()
		{
			var business = NewShop(RoleIds.Barista);
			business.Advance(1);
			var team = business.State.Team;
			Assert.AreEqual(2, team.Count);
			for (var slot = 0; slot < Business.WeekSlots; slot++) Assert.IsTrue(team.Any(e => (e.Week >> slot & 1) != 0), "Nobody in shift " + slot);
			foreach (var person in team)
			{
				Assert.AreEqual(7, Halves(person));
				Assert.AreEqual(2, DaysOff(person));
				Assert.LessOrEqual(business.HoursOf(person), Business.NormalHours, "The shift planner saves the overtime");
			}
			business.State.Software.Remove(SoftwareIds.Shifts);
			Assert.AreEqual(2, business.OvertimeOf(team[0]), 0.001);
		}

		[Test]
		public void FullPlaces_AreNeverTooFull()
		{
			var business = NewShop();
			business.ChooseTaxGroup(3);
			foreach (var role in Catalog.Roles)
				for (var i = 0; i < Business.TeamLimit(role); i++) Crew.One(business, role.Id);
			business.Advance(1);
			foreach (var role in Catalog.Roles)
				for (var slot = 0; slot < Business.WeekSlots; slot++)
					Assert.LessOrEqual(business.State.Team.Count(e => e.RoleId == role.Id && (e.Week >> slot & 1) != 0), role.Limit, role.Id + " " + slot);
			foreach (var person in business.State.Team) Assert.GreaterOrEqual(DaysOff(person), 2);
		}

		[Test]
		public void Sick_StayAtHomeAndAColleagueStepsIn()
		{
			var business = NewShop(Front);
			business.State.Software.Remove(SoftwareIds.Loyalty);
			var sick = 0;
			var covered = 0;
			for (var day = 0; day < 200; day++)
			{
				business.Advance(Business.OpenTicks / 4);
				foreach (var person in business.State.Team)
				{
					if (person.SickUntil < business.Day) continue;
					sick++;
					Assert.IsFalse(business.IsHere(person));
					if (business.Here(person.RoleId) > 0) covered++;
				}
				business.Advance(Business.DayTicks - Business.OpenTicks / 4);
			}
			Assert.That(sick, Is.InRange(5, 80));
			Assert.Greater(covered, sick / 2);
			Assert.Greater(business.State.Journal.LastId, 0);
		}

		[Test]
		public void Wages_AreWhatTheShiftsCostAndPaidTwiceAMonth()
		{
			var business = NewShop(Front);
			business.State.Software.Remove(SoftwareIds.Shifts);
			business.State.CareForTeam = false;
			var expected = 0.0;
			var paid = 0;
			for (var day = 1; day <= 60; day++)
			{
				var owed = business.State.WagesOwed;
				for (var half = 0; half < 2; half++)
				{
					business.Advance(1);
					foreach (var person in business.State.Team.Where(business.IsHere))
					{
						var hours = business.HoursOf(person);
						expected += person.DayWage / 2.0 * (1 + Math.Max(0, hours - 40) / hours);
					}
					business.Advance(Business.HalfTicks - 1);
				}
				if (business.State.WagesOwed < owed)
				{
					paid++;
					Assert.AreEqual(0, day % 15);
					Assert.AreEqual(0, business.State.WagesOwed);
				}
				business.Advance(Business.NightTicks);
			}
			Assert.AreEqual(4, paid);
			Assert.AreEqual(expected, business.State.Total.Wages, 1);
		}

		[Test]
		public void WellTreatedTeam_StaysAndGrows()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager);
			var before = business.State.Team.ToDictionary(e => e.Id, e => e.Skill);
			business.Advance(Business.DayTicks * 120);
			foreach (var id in before.Keys)
			{
				var person = business.State.Team.Find(e => e.Id == id);
				Assert.IsNotNull(person, "Somebody left");
				Assert.Greater(person.Skill, before[id]);
				Assert.LessOrEqual(person.Skill, Business.BestSkill);
				Assert.Greater(person.Mood, 0.6);
			}
		}

		[Test]
		public void BadlyTreatedTeam_LeavesOneByOne()
		{
			var business = NewShop(Front);
			foreach (var person in business.State.Team.ToList())
			{
				person.DayWage /= 2;
				for (var slot = 0; slot < Business.WeekSlots; slot++) business.SetShift(person.Id, slot, true);
			}
			business.State.CareForTeam = false;
			var team = business.State.Team.Count;
			for (var i = 0; i < 4; i++)
			{
				var count = business.State.Team.Count;
				business.Advance(Business.DayTicks * 30);
				Assert.LessOrEqual(count - business.State.Team.Count, 1, "At most one person in 30 days");
			}
			Assert.Less(business.State.Team.Count, team);
		}

		[Test]
		public void WhoLeaves_IsReplacedByItself()
		{
			var business = NewShop(Front);
			foreach (var person in business.State.Team) person.Mood = 0.05;
			var ids = business.State.Team.Select(e => e.Id).ToList();
			for (var day = 0; day < 40; day++)
			{
				business.Advance(Business.DayTicks);
				Assert.GreaterOrEqual(business.State.Team.Count, 4);
			}
			Assert.IsTrue(ids.Any(id => !business.State.Team.Exists(e => e.Id == id)), "Somebody left");
			Assert.AreEqual(4, business.State.Team.Count);
		}

		[Test]
		public void Raise_IsAskedForAndHelps()
		{
			var business = NewShop(RoleIds.Barista);
			business.State.CareForTeam = false;
			var person = business.State.Team[0];
			person.Skill = 1.2;
			person.DayWage = 900;
			Assert.IsTrue(Business.WantsRaise(person));
			var mood = person.Mood;
			Assert.IsTrue(business.Raise(person.Id));
			Assert.Greater(person.Mood, mood);
			Assert.IsFalse(business.Raise(person.Id));
			person.DayWage = 900;
			business.State.CareForTeam = true;
			business.Advance(Business.DayTicks * 20);
			Assert.IsFalse(Business.WantsRaise(person));
		}

		[Test]
		public void OwnPlan_IsRepeatedEveryWeek()
		{
			var business = NewShop(RoleIds.Barista);
			var person = business.State.Team[0];
			business.PlanByItself();
			var free = Enumerable.Range(0, Business.WeekSlots).First(s => (person.Shifts >> s & 1) == 0);
			Assert.IsTrue(business.SetShift(person.Id, free, true));
			Assert.IsTrue(business.OwnPlan);
			var mine = person.Shifts;
			business.Advance(Business.DayTicks * 15);
			Assert.AreEqual(mine, person.Shifts);
			business.PlanByItself();
			Assert.AreNotEqual(mine, person.Shifts);
		}

		[Test]
		public void NewPerson_ComesOnTheirDayAndIsSlowerAtFirst()
		{
			var business = NewShop(RoleIds.Barista);
			var next = business.Candidates(RoleIds.Barista)[0];
			Assert.Greater(next.StartDay, business.Day);
			Assert.LessOrEqual(next.StartDay, business.Day + 5);
			Assert.IsNull(business.Hire(next));
			while (business.Day < next.StartDay)
			{
				business.Advance(50);
				if (business.Day < next.StartDay) Assert.IsFalse(business.IsHere(next));
			}
			business.Advance(Business.DayTicks * 7);
			Assert.Greater(next.DaysWorked, 0);
		}

		[Test]
		public void OldSave_PutsEverybodyIntoAPlan()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager);
			business.Advance(Business.DayTicks * 5 + 333);
			var json = Newtonsoft.Json.Linq.JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "OwnPlan", "CareForTeam", "PlannedWeek", "StaffDay", "LastLeaver", "WagesOwed" }) Assert.IsTrue(json.Remove(name), name);
			foreach (var person in json["Team"].Cast<Newtonsoft.Json.Linq.JObject>())
				foreach (var name in new[] { "Shifts", "Week", "Mood", "HiredDay", "StartDay", "DaysWorked", "SickUntil", "LeavingDay", "AskedDay" }) Assert.IsTrue(person.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			foreach (var person in old.State.Team) Assert.AreNotEqual(0, person.Week, person.RoleId);
			Assert.Greater(old.PeopleHere, 1);
			old.Advance(Business.DayTicks * 10);
			Assert.IsTrue(old.State.Open);
		}

		[Test]
		public void TimeAway_GivesTheSameTeam()
		{
			var watched = NewShop(Catalog.Roles.Select(r => r.Id).ToArray());
			watched.State.Team[0].Mood = 0.1;
			watched.Advance(Business.DayTicks * 2 + 395);
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Business.DayTicks * 40);
			for (var i = 0; i < Business.DayTicks * 40 / 11; i++) watched.Advance(11);
			watched.Advance(Business.DayTicks * 40 % 11);
			Assert.AreEqual(JsonConvert.SerializeObject(away.State), JsonConvert.SerializeObject(watched.State));
		}
	}
}

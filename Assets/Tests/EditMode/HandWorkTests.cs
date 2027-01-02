using System.Linq;
using ITKamianets.Engine.Work;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The player's own work: the rules of what it brings, and the tasks of every role.</summary>
	public sealed class HandWorkTests
	{
		static Business NewShop(params string[] team)
		{
			var business = new Business(new BusinessState());
			business.ChoosePlan(PlanIds.Start);
			business.UseInterior(InteriorIds.Cozy);
			business.OpenShop();
			foreach (var role in team) Crew.Hire(business, role);
			return business;
		}

		/// <summary>Plays tasks without a scene. Every press takes a second of the shop too.</summary>
		static void Play(RoleJob job, Business business, int tasks, bool well)
		{
			for (var i = 0; i < 60000 && job.Done < tasks; i++)
			{
				job.Update(0.02);
				if (i % 50 == 0) business.Advance(1);
				var step = job.Step;
				if (step == null) continue;
				if (job.Asking)
				{
					if (step.Kind == StepKind.Ask) job.Answer(well ? step.Question.Right : (step.Question.Right + 1) % step.Question.Options.Length);
					else if (step.Kind == StepKind.Enter)
					{
						foreach (var id in step.Wanted) job.Enter(id);
						if (!well) job.TakeBack(step.Wanted[0]);
						job.ConfirmEntered();
					}
					else
					{
						job.Pay(well ? step.Change : step.Change + 1);
						job.GiveChange();
					}
				}
				else if (job.Running)
				{
					if (step.Kind != StepKind.Wait && (well ? job.Progress >= (step.From + step.To) / 2 : job.Progress > 0)) job.Press(step.Spot);
				}
				else if (step.Kind == StepKind.Hold) job.Hold(0.1);
				else if (step.Kind == StepKind.Recipe) job.Press(step.Recipe.First(p => job.InBowl(p.Spot) < p.Count).Spot);
				else job.Press(step.Spot, well ? 1 : 0);
			}
		}

		[Test]
		public void EveryRole_HasWorkThatCanBeDoneWellAndBadly()
		{
			foreach (var role in Catalog.Roles)
				for (var seed = 1; seed <= 12; seed++)
				{
					var business = NewShop();
					Assert.IsNull(business.StartShift(role.Id));
					var good = Jobs.Create(role.Id, business, seed);
					Play(good, business, 3, true);
					Assert.AreEqual(3, good.Done, role.Id + ": " + good.Step?.Text + good.Waiting);
					Assert.Greater(good.AverageQuality, 0.99, role.Id);

					business = NewShop();
					business.StartShift(role.Id);
					var bad = Jobs.Create(role.Id, business, seed);
					Play(bad, business, 3, false);
					Assert.AreEqual(3, bad.Done, role.Id);
					Assert.Less(bad.AverageQuality, 0.75, role.Id);
				}
		}

		[Test]
		public void EveryRole_HasItsOwnWay()
		{
			var ways = Catalog.Roles.Select(role =>
			{
				var business = NewShop();
				business.StartShift(role.Id);
				var job = Jobs.Create(role.Id, business, 5);
				for (var i = 0; i < 2000 && job.Step == null; i++)
				{
					business.Advance(1);
					job.Update(0.02);
				}
				return string.Join(",", job.Steps.Select(s => s.Kind + "@" + s.Spot));
			}).ToList();
			Assert.AreEqual(Catalog.Roles.Count, ways.Distinct().Count());
		}

		[Test]
		public void Questions_HaveOneRightAnswer()
		{
			foreach (var role in Catalog.Roles)
				for (var seed = 1; seed <= 60; seed++)
				{
					var business = NewShop();
					business.StartShift(role.Id);
					var job = Jobs.Create(role.Id, business, seed);
					for (var i = 0; i < 2000 && job.Step == null; i++)
					{
						business.Advance(1);
						job.Update(0.02);
					}
					foreach (var step in job.Steps)
					{
						if (step.Kind == StepKind.Ask) CollectionAssert.AllItemsAreUnique(step.Question.Options, role.Id + ": " + step.Text);
						if (step.Kind == StepKind.Change) Assert.Greater(step.Change, 0);
						if (step.Kind == StepKind.Timing) Assert.IsTrue(step.From > 0.05 && step.To < 0.97, role.Id + ": " + step.Text);
					}
				}
		}

		[Test]
		public void HandMadeOrder_IsPaidOnceAndTheGuestLeavesTheQueue()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Barista);
			business.WantsOrder = true;
			while (business.MyOrder == null) business.Advance(1);
			var state = business.State;
			var (served, queue, sales, amount) = (state.Total.Served, state.Queue, state.Total.Sales, business.MyOrder.Amount);
			var result = business.FinishWork(1);
			Assert.AreEqual(served + 1, state.Total.Served);
			Assert.AreEqual(queue - 1, state.Queue);
			Assert.AreEqual(sales + amount + result.Tip, state.Total.Sales, 0.001);
			Assert.Greater(result.Tip, 0);
			Assert.IsNull(business.FinishWork(1), "Nobody is served twice");
		}

		[Test]
		public void Guests_AreNeverLostFromTheBooks()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			business.StartShift(RoleIds.Barista);
			for (var i = 0; i < 3000; i++)
			{
				business.WantsOrder = true;
				business.Advance(1);
				if (i % 9 == 0) business.FinishWork(0.7);
				var state = business.State;
				Assert.AreEqual(state.Total.Arrived, state.Total.Served + state.Total.Lost + state.Queue);
				Assert.IsTrue(business.MyOrder == null || state.Queue > 0);
			}
		}

		[Test]
		public void GoodWork_IsBetterThanOnlyManaging()
		{
			foreach (var role in Catalog.Roles)
			{
				// Four busy days with a small team; the player does a task every 25 minutes.
				double Cash(bool works, int from)
				{
					var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
					business.State.Cash = 100000;
					business.State.Rating = 3.5;
					business.State.Popularity = 0.6;
					business.State.Cleanliness = 0.6;
					business.State.Tick = Business.DayTicks * from;
					if (works) business.StartShift(role.Id);
					for (var i = 0; i < Business.DayTicks * 4; i++)
					{
						business.WantsOrder = works;
						business.Advance(1);
						if (!works || i % 25 != 24) continue;
						// One post a day; the rest of the time nobody makes more of them.
						if (role.Id == RoleIds.Marketing && i % Business.DayTicks == 124) business.Draft = new PostDraft { Subject = "Display", Text = SocialTexts.Posts[0].Right };
						business.FinishWork(1);
					}
					return business.Worth;
				}
				// Several starts: what goes wrong on one day must not decide.
				double Sum(bool works) => Enumerable.Range(0, 8).Sum(i => Cash(works, i * 7));
				TestContext.WriteLine($"{role.Id}: {(Sum(true) - Sum(false)) / 32:0} more a day");
				Assert.Greater(Sum(true), Sum(false), role.Id);
			}
		}

		[Test]
		public void PreparedWork_RunsOutTheSameAwayAsWatched()
		{
			Business Prepared()
			{
				var business = NewShop(RoleIds.Barista);
				foreach (var role in new[] { RoleIds.Marketing, RoleIds.Purchasing, RoleIds.Accountant, RoleIds.PastryCook })
				{
					business.StartShift(role);
					business.FinishWork(0.77);
				}
				business.EndShift();
				return business;
			}
			var away = Prepared();
			var watched = Prepared();
			Assert.Greater(away.State.SupplyMinutes, 0);
			away.Advance(1700);
			for (var i = 0; i < 1700; i++) watched.Advance(1);
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
			Assert.AreEqual(0, away.State.SupplyMinutes);
		}

		[Test]
		public void PreparedWork_HasALimit()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Purchasing);
			for (var i = 0; i < 50; i++) business.FinishWork(1);
			Assert.AreEqual(Business.MostMinutes, business.State.SupplyMinutes);
			business.StartShift(RoleIds.PastryCook);
			for (var i = 0; i < 50; i++) business.FinishWork(1);
			Assert.AreEqual(Business.MostDesserts, business.State.FreshDesserts);
		}

		[Test]
		public void Night_SendsThePlayersGuestHome()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Barista);
			var job = Jobs.Create(RoleIds.Barista, business, 3);
			var steps = false;
			for (var i = 0; i < Business.OpenTicks; i++)
			{
				business.Advance(1);
				job.Update(0.001);
				steps |= job.Step != null;
			}
			Assert.IsTrue(steps);
			Assert.IsTrue(business.IsNight);
			job.Update(0.001);
			job.Update(0.001);
			Assert.IsNull(business.MyOrder);
			Assert.IsNull(job.Step);
			StringAssert.Contains("Night", job.Waiting);
		}

		[Test]
		public void OldSave_LoadsWithoutPreparedWork()
		{
			var json = Newtonsoft.Json.Linq.JObject.FromObject(NewShop().State);
			foreach (var name in new[] { "FreshDesserts", "AdMinutes", "SupplyMinutes", "BookMinutes", "Learned", "Shown" }) json.Remove(name);
			var state = json.ToObject<BusinessState>();
			Assert.AreEqual(0, state.SupplyMinutes);
			Assert.IsFalse(new Business(state).WasShown(RoleIds.Barista));
			Assert.IsTrue(state.Open);
		}

		[Test]
		public void Help_GetsLessWithEveryGoodTask()
		{
			foreach (var skill in Learning.Skills)
			{
				var business = NewShop();
				business.StartShift(skill.RoleId);
				var seen = new System.Collections.Generic.List<Help>();
				for (var i = 0; i < skill.Needed; i++)
				{
					seen.Add(business.HelpWith(skill));
					Finish(business, 0.3, skill);
					Assert.AreEqual(i, business.Learned(skill), "Bad work teaches nothing: " + skill.Id);
					Assert.AreEqual(i == skill.Needed - 1, Finish(business, 0.9, skill).Mastered, skill.Id);
				}
				CollectionAssert.IsOrdered(seen);
				Assert.AreEqual(Help.Tell, seen[0]);
				CollectionAssert.Contains(seen, Help.Check);
				Assert.AreEqual(Help.Alone, business.HelpWith(skill), skill.Id);
				Assert.IsFalse(Finish(business, 1, skill).Mastered, "Learned once");
				Assert.AreEqual(skill.Needed, business.Learned(skill));
				Assert.AreEqual(business.ToLearn(skill.RoleId).Count() == 1, business.KnowsAll(skill.RoleId));
			}
		}

		static WorkResult Finish(Business business, double quality, Skill skill)
		{
			for (var i = 0; i < 5000 && business.MyOrder == null && business.TableOrder == null && (skill.RoleId == RoleIds.Barista || skill.RoleId == RoleIds.Cashier || skill.RoleId == RoleIds.Waiter || skill.RoleId == RoleIds.Chef); i++)
			{
				business.WantsOrder = true;
				business.Advance(1);
			}
			return business.FinishWork(quality, skill);
		}

		[Test]
		public void TenLattes_TeachOnlyLatte()
		{
			var latte = Learning.Find(RoleIds.Barista, "Latte");
			Assert.AreEqual(10, latte.Needed);
			var business = NewShop();
			business.StartShift(RoleIds.Barista);
			for (var i = 0; i < 10; i++) Finish(business, 1, latte);
			Assert.AreEqual(Help.Alone, business.HelpWith(latte));
			Assert.AreEqual(Help.Tell, business.HelpWith(Learning.Find(RoleIds.Barista, "Tea")));
		}

		[Test]
		public void EveryStep_HasATipAndEveryTaskASkill()
		{
			var skills = new System.Collections.Generic.HashSet<Skill>();
			foreach (var role in Catalog.Roles)
				for (var seed = 1; seed <= 80; seed++)
				{
					var business = NewShop();
					// Everything that can be learned is on the menu, and its goods have come.
					foreach (var line in business.Menu) business.SetOnMenu(line.Id, true);
					business.Advance(Business.DayTicks * 2);
					business.State.CustomerNumber = seed * 13;
					business.StartShift(role.Id);
					var job = Jobs.Create(role.Id, business, seed);
					for (var i = 0; i < 2000 && job.Step == null; i++)
					{
						business.Advance(1);
						job.Update(0.02);
					}
					Assert.AreEqual(role.Id, job.Skill?.RoleId);
					skills.Add(job.Skill);
					foreach (var step in job.Steps) Assert.IsFalse(string.IsNullOrEmpty(step.Tip), role.Id + ": " + step.Text);
				}
			CollectionAssert.AreEquivalent(Learning.Skills, skills);
		}

		[Test]
		public void Showing_HappensOnceAndTeachesNothingByItself()
		{
			foreach (var role in Catalog.Roles)
			{
				var business = NewShop();
				business.StartShift(role.Id);
				var job = Jobs.Create(role.Id, business, 4);
				job.CanBeShown = true;
				var shown = 0;
				job.Finished += result => shown += result.Shown ? 1 : 0;
				Play(job, business, 1, true);
				Assert.AreEqual(1, shown, role.Id);
				Assert.IsTrue(business.WasShown(role.Id));
				Assert.AreEqual(1, business.State.Learned.Values.Sum(), "Only the player's own task counts: " + role.Id);
			}
		}

		[Test]
		public void Learned_IsSaved()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Cleaner);
			var skill = Learning.Of(RoleIds.Cleaner).First();
			business.FinishWork(1, skill);
			business.MarkShown(RoleIds.Cleaner);
			var again = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(business.State)));
			Assert.AreEqual(1, again.Learned(skill));
			Assert.IsTrue(again.WasShown(RoleIds.Cleaner));
		}

		[Test]
		public void ClosedShop_HasNoShift()
		{
			var business = NewShop();
			business.StartShift(RoleIds.Cleaner);
			business.CloseShop();
			Assert.IsNull(business.ShiftRole);
			Assert.IsNotNull(business.StartShift(RoleIds.Cleaner));
		}
	}
}

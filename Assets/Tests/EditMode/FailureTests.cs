using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>What goes wrong, what it costs, and what the programs of the shop write down.</summary>
	public sealed class FailureTests
	{
		sealed class Watcher : IBusinessListener
		{
			public readonly List<Activity> Failures = new List<Activity>();
			public readonly List<bool> Recorded = new List<bool>();
			public int Unpaid, Refunds;
			public void CustomerJoined() { }
			public void CustomerLost() { }
			public void CustomerServed(Sale sale)
			{
				if (sale.Unpaid) Unpaid++;
				if (sale.Refund) Refunds++;
			}
			public void CustomerLeft(bool mine, Review review) { }
			public void ReviewWritten(Review review) { }
			public void Posted(SocialPost post) { }
			public void Failed(Activity activity, bool recorded)
			{
				Failures.Add(activity);
				Recorded.Add(recorded);
			}
			public void Delivered(ITKamianets.Engine.Stock.Delivery delivery) { }
			public void DayEnded(Ledger day) { }
			public void Happened(Activity activity) { }
			public void ShopClosed(string reason) { }
		}

		static Business NewShop(bool allSoftware, params string[] team)
		{
			var business = new Business(new BusinessState { Cash = 500000 });
			business.ChoosePlan(PlanIds.Start);
			business.UseInterior(InteriorIds.Cozy);
			if (allSoftware) business.ChoosePlan(PlanIds.Pro);
			business.OpenShop();
			foreach (var role in team) Crew.Hire(business, role);
			return business;
		}

		static readonly string[] Everybody = Catalog.Roles.Select(r => r.Id).ToArray();

		[Test]
		public void EverythingThatCanGoWrong_DoesAndIsRecordedAsNegative()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			var watcher = new Watcher();
			business.Advance(Business.DayTicks * 200, watcher);
			CollectionAssert.AreEquivalent(Failure.All.Select(f => f.Id), watcher.Failures.Select(f => f.Kind).Distinct());
			Assert.IsTrue(watcher.Recorded.All(r => r));
			foreach (var failure in watcher.Failures)
			{
				Assert.IsTrue(failure.Negative);
				Assert.Less(failure.Money, 0, failure.Kind);
				Assert.IsTrue(JournalTexts.Knows(failure.Kind), failure.Kind);
				Assert.AreEqual(Failure.Of(failure.Kind).App, failure.App);
				Assert.Greater(failure.Id, 0);
			}
			Assert.AreEqual(watcher.Unpaid, watcher.Failures.Count(f => f.Kind == ActivityIds.Unpaid));
			Assert.AreEqual(watcher.Refunds, watcher.Failures.Count(f => f.Kind == ActivityIds.Refund));
			var total = business.State.Total;
			Assert.AreEqual(watcher.Failures.Count, total.Failures);
			Assert.AreEqual(-watcher.Failures.Sum(f => f.Money), total.Losses, 0.01);
		}

		[Test]
		public void Losses_HurtButDoNotRuin()
		{
			void Check(string name, Business business, double least, double most)
			{
				business.Advance(Business.DayTicks * 60);
				var total = business.State.Total;
				var part = total.Losses / total.Sales;
				TestContext.WriteLine($"{name}: losses {total.Losses / 60:0} a day, {part:P1} of sales {total.Sales / 60:0}, profit {total.Profit / 60:0}, failures {total.Failures / 60.0:0.0} a day");
				Assert.That(part, Is.InRange(least, most), name);
			}
			Check("alone", NewShop(false), 0.03, 0.12);
			Check("small team", NewShop(false, RoleIds.Barista, RoleIds.Cashier), 0.03, 0.12);
			Check("everybody", NewShop(true, Everybody), 0.01, 0.06);
		}

		[Test]
		public void WithoutTheProgram_MoneyIsSimplyGone()
		{
			var business = NewShop(false, RoleIds.Barista, RoleIds.Cashier);
			var watcher = new Watcher();
			business.Advance(Business.DayTicks * 60, watcher);
			Assert.IsTrue(business.State.Journal.Latest.All(a => a.App != SoftwareIds.Stock && a.App != SoftwareIds.Accounting));
			var stock = watcher.Failures.Where(f => f.App == SoftwareIds.Stock).Sum(f => -f.Money);
			Assert.Greater(stock, 0);
			Assert.AreEqual(stock, business.MissingFor(SoftwareIds.Stock), 0.01);
			var blind = business.BlindSpot(out var missing);
			Assert.IsNotNull(blind);
			Assert.AreEqual(business.State.Unexplained.Values.Sum(), missing, 0.01);
			business.ChoosePlan(blind.Id);
			Assert.AreEqual(0, business.MissingFor(SoftwareIds.Stock));
			business.Advance(Business.DayTicks * 60);
			Assert.IsTrue(business.State.Journal.Latest.Any(a => a.App == SoftwareIds.Stock && a.Negative));
		}

		[Test]
		public void GoodPeopleAndAManager_LoseLess()
		{
			double Losses(double skill, params string[] team)
			{
				var business = NewShop(true, team);
				foreach (var person in business.State.Team) person.Skill = skill;
				business.Advance(Business.DayTicks * 100);
				return business.State.Total.Losses / business.State.Total.Served;
			}
			Assert.Less(Losses(1.2, RoleIds.Barista, RoleIds.Cashier), Losses(0.8, RoleIds.Barista, RoleIds.Cashier));
			Assert.Less(Losses(1, RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager), Losses(1, RoleIds.Barista, RoleIds.Cashier));
		}

		[Test]
		public void TimeAway_FindsTheSameFailures()
		{
			var watched = NewShop(true, Everybody);
			var away = NewShop(true, Everybody);
			const long ticks = Business.DayTicks * 12 + 301;
			for (long i = 0; i < ticks; i++) watched.Advance(1, new Watcher());
			for (long done = 0, step = 5; done < ticks; step = step * 2 + 3)
			{
				var part = Math.Min(step, ticks - done);
				away.Advance(part);
				done += part;
				away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(away.State)));
			}
			Assert.Greater(watched.State.Total.Failures, 5);
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}

		[Test]
		public void NormalDay_IsRecordedToo()
		{
			var business = NewShop(true, RoleIds.Barista);
			business.Advance(Business.DayTicks);
			var normal = business.State.Journal.Latest.Where(a => !a.Negative && a.App != SoftwareIds.Loyalty).ToList();
			CollectionAssert.AreEqual(new[] { ActivityIds.Delivery, ActivityIds.ShiftOpened, ActivityIds.DaySales, ActivityIds.DaySupplies, ActivityIds.DayTaxes, ActivityIds.DayWages, ActivityIds.ShiftClosed, ActivityIds.ShiftWorked }, normal.Select(a => a.Kind));
			var day = business.State.Days[0];
			Assert.AreEqual(day.Served, normal[2].Count);
			Assert.AreEqual(day.Sales, normal[2].Money, 1);
			foreach (var activity in normal) Assert.IsTrue(JournalTexts.Knows(activity.Kind));
		}

		[Test]
		public void Claim_WorksOnceAndTheBooksStillBalance()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			var start = business.Worth - business.State.Total.Profit;
			var (back, nothing) = (0, 0);
			for (var day = 0; day < 40; day++)
			{
				business.Advance(Business.DayTicks);
				foreach (var activity in business.State.Journal.Latest.Where(a => business.AnswerTo(a) == FailureAnswer.Claim).ToList())
				{
					var cash = business.State.Cash;
					Assert.IsTrue(business.Handle(activity.Id, out var returned));
					Assert.AreEqual(cash + returned, business.State.Cash, 0.001);
					Assert.LessOrEqual(returned, -activity.Money);
					Assert.IsFalse(business.Handle(activity.Id, out _), "only once");
					if (returned > 0) back++;
					else nothing++;
				}
			}
			Assert.Greater(back, 0);
			Assert.Greater(nothing, 0);
			Assert.AreEqual(start + business.State.Total.Profit, business.Worth, 0.01);
		}

		[Test]
		public void Talk_IsPossibleWhileThePersonWorksHere()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			Activity found = null;
			for (var day = 0; day < 200 && found == null; day++)
			{
				business.Advance(Business.DayTicks);
				found = business.State.Journal.Latest.Find(a => business.AnswerTo(a) == FailureAnswer.Talk);
			}
			Assert.IsNotNull(found);
			var person = business.State.Team.Find(e => e.Id == found.PersonId);
			Assert.IsTrue(business.Handle(found.Id, out _));
			Assert.AreEqual(business.Day, person.TalkedDay);
			found.Handled = false;
			business.LetGo(person.Id);
			Assert.AreEqual(FailureAnswer.None, business.AnswerTo(found));
		}

		[Test]
		public void BadDrinkByHand_IsGivenBack()
		{
			var business = NewShop(false);
			business.StartShift(RoleIds.Barista);
			while (business.MyOrder == null)
			{
				business.WantsOrder = true;
				business.Advance(1);
			}
			var amount = business.MyOrder.Amount;
			var result = business.FinishWork(0.1);
			Assert.IsNotNull(result.Failure);
			Assert.AreEqual(-amount, result.Failure.Money);
			Assert.AreEqual(Business.OwnerId, result.Failure.PersonId);
			Assert.AreEqual(0, result.Tip);
			Assert.AreSame(result.Failure, business.State.Journal.Latest.Last());
		}

		[Test]
		public void OldSave_WithoutAJournalLoads()
		{
			var business = NewShop(true, RoleIds.Barista);
			business.Advance(Business.DayTicks * 3);
			var json = Newtonsoft.Json.Linq.JObject.FromObject(business.State);
			json.Remove("Journal");
			json.Remove("Unexplained");
			foreach (var ledger in new[] { "Today", "Total" }) ((Newtonsoft.Json.Linq.JObject)json[ledger]).Remove("Losses");
			var old = new Business(json.ToObject<BusinessState>());
			old.Advance(Business.DayTicks * 10);
			Assert.Greater(old.State.Journal.LastId, 0);
		}
	}
}

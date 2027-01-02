using System.Linq;
using ITKamianets.Engine.SimUi;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The player as a guest of the own shop.</summary>
	public sealed class VisitTests
	{
		static Business NewShop(params string[] team)
		{
			var business = new Business(new BusinessState { Cash = 1_000_000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			foreach (var role in team) Crew.Hire(business, role);
			business.OpenShop();
			for (var i = 0; i < 120; i++) business.Advance(1);
			return business;
		}

		[Test]
		public void Visit_IsServedByTheTeam()
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Cashier);
			var arrived = business.State.ArrivalPart;
			Assert.IsTrue(business.StartVisit("latte"));
			Assert.AreEqual(arrived - 1, business.State.ArrivalPart, 1e-9, "The player takes the place of the next guest");
			Assert.AreEqual(business.State.Queue - 1, business.BeforeVisitor);
			var reviews = business.State.Reviews.LastId;
			for (var i = 0; i < 100 && business.Visit.State == VisitState.Waiting; i++) business.Advance(1);
			var visit = business.Visit;
			Assert.AreEqual(VisitState.Served, visit.State);
			Assert.AreEqual(business.OnMenu("latte").Price, visit.Price, 0.01);
			Assert.That(visit.Stars, Is.InRange(1, 5));
			Assert.IsNotNull(visit.Reason);
			Assert.AreEqual(-1, business.BeforeVisitor);
			Assert.AreEqual(business.State.Queue, business.State.Line.Count);
		}

		[Test]
		public void Visit_EndsWhenTheDrinkIsSoldOutOrTheDoorsClose()
		{
			var business = NewShop();
			// The owner alone has a long queue.
			while (!business.StartVisit("latte")) business.Advance(1);
			// Nobody is quick enough on this evening.
			while (!business.IsNight && business.Visit.State == VisitState.Waiting) business.Advance(1);
			Assert.AreNotEqual(VisitState.Waiting, business.Visit.State);
			while (!business.IsNight) business.Advance(1);
			Assert.IsFalse(business.StartVisit("latte"), "At night the doors are closed");
			Assert.IsNull(business.Visit);
		}

		[Test]
		public void Visitors_AreNoShift()
		{
			var business = NewShop(RoleIds.Barista);
			foreach (var role in Catalog.Visitors)
			{
				Assert.IsNull(business.StartShift(role.Id));
				Assert.IsNull(business.ShiftRole);
				Assert.IsFalse(business.PlayerIsIdle);
			}
			business.CloseShop();
			Assert.IsNull(business.WhyNotWork(RoleIds.Owner), "The owner has the key");
			Assert.IsNotNull(business.WhyNotWork(RoleIds.Client));
		}

		[Test]
		public void Client_GoesThroughEveryWay([Values] VisitWay way, [Values(0, 1)] int taste)
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			var job = (ClientJob)Jobs.Create(RoleIds.Client, business, 5);
			var steps = new System.Collections.Generic.List<string>();
			job.StepDone += step => steps.Add(step.Spot + "/" + step.Kind);
			for (var i = 0; i < 4000 && job.Done == 0; i++)
			{
				job.Update(0.5);
				if (i % 4 == 0) business.Advance(1);
				if (job.Step == null) continue;
				Assert.IsNotEmpty(job.Step.Tip, job.Step.Text);
				if (job.Asking) job.Answer(steps.Count == 0 ? (int)way : System.Math.Min(taste, job.Step.Question.Options.Length - 1));
				else if (!job.Running) job.Press(job.Step.Spot);
			}
			Assert.AreEqual(1, job.Done, string.Join(" ", steps));
			Assert.AreEqual(way, job.LastVisit.Way);
			Assert.AreEqual(VisitState.Served, job.LastVisit.State);
			Assert.AreEqual(taste == 1 && way != VisitWay.Table, job.LastVisit.TakeAway);
			Assert.AreEqual(taste == 1 ? Snack.Dessert : Snack.None, job.LastVisit.Snack);
			Assert.IsNull(business.Visit);
			// The menu comes only at the till, or on the phone.
			Assert.AreEqual(way == VisitWay.Queue ? "Queue/Do" : way == VisitWay.Phone ? "Phone/Choose" : "Table/Do", steps[1]);
		}

		/// <summary>The happy hour ends while the guest waits: they pay what the menu said.</summary>
		[Test]
		public void Client_PaysWhatTheMenuSaid([Values] VisitWay way)
		{
			var business = NewShop(RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier);
			business.SetHappyHour(true);
			for (var i = 0; i < Business.DayTicks && !business.IsHappyHour; i++) business.Advance(1);
			var drink = System.Linq.Enumerable.First(business.DrinksOnBoard).Id;
			var told = business.PriceNow(drink);
			var job = (ClientJob)Jobs.Create(RoleIds.Client, business, 5);
			var steps = 0;
			job.StepDone += step =>
			{
				// The queue sees the menu at the door, a table after the choice to scan the code.
				if (++steps == (way == VisitWay.Table ? 3 : 1)) business.SetHappyHour(false);
			};
			for (var i = 0; i < 4000 && job.Done == 0; i++)
			{
				job.Update(0.5);
				if (i % 4 == 0) business.Advance(1);
				if (job.Step == null) continue;
				if (job.Asking) job.Answer(steps == 0 ? (int)way : 0);
				else if (!job.Running) job.Press(job.Step.Spot);
			}
			Assert.AreEqual(1, job.Done);
			Assert.Less(told, business.PriceNow(drink));
			Assert.AreEqual(told, job.LastVisit.Price);
		}
	}
}

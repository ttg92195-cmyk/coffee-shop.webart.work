using System;
using ITKamianets.Engine.Journal;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// A CRM is paid like a real subscription: a month ahead. A dearer plan works at once, for the difference of the days
	/// that are left. A cheaper one, the free one, or a plan of another program begins when the paid month is over. What is paid and not used yet stands in
	/// <see cref="BusinessState.SoftwareOwed"/> below zero, so it is still money of the shop.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>So long a plan works after its month without a payment. Then the free one is left.</summary>
		public const int UnpaidDays = 7;
		/// <summary>On the free plan there is no till: receipts are written by hand.</summary>
		public const double PaperTill = 0.7;

		/// <summary>The CRM of the shop, and the first one of the game before a plan is chosen.</summary>
		public CrmSoftware Program => SoftwareLibrary.CrmOf(State.ProgramPlan) ?? SoftwareLibrary.Crm[0];
		public Plan ProgramPlan => SoftwareLibrary.Plan(State.ProgramPlan);
		/// <summary>The plan that begins when the paid month is over; null when nothing changes.</summary>
		public Plan PlanAfter => SoftwareLibrary.Plan(State.NextPlan);
		public double SoftwarePerDay => (ProgramPlan?.MonthFee ?? 0) / (double)MonthDays;
		public bool PlanIsPaid => ProgramPlan != null && ProgramPlan.MonthFee > 0 && Day < State.ProgramUntil;
		/// <summary>The month is over, and there was not enough money for the next one.</summary>
		public bool PlanIsLate => ProgramPlan != null && ProgramPlan.MonthFee > 0 && Day >= State.ProgramUntil;
		/// <summary>The last day the plan works without a payment.</summary>
		public long PlanStopsOn => State.ProgramUntil + UnpaidDays;

		void SetUpPlan()
		{
			var s = State;
			// A save from before the plans has single programs. It gets the smallest plan that has all of them.
			if (s.ProgramPlan == null && s.Software.Count > 0) s.ProgramPlan = (Program.PlanWith(s.Software.ToArray()) ?? Program.FreePlan).Id;
			if (ProgramPlan == null)
			{
				// The program left the game: nobody pays for its parts, so they do not work. No paid month ends any more
				// either, so a plan that waited for it can be chosen now.
				if (s.ProgramPlan != null)
				{
					s.Software.Clear();
					s.NextPlan = null;
				}
				return;
			}
			UseParts(ProgramPlan);
			if (ProgramPlan.MonthFee == 0 || s.ProgramUntil > 0) return;
			// Before, the fee came after the month: what was used gets its last bill, and tomorrow a paid month begins.
			if (s.SoftwareOwed > 0) Send(BillIds.Software, ref s.SoftwareOwed, 3);
			s.ProgramUntil = Day + 1;
		}

		void UseParts(Plan plan)
		{
			State.Software.Clear();
			State.Software.AddRange(plan.Parts);
			// From now on it is written down.
			foreach (var id in plan.Parts) State.Unexplained.Remove(id);
			_ratesReady = false;
		}

		/// <summary>The change waits for the end of the paid month.</summary>
		public bool PlanWaits(string id) => PlanIsPaid && SoftwareLibrary.Plan(id) is Plan plan && (plan.MonthFee < ProgramPlan.MonthFee || SoftwareLibrary.CrmOf(id) != Program);

		/// <summary>What has to be paid now for this plan.</summary>
		public double PriceOfPlan(string id)
		{
			var plan = SoftwareLibrary.Plan(id);
			if (plan == null || id == State.ProgramPlan && !PlanIsLate || PlanWaits(id)) return 0;
			return PlanIsPaid ? Math.Ceiling((plan.MonthFee - ProgramPlan.MonthFee) * (double)(State.ProgramUntil - Day) / MonthDays - 1e-6) : plan.MonthFee;
		}

		public string WhyNotChoosePlan(string id)
		{
			var plan = SoftwareLibrary.Plan(id);
			if (plan == null) return "Unknown plan";
			if (State.NextPlan == id) return "Chosen";
			if (State.ProgramPlan == id && State.NextPlan == null && !PlanIsLate) return "Your plan";
			var price = PriceOfPlan(id);
			return price <= 0 || Spendable >= price ? null : OpeningCosts > 0 ? KeepForOpening : "Not enough money";
		}

		/// <summary>Takes a plan. Choosing the plan of now again takes back a change that waits.</summary>
		public string ChoosePlan(string id)
		{
			var problem = WhyNotChoosePlan(id);
			if (problem != null) return problem;
			var s = State;
			if (PlanWaits(id))
			{
				s.NextPlan = id;
				return null;
			}
			s.NextPlan = null;
			if (s.ProgramPlan == id && !PlanIsLate) return null;
			var price = PriceOfPlan(id);
			if (!PlanIsPaid)
			{
				// Days that were used without a payment.
				if (s.SoftwareOwed > 0) Send(BillIds.Software, ref s.SoftwareOwed, 3);
				s.ProgramUntil = price > 0 ? Day + MonthDays : 0;
			}
			PayPlan(price);
			s.ProgramPlan = id;
			UseParts(ProgramPlan);
			// The plan brings the till, or takes it away.
			WorkOutEquipment();
			return null;
		}

		void PayPlan(double price)
		{
			if (price <= 0) return;
			State.Cash -= price;
			State.SoftwareOwed -= price;
			RecordBill(ActivityIds.BillPaid, BillIds.Software, -price, false);
		}

		/// <summary>In the morning after the last paid day.</summary>
		void PlanMorning(IBusinessListener listener)
		{
			if (!PlanIsLate) return;
			var s = State;
			var next = PlanAfter ?? ProgramPlan;
			if (next.MonthFee == 0) BeginPlan(next, false, listener);
			else if (s.Cash >= next.MonthFee)
			{
				// What is left of the old month is over.
				UseUpPlan();
				PayPlan(next.MonthFee);
				s.ProgramUntil += MonthDays;
				if (next.Id != s.ProgramPlan) BeginPlan(next, false, listener);
				s.NextPlan = null;
			}
			else if (Day >= PlanStopsOn) BeginPlan(Program.FreePlan, true, listener);
			else if (Day == s.ProgramUntil) RecordBill(ActivityIds.LatePayment, BillIds.Software, -next.MonthFee, true);
		}

		void UseUpPlan()
		{
			if (State.SoftwareOwed >= 0) return;
			Book(ref State.Today.Software, ref State.Total.Software, -State.SoftwareOwed);
			State.SoftwareOwed = 0;
		}

		void BeginPlan(Plan plan, bool unpaid, IBusinessListener listener)
		{
			var s = State;
			if (plan.MonthFee == 0)
			{
				UseUpPlan();
				if (s.SoftwareOwed > 0) Send(BillIds.Software, ref s.SoftwareOwed, 3);
				s.ProgramUntil = 0;
			}
			s.ProgramPlan = plan.Id;
			s.NextPlan = null;
			UseParts(plan);
			WorkOutEquipment();
			var activity = new Activity { Tick = s.Tick, App = SoftwareIds.OnlineOrders, Kind = unpaid ? ActivityIds.PlanStopped : ActivityIds.PlanChanged, ItemId = plan.Id, Negative = unpaid };
			s.Journal.Add(activity);
			listener?.Happened(activity);
		}
	}
}

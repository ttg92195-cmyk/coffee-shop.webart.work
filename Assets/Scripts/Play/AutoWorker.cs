#if UNITY_EDITOR || COFFEE_TOUR
using ITKamianets.Engine.Work;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Plays a shift by itself, through the same places and presses as a player. For tests and the photo tour only.</summary>
	public static class AutoWorker
	{
		/// <summary>Which option is taken when every one is right.</summary>
		public static int Taste;

		/// <summary>Call once per frame.</summary>
		public static void Work(RolePlay play)
		{
			var job = play.Job;
			var step = job?.Step;
			if (step == null || job.Showing) return;
			if (job.Asking)
			{
				if (step.Kind == StepKind.Ask) job.Answer(step.Question.Right);
				else if (step.Kind == StepKind.Choose) job.Answer(Mathf.Min(Taste, step.Question.Options.Length - 1));
				else if (step.Kind == StepKind.Enter)
				{
					if (job.Entered.Count < step.Wanted.Length) job.Enter(step.Wanted[job.Entered.Count]);
					else job.ConfirmEntered();
				}
				else if (job.Paid == step.Change) job.GiveChange();
				else
				{
					foreach (var money in CashierJob.Money)
					{
						if (money > step.Change - job.Paid) continue;
						job.Pay(money);
						break;
					}
				}
				return;
			}
			if (job.Running)
			{
				if (step.Kind != StepKind.Wait && job.Progress >= (step.From + step.To) / 2) play.Act();
				return;
			}
			var target = play.NextSpot();
			if (target == null)
			{
				if (step.Anywhere) play.Act();
				return;
			}
			if (play.Focus != target) play.GoTo(target, step.Kind == StepKind.Photo);
			else if (step.Kind == StepKind.Watch) return;
			else if (step.Kind == StepKind.Hold) play.HoldNow();
			else play.Act();
		}
	}
}
#endif

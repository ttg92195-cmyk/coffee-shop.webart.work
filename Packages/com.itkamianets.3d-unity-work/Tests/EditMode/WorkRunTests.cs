using NUnit.Framework;

namespace ITKamianets.Engine.Work.Tests
{
	public sealed class WorkRunTests
	{
		enum Place { Machine, Counter }

		sealed class Step : WorkStep<Place> { }

		sealed class Job : WorkRun<Step, Place>
		{
			public double Quality = -1;
			public int Worked;

			public Job() : base(1) { }

			protected override void Plan()
			{
				Add(StepKind.Timing, Place.Machine, "Pull", new WorkTime(25, 30, 40, 2.75));
				Add(StepKind.Wait, Place.Counter, "Pay", WorkTime.Of(12, 3));
			}

			protected override void Active() => Worked++;

			protected override bool Finish(double quality, Skill skill, bool shown)
			{
				Quality = quality;
				return true;
			}
		}

		sealed class Guest : WorkRun<Step, Place>
		{
			public int Chosen = -1;
			public bool Ready;
			public double Quality = -1;

			public Guest() : base(1) { }

			protected override void Plan()
			{
				Choose(Place.Counter, "Choose", "Menu", "What?", "Tea", "Cocoa");
				Watch(Place.Counter, "Wait", () => Ready);
			}

			protected override void OnAnswer(int option, bool right) => Chosen = option;

			protected override bool Finish(double quality, Skill skill, bool shown)
			{
				Quality = quality;
				return true;
			}
		}

		[Test]
		public void Taste_IsNotJudgedAndWatchingEndsByItself()
		{
			var job = new Guest();
			var marks = 0;
			job.Marked += (quality, word) => marks++;
			job.Update(0.1);
			job.Press(Place.Counter);
			job.Answer(1);
			Assert.AreEqual(1, job.Chosen);
			job.Press(Place.Counter);
			job.Update(5);
			Assert.AreEqual(1, job.At, "Still waiting");
			job.Ready = true;
			job.Update(0.1);
			Assert.AreEqual(1, job.Quality);
			Assert.AreEqual(0, marks);
		}

		[Test]
		public void RealTimes_BecomeGameTimes()
		{
			var espresso = new WorkTime(25, 30, 40, 2.75);
			Assert.AreEqual(10, espresso.GoodAfter, 0.01);
			var step = new Step();
			step.Take(espresso);
			Assert.AreEqual(0.625, step.From, 0.001);
			Assert.AreEqual(0.75, step.To, 0.001);
			Assert.AreEqual(40, step.RealSeconds);
		}

		[Test]
		public void Timing_IsJudgedAndWaitingOnlyTakesTime()
		{
			var job = new Job();
			job.Update(0.1);
			job.Press(Place.Machine);
			job.Update(10);
			job.Press(Place.Machine);
			Assert.AreEqual(1, job.At);
			job.Press(Place.Counter);
			job.Press(Place.Counter);
			Assert.AreEqual(1, job.At, "A press does not make it faster");
			job.Update(3.9);
			Assert.AreEqual(0, job.Done);
			job.Update(0.2);
			Assert.AreEqual(1, job.Done);
			Assert.AreEqual(1, job.Quality);
			Assert.Greater(job.Worked, 4);
		}

		[Test]
		public void ForgottenMachine_StopsTooLate()
		{
			var job = new Job();
			job.Update(0.1);
			job.Press(Place.Machine);
			job.Update(60);
			job.Press(Place.Counter);
			job.Update(5);
			Assert.AreEqual(0, job.Quality, 0.01);
		}

		[Test]
		public void Help_Fades()
		{
			var skill = new Skill { Needed = 9 };
			Assert.AreEqual(Help.Tell, skill.HelpAfter(2));
			Assert.AreEqual(Help.Check, skill.HelpAfter(3));
			Assert.AreEqual(Help.Alone, skill.HelpAfter(9));
		}
	}
}

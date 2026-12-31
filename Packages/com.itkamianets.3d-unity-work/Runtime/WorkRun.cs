using System;
using System.Collections.Generic;

namespace ITKamianets.Engine.Work
{
	/// <summary>
	/// Runs the work of one role: plans a task as a list of steps and judges how well each was done. Plain C# without scene
	/// objects, so every role can be played in a test. A game says what the tasks are and what a finished one brings.
	/// </summary>
	public abstract class WorkRun<TStep, TPlace> where TStep : WorkStep<TPlace>, new() where TPlace : struct
	{
		public const double WrongAnswer = 0.2;

		protected readonly Random Random;
		readonly List<TStep> _steps = new List<TStep>();
		readonly Dictionary<TPlace, int> _bowl = new Dictionary<TPlace, int>();
		readonly List<string> _entered = new List<string>();
		double _sum;
		int _marks;
		double _all;

		protected WorkRun(int seed)
		{
			Random = new Random(seed);
		}

		public IReadOnlyList<TStep> Steps => _steps;
		public int At { get; private set; }
		public TStep Step => At < _steps.Count ? _steps[At] : null;
		/// <summary>What this task is about: the guest's words, the recipe.</summary>
		public string Note { get; protected set; } = "";
		/// <summary>What the player learns with this task.</summary>
		public Skill Skill { get; protected set; }
		public Help Help { get; private set; }
		/// <summary>There is a colleague in the scene who can show the first task.</summary>
		public bool CanBeShown;
		/// <summary>A colleague does this task now and the player watches.</summary>
		public bool Showing { get; private set; }
		/// <summary>Why there is nothing to do now.</summary>
		public string Waiting { get; protected set; } = "";
		/// <summary>The needle or the bar, 0 to 1.</summary>
		public double Progress { get; private set; }
		/// <summary>The needle moves: the next press stops it, unless the step is a <see cref="StepKind.Wait"/>.</summary>
		public bool Running { get; private set; }
		/// <summary>A question or the change is open on the screen.</summary>
		public bool Asking { get; private set; }
		/// <summary>Money counted out so far.</summary>
		public int Paid { get; private set; }
		/// <summary>What was entered so far, in the order of the presses.</summary>
		public IReadOnlyList<string> Entered => _entered;
		public int Done { get; private set; }
		public double AverageQuality => Done == 0 ? 0 : _all / Done;

		/// <summary>A step was judged, 0 to 1, with a word about it (may be null).</summary>
		public event Action<double, string> Marked;
		public event Action<TStep> StepDone;

		// ---- What the game decides ----

		/// <summary>Plans the next task, or leaves the list empty and says in <see cref="Waiting"/> what it waits for.</summary>
		protected abstract void Plan();
		/// <summary>The task lost its sense, for example the guest went home.</summary>
		protected virtual bool Lost => false;
		protected virtual Help HelpWith(Skill skill) => Help.Tell;
		/// <summary>A colleague has shown this role once already.</summary>
		protected virtual bool WasShown => true;
		protected virtual void MarkShown() { }
		/// <summary>The last step is done. False when there was nothing to finish any more.</summary>
		protected abstract bool Finish(double quality, Skill skill, bool shown);
		/// <summary>The player did something, or a machine works for them: nobody can call them idle.</summary>
		protected virtual void Active() { }
		/// <summary>The guest hears the answer before the next step.</summary>
		protected virtual void OnAnswer(int option, bool right) { }
		protected virtual string Translate(string english) => english;
		protected virtual string Money(int amount) => amount.ToString();

		// ---- Planning ----

		protected TStep Add(StepKind kind, TPlace spot, string text)
		{
			var step = new TStep { Kind = kind, Spot = spot, Text = text };
			_steps.Add(step);
			return step;
		}

		protected TStep Add(StepKind kind, TPlace spot, string text, WorkTime time)
		{
			var step = Add(kind, spot, text);
			step.Take(time);
			return step;
		}

		/// <summary>A question whose first option is the right one; they are shown in another order.</summary>
		protected TStep Ask(TPlace spot, string text, string title, string question, string why, params string[] rightFirst)
		{
			var step = Add(StepKind.Ask, spot, text);
			var options = new List<string>(rightFirst);
			for (var i = options.Count - 1; i > 0; i--)
			{
				var j = Random.Next(i + 1);
				(options[i], options[j]) = (options[j], options[i]);
			}
			step.Question = new WorkQuestion { Title = title, Text = question, Options = options.ToArray(), Right = options.IndexOf(rightFirst[0]), Why = why };
			return step;
		}

		/// <summary>A question of taste. The options stay in this order; <see cref="OnAnswer"/> hears which one it was.</summary>
		protected TStep Choose(TPlace spot, string text, string title, string question, params string[] options)
		{
			var step = Add(StepKind.Choose, spot, text);
			step.Question = new WorkQuestion { Title = title, Text = question, Options = options };
			return step;
		}

		/// <summary>Goes on by itself when something happened in the game.</summary>
		protected TStep Watch(TPlace spot, string text, Func<bool> when)
		{
			var step = Add(StepKind.Watch, spot, text);
			step.When = when;
			return step;
		}

		protected T Pick<T>(IReadOnlyList<T> list) => list[Random.Next(list.Count)];

		// ---- What the player does ----

		public virtual void Update(double seconds)
		{
			if (_steps.Count > 0 && Lost) Clear();
			if (_steps.Count == 0)
			{
				Active();
				Plan();
				if (_steps.Count == 0) return;
				Help = Skill == null ? Help.Tell : HelpWith(Skill);
				Showing = CanBeShown && !WasShown;
				return;
			}
			if (Showing) Active();
			if (Step.Kind == StepKind.Watch)
			{
				if (Step.When()) Next();
				return;
			}
			if (!Running) return;
			Active();
			Progress += seconds / Step.Seconds;
			if (Progress < 1) return;
			if (Step.Kind == StepKind.Wait) Next();
			else Stop();
		}

		/// <summary>True when something can be done at this place now.</summary>
		public bool Uses(TPlace spot, int index)
		{
			var step = Step;
			if (step == null) return false;
			if (step.Kind != StepKind.Recipe) return Same(step.Spot, spot) && step.Index == index;
			foreach (var part in step.Recipe)
				if (Same(part.Spot, spot)) return true;
			return false;
		}

		static bool Same(TPlace a, TPlace b) => EqualityComparer<TPlace>.Default.Equals(a, b);

		/// <summary>A press at a place. <paramref name="aim"/> is how well the camera points at it, for a photo.</summary>
		public void Press(TPlace spot, double aim = 1)
		{
			var step = Step;
			if (step == null || Asking) return;
			if (Running)
			{
				if (step.Kind != StepKind.Wait) Stop();
				return;
			}
			Active();
			switch (step.Kind)
			{
				case StepKind.Do: Next(); break;
				case StepKind.Timing:
				case StepKind.Wait: Running = true; Progress = 0; break;
				case StepKind.Photo: Mark(aim, aim > 0.8 ? "Great photo!" : aim > 0.5 ? "Good photo" : "A bit off centre"); Next(); break;
				case StepKind.Ask:
				case StepKind.Choose: Asking = true; break;
				case StepKind.Change: Asking = true; Paid = 0; break;
				case StepKind.Enter: Asking = true; _entered.Clear(); break;
				case StepKind.Recipe: Put(spot); break;
			}
		}

		public void Hold(double seconds)
		{
			var step = Step;
			if (step == null || step.Kind != StepKind.Hold) return;
			Active();
			Progress += seconds / step.Seconds;
			if (Progress >= 1) Next();
		}

		/// <summary>The colleague gives the right answer; nothing opens on the player's screen.</summary>
		public void ShowAnswer()
		{
			if (Showing && Step != null) Next();
		}

		/// <summary>The player has seen enough and goes on with this task.</summary>
		public void TakeOver()
		{
			if (!Showing) return;
			Showing = false;
			Running = false;
			Progress = 0;
			MarkShown();
		}

		void Stop()
		{
			var step = Step;
			var off = Progress < step.From ? step.From - Progress : Progress > step.To ? Progress - step.To : 0;
			var quality = Math.Max(0, 1 - off * 4);
			Mark(quality, off <= 0 ? "Perfect!" : Progress < step.From ? "Too early" : "Too late");
			Next();
		}

		public void Answer(int option)
		{
			var step = Step;
			if (!Asking || (step.Kind != StepKind.Ask && step.Kind != StepKind.Choose)) return;
			Active();
			if (step.Kind == StepKind.Choose)
			{
				OnAnswer(option, true);
				Next();
				return;
			}
			var right = option == step.Question.Right;
			Mark(right ? 1 : WrongAnswer, right ? "Right!" : step.Question.Why ?? string.Format(Translate("No: {0}"), step.Question.Options[step.Question.Right]));
			OnAnswer(option, right);
			Next();
		}

		/// <summary>Puts a note or a coin on the counter; 0 takes everything back.</summary>
		public void Pay(int money)
		{
			Active();
			Paid = money == 0 ? 0 : Paid + money;
		}

		public void GiveChange()
		{
			var step = Step;
			if (!Asking || step.Kind != StepKind.Change) return;
			Active();
			Mark(Paid == step.Change ? 1 : WrongAnswer, Paid == step.Change ? "Right!" : string.Format(Translate("The change was {0}"), Money(step.Change)));
			Next();
		}

		/// <summary>Adds one piece to the order on the screen.</summary>
		public void Enter(string id)
		{
			if (!Asking || Step.Kind != StepKind.Enter) return;
			Active();
			_entered.Add(id);
		}

		/// <summary>Takes one piece back.</summary>
		public void TakeBack(string id)
		{
			Active();
			_entered.Remove(id);
		}

		/// <summary>The order is complete: right when nothing is missing and nothing is too much.</summary>
		public void ConfirmEntered()
		{
			var step = Step;
			if (!Asking || step.Kind != StepKind.Enter) return;
			Active();
			var right = _entered.Count == step.Wanted.Length;
			foreach (var id in step.Wanted) right &= _entered.Contains(id);
			Mark(right ? 1 : WrongAnswer, right ? "Right!" : step.Question?.Why ?? "That was not the order");
			Next();
		}

		void Put(TPlace spot)
		{
			_bowl.TryGetValue(spot, out var count);
			_bowl[spot] = ++count;
			var missing = false;
			foreach (var part in Step.Recipe)
			{
				_bowl.TryGetValue(part.Spot, out var has);
				if (has < part.Count) missing = true;
				if (Same(part.Spot, spot) && count > part.Count) Mark(0, "Too much!");
			}
			if (missing) return;
			Mark(1, "Everything is in");
			Next();
		}

		public int InBowl(TPlace spot) => _bowl.TryGetValue(spot, out var count) ? count : 0;

		void Mark(double quality, string word)
		{
			_sum += quality;
			_marks++;
			Marked?.Invoke(quality, word);
		}

		void Next()
		{
			var step = Step;
			Running = Asking = false;
			Progress = 0;
			At++;
			StepDone?.Invoke(step);
			if (At < _steps.Count) return;

			var quality = _marks == 0 ? 1 : _sum / _marks;
			var skill = Skill;
			var shown = Showing;
			Clear();
			// Counted first, so whoever hears about the finished task sees the right number.
			if (!shown)
			{
				Done++;
				_all += quality;
			}
			if (Finish(quality, skill, shown) || shown) return;
			Done--;
			_all -= quality;
		}

		void Clear()
		{
			_steps.Clear();
			_bowl.Clear();
			At = 0;
			_sum = 0;
			_marks = 0;
			Progress = 0;
			Paid = 0;
			_entered.Clear();
			Running = Asking = Showing = false;
			Note = "";
			Skill = null;
		}
	}
}

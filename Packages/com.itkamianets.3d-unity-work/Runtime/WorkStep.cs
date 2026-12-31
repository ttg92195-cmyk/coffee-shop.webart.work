namespace ITKamianets.Engine.Work
{
	public enum StepKind
	{
		/// <summary>One press.</summary>
		Do,
		/// <summary>Press to start, press again while the needle is in the green part.</summary>
		Timing,
		/// <summary>Keep pressing until it is done.</summary>
		Hold,
		/// <summary>Choose the right answer.</summary>
		Ask,
		/// <summary>Count out money.</summary>
		Change,
		/// <summary>Look at it through the camera and press.</summary>
		Photo,
		/// <summary>Put in the right number of each ingredient.</summary>
		Recipe,
		/// <summary>Press to start, then it takes its time by itself.</summary>
		Wait,
		/// <summary>Choose what you like: every option is right and nothing is judged.</summary>
		Choose,
		/// <summary>Nothing to press: it is done as soon as <see cref="WorkStep{TPlace}.When"/> says so.</summary>
		Watch,
		/// <summary>Put together what somebody asked for, piece by piece, as on a till or an order pad: <see cref="WorkStep{TPlace}.Wanted"/>.</summary>
		Enter,
	}

	public sealed class WorkQuestion
	{
		public string Title;
		public string Text;
		public string[] Options = new string[0];
		public int Right;
		/// <summary>Shown after a wrong answer.</summary>
		public string Why;
	}

	/// <summary>One thing to do at a place. Texts are already in the player's language.</summary>
	public class WorkStep<TPlace> where TPlace : struct
	{
		public StepKind Kind;
		public TPlace Spot;
		/// <summary>Which one, where there are several of the same place.</summary>
		public int Index;
		/// <summary>The line in the list of steps.</summary>
		public string Text;
		/// <summary>What a colleague says about it: how it is done.</summary>
		public string Tip;
		/// <summary>How long the whole bar takes in the game.</summary>
		public double Seconds = 2.5;
		/// <summary>How long the whole bar takes in real life; 0 when the step has no real time to show.</summary>
		public double RealSeconds;
		/// <summary>The green part of the bar, 0 to 1.</summary>
		public double From, To;
		public WorkQuestion Question;
		/// <summary>Money to give back.</summary>
		public int Change;
		public (TPlace Spot, int Count)[] Recipe;
		/// <summary>For <see cref="StepKind.Watch"/>: what the step waits for.</summary>
		public System.Func<bool> When;
		/// <summary>For <see cref="StepKind.Enter"/>: the ids that have to be entered, in any order.</summary>
		public string[] Wanted;

		/// <summary>Takes both times from a researched duration.</summary>
		public void Take(WorkTime time)
		{
			Seconds = time.GameSeconds;
			RealSeconds = time.Full;
			From = time.From / time.Full;
			To = time.To / time.Full;
		}
	}

	/// <summary>
	/// How long something takes in real life and how fast the game shows it. The green part is the real good range, so what
	/// the player learns by heart ("an espresso runs 25 to 30 seconds") is true outside of the game too.
	/// </summary>
	public readonly struct WorkTime
	{
		/// <summary>Real seconds: the good range and the end of the bar.</summary>
		public readonly double From, To, Full;
		/// <summary>Real seconds that pass in one second of the game.</summary>
		public readonly double Pace;

		public WorkTime(double from, double to, double full, double pace)
		{
			From = from;
			To = to;
			Full = full;
			Pace = pace;
		}

		/// <summary>Something that only takes time, with nothing to hit.</summary>
		public static WorkTime Of(double seconds, double pace) => new WorkTime(0, seconds, seconds, pace);

		/// <summary>The whole bar in the game.</summary>
		public double GameSeconds => Full / Pace;
		/// <summary>From the start to the middle of the good range in the game.</summary>
		public double GoodAfter => (From + To) / 2 / Pace;
	}
}

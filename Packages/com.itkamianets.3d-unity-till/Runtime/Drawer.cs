namespace ITKamianets.Engine.Till
{
	/// <summary>The cash drawer: what is really in it, and what the receipts say must be in it.</summary>
	public sealed class Drawer
	{
		public double Money;
		public double Expected;
		/// <summary>What was put into it in the morning.</summary>
		public double Float;

		public void Open(double money) => Money = Expected = Float = money;

		/// <summary>A guest paid.</summary>
		public void Take(double money)
		{
			Money += money;
			Expected += money;
		}

		/// <summary>Money was given back, and there is a receipt for it.</summary>
		public void Give(double money) => Take(-money);

		/// <summary>Money is gone and no receipt knows it.</summary>
		public void Lose(double money) => Money -= money;

		/// <summary>Counts and empties the drawer. The result is what is too much, or below zero what is missing.</summary>
		public double Close(out double counted)
		{
			counted = Money;
			var difference = Money - Expected;
			Money = Expected = Float = 0;
			return difference;
		}
	}
}

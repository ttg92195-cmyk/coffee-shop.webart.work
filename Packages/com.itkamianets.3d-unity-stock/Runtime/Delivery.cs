using System.Collections.Generic;

namespace ITKamianets.Engine.Stock
{
	/// <summary>Who brings the goods, and how well.</summary>
	public class Supplier
	{
		public string Id;
		/// <summary>1 is the normal price.</summary>
		public double Price = 1;
		/// <summary>Days until the goods come; 0 for the same day.</summary>
		public int Days = 1;
		/// <summary>The smallest order in money.</summary>
		public double Smallest;
		/// <summary>How often a delivery comes a day later, and how often something is missing in it.</summary>
		public double Late, Short;
	}

	public sealed class DeliveryLine
	{
		public string Id;
		public long Amount;
		/// <summary>For one unit.</summary>
		public double Price;
	}

	public enum Arrival { OnTime, Late, Short }

	/// <summary>An order on its way. Plain data for the save.</summary>
	public sealed class Delivery
	{
		public long Id;
		public string SupplierId;
		/// <summary>When it comes, in the time of the game.</summary>
		public long At;
		/// <summary>It was late already and will not be late again.</summary>
		public bool Late;
		public List<DeliveryLine> Lines = new List<DeliveryLine>();

		public double Total()
		{
			var total = 0.0;
			foreach (var line in Lines) total += line.Amount * line.Price;
			return total;
		}

		/// <summary>How it comes, from a number between 0 and 1 that belongs to this delivery.</summary>
		public Arrival Judge(Supplier supplier, double roll)
		{
			if (roll < supplier.Late) return Late ? Arrival.OnTime : Arrival.Late;
			return roll < supplier.Late + supplier.Short ? Arrival.Short : Arrival.OnTime;
		}
	}

	public static class Packs
	{
		/// <summary>Goods come in whole packs: the amount that is at least <paramref name="needed"/>.</summary>
		public static long For(long needed, long pack) => needed <= 0 ? 0 : (needed + pack - 1) / pack * pack;
	}
}

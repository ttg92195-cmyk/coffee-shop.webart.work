using System;
using System.Collections.Generic;

namespace ITKamianets.Engine.Stock
{
	/// <summary>Goods that came together: one price and one last day.</summary>
	public sealed class Batch
	{
		/// <summary>In the smallest unit: grams, millilitres or pieces.</summary>
		public long Amount;
		/// <summary>What one unit cost.</summary>
		public double Price;
		/// <summary>The last day it can be used; 0 when it never goes bad.</summary>
		public long LastDay;
	}

	/// <summary>One kind of goods. What goes bad first is used first. Plain data: it is saved with the business.</summary>
	public sealed class Shelf
	{
		public string Id;
		/// <summary>In the order of use.</summary>
		public List<Batch> Batches = new List<Batch>();
		/// <summary>The last day somebody asked for it and there was none.</summary>
		public long EmptyDay;

		public long Left()
		{
			long left = 0;
			foreach (var batch in Batches) left += batch.Amount;
			return left;
		}

		/// <summary>What the goods on the shelf cost.</summary>
		public double Value()
		{
			var value = 0.0;
			foreach (var batch in Batches) value += batch.Amount * batch.Price;
			return value;
		}

		public bool Has(long amount)
		{
			for (var i = 0; i < Batches.Count && amount > 0; i++) amount -= Batches[i].Amount;
			return amount <= 0;
		}

		public void Put(long amount, double price, long lastDay = 0)
		{
			if (amount <= 0) return;
			var at = Batches.Count;
			while (at > 0 && Before(lastDay, Batches[at - 1].LastDay)) at--;
			if (at > 0 && Batches[at - 1].LastDay == lastDay && Batches[at - 1].Price == price) Batches[at - 1].Amount += amount;
			else Batches.Insert(at, new Batch { Amount = amount, Price = price, LastDay = lastDay });
		}

		static bool Before(long day, long other) => day != 0 && (other == 0 || day < other);

		/// <summary>Takes from the oldest batches, at most what is there. Returns what the goods cost.</summary>
		public double Take(long amount)
		{
			var value = 0.0;
			while (amount > 0 && Batches.Count > 0)
			{
				var batch = Batches[0];
				var part = Math.Min(amount, batch.Amount);
				value += part * batch.Price;
				amount -= part;
				batch.Amount -= part;
				if (batch.Amount == 0) Batches.RemoveAt(0);
			}
			return value;
		}

		/// <summary>Takes out what cannot be used after <paramref name="day"/>. Returns what it cost.</summary>
		public double Expire(long day, out long amount)
		{
			amount = 0;
			var value = 0.0;
			while (Batches.Count > 0 && Batches[0].LastDay != 0 && Batches[0].LastDay <= day)
			{
				amount += Batches[0].Amount;
				value += Batches[0].Amount * Batches[0].Price;
				Batches.RemoveAt(0);
			}
			return value;
		}
	}
}

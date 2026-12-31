using System.Collections.Generic;

namespace ITKamianets.Engine.Till
{
	/// <summary>Numbers go into saves: never change them.</summary>
	public enum PaymentKind
	{
		/// <summary>Nobody paid.</summary>
		None = 0,
		Cash = 1,
		Card = 2,
	}

	public sealed class ReceiptLine
	{
		public string Id;
		public double Price;
	}

	/// <summary>One sale, as a till prints it. Plain data for a save.</summary>
	public sealed class Receipt
	{
		public long Number;
		/// <summary>The time of the business, in its own units.</summary>
		public long Tick;
		public List<ReceiptLine> Lines = new List<ReceiptLine>();
		public double Discount;
		public double Total;
		public PaymentKind Payment;
		/// <summary>What the guest gave on top. Not a part of the price.</summary>
		public double Tip;
		/// <summary>Eaten in the shop, not taken away.</summary>
		public bool Inside;
		/// <summary>No receipt went to the tax office.</summary>
		public bool Untaxed;
		/// <summary>Who served.</summary>
		public string PersonId;
		/// <summary>Money that went back to the guest or to the bank.</summary>
		public double Refunded;

		/// <summary>Lines of an older receipt, used again.</summary>
		readonly Stack<ReceiptLine> _spare = new Stack<ReceiptLine>();

		public void Add(string id, double price)
		{
			var line = _spare.Count > 0 ? _spare.Pop() : new ReceiptLine();
			line.Id = id;
			line.Price = price;
			Lines.Add(line);
		}

		/// <summary>Adds the lines up, less the discount.</summary>
		public double Pay(PaymentKind payment)
		{
			Payment = payment;
			Total = -Discount;
			for (var i = 0; i < Lines.Count; i++) Total += Lines[i].Price;
			return Total;
		}

		internal void Clear()
		{
			for (var i = Lines.Count - 1; i >= 0; i--) _spare.Push(Lines[i]);
			Lines.Clear();
			Discount = Total = Tip = Refunded = 0;
			Payment = PaymentKind.None;
			Inside = Untaxed = false;
			PersonId = null;
			Tick = 0;
		}

		// Hundreds of receipts are in a save: what is empty is not written.
		public bool ShouldSerializeDiscount() => Discount != 0;
		public bool ShouldSerializeTip() => Tip != 0;
		public bool ShouldSerializeInside() => Inside;
		public bool ShouldSerializeUntaxed() => Untaxed;
		public bool ShouldSerializeRefunded() => Refunded != 0;
		public bool ShouldSerializePersonId() => PersonId != null;
	}

	/// <summary>The latest receipts.</summary>
	public sealed class ReceiptBook
	{
		public const int Kept = 200;

		/// <summary>The book never has more.</summary>
		public int Most = Kept;
		public long LastNumber;
		/// <summary>The newest receipt that real software has confirmed.</summary>
		public long SentNumber;
		/// <summary>Oldest first.</summary>
		public List<Receipt> Latest = new List<Receipt>();

		readonly Stack<Receipt> _free = new Stack<Receipt>();

		/// <summary>An empty receipt with the next number, already in the book. When the book is full its oldest eighth is dropped and used again.</summary>
		public Receipt Next()
		{
			if (Latest.Count > 0 && Latest.Count >= Most)
			{
				// Several at once: moving the whole list for each sale would be slow.
				var old = System.Math.Min(Latest.Count, Latest.Count - Most + 1 + Most / 8);
				for (var i = 0; i < old; i++) _free.Push(Latest[i]);
				Latest.RemoveRange(0, old);
			}
			var receipt = _free.Count > 0 ? _free.Pop() : new Receipt();
			receipt.Clear();
			receipt.Number = ++LastNumber;
			Latest.Add(receipt);
			return receipt;
		}

		/// <summary>Null when it is not in the book any more.</summary>
		public Receipt Find(long number)
		{
			if (Latest.Count == 0) return null;
			var at = number - Latest[0].Number;
			return at >= 0 && at < Latest.Count ? Latest[(int)at] : null;
		}
	}
}

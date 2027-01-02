using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Till;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The till: every sale is a receipt, paid by card or in cash. The bank keeps a fee and sends card money the next morning.
	/// The drawer gets a float in the morning and is counted in the evening, so what was stolen or given away by mistake shows
	/// up there. Random numbers 210 to 219 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>The line of a dessert on a receipt. Drinks use their own ids.</summary>
		public const string DessertLine = "dessert", SandwichLine = "sandwich", DishLine = "dish";
		/// <summary>Best sellers and sales by hour are kept for so many days.</summary>
		const int DaysInDetail = 7;
		/// <summary>After the player counted the drawer everybody is more careful with cash the next day.</summary>
		const double CountedCare = 0.6;

		/// <summary>The bank sends it tomorrow morning.</summary>
		public double CardMoneyOnTheWay => State.CardMoney;

		/// <summary>The player may close the till now: it is the last hour and nobody counted yet.</summary>
		public bool TillCanBeCounted => State.Open && TickOfDay >= OpenTicks - 60 && TickOfDay < OpenTicks && State.CountedDay != Day;
		/// <summary>The player is counting the drawer instead of serving a guest.</summary>
		public bool Counting { get; private set; }

		/// <summary>True when the player can start to count.</summary>
		public bool StartCounting()
		{
			if (ShiftRole != RoleIds.Cashier || MyOrder != null || !TillCanBeCounted) return false;
			WantsOrder = false;
			return Counting = true;
		}

		/// <summary>The first minute of a day: card money of yesterday arrives and the drawer gets its float.</summary>
		void OpenTill()
		{
			var s = State;
			s.TillDay = Day;
			s.Cash += s.CardMoney + s.Drawer.Money;
			s.CardMoney = 0;
			s.Drawer.Open(Math.Min(Catalog.DrawerFloat, Math.Max(0, Math.Floor(s.Cash))));
			s.Cash -= s.Drawer.Money;
			RecordNormal(SoftwareIds.Pos, ActivityIds.ShiftOpened, 0, (int)s.Drawer.Money);
		}

		/// <summary>The evening: the drawer is counted and its money goes to the rest.</summary>
		void CloseTill(Ledger day)
		{
			var s = State;
			var start = s.Drawer.Float;
			var difference = Math.Round(s.Drawer.Close(out var counted), 2);
			s.Cash += counted;
			RecordNormal(SoftwareIds.Pos, ActivityIds.ShiftClosed, counted - start, (int)day.Served);
			if (Math.Abs(difference) >= 1 && HasSoftware(SoftwareIds.Pos))
				s.Journal.Add(new Activity { Tick = s.Tick, App = SoftwareIds.Pos, Kind = ActivityIds.CashDifference, Negative = difference < 0, Money = difference });
			var old = s.Days.Count - 1 - DaysInDetail;
			if (old >= 0) s.Days[old].Forget();
		}

		/// <summary>Writes the receipt and puts the money where it belongs.</summary>
		void Ring(Order order, bool unpaid, bool stays, string personId)
		{
			var s = State;
			if (s.TillDay != Day) OpenTill();
			var receipt = s.Receipts.Next();
			receipt.Tick = s.Tick;
			receipt.Inside = stays;
			receipt.PersonId = personId;
			receipt.Add(order.Drink.Id, order.Price);
			var snack = order.Food != Snack.None ? order.SnackId : null;
			if (snack != null) receipt.Add(snack, order.SnackPrice);
			var amount = receipt.Pay(unpaid ? PaymentKind.None : order.Card ? PaymentKind.Card : PaymentKind.Cash);

			if (amount > 0 && !unpaid && Chance.Of(s.CustomerNumber, 231) < _untaxedChance)
			{
				receipt.Untaxed = true;
				Untaxed(amount);
			}
			if (receipt.Payment == PaymentKind.Cash) s.Drawer.Take(amount);
			else if (receipt.Payment == PaymentKind.Card)
			{
				var fee = amount * Catalog.CardFee;
				s.CardMoney += amount - fee;
				Book(ref s.Today.CardFees, ref s.Total.CardFees, fee);
				Book(ref s.Today.CardSales, ref s.Total.CardSales, amount);
			}
			Book(ref s.Today.Sales, ref s.Total.Sales, amount);
			s.Today.Count(TickOfDay / HourTicks, amount);
			s.Today.CountItem(order.Drink.Id);
			if (snack != null) s.Today.CountItem(snack);
		}

		Receipt LastReceipt => State.Receipts.Find(State.Receipts.LastNumber);

		/// <summary>Any receipt of the last days that was paid by card and not given back; null when there is none.</summary>
		Receipt CardReceipt(double pick)
		{
			var latest = State.Receipts.Latest;
			var start = (int)(pick * latest.Count);
			for (var i = 0; i < latest.Count; i++)
			{
				var receipt = latest[(start + i) % latest.Count];
				if (receipt.Payment == PaymentKind.Card && receipt.Refunded == 0 && receipt.Total > 0) return receipt;
			}
			return null;
		}

		/// <summary>Takes the money of a failure from where it was.</summary>
		void Take(MoneyFrom from, double money, Receipt receipt)
		{
			var s = State;
			switch (from)
			{
				case MoneyFrom.Bank: s.Cash -= money; break;
				case MoneyFrom.Drawer: s.Drawer.Lose(money); break;
				case MoneyFrom.Receipt:
					if (receipt == null) s.Cash -= money;
					else
					{
						receipt.Refunded = money;
						if (receipt.Payment == PaymentKind.Card) s.CardMoney -= money;
						else s.Drawer.Give(money);
					}
					break;
			}
		}

		// ---- What the owner sees ----

		public string PersonOn(Receipt receipt)
		{
			if (receipt.PersonId == OwnerId) return null;
			return State.Team.Find(e => e.Id == receipt.PersonId)?.Name;
		}

		/// <summary>Sold in the days in detail and today, the best first.</summary>
		public List<KeyValuePair<string, int>> BestSellers()
		{
			var sold = new Dictionary<string, int>();
			void Add(Ledger day)
			{
				if (day.Sold == null) return;
				foreach (var item in day.Sold) sold[item.Id] = (sold.TryGetValue(item.Id, out var count) ? count : 0) + item.Count;
			}
			foreach (var day in State.Days) Add(day);
			Add(State.Today);
			var list = new List<KeyValuePair<string, int>>(sold);
			list.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
			return list;
		}
	}
}

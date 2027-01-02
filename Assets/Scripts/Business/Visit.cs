using System.Collections.Generic;
using System;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.SimUi;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Everything before <see cref="Served"/> still goes on.</summary>
	public enum VisitState { Seated, Waiting, Making, Carried, Served, Left, SoldOut }

	/// <summary>How the guest orders: in the queue, from the phone on the way, or at a table.</summary>
	public enum VisitWay { Queue, Phone, Table }

	public enum Snack { None, Dessert, Sandwich, Dish }

	/// <summary>The player as a guest of the own shop: what they ordered and how it went.</summary>
	public sealed class Visit
	{
		public long Number;
		public VisitWay Way;
		/// <summary>Null until the guest has said what they want.</summary>
		public Drink Drink;
		public Snack Snack;
		/// <summary>In a cup to go, packed; otherwise at a table when one is free.</summary>
		public bool TakeAway;
		/// <summary>A table is kept for this guest.</summary>
		public bool Reserved;
		public VisitState State;
		/// <summary>It is their turn at the till, and the cashier waits for the order.</summary>
		public bool Asked => AskedAt > 0;
		public long AskedAt;
		/// <summary>The minute an order from the phone is wanted at.</summary>
		public long ReadyAt;
		/// <summary>The minute the called waiter comes to the table; 0 when nobody was called.</summary>
		public long WaiterAt;
		public long Since;
		public int Patience;
		/// <summary>Minutes in the queue, or minutes an order from the phone was late.</summary>
		public int Waited;
		public double Price;
		/// <summary>What the guest was told when they ordered; 0 when they were told nothing yet.</summary>
		public int DrinkPrice, SnackPrice;
		/// <summary>0 to 1: the drink, the tables and the floor, the room.</summary>
		public double Coffee, Clean, Comfort;
		/// <summary>What an honest guest would write, 1 to 5.</summary>
		public int Stars;
		/// <summary>One of <see cref="ReasonIds"/>: what the guest remembers most.</summary>
		public string Reason;
	}

	/// <summary>
	/// A visit of the player. The player takes the place of the next guest who would come, so the shop earns neither more nor less
	/// by it. The team serves for real; only the review stays on the phone and never changes the rating. Not saved, like a shift.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>Null when the player is no guest now.</summary>
		public Visit Visit { get; private set; }
		/// <summary>The line of the menu the guest who orders now has chosen already; -1 for everybody else.</summary>
		int _wanted = -1;

		/// <summary>Guests can come in at this minute.</summary>
		public bool DoorsAreOpen => State.Open && !IsNight && !Moving && SupplyNow != Supply.Closed;

		public bool QueueIsFull => State.Queue >= QueueLimit;

		/// <summary>In front of the player; -1 when they do not wait.</summary>
		public int BeforeVisitor => Visit == null ? -1 : State.Line.FindIndex(w => w.Number == Visit.Number);

		string WhyNotVisit(string roleId) =>
			CurrentInterior == null ? "Choose an interior first" : roleId == RoleIds.Client && !State.Open ? "Open the shop first" : roleId == RoleIds.Client && Renovating ? "The workers are still building" : null;

		/// <summary>The visit is not over yet.</summary>
		bool VisitGoesOn => Visit != null && Visit.State < VisitState.Served;

		/// <summary>The player joins the queue; what they want they may say only at the till. False when the doors are closed or the queue is too long.</summary>
		public bool StartVisit(string drinkId = null)
		{
			EndVisit();
			var drink = DrinkOf(drinkId);
			var s = State;
			if ((drinkId != null && drink == null) || !DoorsAreOpen || QueueIsFull) return false;
			Counted();
			Join(s.Total.Arrived);
			var waiter = s.Line[s.Line.Count - 1];
			Visit = new Visit { Number = waiter.Number, Drink = drink, State = VisitState.Waiting, Since = waiter.Since, Patience = waiter.Patience };
			return true;
		}

		/// <summary>Whoever still waits becomes a guest like the others. A table that was kept for a guest who never got the order is free again.</summary>
		public void EndVisit()
		{
			if (VisitGoesOn) FreeTheTable();
			Visit = null;
		}

		/// <summary>The seats of the others get free little by little. The one of the player stays theirs until they have the order; then they sit like everybody.</summary>
		int SeatOfVisitor => VisitGoesOn && Visit.Reserved ? 1 : 0;

		void FreeTheTable()
		{
			if (State.SeatsBusy > 0) State.SeatsBusy -= SeatOfVisitor;
		}

		bool IsVisitor(Waiter waiter) => Visit != null && Visit.State == VisitState.Waiting && waiter.Number == Visit.Number;

		/// <summary>What a guest can choose from.</summary>
		public IEnumerable<Drink> DrinksOnBoard
		{
			get
			{
				for (var i = 0; i < AllDrinks.Length; i++)
					if (_menu[i].On) yield return AllDrinks[i];
			}
		}

		Drink DrinkOf(string id) => id == null ? null : Array.Find(AllDrinks, d => d.Id == id);

		/// <summary>The player takes the place of the next guest.</summary>
		void Counted()
		{
			State.Today.Arrived++;
			State.Total.Arrived++;
			State.HourArrived++;
			State.ArrivalPart -= 1;
		}

		void VisitEnds(VisitState how)
		{
			if (how != VisitState.Served && VisitGoesOn) FreeTheTable();
			Visit.State = how;
			Visit.Waited = (int)Math.Max(0, (Visit.Asked ? Visit.AskedAt : State.Tick) - (Visit.Way == VisitWay.Queue ? Visit.Since : Visit.ReadyAt));
			Visit.Stars = how == VisitState.SoldOut ? 2 : 1;
			Visit.Reason = how == VisitState.SoldOut ? ReasonIds.SoldOut : ReasonIds.Wait;
			_wanted = -1;
		}

		void PayAsVisitor(Order order, IBusinessListener listener)
		{
			OneOf(Visit.Way == VisitWay.Table ? RoleIds.Waiter : RoleIds.Cashier, State.CustomerNumber, out var person, out _);
			var sale = Complete(order, false, person);
			sale.Visitor = true;
			Visit.Price = order.Amount;
			// Sold out in the last minute: the drink comes alone.
			Visit.Snack = order.Food;
			listener?.CustomerServed(sale);
		}

		/// <summary>The cup is in the hand, or on the table: what would an honest guest write?</summary>
		void VisitorHasIt(double annoyed)
		{
			VisitEnds(VisitState.Served);
			(Visit.Coffee, Visit.Clean, Visit.Comfort) = (CoffeeOfTeam, State.Cleanliness, CurrentInterior?.Comfort ?? 0);
			_seen.Clear();
			See(ReasonIds.Quick, ReasonIds.Wait, 1 - annoyed, 0.35);
			See(ReasonIds.GoodCoffee, ReasonIds.BadCoffee, Visit.Coffee, 0.30);
			See(ReasonIds.Clean, ReasonIds.Dirty, Visit.Clean, 0.20);
			See(ReasonIds.Cozy, ReasonIds.Plain, Visit.Comfort, 0.15);
			// As kind as the average guest of Tell, without the luck.
			Visit.Stars = Opinion.Stars(_seen, 0.35);
			var about = _seen[Opinion.About(_seen, Visit.Stars)];
			Visit.Reason = Visit.Stars >= 4 ? about.Praise : about.Complaint;
			_seen.Clear();
		}
	}
}

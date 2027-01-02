using System;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What one guest wants. The player makes it by hand, or the team does.</summary>
	public sealed class Order
	{
		public Drink Drink;
		public bool Dessert;
		public bool Sandwich;
		public bool Dish;
		public Snack Food => Dessert ? Snack.Dessert : Sandwich ? Snack.Sandwich : Dish ? Snack.Dish : Snack.None;
		/// <summary>How it came to the bar, for the player who makes it: from the queue, from a phone or from a table.</summary>
		public VisitWay Way;
		/// <summary>Which dessert, sandwich or dish it is; null for none.</summary>
		public string SnackId;
		/// <summary>The guest does not drink cow milk.</summary>
		public bool PlantMilk;
		public bool WantsToStay;
		public GuestKind Kind;
		/// <summary>Null when it is nobody the shop knows.</summary>
		public Regular Regular;
		/// <summary>What this guest would like to hear about, once they have not asked for it themselves; None when they would not.</summary>
		public Snack Suits;
		/// <summary>The price without a loyalty card.</summary>
		public int FullPrice;
		/// <summary>Pays by card, not in cash.</summary>
		public bool Card;
		/// <summary>What the drink and the dessert or sandwich cost now, and both together.</summary>
		public double Price, SnackPrice;
		public double Amount;
	}

	/// <summary>What one finished piece of the player's own work gave to the business.</summary>
	public sealed class WorkResult
	{
		public string RoleId;
		/// <summary>0 to 1.</summary>
		public double Quality;
		/// <summary>The guest who got the order; only for the barista and the cashier.</summary>
		public Sale? Sale;
		public double Tip;
		/// <summary>Desserts added to the display.</summary>
		public int Desserts;
		/// <summary>What the goods cost that the player ordered.</summary>
		public double Ordered;
		/// <summary>Shop minutes added to the watched stock or the books in order.</summary>
		public int Minutes;
		/// <summary>The drawer was counted; the next day less cash goes wrong.</summary>
		public bool Counted;
		/// <summary>The coffee machine was cleaned in the evening.</summary>
		public bool Cleaned;
		/// <summary>The kind of equipment the manager called the service for; null when it was something else.</summary>
		public string Serviced;
		/// <summary>Who learned something from the manager.</summary>
		public string Taught;
		/// <summary>The bill the accountant paid; null when there was none.</summary>
		public string PaidBill;
		public double Paid;
		/// <summary>Part of the shop that got clean, 0 to 1.</summary>
		public double Clean;
		/// <summary>What the guest wrote about it; null when they wrote nothing.</summary>
		public Review Review;
		/// <summary>What went wrong with the guest; null when nothing did.</summary>
		public Activity Failure;
		/// <summary>The new post on the page; only for marketing.</summary>
		public SocialPost Post;
		/// <summary>The day the new post waits for; 0 when it is online or there is none.</summary>
		public long PostDay;
		/// <summary>What the player got better at, and whether that was the last time somebody had to help.</summary>
		public Skill Skill;
		public bool Mastered;
		/// <summary>How it was as a guest; null for work.</summary>
		public Visit Visit;
		/// <summary>A colleague did it to show how; the player only watched.</summary>
		public bool Shown;
	}

	/// <summary>
	/// The player's own work: one shift in one role, in first person. The rules of what it brings are here, so the views
	/// only report how well a task was done. A shift is not saved: closing the game ends it, what it brought stays.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>When the player does the work of an empty place, somebody still helps once more people wait than this.</summary>
		public const int PatientQueue = 3;
		/// <summary>The most that hands-on work can prepare in advance: one open day.</summary>
		public const int MostMinutes = OpenTicks;
		public const int MostDesserts = 24;
		public const int TaskMinutes = 120;
		public const int TaskDesserts = 6;
		/// <summary>The most a careful order by hand saves of the normal price.</summary>
		public const double HandDiscount = 0.12;
		public const double BooksFactor = 0.25;
		public const double FreshDessertsFactor = 1.6;

		/// <summary>The role the player works in now; null when the player only manages.</summary>
		public string ShiftRole { get; private set; }
		/// <summary>The guest the player serves now. Still counted in the queue until the order is done.</summary>
		public Order MyOrder { get; private set; }
		/// <summary>The player is free: the next guest is theirs, before the team takes them.</summary>
		public bool WantsOrder { get; set; }

		public string WhyNotWork(string roleId)
		{
			if (Catalog.IsVisitor(roleId)) return WhyNotVisit(roleId);
			if (Catalog.Role(roleId) == null) return "Unknown role";
			if (Renovating) return "The workers are still building";
			if ((roleId == RoleIds.Waiter || roleId == RoleIds.Chef) && CurrentInterior != null && Seats == 0) return "There are no tables here";
			return WhatIsMissingFor(roleId) ?? (State.Open ? null : "Open the shop first");
		}

		public string StartShift(string roleId)
		{
			var problem = WhyNotWork(roleId);
			if (problem != null) return problem;
			EndShift();
			// The owner and a guest look at the shop: the team works as if nobody was there.
			if (Catalog.IsVisitor(roleId)) return null;
			ShiftRole = roleId;
			PlayerWorks();
			_ratesReady = false;
			LookAtTeam();
			return null;
		}

		/// <summary>The guest the player was serving goes back to the team.</summary>
		public void EndShift()
		{
			ShiftRole = null;
			MyOrder = null;
			TableOrder = null;
			WantsOrder = Counting = false;
			GuestIsCalm = false;
			Draft = null;
			_ratesReady = false;
			LookAtTeam();
		}

		/// <summary>Guests the team may take: the player's own guest is not one of them.</summary>
		int TeamQueue => State.Queue - (MyOrder != null ? 1 : 0);

		/// <summary>True while the team, or the owner behind it, serves the queue by itself.</summary>
		bool TeamServes
		{
			get
			{
				var alone = (ShiftRole == RoleIds.Barista || ShiftRole == RoleIds.Cashier) && Here(ShiftRole) == 0;
				return TeamQueue > (alone ? PatientQueue : 0);
			}
		}

		void TakeOrder(IBusinessListener listener)
		{
			if (ShiftRole == RoleIds.Waiter || ShiftRole == RoleIds.Chef)
			{
				TakeTable();
				return;
			}
			if (!WantsOrder || MyOrder != null || State.Queue == 0 || (ShiftRole != RoleIds.Barista && ShiftRole != RoleIds.Cashier)) return;
			_guest = RegularOf(State.Line[0].Number);
			MyOrder = NextOrder(out var missing);
			_guest = null;
			if (MyOrder == null)
			{
				LeaveWithout(TakeFromLine(false), missing, listener);
				return;
			}
			WhatSuits(MyOrder);
			if (ShiftRole == RoleIds.Barista) WhereFrom(MyOrder);
			_myPatienceAtStart = (int)(LearnedPart(ShiftRole) < 0.34 ? ServedPatience * BeginnerTime : ServedPatience);
			_myPatience = _myPatienceAtStart;
		}

		/// <summary>The player finished a task of the role this well (0 to 1). Null when there was nothing to finish.</summary>
		public WorkResult FinishWork(double quality, Skill skill = null)
		{
			if (ShiftRole == null || !State.Open) return null;
			quality = Clamp(quality, 0, 1);
			PlayerWorks();
			var s = State;
			var result = new WorkResult { RoleId = ShiftRole, Quality = quality };
			switch (ShiftRole)
			{
				case RoleIds.Barista:
				case RoleIds.Cashier:
					if (MyOrder == null)
					{
						if (!Counting) return null;
						Counting = false;
						if (ShiftRole == RoleIds.Barista)
						{
							if (quality >= 0.5) s.CleanedDay = Day;
							result.Cleaned = true;
							break;
						}
						if (quality >= 0.5) s.CountedDay = Day;
						result.Counted = true;
						break;
					}
					var order = MyOrder;
					var patience = MyGuestPatience;
					_guest = State.Regulars.Contains(order.Regular) ? order.Regular : null;
					TakeFromLine(true);
					MyOrder = null;
					WantsOrder = false;
					var sale = Complete(order, _guest == null && Chance.Of(s.Total.Served + 1, 108) < UnpaidByHand, OwnerId);
					result.Failure = FailByHand(order, quality, ref sale);
					result.Sale = sale;
					// Good work gets a tip, and people remember a bad coffee longer than a good one.
					result.Tip = quality < 0.6 || sale.Unpaid ? 0 : Math.Round(order.Amount * 0.25 * quality);
					s.Cash += result.Tip;
					s.Today.Sales += result.Tip;
					s.Total.Sales += result.Tip;
					LastReceipt.Tip = result.Tip;
					Rate(0.002 * (quality - 0.5));
					// Who runs away writes nothing.
					if (!sale.Unpaid) result.Review = TellAboutPlayer(quality, patience);
					if (_guest != null)
					{
						if (ShiftRole == RoleIds.Barista) _guest.Known = true;
						Visited(_guest, order, 1 - patience, quality, sale.Refund, OwnerId, null);
					}
					else if (!sale.Unpaid && !sale.Refund) MayComeAgain(order, 1 - patience, quality, null);
					_guest = null;
					break;
				case RoleIds.Manager:
					Rate(quality >= 0.5 ? 0.008 * quality : -0.004);
					var service = quality >= 0.5 ? ServiceAsked : null;
					ServiceAsked = null;
					if (service != null && CallService(service) == null) result.Serviced = service;
					else result.Taught = Teach(quality)?.Name;
					break;
				case RoleIds.PastryCook:
					result.Desserts = Math.Min(Math.Min(MostDesserts - s.FreshDesserts, CanBake), (int)Math.Round(TaskDesserts * quality));
					Bake(result.Desserts);
					break;
				case RoleIds.Purchasing:
					result.Minutes = Add(ref s.SupplyMinutes, quality);
					result.Ordered = OrderByHand(quality);
					break;
				case RoleIds.Accountant:
					result.Minutes = Add(ref s.BookMinutes, quality);
					// Sales that were forgotten get their receipt, and the next bill is paid.
					Untaxed(-0.5 * quality * s.UntaxedSales);
					var next = quality >= 0.5 ? NextBill : null;
					if (next != null && Settle(next, null)) (result.PaidBill, result.Paid) = (next.Kind, next.Amount);
					break;
				case RoleIds.Marketing:
					if (Draft != null) PostOrPlan(Draft, quality, result);
					Draft = null;
					break;
				case RoleIds.Cleaner:
					var before = s.Cleanliness;
					s.Cleanliness = Math.Min(1, before + 0.08 * quality);
					result.Clean = s.Cleanliness - before;
					break;
				case RoleIds.Waiter:
				case RoleIds.Chef:
					if (TableOrder == null) return null;
					result.Sale = SellAtTable();
					result.Tip = quality < 0.6 ? 0 : Math.Round(result.Sale.Value.Amount * 0.3 * quality);
					s.Cash += result.Tip;
					s.Today.Sales += result.Tip;
					s.Total.Sales += result.Tip;
					LastReceipt.Tip = result.Tip;
					Rate(0.006 * (quality - 0.5));
					break;
			}
			if (skill != null) Learn(skill, result);
			_ratesReady = false;
			return result;
		}

		/// <summary>A colleague finished a task to show it: a guest is served like by the team, the rest was only practice.</summary>
		public WorkResult FinishShowing()
		{
			if (ShiftRole == null || !State.Open) return null;
			var result = new WorkResult { RoleId = ShiftRole, Quality = 1, Shown = true };
			if (ShiftRole == RoleIds.Barista || ShiftRole == RoleIds.Cashier)
			{
				if (MyOrder == null)
				{
					if (!Counting) return null;
					Counting = false;
					if (ShiftRole == RoleIds.Barista) (State.CleanedDay, result.Cleaned) = (Day, true);
					else (State.CountedDay, result.Counted) = (Day, true);
					MarkShown(ShiftRole);
					return result;
				}
				var order = MyOrder;
				TakeFromLine(true);
				MyOrder = null;
				WantsOrder = false;
				result.Sale = Complete(order, false, OwnerId);
				if (State.Regulars.Contains(order.Regular)) Visited(order.Regular, order, 0.2, 0.9, false, null, null);
				_ratesReady = false;
			}
			if (ShiftRole == RoleIds.Waiter || ShiftRole == RoleIds.Chef)
			{
				if (TableOrder == null) return null;
				result.Sale = SellAtTable();
			}
			MarkShown(ShiftRole);
			return result;
		}

		/// <summary>What the manager talks about now: the service comes when the task is done well.</summary>
		public string ServiceAsked { get; set; }

		void Rate(double change) => State.Rating = Clamp(State.Rating + change, 1, 5);

		static int Add(ref int minutes, double quality)
		{
			var added = Math.Min(MostMinutes - minutes, (int)Math.Round(TaskMinutes * quality));
			minutes += added;
			return added;
		}

		/// <summary>One open minute less of everything prepared by hand.</summary>
		void UseMinutes()
		{
			UseMinute(ref State.SupplyMinutes);
			UseMinute(ref State.BookMinutes);
		}

		void UseMinute(ref int minutes)
		{
			if (minutes > 0 && --minutes == 0) _ratesReady = false;
		}
	}
}

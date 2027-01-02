using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The words for what the programs record. English is the key of the translation.</summary>
	public static class JournalTexts
	{
		static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
		{
			[ActivityIds.Unpaid] = "Left without paying",
			[ActivityIds.Refund] = "Money back for a bad drink",
			[ActivityIds.ShortChange] = "Too much change given",
			[ActivityIds.TillTheft] = "Money stolen from the till",
			[ActivityIds.FakeMoney] = "Fake banknote in the till",
			[ActivityIds.Chargeback] = "The bank took a payment back",
			[ActivityIds.DessertTheft] = "Desserts stolen: {0}",
			[ActivityIds.Spoiled] = "Milk spoiled, litres: {0}",
			[ActivityIds.ShortDelivery] = "Supplier brought too little",
			[ActivityIds.Broken] = "Cups broken: {0}",
			[ActivityIds.Late] = "Came late to work",
			[ActivityIds.NotCollected] = "Online order not picked up",
			[ActivityIds.CardAbuse] = "Free coffee taken twice",
			[ActivityIds.DaySales] = "Sales of the day: {0}",
			[ActivityIds.DaySupplies] = "Ingredients of the day",
			[ActivityIds.DayTaxes] = "Taxes of the day",
			[ActivityIds.DayWages] = "Wages of the day",
			[ActivityIds.ServiceDone] = "Service done: {1}",
			[ActivityIds.BrokeDown] = "Broken: {1}",
			[ActivityIds.Repaired] = "Works again: {1}",
			[ActivityIds.GoalReached] = "Goal reached: {1}",
			[ActivityIds.PlanChanged] = "The plan of the CRM now: {1}",
			[ActivityIds.PlanStopped] = "The CRM was not paid, the plan now: {1}",
			[ActivityIds.WorksDone] = "The new interior is ready, the doors are open",
			[ActivityIds.GuestJoined] = "A new regular guest",
			[ActivityIds.PointsUsed] = "Free coffee with a card",
			[ActivityIds.GuestLost] = "A regular went to a competitor, visits: {0}",
			[ActivityIds.PowerCut] = "No electricity, hours: {0}",
			[ActivityIds.NoWater] = "No water, hours: {0}",
			[ActivityIds.Blogger] = "A food blogger wrote about you, days: {0}",
			[ActivityIds.Inspection] = "Inspection of the kitchen",
			[ActivityIds.BeansJump] = "Beans cost more this month: +{0}%",
			[ActivityIds.Returned] = "Money came back",
			[ActivityIds.Delivery] = "Goods delivered: {1}",
			[ActivityIds.StockCount] = "Stock counted",
			[ActivityIds.WrittenOff] = "Out of date, thrown away: {1}",
			[ActivityIds.RanOut] = "Sold out: {1}",
			[ActivityIds.ShiftWorked] = "Shifts of the day, people: {0}",
			[ActivityIds.Overtime] = "Overtime of the week, hours: {0}",
			[ActivityIds.Sick] = "Ill, days: {0}",
			[ActivityIds.Resigned] = "Leaves the shop, days left: {0}",
			[ActivityIds.WagesPaid] = "Wages paid",
			[ActivityIds.BillPaid] = "Bill paid: {1}",
			[ActivityIds.TaxPaid] = "Taxes paid: {1}",
			[ActivityIds.ReportFiled] = "Tax report filed",
			[ActivityIds.LatePayment] = "Not paid in time: {1}",
			[ActivityIds.Fine] = "Fine of the tax office",
			[ActivityIds.ShiftOpened] = "Till opened, change in it: {0}",
			[ActivityIds.ShiftClosed] = "Till closed, receipts: {0}",
			[ActivityIds.CashDifference] = "The drawer does not match",
		};

		public static string Title(Activity activity) => Titles.TryGetValue(activity.Kind, out var text) ? Texts.It(text, UiKit.Whole(activity.Count), Goods(activity.ItemId)) : activity.Kind;

		static string Goods(string id)
		{
			switch (id)
			{
				case BillIds.Rent: return Texts.It("rent");
				case BillIds.Power: return Texts.It("electricity");
				case BillIds.Software: return Texts.It("CRM");
				case BillIds.Tax: return Texts.It("taxes");
				case BillIds.Social: return Texts.It("social tax");
				case BillIds.Fine: return Texts.It("fine");
				case BillIds.Equipment: return Texts.It("machines and service");
				case BillIds.Loan: return Texts.It("loan");
				case BillIds.Partner: return Texts.It("partner");
				case GoalIds.FirstProfit: return Texts.It("a month with a profit");
				case GoalIds.NoDebts: return Texts.It("no debts");
				case GoalIds.MoneyBack: return Texts.It("the start money is earned back");
				case GoalIds.Rating: return Texts.It("rating 4.5");
				case GoalIds.SecondShop: return Texts.It("a second shop");
			}
			if (SoftwareLibrary.Plan(id) is Plan plan) return plan.FullName;
			if (System.Array.IndexOf(EquipmentKinds.All, id) >= 0) return Texts.It(EquipmentKinds.Name(id));
			foreach (var goods in Catalog.Ingredients)
				if (goods.Id == id) return Texts.It(goods.Name);
			return Texts.It(Catalog.Supplier(id)?.Name);
		}

		/// <summary>The number of the receipt a failure is about; null when it is about something else.</summary>
		public static string Receipt(Activity activity)
		{
			return long.TryParse(activity.ItemId, out var number) ? Texts.It("receipt {0}", number) : null;
		}

		public static IEnumerable<string> All() => Titles.Values;
		public static bool Knows(string kind) => Titles.ContainsKey(kind);
	}
}

using System.Linq;
using System;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class CalendarTests
	{
		[Test]
		public void ANewBusiness_BeginsToday()
		{
			var state = new BusinessState();
			Business.BeginOn(state, Business.FirstDateOf(state, new DateTime(2026, 12, 30, 15, 0, 0)));
			var business = new Business(state);
			Assert.AreEqual("30/12/2026", business.Written(1));
			Assert.AreEqual("31/12/2026", business.Written(2));
			Assert.AreEqual("01/01/2027", business.Written(3));
			Assert.AreEqual(2, business.WeekdayOf(1), "A Wednesday");
			Assert.AreEqual("New Year", business.OutsideOn(3).Holiday.Name);
		}

		[Test]
		public void AnOldSave_IsAtTodayAndPaysNothingTwice()
		{
			var state = new BusinessState { Tick = 270 * Business.DayTicks + 58, BilledMonth = 8 };
			var first = Business.FirstDateOf(state, new DateTime(2026, 12, 30));
			Business.BeginOn(state, first);
			var business = new Business(state);
			Assert.AreEqual("30/12/2026", business.Written(business.Day));
			var billed = state.BilledMonth;
			Business.BeginOn(state, Business.FirstDateOf(state, new DateTime(2027, 5, 1)));
			Assert.AreEqual(first, state.StartDate, "The date is given once");
			Assert.AreEqual(billed, state.BilledMonth);
		}

		[Test]
		public void Easter_MovesWithTheYear()
		{
			var business = new Business(new BusinessState { StartDate = Business.NumberOf(new DateTime(2026, 1, 1)) });
			long Day(int year, int month, int day) => (long)(new DateTime(year, month, day) - new DateTime(2026, 1, 1)).TotalDays + 1;
			foreach (var day in new[] { Day(2026, 4, 12), Day(2027, 5, 2), Day(2028, 4, 16) }) Assert.AreEqual("Easter", business.OutsideOn(day).Holiday?.Name, business.Written(day));
		}

		/// <summary>The months of the game became those of the calendar in the middle of one: what was not billed is billed once, and nothing twice.</summary>
		[Test]
		public void AnOldSave_GetsOneBillForTheDaysSinceTheLastOne()
		{
			var before = new Business(new BusinessState { Cash = 900000 });
			before.UseInterior(InteriorIds.Cozy);
			before.ChoosePlan(PlanIds.Start);
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier }) Crew.Hire(before, role);
			before.OpenShop();
			before.Advance(Business.DayTicks * 45 + 200);
			var state = before.State;
			// As such a save was: billed on day 31, and 15 days since then.
			(state.StartDate, state.BilledMonth, state.OwedFrom) = (0, 1, 0);
			state.Bills.Clear();
			state.RentOwed = Catalog.DayRent * 15;
			(state.PartnerMoney, state.PartnerPart) = (50000, 0.3);

			var today = new DateTime(2026, 12, 30);
			Business.BeginOn(state, Business.FirstDateOf(state, today));
			var business = new Business(state);
			Assert.AreEqual(46, business.Day);
			Assert.AreEqual(31, state.OwedFrom);
			var guess = -business.NextPayments().Find(p => p.Kind == BillIds.Rent).Amount;
			while (business.DateOn(business.Day) < new DateTime(2027, 1, 1))
			{
				Assert.IsFalse(state.Bills.Exists(b => b.Kind == BillIds.Rent || b.Kind == BillIds.Partner), "Not before the month is over");
				business.Advance(1);
			}
			business.Advance(1);
			var rent = state.Bills.Find(b => b.Kind == BillIds.Rent).Amount;
			Assert.AreEqual(Catalog.DayRent * 17, rent, Catalog.DayRent * 0.7);
			Assert.AreEqual(rent, guess, Catalog.DayRent * 1.5);
			var profit = state.Days.GetRange(state.Days.Count - 17, 17).Sum(d => d.Profit + d.Finance);
			Assert.Greater(profit, 0);
			Assert.AreEqual(profit * business.PartOfOthers, state.Bills.Find(b => b.Kind == BillIds.Partner).Amount, 0.02);

			// The next month is a usual one.
			var rents = 0;
			for (var last = business.Day + 31; business.Day <= last;)
			{
				var had = state.Bills.Find(b => b.Kind == BillIds.Rent);
				business.Advance(1);
				var bill = state.Bills.Find(b => b.Kind == BillIds.Rent);
				if (bill == null || bill == had) continue;
				rents++;
				Assert.AreEqual(Catalog.DayRent * 31, bill.Amount, Catalog.DayRent * 0.1);
			}
			Assert.AreEqual(1, rents);
		}
	}
}

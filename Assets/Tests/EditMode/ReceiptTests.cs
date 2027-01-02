using System;
using System.Linq;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Till;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class ReceiptTests
	{
		static Business NewShop(bool allSoftware, params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 300000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			if (allSoftware) business.ChoosePlan(PlanIds.Pro);
			foreach (var role in roles) Crew.Hire(business, role);
			business.OpenShop();
			return business;
		}

		static Business Copy(Business business) => new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(business.State)));

		[Test]
		public void Receipts_AddUpToTheSalesOfTheDay()
		{
			var business = NewShop(true);
			business.State.Receipts.Most = 100000;
			business.Advance(Business.DayTicks * 3);
			for (var day = 0; day < 3; day++)
			{
				var receipts = business.State.Receipts.Latest.Where(r => r.Tick / Business.DayTicks == day).ToList();
				var ledger = business.State.Days[day];
				Assert.AreEqual(ledger.Sales, receipts.Sum(r => r.Total + r.Tip), 0.001);
				Assert.AreEqual(ledger.Served, receipts.Count);
				Assert.AreEqual(ledger.CardSales, receipts.Where(r => r.Payment == PaymentKind.Card).Sum(r => r.Total), 0.001);
				Assert.AreEqual(ledger.CardSales * Catalog.CardFee, ledger.CardFees, 0.0051);
				Assert.AreEqual(ledger.Served, ledger.Sold.Where(s => s.Id != Business.DessertLine && s.Id != Business.DishLine).Sum(s => s.Count));
				foreach (var receipt in receipts) Assert.AreEqual(receipt.Total, receipt.Lines.Sum(l => l.Price) - receipt.Discount, 0.001);
			}
		}

		[Test]
		public void MostGuests_PayByCard()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 60);
			Assert.AreEqual(Catalog.CardShare, business.State.Total.CardSales / business.State.Total.Sales, 0.03);
		}

		[Test]
		public void DrawerAndCards_HoldTheSalesOfToday()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.State.Receipts.Most = 100000;
			for (var i = 0; i < 40; i++)
			{
				business.Advance(200);
				var state = business.State;
				if ((int)(business.State.Tick % Business.DayTicks) == 0 || (int)(business.State.Tick % Business.DayTicks) >= Business.OpenTicks) continue;
				var today = state.Receipts.Latest.Where(r => r.Tick / Business.DayTicks + 1 == business.Day).ToList();
				var cash = today.Where(r => r.Payment == PaymentKind.Cash).Sum(r => r.Total - r.Refunded);
				Assert.AreEqual(state.Drawer.Float + cash, state.Drawer.Expected, 0.001);
				Assert.LessOrEqual(state.Drawer.Money, state.Drawer.Expected + 0.001);
				Assert.GreaterOrEqual(state.Drawer.Money, 0);
			}
		}

		[Test]
		public void CardMoney_ArrivesTheNextMorningAlsoAfterALoad()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.OpenTicks);
			var waiting = business.CardMoneyOnTheWay;
			Assert.Greater(waiting, 500);
			Assert.AreEqual(0, business.State.Drawer.Money, "Counted and empty at night");
			var loaded = Copy(business);
			var worth = loaded.Worth;
			var cash = loaded.State.Cash;
			loaded.Advance(Business.DayTicks - Business.OpenTicks);
			Assert.AreEqual(cash, loaded.State.Cash, "Not at night");
			loaded.Advance(1);
			Assert.Less(loaded.CardMoneyOnTheWay, 200);
			Assert.Greater(loaded.State.Cash + loaded.State.Drawer.Money + loaded.StockValue, worth - 200);
		}

		[Test]
		public void MoneyFailures_PointAtTheirReceipt()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.State.Receipts.Most = 100000;
			var refunds = 0;
			var chargebacks = 0;
			var change = 0;
			for (var day = 0; day < 60; day++)
			{
				var before = business.State.Journal.LastId;
				business.Advance(Business.DayTicks);
				foreach (var activity in business.State.Journal.Latest.Where(a => a.Id > before))
				{
					if (activity.Kind != ActivityIds.Refund && activity.Kind != ActivityIds.Chargeback && activity.Kind != ActivityIds.ShortChange && activity.Kind != ActivityIds.Unpaid) continue;
					var receipt = business.State.Receipts.Find(long.Parse(activity.ItemId));
					Assert.IsNotNull(receipt, activity.Kind);
					Assert.IsNotNull(JournalTexts.Receipt(activity));
					switch (activity.Kind)
					{
						case ActivityIds.Refund:
							refunds++;
							Assert.AreEqual(-activity.Money, receipt.Refunded);
							break;
						case ActivityIds.Chargeback:
							chargebacks++;
							Assert.AreEqual(PaymentKind.Card, receipt.Payment);
							Assert.AreEqual(receipt.Total, receipt.Refunded);
							break;
						case ActivityIds.ShortChange:
							change++;
							Assert.AreEqual(PaymentKind.Cash, receipt.Payment);
							break;
						default: Assert.AreEqual(PaymentKind.None, receipt.Payment); break;
					}
				}
			}
			Assert.Greater(refunds, 0);
			Assert.Greater(chargebacks, 0);
			Assert.Greater(change, 0);
		}

		[Test]
		public void Evening_FindsTheMissingCash()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			var found = 0;
			for (var day = 0; day < 60; day++)
			{
				var before = business.State.Journal.LastId;
				business.Advance(Business.DayTicks);
				var today = business.State.Journal.Latest.Where(a => a.Id > before).ToList();
				Assert.AreEqual(1, today.Count(a => a.Kind == ActivityIds.ShiftOpened));
				Assert.AreEqual(1, today.Count(a => a.Kind == ActivityIds.ShiftClosed));
				var gone = today.Where(a => Failure.Of(a.Kind)?.From == MoneyFrom.Drawer).Sum(a => a.Money);
				var difference = today.Find(a => a.Kind == ActivityIds.CashDifference);
				Assert.AreEqual(gone, difference?.Money ?? 0, 0.01);
				if (difference == null) continue;
				Assert.IsTrue(difference.Negative);
				found++;
			}
			Assert.Greater(found, 3);
		}

		[Test]
		public void PlayerCountsTheDrawer_OnceInTheLastHour()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(300);
			Assert.IsNull(business.StartShift(RoleIds.Cashier));
			Assert.IsFalse(business.StartCounting(), "Too early");
			business.Advance(Business.OpenTicks - 30 - (int)(business.State.Tick % Business.DayTicks));
			var job = (CashierJob)Jobs.Create(RoleIds.Cashier, business, 1);
			job.Update(0.1);
			Assert.IsTrue(business.Counting);
			Assert.IsNull(business.MyOrder);
			var worth = business.Worth;
			var result = business.FinishWork(1, Learning.Find(RoleIds.Cashier, "Cash and change"));
			Assert.IsTrue(result.Counted);
			Assert.IsNull(result.Sale);
			Assert.AreEqual(worth, business.Worth, 0.001);
			Assert.AreEqual(business.Day, business.State.CountedDay);
			Assert.IsFalse(business.StartCounting(), "Once a day");
		}

		[Test]
		public void Save_StaysSmallAndTheBookIsCapped()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 80);
			Assert.That(business.State.Receipts.Latest.Count, Is.InRange(ReceiptBook.Kept * 7 / 8, ReceiptBook.Kept));
			Assert.AreEqual(business.State.Total.Served, business.State.Receipts.LastNumber);
			Assert.LessOrEqual(business.State.Days.Count(d => d.Sold != null), 7);
			TestContext.WriteLine("receipts " + JsonConvert.SerializeObject(business.State.Receipts).Length + ", all " + JsonConvert.SerializeObject(business.State).Length);
		}

		[Test]
		public void OldSave_OpensATill()
		{
			var business = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 5 + 333);
			var json = Newtonsoft.Json.Linq.JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "Receipts", "Drawer", "CardMoney", "TillDay", "CountedDay" }) Assert.IsTrue(json.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			old.Advance(Business.DayTicks * 10);
			Assert.Greater(old.State.Receipts.LastNumber, 100);
			Assert.IsTrue(old.State.Open);
		}

		[Test]
		public void TimeAway_WritesTheSameReceipts()
		{
			var watched = NewShop(true, RoleIds.Barista, RoleIds.Cashier);
			watched.Advance(Business.DayTicks + 395);
			var away = Copy(watched);
			away.Advance(Business.DayTicks * 9);
			for (var i = 0; i < Business.DayTicks * 9 / 7; i++) watched.Advance(7);
			watched.Advance(Business.DayTicks * 9 % 7);
			Assert.AreEqual(JsonConvert.SerializeObject(away.State), JsonConvert.SerializeObject(watched.State));
		}
	}
}

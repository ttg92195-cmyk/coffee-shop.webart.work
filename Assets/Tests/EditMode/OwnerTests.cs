using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>What the owner decides: the program, the interior, the brand and whose money it is.</summary>
	public sealed class OwnerTests
	{
		static Business NewShop(double cash = 200000, string plan = PlanIds.Start, int days = 0)
		{
			var business = new Business(new BusinessState { Cash = cash });
			Assert.IsNull(business.UseInterior(InteriorIds.Cozy));
			Assert.IsNull(business.ChoosePlan(plan));
			Assert.IsTrue(business.OpenShop());
			business.Advance(Business.DayTicks * days);
			return business;
		}

		static Business Copy(Business business) => new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(business.State)));

		// ---- Program ----

		[Test]
		public void Plan_IsPaidAMonthAhead()
		{
			var business = new Business(new BusinessState { Cash = 200000 });
			var worth = business.Worth;
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			var fee = business.ProgramPlan.MonthFee;
			Assert.AreEqual(200000 - fee, business.State.Cash, 0.01);
			Assert.AreEqual(worth, business.Worth, 0.01, "Paid days are still money");
			Assert.AreEqual(business.Day + 30, business.State.ProgramUntil);
			Assert.AreEqual("Your plan", business.WhyNotChoosePlan(PlanIds.Start));
		}

		[Test]
		public void DearerPlan_WorksAtOnceForTheDaysThatAreLeft()
		{
			var business = NewShop(days: 10);
			var (until, cash) = (business.State.ProgramUntil, business.State.Cash);
			var left = until - business.Day;
			var difference = SoftwareLibrary.Plan(PlanIds.Pro).MonthFee - SoftwareLibrary.Plan(PlanIds.Start).MonthFee;
			Assert.IsNull(business.ChoosePlan(PlanIds.Pro));
			Assert.IsTrue(business.HasSoftware(SoftwareIds.Stock));
			Assert.AreEqual(until, business.State.ProgramUntil, "The month stays the same");
			Assert.AreEqual(difference * left / 30.0, cash - business.State.Cash, 1.01);
		}

		[Test]
		public void CheaperPlan_WaitsForTheEndOfTheMonth()
		{
			var business = NewShop(plan: PlanIds.Pro, days: 5);
			var (until, cash) = (business.State.ProgramUntil, business.State.Cash);
			Assert.IsNull(business.ChoosePlan(PlanIds.Free));
			Assert.AreEqual(cash, business.State.Cash);
			Assert.AreEqual(PlanIds.Pro, business.State.ProgramPlan);
			Assert.IsNull(business.ChoosePlan(PlanIds.Start), "Another choice");
			Assert.IsNull(business.ChoosePlan(PlanIds.Pro), "It can be taken back");
			Assert.IsNull(business.State.NextPlan);
			business.ChoosePlan(PlanIds.Free);
			business.Advance(Business.DayTicks * (until - business.Day - 1));
			Assert.AreEqual(PlanIds.Pro, business.State.ProgramPlan, "Paid until the last day");
			business.Advance(Business.DayTicks + 1);
			Assert.AreEqual(PlanIds.Free, business.State.ProgramPlan);
			Assert.IsTrue(business.State.Open, "The shop works on the free plan");
			var served = business.State.Total.Served;
			business.Advance(Business.DayTicks * 3);
			Assert.Greater(business.State.Total.Served, served);
			Assert.AreEqual(0, business.State.SoftwareOwed, 0.001);
			Assert.IsTrue(business.State.Journal.Latest.Any(a => a.Kind == ActivityIds.PlanChanged));
		}

		[Test]
		public void Plan_IsRenewedByItself()
		{
			var business = NewShop();
			var until = business.State.ProgramUntil;
			business.Advance(Business.DayTicks * 31);
			Assert.AreEqual(until + 30, business.State.ProgramUntil);
			Assert.AreEqual(PlanIds.Start, business.State.ProgramPlan);
			Assert.AreEqual(SoftwareLibrary.Plan(PlanIds.Start).MonthFee * 31 / 30.0, business.State.Total.Software, SoftwareLibrary.Plan(PlanIds.Start).MonthFee * 0.05);
		}

		[Test]
		public void UnpaidPlan_BecomesTheFreeOne()
		{
			var business = NewShop();
			business.State.ProgramUntil = business.Day + 1;
			business.State.Team.Clear();
			for (var i = 0; i < Business.UnpaidDays; i++)
			{
				business.State.Cash = -100000;
				business.Advance(Business.DayTicks);
				Assert.AreEqual(PlanIds.Start, business.State.ProgramPlan, "Day " + i);
			}
			Assert.IsTrue(business.PlanIsLate);
			business.State.Cash = -100000;
			business.Advance(Business.DayTicks + 1);
			Assert.AreEqual(PlanIds.Free, business.State.ProgramPlan);
			Assert.IsFalse(business.HasSoftware(SoftwareIds.Pos));
		}

		// ---- Renovation ----

		[Test]
		public void FirstInterior_IsReadyAtOnce()
		{
			var business = new Business(new BusinessState { Cash = 200000 });
			var offer = business.OfferOf(InteriorIds.Cozy);
			Assert.AreEqual(0, offer.Days);
			Assert.AreEqual(Catalog.Interior(InteriorIds.Cozy).Price, offer.Price);
		}

		[Test]
		public void NewInterior_CostsMoneyAndDaysWithClosedDoors()
		{
			var business = NewShop(days: 5);
			var offer = business.OfferOf(InteriorIds.Loft);
			Assert.Greater(offer.Days, 1);
			Assert.Greater(offer.Price, Catalog.Interior(InteriorIds.Loft).Price);
			var (cash, posts, served, day, rent) = (business.State.Cash, business.State.Page.LastId, business.State.Total.Served, business.Day, business.State.Total.Rent);
			Assert.IsNull(business.Renovate(InteriorIds.Loft, true));
			Assert.AreEqual(cash - offer.Price, business.State.Cash, 0.01);
			Assert.AreEqual(InteriorIds.Cozy, business.State.InteriorId, "Not ready yet");
			Assert.IsNotNull(business.WhyNotRenovate(InteriorIds.Garden));
			Assert.IsNotNull(business.WhyNotWork(RoleIds.Barista));
			Assert.IsNotNull(business.Move(LocationIds.Mall));
			business.Advance(Business.DayTicks * (offer.Days - 1));
			Assert.IsTrue(business.Renovating);
			Assert.AreEqual(served, business.State.Total.Served, "The doors are closed");
			Assert.Greater(business.State.Total.Rent, rent, "The rent goes on");
			business.Advance(Business.DayTicks + Business.DayTicks / 2);
			Assert.IsFalse(business.Renovating);
			Assert.AreEqual(InteriorIds.Loft, business.State.InteriorId);
			Assert.AreEqual(day + offer.Days, business.Day);
			Assert.GreaterOrEqual(business.State.Page.LastId, posts + 2, "The page told about both");
			Assert.IsTrue(business.IsFamous);
			Assert.Greater(business.State.Total.Served, served);
			// The old furniture is in the storage: cheaper, never free.
			Assert.That(business.OfferOf(InteriorIds.Cozy).Price, Is.InRange(1, Catalog.Interior(InteriorIds.Loft).Price));
		}

		[Test]
		public void QuietRenovation_IsNotOnThePage()
		{
			var business = NewShop(days: 2);
			business.Renovate(InteriorIds.Loft, false);
			business.Advance(Business.DayTicks * 8);
			Assert.IsFalse(business.State.Page.Posts.Any(p => p.Text == SocialTexts.Closing || p.Text == SocialTexts.NewLook));
			Assert.IsFalse(business.IsFamous);
		}

		[Test]
		public void Renovation_IsTheSameWatchedAndAway()
		{
			var watched = NewShop(days: 3);
			watched.Renovate(InteriorIds.Garden, true);
			var away = Copy(watched);
			for (var i = 0; i < Business.DayTicks * 9; i++) watched.Advance(1);
			away.Advance(Business.DayTicks * 9);
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
			Assert.AreEqual(InteriorIds.Garden, away.State.InteriorId);
		}

		[Test]
		public void WithoutMoney_NobodyBuilds()
		{
			var business = NewShop(days: 1);
			business.State.Cash = 10000;
			Assert.AreEqual("Not enough money", business.Renovate(InteriorIds.Loft, true));
			Assert.IsFalse(business.Renovating);
		}

		// ---- Brand ----

		[Test]
		public void PopularShop_HasMoreGuests()
		{
			double Guests(double known)
			{
				var business = NewShop();
				business.State.Popularity = known;
				business.Advance(Business.DayTicks);
				return business.State.Total.Served + business.State.Total.Lost;
			}
			Assert.Greater(Guests(1), Guests(0) * 1.2);
		}

		[Test]
		public void NewShop_IsUnknownAndABrandHelps()
		{
			var plain = NewShop();
			Assert.AreEqual(Business.NewShopPopularity, plain.State.Popularity);
			Assert.Less(plain.PopularityFactor, 1);
			var known = NewShop();
			Assert.IsNotNull(known.BuyBrand(BrandIds.Sign), "First a logo");
			var cash = known.State.Cash;
			Assert.IsNull(known.BuyBrand(BrandIds.Logo));
			Assert.IsNull(known.BuyBrand(BrandIds.Sign));
			Assert.AreEqual(13500, cash - known.State.Cash);
			Assert.AreEqual(13500, known.State.Today.Brand);
			Assert.AreEqual("Yours", known.WhyNotBrand(BrandIds.Sign));
			plain.Advance(Business.DayTicks * 60);
			known.Advance(Business.DayTicks * 60);
			Assert.Greater(known.State.Popularity, plain.State.Popularity + 0.1);
			Assert.Greater(plain.State.Popularity, Business.NewShopPopularity);
		}

		[Test]
		public void Campaign_LiftsForAWhile()
		{
			var (plain, loud) = (NewShop(), NewShop());
			Assert.IsNull(loud.StartCampaign(BrandIds.Flyers));
			Assert.AreEqual("One at a time", loud.WhyNotCampaign(BrandIds.Online));
			plain.Advance(Business.DayTicks * 5);
			loud.Advance(Business.DayTicks * 5);
			Assert.IsNull(loud.Campaign);
			var after = loud.State.Popularity - plain.State.Popularity;
			Assert.Greater(after, 0.03);
			plain.Advance(Business.DayTicks * 60);
			loud.Advance(Business.DayTicks * 60);
			Assert.Less(loud.State.Popularity - plain.State.Popularity, after);
		}

		[Test]
		public void PrintedCups_CostForEveryGuest()
		{
			var business = NewShop();
			business.BuyBrand(BrandIds.Logo);
			business.BuyBrand(BrandIds.Cups);
			var before = business.State.Total.Brand;
			business.Advance(Business.DayTicks);
			Assert.AreEqual(business.State.Total.Served * Business.PrintedCup, business.State.Total.Brand - before, 0.02);
		}

		[Test]
		public void OldSave_IsKnownAsUsual()
		{
			var old = NewShop(days: 20);
			old.State.Popularity = -1;
			var back = Copy(old);
			Assert.That(back.PopularityFactor, Is.InRange(0.98, 1.1));
		}

		[Test]
		public void Name_IsShort()
		{
			var business = NewShop();
			business.NameBrand("  A very long name of a small coffee shop ");
			Assert.AreEqual(Business.LongestName, business.State.Brand.Name.Length);
			business.NameBrand(" ");
			Assert.IsNull(business.State.Brand.Name);
		}

		// ---- Money ----

		[Test]
		public void Investor_GivesMoneyForAPart()
		{
			var business = NewShop(30000, days: 3);
			var offers = business.InvestorOffers();
			Assert.AreEqual(3, offers.Count);
			var (cash, offer) = (business.State.Cash, offers[1]);
			Assert.IsNull(business.TakeInvestor(offer));
			Assert.AreEqual(cash + offer.Amount, business.State.Cash, 0.01);
			Assert.AreEqual(offer.Part, business.PartOfOthers, 0.001);
			for (var i = 0; i < 40 && business.InvestorOffers().Count > 0; i++) business.TakeInvestor(business.InvestorOffers()[0]);
			Assert.LessOrEqual(business.PartOfOthers, Business.MostForOthers + 0.0001);
			Assert.GreaterOrEqual(business.PartOfOwner, 0.4 - 0.0001);
		}

		[Test]
		public void ShopInDebt_GetsWorseOffers()
		{
			var business = NewShop(30000, days: 3);
			business.State.Cash = 5000;
			var good = business.InvestorOffers()[0];
			business.State.Cash = -5000;
			Assert.IsTrue(business.NeedsMoney);
			var bad = business.InvestorOffers()[0];
			Assert.Greater(bad.Part / bad.Amount, good.Part / good.Amount);
		}

		[Test]
		public void OwnMoney_LeavesTheShopToTheOwner()
		{
			var business = NewShop(30000, days: 1);
			business.State.Cash = -8000;
			Assert.IsNull(business.PutIn(25000));
			Assert.AreEqual(17000, business.State.Cash, 0.01);
			Assert.AreEqual(25000, business.State.Pocket, 0.01);
			Assert.AreEqual(1, business.PartOfOwner);
			Assert.IsNull(business.PutIn(25000));
			Assert.IsNotNull(business.PutIn(1), "The pocket is empty");
			Assert.IsNotNull(business.TakeOut(1000000));
		}

		[Test]
		public void OldPartner_KeepsThePart()
		{
			var business = new Business(new BusinessState { PartnerMoney = 20000 });
			Assert.AreEqual(Business.PartnerShare, business.PartOfOthers);
		}

		/// <summary>Nobody signs numbers that were never on the screen.</summary>
		[Test]
		public void AnOfferThatChanged_IsNotTaken()
		{
			var business = NewShop(200000, PlanIds.Free);
			business.State.Cash = -19500;
			business.State.OpeningPaid = true;
			var seen = business.InvestorOffers()[0];
			business.State.Cash = -20500;
			Assert.AreNotEqual(seen.Amount, business.InvestorOffers()[0].Amount);
			Assert.AreEqual("This offer is over", business.TakeInvestor(seen));
			Assert.AreEqual(-20500, business.State.Cash);
			Assert.AreEqual(0, business.PartOfOthers);
			Assert.IsNull(business.TakeInvestor(business.InvestorOffers()[0]));
		}

		/// <summary>A new plan brings its till at once, not after the next start of the game.</summary>
		[Test]
		public void ThePlan_ChangesTheTillAtOnce()
		{
			var business = NewShop(500000, PlanIds.Free);
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier }) Crew.Hire(business, role);
			business.State.Rating = 5;
			business.Advance(Business.DayTicks);
			var free = Copy(business);
			Assert.IsNull(business.ChoosePlan(PlanIds.Start));
			var again = Copy(business);
			foreach (var shop in new[] { free, business, again }) shop.Advance(Business.OpenTicks);
			Assert.AreEqual(again.State.Total.Served, business.State.Total.Served);
			Assert.AreEqual(again.State.Total.Lost, business.State.Total.Lost);
		}

		/// <summary>Regular guests plan their visit in the morning: when the workers come at noon, they find closed doors too.</summary>
		[Test]
		public void NobodyComesIn_WhileTheWorkersBuild([Values] bool moves)
		{
			var business = new Business(new BusinessState { Cash = 1_000_000 });
			business.UseInterior(InteriorIds.Cozy);
			business.ChoosePlan(PlanIds.Start);
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier }) Crew.Hire(business, role);
			business.OpenShop();
			// Until a morning after which more regulars are still to come.
			for (var day = 0; day < 60; day++)
			{
				// The first step of a day is when they plan.
				business.Advance(1);
				if (business.State.Regulars.Exists(regular => regular.Due > business.State.Tick + 60 && regular.Due < business.State.Tick + Business.OpenTicks)) break;
				business.Advance(Business.DayTicks - 1);
			}
			business.Advance(30);
			Assert.IsTrue(business.State.Regulars.Exists(regular => regular.Due > business.State.Tick && regular.Due < business.State.Tick + Business.OpenTicks), "Somebody planned to come today");
			if (moves) Assert.IsNull(business.Move(LocationIds.Office));
			else Assert.IsNull(business.Renovate(InteriorIds.Loft, true));
			var (arrived, served) = (business.State.Total.Arrived, business.State.Total.Served);
			Assert.IsTrue(business.Moving);
			while (business.Moving)
			{
				Assert.AreEqual(arrived, business.State.Total.Arrived);
				Assert.AreEqual(served, business.State.Total.Served);
				Assert.AreEqual(0, business.State.SeatsBusy);
				business.Advance(1);
			}
			business.Advance(Business.DayTicks);
			Assert.Greater(business.State.Total.Served, served, "The doors are open again");
		}
	}
}

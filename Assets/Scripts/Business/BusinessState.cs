using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using ITKamianets.Engine.Stock;
using ITKamianets.Engine.Till;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Somebody who works in the shop, or a candidate.</summary>
	public sealed class Employee
	{
		public string Id;
		public string RoleId;
		public string Name;
		/// <summary>0.80 (beginner) to 1.25 (expert).</summary>
		public double Skill;
		public int DayWage;
		/// <summary>The owner called this person back to work in this hour: no pause until the next one.</summary>
		public long AwakeHour = -1;
		/// <summary>The day of the last talk with the owner.</summary>
		public long TalkedDay = -100;

		/// <summary>The shifts of a normal week, one bit for each morning and evening from Monday, and those of this week with changes for sick people.</summary>
		public int Shifts;
		public int Week;
		/// <summary>0 to 1.</summary>
		public double Mood = Business.GoodMood;
		/// <summary>-1 for people from a save of before there was a plan: they know the shop.</summary>
		public long HiredDay = -1;
		/// <summary>The first day at work.</summary>
		public long StartDay;
		public int DaysWorked;
		/// <summary>The last day at home.</summary>
		public long SickUntil;
		/// <summary>The last day at work after giving notice; 0 when they stay.</summary>
		public long LeavingDay;
		/// <summary>Since when they want more money; 0 when they do not.</summary>
		public long AskedDay;
		/// <summary>At work now. Worked out from the plan, not saved.</summary>
		internal bool Here;
		public Contract Contract;
		public bool ShouldSerializeContract() => Contract != Contract.FullTime;

		/// <summary>The id as a number, asked for every hour. Not saved.</summary>
		internal ulong Hash => _hash != 0 ? _hash : _hash = Chance.Hash(Id) + 1;
		ulong _hash;
	}

	/// <summary>Numbers go into saves: never change them.</summary>
	public enum Contract { FullTime = 0, HalfTime = 1, Outsourced = 2 }

	/// <summary>The player's own rule for one kind of goods, in days of normal use. Without a rule the order is worked out by itself.</summary>
	public sealed class OrderRule
	{
		/// <summary>Order when there is less than this left.</summary>
		public int Level;
		/// <summary>Order so much that it lasts for these days.</summary>
		public int Days;
	}

	/// <summary>How many of a drink or dessert were sold. The menu is short, so a list is quicker than a dictionary.</summary>
	public sealed class SoldItem
	{
		public string Id;
		public int Count;
	}

	/// <summary>Money and people over some time: a day, or everything since the start.</summary>
	public sealed class Ledger
	{
		public long Day;
		public long Arrived;
		public long Served;
		public long Lost;
		/// <summary>Those of the lost who left because what they wanted was sold out.</summary>
		public long Missed;
		public double Sales;
		/// <summary>What the goods that were used had cost.</summary>
		public double Ingredients;
		/// <summary>What the goods that went bad had cost.</summary>
		public double Waste;
		public double Wages;
		public double Rent;
		public double Software;
		public double Taxes;
		/// <summary>The social contribution on wages, electricity, and fines for mistakes and late payments.</summary>
		public double SocialTax;
		public double Utilities;
		public double Fines;
		/// <summary>Service, repairs and rent of machines.</summary>
		public double Equipment;
		/// <summary>Interest of a loan, and what the partner gets.</summary>
		public double Finance;
		/// <summary>Logo, signs, printed cups and campaigns.</summary>
		public double Brand;
		/// <summary>The part of the sales that was paid by card, and what the bank kept of it.</summary>
		public double CardSales;
		public double CardFees;
		/// <summary>Money lost by failures: theft, unpaid orders and the like, less what came back.</summary>
		public double Losses;
		public long Failures;

		public double Costs => Ingredients + Waste + Wages + Rent + Software + Taxes + SocialTax + Utilities + Fines + Equipment + Finance + Brand + CardFees + Losses;
		public double Profit => Sales - Costs;

		/// <summary>What was sold and how much in each open hour. Only for the last days; null for the rest and for the total.</summary>
		public List<SoldItem> Sold;
		public int[] ByHour;

		public void Count(int hour, double amount)
		{
			if (ByHour == null) ByHour = new int[Business.OpenHours];
			ByHour[hour] += (int)amount;
		}

		public void CountItem(string id)
		{
			if (Sold == null) Sold = new List<SoldItem>();
			for (var i = 0; i < Sold.Count; i++)
				if (Sold[i].Id == id) { Sold[i].Count++; return; }
			Sold.Add(new SoldItem { Id = id, Count = 1 });
		}

		public void Forget()
		{
			Sold = null;
			ByHour = null;
		}

		public bool ShouldSerializeSold() => Sold != null;
		public bool ShouldSerializeByHour() => ByHour != null;
		public bool ShouldSerializeFinance() => Finance != 0;
		public bool ShouldSerializeBrand() => Brand != 0;

		/// <summary>A finished day keeps two digits: seventeen of them only fill the save.</summary>
		public void Round()
		{
			Sales = Math.Round(Sales, 2);
			Ingredients = Math.Round(Ingredients, 2);
			Waste = Math.Round(Waste, 2);
			Wages = Math.Round(Wages, 2);
			Rent = Math.Round(Rent, 2);
			Software = Math.Round(Software, 2);
			Taxes = Math.Round(Taxes, 2);
			SocialTax = Math.Round(SocialTax, 2);
			Utilities = Math.Round(Utilities, 2);
			Fines = Math.Round(Fines, 2);
			Equipment = Math.Round(Equipment, 2);
			Finance = Math.Round(Finance, 2);
			Brand = Math.Round(Brand, 2);
			CardSales = Math.Round(CardSales, 2);
			CardFees = Math.Round(CardFees, 2);
			Losses = Math.Round(Losses, 2);
		}

		/// <summary>Two shops together.</summary>
		public Ledger With(Ledger other) => Since(new Ledger().Since(other));

		public Ledger Copy() => (Ledger)MemberwiseClone();

		/// <summary>What was added since <paramref name="before"/>.</summary>
		public Ledger Since(Ledger before) => new Ledger
		{
			Day = Day,
			Arrived = Arrived - before.Arrived,
			Served = Served - before.Served,
			Lost = Lost - before.Lost,
			Missed = Missed - before.Missed,
			Sales = Sales - before.Sales,
			Ingredients = Ingredients - before.Ingredients,
			Waste = Waste - before.Waste,
			Wages = Wages - before.Wages,
			Rent = Rent - before.Rent,
			Software = Software - before.Software,
			Taxes = Taxes - before.Taxes,
			SocialTax = SocialTax - before.SocialTax,
			Utilities = Utilities - before.Utilities,
			Fines = Fines - before.Fines,
			Equipment = Equipment - before.Equipment,
			Finance = Finance - before.Finance,
			Brand = Brand - before.Brand,
			CardSales = CardSales - before.CardSales,
			CardFees = CardFees - before.CardFees,
			Losses = Losses - before.Losses,
			Failures = Failures - before.Failures,
		};
	}

	/// <summary>The whole business, exactly as it is saved. Plain data: the rules are in <see cref="Business"/>.</summary>
	public sealed class BusinessState
	{
		public double Cash = Catalog.StartingCash;
		/// <summary>The date of the first day, in days since 1 January 1970; 0 before it was given one.</summary>
		public long StartDate;
		public bool Open;
		/// <summary>Why the shop was closed by the game (out of money); null otherwise.</summary>
		public string ClosedReason;

		public string InteriorId;
		public List<string> OwnedInteriors = new List<string>();
		/// <summary>Interiors from VRoom: what the rules need to know, so that time away needs no network.</summary>
		public List<RoomInterior> Rooms = new List<RoomInterior>();
		/// <summary>The plan of the CRM; it says which program it is. Null before one is chosen.</summary>
		public string ProgramPlan;
		/// <summary>The plan that begins after the paid month; null when it stays. The first day that is not paid.</summary>
		public string NextPlan;
		public long ProgramUntil;
		/// <summary>Where the player draws rooms and looks for people: ids of the folder Software. Null is the first one.</summary>
		public string InteriorSoftware, HiringSoftware;
		/// <summary>Workers in the shop, and a new version of the VRoom room that nobody has built yet.</summary>
		public Works Works;
		public RoomInterior ChangedRoom;
		/// <summary>0 to 1: how many people around know the shop. Below zero in a save from before there was popularity.</summary>
		public double Popularity = -1;
		public Brand Brand = new Brand();
		/// <summary>The part of the profit that belongs to investors; 0 with their money is the usual part of a partner.</summary>
		public double PartnerPart;
		/// <summary>Own money of the owner that is not in the shop.</summary>
		public double Pocket = 50000;
		/// <summary>The parts that the plan opens. In a save from before the plans, the programs that were bought.</summary>
		public List<string> Software = new List<string>();
		public List<Employee> Team = new List<Employee>();
		/// <summary>The last price for the whole menu. A save from before the menu has only this.</summary>
		public int PriceLevel = 1;
		public List<MenuLine> Menu = new List<MenuLine>();
		/// <summary>What the player added to the common menu.</summary>
		public List<OwnItem> OwnItems = new List<OwnItem>();
		public int LastOwnItem;
		/// <summary>A drink with a dessert or a sandwich is cheaper; everything is cheaper in the quiet hours.</summary>
		public bool Combo;
		public bool HappyHour;
		/// <summary>What the owner switched off, as bits of <see cref="ServiceOption"/>: 0 is everything on, also for old saves.</summary>
		public int ServiceOff;

		/// <summary>Where the shop is; a save from before there were places is in the housing estate. The doors open on the day after a move.</summary>
		public string LocationId = LocationIds.Estate;
		public long ReadyDay;
		public List<string> CountedStreets = new List<string>();
		public List<Rival> Rivals = new List<Rival>();
		public long RivalsMonth;

		/// <summary>One of each kind. A save from before there was equipment gets used ones for free.</summary>
		public List<OwnedEquipment> Equipment = new List<OwnedEquipment>();
		public bool AutoService = true;
		public long EquipmentDay;
		/// <summary>The day the player cleaned the machine.</summary>
		public long CleanedDay = -100;
		/// <summary>Service, repairs and rent of machines this month.</summary>
		public double EquipmentOwed;

		/// <summary>Every shop has its own weather. 0 for a save from before there was any.</summary>
		public long Seed;
		public bool PowerCuts = true;
		public long OutsideDay;
		/// <summary>Places with a paid terrace.</summary>
		public List<string> Terraces = new List<string>();
		/// <summary>A blogger wrote about the shop: how many more come, until a day.</summary>
		public double Fame = 1;
		public long FameUntil;

		/// <summary>The plan of the week was made by the player and is repeated.</summary>
		public bool OwnPlan;
		/// <summary>Raises and new people for those who leave happen by themselves.</summary>
		public bool CareForTeam = true;
		public long PlannedWeek = -1;
		/// <summary>The day whose morning was already looked at.</summary>
		public long StaffDay;
		public long LastLeaver = -100;
		/// <summary>Earned by the team and not paid yet: wages are paid twice a month.</summary>
		public double WagesOwed;
		/// <summary>The pay day came without enough money.</summary>
		public bool WagesLate;

		/// <summary>The group of the single tax, and the sales of this year and the last one that decide about it.</summary>
		public int TaxGroup = 2;
		public double YearSales;
		public double LastYearSales;
		/// <summary>Sales of this month without a receipt for the tax office.</summary>
		public double UntaxedSales;
		/// <summary>Costs of this month that will be a bill, and the bills that wait for money or for their day.</summary>
		public double RentOwed;
		public double PowerOwed;
		/// <summary>Below zero: paid for days that are still to come.</summary>
		public double SoftwareOwed;
		public double TaxOwed;
		public double SocialOwed;
		public List<Bill> Bills = new List<Bill>();
		public long BillsDay;
		public long BilledMonth = -1;
		/// <summary>The first day whose costs and profit are in no bill yet; 0 in a save from before it was kept.</summary>
		public long OwedFrom;

		/// <summary>The start the player chose, and all the money of it. A save from before there was a choice had an easy start with savings.</summary>
		public string Source = SourceIds.Savings;
		public string Level = LevelIds.Easy;
		public double Invested = Catalog.StartingCash;
		public bool OpeningPaid;
		public Loan Loan;
		public double InterestOwed;
		/// <summary>0 to 1.</summary>
		public double BankTrust = 0.6;
		/// <summary>What the partner gave; 0 without one.</summary>
		public double PartnerMoney;
		public OwnerPlan Plan;
		/// <summary>The days the goals were reached.</summary>
		public Dictionary<string, long> Goals = new Dictionary<string, long>();

		/// <summary>The second shop of a company; there is another shop; the owner is not here; the sales of the other shop this year.</summary>
		public bool Branch;
		public bool HasSister;
		public bool Alone;
		public double OtherSales;

		/// <summary>1 to 5 stars.</summary>
		public double Rating = 2.5;
		/// <summary>0 to 1.</summary>
		public double Cleanliness = 1;

		/// <summary>Game minutes the shop has been running. It stands still while the shop is closed by the player.</summary>
		public long Tick;
		/// <summary>Real time (UTC, milliseconds since 1970) up to which the business was calculated.</summary>
		public long CalculatedToMs;

		public double ArrivalPart;
		public double ServicePart;
		public double LeavePart;
		public int Queue;
		/// <summary>The same guests one by one, with their patience.</summary>
		public List<Waiter> Line = new List<Waiter>();
		public int SeatsBusy;
		public long CustomerNumber;
		public int HourArrived;
		public int HourServed;
		public int HourLost;

		/// <summary>Posts that wait for their day, how many the owner wants a week, and how people talk about the page: from -1, tired of it, to 1.</summary>
		public List<PlannedPost> Planned = new List<PlannedPost>();
		public int PostsAWeek = 4;
		public double Buzz;

		/// <summary>What the player's own work prepared: desserts in the display, and open minutes of a watched stock and books in order.</summary>
		public int FreshDesserts;
		/// <summary>What the flour, eggs and butter in them had cost.</summary>
		public double FreshDessertsValue;
		public int SupplyMinutes;
		public int BookMinutes;

		/// <summary>The goods in the shop, what is on its way, and how they are ordered. A save from before there was a stock has none: the first minute buys it.</summary>
		public List<Shelf> Stock = new List<Shelf>();
		public List<Delivery> Deliveries = new List<Delivery>();
		public long LastDeliveryId;
		public string SupplierId = SupplierIds.Wholesale;
		public Dictionary<string, OrderRule> OrderRules = new Dictionary<string, OrderRule>();

		/// <summary>The till: the latest receipts, the drawer, and card money that comes tomorrow. The days say when the till was opened and when the player counted it.</summary>
		public ReceiptBook Receipts = new ReceiptBook();
		public Drawer Drawer = new Drawer();
		public double CardMoney;
		public long TillDay;
		public long CountedDay = -100;

		/// <summary>What the player learned by working: good tasks of each <see cref="Skill"/>, and the roles a colleague has shown once.</summary>
		public Dictionary<string, int> Learned = new Dictionary<string, int>();
		public List<string> Shown = new List<string>();

		/// <summary>People who come again, how many there ever were, and how many went away.</summary>
		public List<Regular> Regulars = new List<Regular>();
		public int LastRegularId;
		public int RegularsEver;
		public int RegularsLost;
		public long RegularsDay;

		/// <summary>What guests wrote, and the page where they write it.</summary>
		public ReviewBook Reviews = new ReviewBook();
		public SocialPage Page = new SocialPage();

		/// <summary>What the programs of the shop recorded, and the money lost where no program looks, by the id of the missing one.</summary>
		public ActivityBook Journal = new ActivityBook();
		public Dictionary<string, double> Unexplained = new Dictionary<string, double>();

		public Ledger Today = new Ledger();
		public Ledger Total = new Ledger();
		public List<Ledger> Days = new List<Ledger>();
	}
}

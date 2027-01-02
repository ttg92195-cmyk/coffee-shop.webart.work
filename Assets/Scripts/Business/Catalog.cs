using System;
using System.Collections.Generic;
using ITKamianets.Engine.Stock;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of the roles. They go into the save: never rename them.</summary>
	public static class RoleIds
	{
		/// <summary>The player as themself and as a guest. Nobody is hired for these two.</summary>
		public const string Owner = "owner";
		public const string Client = "client";
		public const string Barista = "barista";
		public const string Cashier = "cashier";
		public const string Manager = "manager";
		public const string PastryCook = "pastry-cook";
		public const string Purchasing = "purchasing-manager";
		public const string Accountant = "accountant";
		public const string Marketing = "marketing-specialist";
		public const string Cleaner = "cleaner";
		/// <summary>These two do not come from EduDB.</summary>
		public const string Waiter = "waiter", Chef = "chef";
	}

	/// <summary>Stable ids of the parts of the software. They go into the save and into activities: never rename them.</summary>
	public static class SoftwareIds
	{
		public const string Pos = "pos";
		public const string Stock = "stock";
		public const string Accounting = "accounting";
		public const string Shifts = "shifts";
		public const string Loyalty = "loyalty";
		public const string OnlineOrders = "online-orders";
	}

	/// <summary>Stable ids of the interiors. They go into the save: never rename them.</summary>
	public static class InteriorIds
	{
		public const string Cozy = "cozy-corner";
		public const string Loft = "city-loft";
		public const string Garden = "green-garden";
	}

	public sealed class Role
	{
		public string Id;
		public string Name;
		public string Duty;
		public string Effect;
		/// <summary>The EduDB subjects this role learns from.</summary>
		public string Subjects;
		public int Limit;
		public int DayWage;
		/// <summary>What a company from outside takes a day for this work, seven days a week; 0 when it cannot be given away.</summary>
		public int Outside;
		/// <summary>Needed from the first day; until somebody is hired the owner does this work.</summary>
		public bool FirstDay;
	}

	/// <summary>One part of a CRM: what records a kind of activity, and what a plan opens.</summary>
	public sealed class Software
	{
		public string Id;
		public string Name;
	}

	/// <summary>A plan of a CRM, paid every month for one shop. The programs and their plans are in the folder Software.</summary>
	public sealed class Plan
	{
		public string Id;
		public string Name;
		public string FullName => SoftwareLibrary.CrmOf(Id)?.Name + " " + Name;
		public string Adds;
		public int MonthFee;
		/// <summary>Ids of the parts it opens, with those of the plans before it.</summary>
		public string[] Parts;
		public bool Has(string part) => Array.IndexOf(Parts, part) >= 0;
		public bool HasTill => Has(SoftwareIds.Pos);
	}

	public class Interior
	{
		public string Id;
		public string Name;
		public string Look;
		public int Price;
		public int Seats;
		/// <summary>How much more people walk in because of how it looks (1 = no change).</summary>
		public double Appeal;
		/// <summary>0 to 1: how nice it is to sit here. Part of the rating.</summary>
		public double Comfort;
	}

	/// <summary>Stable ids of what the shop buys. They go into the save: never rename them.</summary>
	public static class GoodsIds
	{
		public const string Beans = "beans", Milk = "milk", PlantMilk = "plant-milk", Tea = "tea", Cups = "cups", Sugar = "sugar";
		public const string Desserts = "desserts", Flour = "flour", Eggs = "eggs", Butter = "butter";
		public const string Cocoa = "cocoa", Matcha = "matcha", Lemons = "lemons", Syrup = "syrup", Sandwiches = "sandwiches";
		public const string Pastries = "pastries", Cream = "cream";
	}

	/// <summary>Stable ids of the suppliers. They go into the save: never rename them.</summary>
	public static class SupplierIds
	{
		public const string Wholesale = "wholesale", Maker = "maker", Express = "express";
	}

	public sealed class Ingredient
	{
		public string Id;
		public string Name;
		/// <summary>How the amount is written, and how many of the smallest unit that is: 1000 grams are one kilogram.</summary>
		public string Unit;
		public int PerUnit = 1;
		/// <summary>The normal price of one <see cref="Unit"/>.</summary>
		public double Price;
		/// <summary>Good for so many days, the day of the delivery included; 0 when it does not go bad.</summary>
		public int Days;
		/// <summary>In the smallest unit.</summary>
		public int Pack;

		/// <summary>It goes bad within a week, so it is ordered every day.</summary>
		public bool Fresh => Days > 0 && Days <= 7;
		public double UnitPrice => Price / PerUnit;
	}

	public sealed class GoodsSupplier : Supplier
	{
		public string Name;
		public string About;
	}

	/// <summary>One line of a recipe, in the smallest unit: grams, millilitres or pieces.</summary>
	public readonly struct Part
	{
		/// <summary>The place in <see cref="Catalog.Ingredients"/>.</summary>
		public readonly int Goods;
		public readonly int Amount;
		public Part(string id, int amount) { Goods = Catalog.GoodsAt(id); Amount = amount; }
	}

	public sealed class Drink
	{
		/// <summary>On receipts and in saves: never rename it.</summary>
		public string Id;
		public string Name;
		/// <summary>The common drink that one of the player is made like; null for a common one.</summary>
		public Drink Like;
		public int Price;
		/// <summary>How many of a hundred guests want it, and how that changes over the day. Game numbers.</summary>
		public double Taste, Morning = 1, Noon = 1, Evening = 1;
		/// <summary>The time of the barista: 1 is an average drink.</summary>
		public double Effort = 1;
		/// <summary>On the menu of a new shop.</summary>
		public bool FromStart;
		public bool Cold, Seasonal;
		public Part[] Recipe;

		/// <summary>Made with the coffee machine or its steam, and with ground coffee.</summary>
		public bool Machine => Like != null ? Like.Machine : Id != "tea" && Id != "filter" && Id != "lemonade";
		public bool Beans
		{
			get
			{
				foreach (var part in Recipe)
					if (Catalog.Ingredients[part.Goods].Id == GoodsIds.Beans) return true;
				return false;
			}
		}

		/// <summary>From the hour after the opening.</summary>
		public double TasteAt(int hour) => hour < 4 ? Morning : hour < 8 ? Noon : Evening;

		/// <summary>What the recipe costs at normal prices.</summary>
		public double Cost => Catalog.CostOf(Recipe);
	}

	/// <summary>
	/// Everything that can be hired, bought or sold. The roles and their descriptions come from the coffee shop page of
	/// EduDB (https://edudb.webart.work/business/coffee-shop). The software list is a static placeholder until the real
	/// list is ready: only this file has to change. Money is in hryvnias.
	/// </summary>
	public static class Catalog
	{
		public const double StartingCash = 60000;
		public const double DayRent = 1800;
		/// <summary>Electricity and water: about 22 kWh a day at 8 hryvnia. A game number.</summary>
		public const double DayPower = 180;
		/// <summary>Four of five guests pay by card: https://kosht.media/yak-pratsiuie-kav-iarnia-rozbir-pro-prymishchennia-personal-i-bukhhalteriiu-z-keruiuchym-partnerom-escobar/</summary>
		public const double CardShare = 0.80;
		/// <summary>What the bank keeps of a card payment in 2026: https://www.monobank.ua/acquiring</summary>
		public const double CardFee = 0.013;
		/// <summary>Change for the first guests of the day.</summary>
		public const double DrawerFloat = 1000;

		public static readonly IReadOnlyList<Role> Roles = new[]
		{
			new Role { Id = RoleIds.Barista, Name = "Barista", FirstDay = true, Limit = 3, DayWage = 950, Duty = "Makes coffee and other drinks, and sets the grind, the water and the milk.", Effect = "About 11 drinks an hour each, and better coffee.", Subjects = "Cooking, Chemistry, English language" },
			new Role { Id = RoleIds.Cashier, Name = "Cashier", FirstDay = true, Limit = 2, DayWage = 770, Duty = "Takes orders and payments, and closes the till at the end of the day.", Effect = "Takes about 22 orders an hour.", Subjects = "Maths, Ukrainian language, English language" },
			new Role { Id = RoleIds.Manager, Name = "Manager", Limit = 1, DayWage = 1500, Outside = 900, Duty = "Plans shifts, trains new people and solves problems of guests.", Effect = "A team of 5 or more works 30% slower without one.", Subjects = "Business, Maths, Ukrainian language" },
			new Role { Id = RoleIds.PastryCook, Name = "Pastry cook", Limit = 1, DayWage = 950, Outside = 550, Duty = "Fills croissants, cuts cakes and fills ice cream for the display.", Effect = "Desserts cost less and sell almost twice as often. Half a day is enough.", Subjects = "Cooking, Chemistry, Maths" },
			new Role { Id = RoleIds.Purchasing, Name = "Purchasing manager", Limit = 1, DayWage = 1000, Outside = 450, Duty = "Orders beans, milk and cups, and watches stock and expiry dates.", Effect = "Not a must: the manager or the owner can order in the program. A specialist buys about 15% cheaper.", Subjects = "Maths, Business" },
			new Role { Id = RoleIds.Accountant, Name = "Accountant", Limit = 1, DayWage = 700, Outside = 50, Duty = "Keeps the records, pays taxes and salaries, and files reports on time.", Effect = "Almost no fines, and reports are never late.", Subjects = "Maths, Business, Informatics" },
			new Role { Id = RoleIds.Marketing, Name = "Marketing specialist", Limit = 1, DayWage = 1100, Outside = 600, Duty = "Runs social networks and advertising, and finds out what brings customers.", Effect = "Keeps the page alive and the shop known. Half a day is enough for one shop.", Subjects = "Business, Ukrainian language, Informatics" },
			new Role { Id = RoleIds.Cleaner, Name = "Cleaner", Limit = 1, DayWage = 600, Outside = 350, Duty = "Keeps the rooms clean and uses cleaning products safely.", Effect = "Keeps the shop clean when it gets busy.", Subjects = "Chemistry, Biology" },
			// EduDB does not list this one: the owner of the game asked for it on 2026-12-29.
			new Role { Id = RoleIds.Waiter, Name = "Waiter", Limit = 1, DayWage = 700, Duty = "Takes orders at the tables, brings them and clears the tables.", Effect = "Guests at the tables order dessert more often, and tables get clean sooner.", Subjects = "Ukrainian language, English language, Maths" },
			// Asked for on 2026-12-30: some coffee shops have a real kitchen.
			new Role { Id = RoleIds.Chef, Name = "Chef", Limit = 1, DayWage = 1500, Duty = "Cooks breakfasts and hot dishes for the guests at the tables.", Effect = "Opens the kitchen: hot dishes come on the menu.", Subjects = "Cooking, Biology, Maths" },
		};

		/// <summary>The parts of the program, as the activities name them.</summary>
		public static readonly IReadOnlyList<Software> SoftwareList = new[]
		{
			new Software { Id = SoftwareIds.Pos, Name = "Till system (POS)" },
			new Software { Id = SoftwareIds.Stock, Name = "Stock control" },
			new Software { Id = SoftwareIds.Accounting, Name = "Accounting" },
			new Software { Id = SoftwareIds.Shifts, Name = "Shift planner" },
			new Software { Id = SoftwareIds.Loyalty, Name = "Loyalty cards" },
			new Software { Id = SoftwareIds.OnlineOrders, Name = "Online orders" },
		};

		public static readonly IReadOnlyList<Interior> Interiors = new[]
		{
			new Interior { Id = InteriorIds.Cozy, Name = "Cozy Corner", Price = 24000, Seats = 10, Appeal = 1.00, Comfort = 0.55, Look = "Oak floor, cream walls, round tables and warm lamps." },
			new Interior { Id = InteriorIds.Loft, Name = "City Loft", Price = 42000, Seats = 12, Appeal = 1.15, Comfort = 0.75, Look = "Brick wall, dark steel, square tables and big pendants." },
			new Interior { Id = InteriorIds.Garden, Name = "Green Garden", Price = 65000, Seats = 16, Appeal = 1.35, Comfort = 1.00, Look = "Light terrazzo, sage walls and plants everywhere." },
		};

		/// <summary>What the shop buys. The recipes below cost what the drinks cost before there was a stock, so the balance did not move.</summary>
		public static readonly IReadOnlyList<Ingredient> Ingredients = new[]
		{
			new Ingredient { Id = GoodsIds.Beans, Name = "Coffee beans", Unit = "kg", PerUnit = 1000, Price = 520, Days = 90, Pack = 1000 },
			new Ingredient { Id = GoodsIds.Milk, Name = "Milk", Unit = "l", PerUnit = 1000, Price = 42, Days = 5, Pack = 1000 },
			new Ingredient { Id = GoodsIds.PlantMilk, Name = "Plant milk", Unit = "l", PerUnit = 1000, Price = 90, Days = 30, Pack = 1000 },
			new Ingredient { Id = GoodsIds.Tea, Name = "Tea", Unit = "pcs", Price = 3.8, Days = 365, Pack = 50 },
			new Ingredient { Id = GoodsIds.Cups, Name = "Cups with lids", Unit = "pcs", Price = 4.6, Pack = 50 },
			new Ingredient { Id = GoodsIds.Sugar, Name = "Sugar", Unit = "kg", PerUnit = 1000, Price = 40, Pack = 1000 },
			new Ingredient { Id = GoodsIds.Desserts, Name = "Ready desserts", Unit = "pcs", Price = 65, Days = 3, Pack = 1 },
			new Ingredient { Id = GoodsIds.Flour, Name = "Flour", Unit = "kg", PerUnit = 1000, Price = 30, Days = 180, Pack = 1000 },
			new Ingredient { Id = GoodsIds.Eggs, Name = "Eggs", Unit = "pcs", Price = 7, Days = 25, Pack = 10 },
			new Ingredient { Id = GoodsIds.Butter, Name = "Butter", Unit = "kg", PerUnit = 1000, Price = 420, Days = 40, Pack = 500 },
			new Ingredient { Id = GoodsIds.Sandwiches, Name = "Sandwiches", Unit = "pcs", Price = 68, Days = 3, Pack = 1 },
			new Ingredient { Id = GoodsIds.Cocoa, Name = "Cocoa", Unit = "kg", PerUnit = 1000, Price = 420, Days = 365, Pack = 500 },
			new Ingredient { Id = GoodsIds.Matcha, Name = "Matcha", Unit = "kg", PerUnit = 1000, Price = 4200, Days = 120, Pack = 100 },
			new Ingredient { Id = GoodsIds.Lemons, Name = "Lemons", Unit = "pcs", Price = 8, Days = 20, Pack = 10 },
			new Ingredient { Id = GoodsIds.Syrup, Name = "Syrup of the season", Unit = "l", PerUnit = 1000, Price = 380, Days = 180, Pack = 1000 },
			new Ingredient { Id = GoodsIds.Pastries, Name = "Frozen croissants and cakes", Unit = "pcs", Price = 27, Days = 180, Pack = 10 },
			new Ingredient { Id = GoodsIds.Cream, Name = "Cream and toppings", Unit = "kg", PerUnit = 1000, Price = 250, Days = 30, Pack = 500 },
		};

		public static readonly IReadOnlyList<GoodsSupplier> Suppliers = new[]
		{
			new GoodsSupplier { Id = SupplierIds.Wholesale, Name = "City wholesale", About = "Normal prices, comes the next morning.", Price = 1, Days = 1, Late = 0.02, Short = 0.06 },
			new GoodsSupplier { Id = SupplierIds.Maker, Name = "Straight from the makers", About = "Cheaper, but two days, big orders and more mistakes.", Price = 0.90, Days = 2, Smallest = 2000, Late = 0.06, Short = 0.12 },
			new GoodsSupplier { Id = SupplierIds.Express, Name = "Express courier", About = "A quarter more expensive, comes in an hour.", Price = 1.25, Days = 0 },
		};

		public static readonly IReadOnlyList<Drink> Drinks = new[]
		{
			new Drink { Id = "espresso", Name = "Espresso", Price = 60, Taste = 12, Morning = 1.4, Noon = 1.0, Evening = 0.6, Effort = 0.8, FromStart = true, Recipe = new[] { new Part(GoodsIds.Beans, 18), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "americano", Name = "Americano", Price = 65, Taste = 22, Morning = 1.2, Noon = 1.0, Evening = 0.8, Effort = 0.9, FromStart = true, Recipe = new[] { new Part(GoodsIds.Beans, 18), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 10) } },
			new Drink { Id = "cappuccino", Name = "Cappuccino", Price = 85, Taste = 24, Morning = 1.3, Noon = 0.9, Evening = 0.8, Effort = 1.1, FromStart = true, Recipe = new[] { new Part(GoodsIds.Beans, 18), new Part(GoodsIds.Milk, 210), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "latte", Name = "Latte", Price = 95, Taste = 17, Morning = 0.9, Noon = 1.1, Evening = 1.0, Effort = 1.1, FromStart = true, Recipe = new[] { new Part(GoodsIds.Beans, 18), new Part(GoodsIds.Milk, 310), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "flat-white", Name = "Flat white", Price = 100, Taste = 11, Morning = 1.1, Noon = 1.0, Evening = 0.9, Effort = 1.1, FromStart = true, Recipe = new[] { new Part(GoodsIds.Beans, 27), new Part(GoodsIds.Milk, 250), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "tea", Name = "Tea", Price = 55, Taste = 14, Morning = 0.6, Noon = 0.9, Evening = 1.6, Effort = 0.8, FromStart = true, Recipe = new[] { new Part(GoodsIds.Tea, 1), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 10) } },
			new Drink { Id = "filter", Name = "Filter coffee", Price = 65, Taste = 9, Morning = 1.4, Noon = 0.9, Evening = 0.6, Effort = 0.6, FromStart = false, Recipe = new[] { new Part(GoodsIds.Beans, 16), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "cocoa", Name = "Cocoa", Price = 95, Taste = 8, Morning = 0.7, Noon = 0.9, Evening = 1.5, Effort = 1.0, FromStart = false, Recipe = new[] { new Part(GoodsIds.Cocoa, 25), new Part(GoodsIds.Milk, 250), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 10) } },
			new Drink { Id = "matcha", Name = "Matcha latte", Price = 125, Taste = 8, Morning = 0.8, Noon = 1.2, Evening = 1.0, Effort = 1.2, FromStart = false, Recipe = new[] { new Part(GoodsIds.Matcha, 3), new Part(GoodsIds.Milk, 230), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "iced-latte", Name = "Iced latte", Price = 110, Taste = 10, Morning = 0.6, Noon = 1.4, Evening = 1.0, Effort = 1.0, FromStart = false, Cold = true, Recipe = new[] { new Part(GoodsIds.Beans, 18), new Part(GoodsIds.Milk, 200), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 5) } },
			new Drink { Id = "lemonade", Name = "Lemonade", Price = 90, Taste = 8, Morning = 0.4, Noon = 1.4, Evening = 1.2, Effort = 0.9, FromStart = false, Cold = true, Recipe = new[] { new Part(GoodsIds.Lemons, 2), new Part(GoodsIds.Cups, 1), new Part(GoodsIds.Sugar, 25) } },
			new Drink { Id = "seasonal-latte", Name = "Seasonal latte", Price = 125, Taste = 11, Morning = 0.9, Noon = 1.0, Evening = 1.1, Effort = 1.2, FromStart = false, Seasonal = true, Recipe = new[] { new Part(GoodsIds.Beans, 18), new Part(GoodsIds.Milk, 260), new Part(GoodsIds.Syrup, 25), new Part(GoodsIds.Cups, 1) } },
		};

		public const int DessertPrice = 110, SandwichPrice = 130, DishPrice = 240;
		/// <summary>One dessert finished here, by the pastry cook or by the player: nobody bakes cakes in a coffee shop, they are bought frozen, filled, cut and decorated. It costs a little more than half of a ready one.</summary>
		public static readonly Part[] DessertRecipe = { new Part(GoodsIds.Pastries, 1), new Part(GoodsIds.Cream, 40) };
		/// <summary>One plate of the chef: an omelette, pancakes or waffles.</summary>
		public static readonly Part[] DishRecipe = { new Part(GoodsIds.Flour, 100), new Part(GoodsIds.Eggs, 3), new Part(GoodsIds.Butter, 40), new Part(GoodsIds.Milk, 150), new Part(GoodsIds.Sugar, 10) };

		public static double CostOf(Part[] recipe)
		{
			var cost = 0.0;
			foreach (var part in recipe) cost += part.Amount * Ingredients[part.Goods].UnitPrice;
			return cost;
		}

		public static Drink DrinkOf(string id)
		{
			foreach (var drink in Drinks)
				if (drink.Id == id) return drink;
			return null;
		}

		public static int GoodsAt(string id)
		{
			for (var i = 0; i < Ingredients.Count; i++)
				if (Ingredients[i].Id == id) return i;
			throw new KeyNotFoundException(id);
		}

		public static readonly string[] PriceNames = { "Low", "Normal", "High" };
		public static readonly double[] PriceFactors = { 0.88, 1.0, 1.15 };

		/// <summary>Invented regular guests: none of these is a real person, and nobody of the team has the same name.</summary>
		public static readonly string[] GuestNames =
		{
			"Alina", "Anton", "Halyna", "Valentyn", "Diana", "Viktor", "Yeva", "Hlib", "Zoriana", "Danylo", "Inna", "Yevhen",
			"Karyna", "Zakhar", "Larysa", "Illia", "Liubov", "Kyrylo", "Marta", "Lev", "Myroslava", "Lukian", "Nina", "Mykola",
			"Olha", "Matvii", "Polina", "Oleh", "Ruslana", "Pavlo", "Svitlana", "Rostyslav", "Tamara", "Semen", "Uliana", "Stepan",
			"Khrystyna", "Tymofii", "Yaryna", "Vadym", "Bohdana", "Vasyl", "Emiliia", "Yaroslav", "Liliia", "Zenovii", "Nonna", "Fedir",
		};

		public static readonly string[] FirstNames =
		{
			"Olena", "Andrii", "Iryna", "Taras", "Sofiia", "Maksym", "Nadiia", "Bohdan", "Yuliia", "Denys", "Kateryna", "Ostap",
			"Mariia", "Roman", "Daryna", "Ihor", "Oksana", "Nazar", "Solomiia", "Petro", "Vira", "Artem", "Zlata", "Yurii",
		};

		// Asked for every hour of every day that is calculated.
		static readonly Dictionary<string, Role> RolesById = ById(Roles, r => r.Id);
		static readonly Dictionary<string, Software> SoftwareById = ById(SoftwareList, s => s.Id);
		static readonly Dictionary<string, GoodsSupplier> SuppliersById = ById(Suppliers, s => s.Id);
		static readonly Dictionary<string, Interior> InteriorsById = ById(Interiors, i => i.Id);

		public static Role Role(string id) => Find(RolesById, id);

		/// <summary>What the player can be besides the jobs: the owner, who has the reports, and a guest.</summary>
		public static readonly IReadOnlyList<Role> Visitors = new[] { new Role { Id = RoleIds.Owner, Name = "Owner" }, new Role { Id = RoleIds.Client, Name = "Client" } };
		public static bool IsVisitor(string id) => id == RoleIds.Owner || id == RoleIds.Client;
		/// <summary>Whoever the player is now, a job or not.</summary>
		public static string PersonName(string id) => id == RoleIds.Owner ? Visitors[0].Name : id == RoleIds.Client ? Visitors[1].Name : Role(id).Name;
		public static Software Software(string id) => Find(SoftwareById, id);
		public static GoodsSupplier Supplier(string id) => Find(SuppliersById, id);
		public static Interior Interior(string id) => Find(InteriorsById, id);

		static Dictionary<string, T> ById<T>(IReadOnlyList<T> list, System.Func<T, string> id)
		{
			var all = new Dictionary<string, T>();
			foreach (var item in list) all[id(item)] = item;
			return all;
		}

		static T Find<T>(Dictionary<string, T> all, string id) where T : class => id != null && all.TryGetValue(id, out var found) ? found : null;
	}
}

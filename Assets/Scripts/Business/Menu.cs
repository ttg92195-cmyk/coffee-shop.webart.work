using System;
using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What the player decided about one thing on the menu.</summary>
	public sealed class MenuLine
	{
		public string Id;
		public int Price;
		public bool On;
		/// <summary>Its goods are in the shop. Something new waits for the first delivery.</summary>
		public bool Ready;
	}

	/// <summary>
	/// What is sold and for how much. Guests choose by taste, the time of the day and the price; the price of the whole menu
	/// decides how many come. A short menu bores people, a long one slows the team down. Random numbers 240 to 249 belong to
	/// this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>What people pay in this town is 1: 14% cheaper brings about a fifth more guests.</summary>
		const double PriceDemand = 1.4;
		/// <summary>Up to here expensive is only expensive. Above it people tell each other.</summary>
		const double TooExpensive = 1.2;
		/// <summary>A star more than usual is worth so much of the price.</summary>
		const double PricePerStar = 0.04;
		/// <summary>One thing that costs more than usual loses to the others.</summary>
		const double PriceTaste = 2.2;
		public const double ComboDiscount = 0.10;
		const double ComboTaste = 1.4;
		public const double HappyDiscount = 0.20;
		const double HappyGuests = 1.45;
		/// <summary>14:00 to 16:00, the quiet hours.</summary>
		public const int HappyFrom = 6, HappyTo = 8;
		/// <summary>A normal small menu, one that has something for everybody, and one that the team still knows by heart.</summary>
		const int ShortMenu = 7, FullMenu = 11, EasyMenu = 10;
		/// <summary>The part of the guests who take a dessert or a sandwich, for the needs of a day.</summary>
		const double DessertShare = 0.24, SandwichShare = 0.13;
		/// <summary>So many of the guests who sit down eat something hot when there is a chef, and that part of all guests sits down.</summary>
		const double DishShare = 0.26, SeatedShare = 0.6;
		public const string NoChef = "Hire a chef first";

		/// <summary>The common drinks in the order of <see cref="Catalog.Drinks"/>, then those of the player.</summary>
		Drink[] AllDrinks;
		static readonly double UsualEffort = UsualEffortOf();

		/// <summary>In the order of <see cref="AllDrinks"/>, then the dessert, the sandwich, and those of the player.</summary>
		MenuLine[] _menu;
		/// <summary>For the lines after the drinks: what they are like.</summary>
		Snack[] _snacks;

		bool _menuReady;
		long _menuDay;
		/// <summary>For each hour: the running sum of how much people like each drink.</summary>
		double[,] _drinkEnds;
		/// <summary>The part of all drinks on an average day, with those that wait for their goods.</summary>
		double[] _drinkShares;
		double _effort = 1, _variety = 1, _dessertTaste = 1, _sandwichTaste = 1, _dishTaste, _menuPrice = 1;

		void SetUpMenu()
		{
			var drinks = new List<Drink>(Catalog.Drinks);
			var snacks = new List<(string Id, Snack Kind)> { (DessertLine, Snack.Dessert), (SandwichLine, Snack.Sandwich), (DishLine, Snack.Dish) };
			foreach (var item in State.OwnItems)
			{
				if (item.Gone) continue;
				if (IsSnack(item.Like)) snacks.Add((item.Id, KindOfLine(item.Like)));
				else drinks.Add(DrinkFor(item));
			}
			AllDrinks = drinks.ToArray();
			_snacks = snacks.ConvertAll(s => s.Kind).ToArray();
			_drinkEnds = new double[OpenHours, AllDrinks.Length];
			_drinkShares = new double[AllDrinks.Length];
			_menu = new MenuLine[AllDrinks.Length + _snacks.Length];
			for (var i = 0; i < _menu.Length; i++)
			{
				var snack = i - AllDrinks.Length;
				var (id, price, start) = snack < 0 ? (AllDrinks[i].Id, AllDrinks[i].Price, AllDrinks[i].FromStart) : (snacks[snack].Id, UsualPriceOf(snacks[snack].Kind), snack == 0);
				_menu[i] = State.Menu.Find(m => m.Id == id);
				// An old save had three levels for everything.
				if (_menu[i] == null) State.Menu.Add(_menu[i] = new MenuLine { Id = id, Price = (int)Math.Round(price * Catalog.PriceFactors[State.PriceLevel]), On = start, Ready = start });
			}
		}

		static double UsualEffortOf()
		{
			var (sum, all) = (0.0, 0.0);
			foreach (var drink in Catalog.Drinks)
			{
				if (!drink.FromStart) continue;
				sum += drink.Taste * drink.Effort;
				all += drink.Taste;
			}
			return sum / all;
		}

		// ---- Reading ----

		/// <summary>In the order of the catalog.</summary>
		public IReadOnlyList<MenuLine> Menu => _menu;

		public MenuLine OnMenu(string id) => Array.Find(_menu, m => m.Id == id);

		public int MenuLength
		{
			get
			{
				var count = 0;
				foreach (var line in _menu)
					if (line.On) count++;
				return count;
			}
		}

		/// <summary>The prices of the menu against what people expect here: 1 is normal.</summary>
		public double PriceOfMenu
		{
			get
			{
				if (!MenuIsReady) WorkOutMenu();
				return _menuPrice;
			}
		}

		/// <summary>What people expect to pay here for a common thing.</summary>
		public static int UsualPrice(string id) => Catalog.DrinkOf(id)?.Price ?? UsualPriceOf(KindOfLine(id));

		static int UsualPriceOf(Snack snack) => snack == Snack.Dish ? Catalog.DishPrice : snack == Snack.Sandwich ? Catalog.SandwichPrice : Catalog.DessertPrice;

		/// <summary>The same for anything on this menu.</summary>
		public int UsualPriceHere(string id) => OwnItemOf(id) is OwnItem own ? UsualPriceOf(own.Like, own.Extra) : UsualPrice(id);

		/// <summary>What the goods in one of them cost at normal prices.</summary>
		public double CostOf(string id)
		{
			foreach (var drink in AllDrinks)
				if (drink.Id == id) return drink.Cost;
			if ((OwnItemOf(id)?.Like ?? id) == DishLine) return Catalog.CostOf(Catalog.DishRecipe);
			if ((OwnItemOf(id)?.Like ?? id) == SandwichLine) return Catalog.Ingredients[Sandwiches].UnitPrice;
			return Best(RoleIds.PastryCook) > 0 ? Catalog.CostOf(Catalog.DessertRecipe) : Catalog.Ingredients[ReadyDesserts].UnitPrice;
		}

		/// <summary>Sold today and in the days that are kept in detail.</summary>
		public int SoldLately(string id)
		{
			var count = Sold(State.Today, id);
			for (var i = State.Days.Count - 1; i >= 0 && State.Days[i].Sold != null; i--) count += Sold(State.Days[i], id);
			return count;
		}

		static int Sold(Ledger day, string id)
		{
			if (day.Sold != null)
				foreach (var item in day.Sold)
					if (item.Id == id) return item.Count;
			return 0;
		}

		public bool IsHappyHour => State.HappyHour && !IsNight && IsHappy(TickOfDay / HourTicks);
		static bool IsHappy(int hour) => hour >= HappyFrom && hour < HappyTo;

		// ---- The player's decisions ----

		/// <summary>All prices at once: cheap, normal or high.</summary>
		public void SetPriceLevel(int level)
		{
			State.PriceLevel = Math.Max(0, Math.Min(Catalog.PriceFactors.Length - 1, level));
			foreach (var line in _menu) line.Price = (int)Math.Round(UsualPriceHere(line.Id) * Catalog.PriceFactors[State.PriceLevel]);
			MenuChanged();
		}

		public void SetPrice(string id, int price)
		{
			var line = OnMenu(id);
			if (line == null) return;
			line.Price = Math.Max(5, Math.Min(UsualPriceHere(id) * 3, price));
			MenuChanged();
		}

		/// <summary>Puts something on the menu or takes it off. Null when done, or why it cannot be done.</summary>
		public string SetOnMenu(string id, bool on)
		{
			var line = OnMenu(id);
			if (line == null) return "Unknown item";
			if (line.On == on) return null;
			if (!on && Array.FindIndex(_menu, m => m == line) < AllDrinks.Length && DrinksOnMenu < 2) return "One drink has to stay";
			if (on && (OwnItemOf(id)?.Like ?? id) == DishLine && Count(RoleIds.Chef) == 0) return NoChef;
			line.On = on;
			MenuChanged();
			CheckGoodsOfMenu();
			return null;
		}

		int DrinksOnMenu
		{
			get
			{
				var count = 0;
				for (var i = 0; i < AllDrinks.Length; i++)
					if (_menu[i].On) count++;
				return count;
			}
		}

		public void SetCombo(bool on)
		{
			State.Combo = on;
			MenuChanged();
		}

		public void SetHappyHour(bool on)
		{
			State.HappyHour = on;
			MenuChanged();
		}

		void MenuChanged()
		{
			_menuReady = false;
			_ratesReady = false;
		}

		/// <summary>Whoever adds something to eat to the bill: its line comes with the kind.</summary>
		void AddFood(Order order, Snack kind)
		{
			(order.Dessert, order.Sandwich, order.Dish) = (kind == Snack.Dessert, kind == Snack.Sandwich, kind == Snack.Dish);
			order.SnackId = SnackLine(kind).Id;
			order.SnackPrice = SnackPriceNow(kind);
			order.Amount = order.Price + order.SnackPrice;
		}

		/// <summary>Without a chef nobody cooks: the hot dishes leave the menu.</summary>
		void CloseTheKitchen()
		{
			if (Count(RoleIds.Chef) > 0) return;
			for (var i = 0; i < _snacks.Length; i++)
			{
				var line = _menu[AllDrinks.Length + i];
				if (_snacks[i] != Snack.Dish || !line.On) continue;
				line.On = false;
				MenuChanged();
			}
		}

		void OpenTheKitchen()
		{
			OnMenu(DishLine).On = true;
			MenuChanged();
			CheckGoodsOfMenu();
		}

		// ---- Rules ----

		/// <summary>Something new is offered as soon as its goods are here. What is sold out later stays on the board, and guests are disappointed.</summary>
		void CheckGoodsOfMenu()
		{
			for (var i = 0; i < _menu.Length; i++)
			{
				var line = _menu[i];
				if (!line.On || line.Ready) continue;
				if (i < AllDrinks.Length ? Lacks(AllDrinks[i].Recipe, false) >= 0 : _snacks[i - AllDrinks.Length] == Snack.Sandwich ? !_shelves[Sandwiches].Has(1) : _snacks[i - AllDrinks.Length] == Snack.Dish && Lacks(Catalog.DishRecipe, false) >= 0) continue;
				line.Ready = true;
				_menuReady = false;
			}
		}

		bool MenuIsReady => _menuReady && _menuDay == Day;

		/// <summary>How much people like a drink in an hour, with its price.</summary>
		double TasteOf(Drink drink, MenuLine line, int hour) => drink.Taste * drink.TasteAt(hour) * SeasonOf(drink) * WeatherTaste(drink) * Math.Exp(-PriceTaste * (line.Price / (double)drink.Price - 1));

		/// <summary>The drink of the season is news for half of it.</summary>
		double SeasonOf(Drink drink) => !drink.Seasonal ? 1 : (Day - 1) % SeasonDays < SeasonDays / 2 ? 1.3 : 0.6;
		const int SeasonDays = 90;

		/// <summary>Once a day and after each change: who wants what in each hour.</summary>
		void WorkOutMenu()
		{
			Array.Clear(_drinkShares, 0, _drinkShares.Length);
			for (var hour = 0; hour < OpenHours; hour++)
			{
				var (sum, all) = (0.0, 0.0);
				for (var i = 0; i < AllDrinks.Length; i++)
				{
					var taste = _menu[i].On ? TasteOf(AllDrinks[i], _menu[i], hour) : 0;
					all += taste;
					_drinkEnds[hour, i] = sum += _menu[i].Ready && CanMake(AllDrinks[i]) ? taste : 0;
				}
				for (var i = 0; i < AllDrinks.Length; i++)
					if (_menu[i].On) _drinkShares[i] += TasteOf(AllDrinks[i], _menu[i], hour) / all * _location.Hours[hour] / OpenHours;
			}

			_offered = OfferedPart();
			var (effort, price, usual) = (0.0, 0.0, 0.0);
			for (var i = 0; i < AllDrinks.Length; i++)
			{
				effort += _drinkShares[i] * AllDrinks[i].Effort;
				price += _drinkShares[i] * _menu[i].Price;
				usual += _drinkShares[i] * AllDrinks[i].Price;
			}
			foreach (var (kind, share) in SnackShares)
			{
				var snack = SnackPriceOnMenu(kind);
				if (snack > 0) (price, usual) = (price + share * snack, usual + share * UsualPriceOf(kind));
			}
			_menuPrice = price / usual;
			var length = MenuLength;
			_effort = effort / UsualEffort * (1 + 0.035 * Math.Max(0, length - EasyMenu));
			_variety = length < ShortMenu ? 1 - 0.08 * (ShortMenu - length) : 1 + 0.018 * (Math.Min(length, FullMenu) - ShortMenu);
			_dessertTaste = SnackTaste(Snack.Dessert, false);
			_sandwichTaste = SnackTaste(Snack.Sandwich, true);
			_dishTaste = SnackTaste(Snack.Dish, true);
			_menuDay = Day;
			_menuReady = true;
		}

		/// <summary>1 when everything on the menu can be made. Without a machine many people turn around.</summary>
		double _offered = 1;

		double OfferedPart()
		{
			if (_machineWorks && _grinderWorks && _supply == Supply.Normal) return 1;
			var part = 0.0;
			for (var i = 0; i < AllDrinks.Length; i++)
				if (CanMake(AllDrinks[i])) part += _drinkShares[i];
			return 0.35 + 0.65 * part;
		}

		static readonly (Snack Kind, double Share)[] SnackShares = { (Snack.Dessert, DessertShare), (Snack.Sandwich, SandwichShare), (Snack.Dish, DishShare * SeatedShare) };

		/// <summary>How much people like one of them for its price.</summary>
		double TasteOf(MenuLine line, Snack kind) => Math.Exp(-PriceTaste * (line.Price / (double)UsualPriceOf(kind) - 1));

		/// <summary>The best one decides whether somebody takes any.</summary>
		double SnackTaste(Snack kind, bool ready)
		{
			var best = 0.0;
			for (var i = 0; i < _snacks.Length; i++)
			{
				var line = _menu[AllDrinks.Length + i];
				if (_snacks[i] == kind && line.On && (line.Ready || !ready)) best = Math.Max(best, TasteOf(line, kind));
			}
			return best * (State.Combo ? ComboTaste : 1);
		}

		/// <summary>The price of the kind on the menu, the middle of all of them; 0 when there is none.</summary>
		double SnackPriceOnMenu(Snack kind)
		{
			var (sum, count) = (0.0, 0);
			for (var i = 0; i < _snacks.Length; i++)
				if (_snacks[i] == kind && _menu[AllDrinks.Length + i].On) (sum, count) = (sum + _menu[AllDrinks.Length + i].Price, count + 1);
			return count == 0 ? 0 : sum / count;
		}

		/// <summary>The one that is offered: the common one while it is on the menu.</summary>
		MenuLine SnackLine(Snack kind)
		{
			MenuLine first = null;
			for (var i = 0; i < _snacks.Length; i++)
			{
				if (_snacks[i] != kind) continue;
				var line = _menu[AllDrinks.Length + i];
				if (line.On) return line;
				first = first ?? line;
			}
			return first;
		}

		/// <summary>The one a guest chooses.</summary>
		MenuLine SnackLine(Snack kind, double luck)
		{
			if (State.OwnItems.Count == 0) return SnackLine(kind);
			var all = 0.0;
			for (var i = 0; i < _snacks.Length; i++)
				if (_snacks[i] == kind && _menu[AllDrinks.Length + i].On) all += TasteOf(_menu[AllDrinks.Length + i], kind);
			var pick = luck * all;
			for (var i = 0; i < _snacks.Length; i++)
			{
				var line = _menu[AllDrinks.Length + i];
				if (_snacks[i] == kind && line.On && (pick -= TasteOf(line, kind)) < 0) return line;
			}
			return SnackLine(kind);
		}

		/// <summary>Guests because of the menu and its prices: 1 for the first menu at normal prices.</summary>
		double MenuDemand(Location location)
		{
			if (!MenuIsReady) WorkOutMenu();
			var price = _menuPrice / location.Wallet;
			// A place with good reviews may ask for a little more.
			if (price > 1) price = Math.Max(1, price - PricePerStar * (State.Rating - 3.5));
			return _offered * _variety * Math.Exp(-PriceDemand * (price - 1) - 5 * Math.Max(0, price - TooExpensive));
		}

		/// <summary>Guests of a whole day because of the cheap hours.</summary>
		double HappyDay(Location location)
		{
			if (!State.HappyHour) return 1;
			var more = 0.0;
			for (var hour = HappyFrom; hour < HappyTo; hour++) more += location.Hours[hour] / OpenHours * (HappyGuests - 1);
			return 1 + more;
		}

		/// <summary>The drink the guest asks for: something on the board in this hour.</summary>
		int ChooseDrink(double luck, int hour)
		{
			var last = AllDrinks.Length - 1;
			var pick = luck * _drinkEnds[hour, last];
			for (var i = 0; i < last; i++)
				if (pick < _drinkEnds[hour, i]) return i;
			for (var i = last; i > 0; i--)
				if (_menu[i].On && _menu[i].Ready && CanMake(AllDrinks[i])) return i;
			// Nothing on the menu works without the machine: tea always does.
			return CanMake(AllDrinks[0]) ? 0 : Array.FindIndex(AllDrinks, d => d.Id == "tea");
		}

		int PriceNow(MenuLine line, int hour) => State.HappyHour && IsHappy(hour) ? (int)Math.Round(line.Price * (1 - HappyDiscount)) : line.Price;
		int SnackPriceNow(MenuLine line, int hour) => (int)Math.Round(PriceNow(line, hour) * (State.Combo ? 1 - ComboDiscount : 1));

		// Desserts are for the afternoon, sandwiches for breakfast and lunch. Both are 1 on average.
		static readonly double[] DessertHours = { 0.6, 0.7, 0.8, 0.9, 1.0, 1.1, 1.3, 1.5, 1.5, 1.3, 1.1, 0.9 };
		static readonly double[] SandwichHours = { 1.1, 1.2, 0.8, 0.8, 1.6, 1.7, 1.0, 0.6, 0.6, 0.6, 0.6, 0.3 };
		/// <summary>Breakfast and lunch.</summary>
		static readonly double[] DishHours = { 1.3, 1.5, 1.3, 1.0, 1.4, 1.5, 1.0, 0.7, 0.6, 0.6, 0.6, 0.5 };
	}
}

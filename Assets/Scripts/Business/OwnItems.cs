using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What makes a drink of the player different from the common one it is made like.</summary>
	public enum Extra { None, Syrup, Coffee, Milk }

	/// <summary>Something the player put on the menu by themself: a name, what it is made like, and what is added.</summary>
	public sealed class OwnItem
	{
		/// <summary>On receipts and in saves.</summary>
		public string Id;
		/// <summary>As the player typed it; it is not translated.</summary>
		public string Name;
		/// <summary>The common drink, dessert or sandwich it is made like.</summary>
		public string Like;
		public Extra Extra;
		/// <summary>Taken off for good. The name stays while receipts and lists still show it.</summary>
		public bool Gone;
	}

	/// <summary>The menu is open: next to the common drinks and snacks the player adds their own.</summary>
	public sealed partial class Business
	{
		public const int MostOwnItems = 8;
		public const int LongestItemName = 22;
		/// <summary>Fewer people look for something they do not know yet.</summary>
		const double OwnTaste = 0.6;

		static readonly (Extra Extra, string Name, string Goods, int Amount, int Price)[] Extras =
		{
			(Extra.None, "Nothing", null, 0, 0),
			(Extra.Syrup, "Syrup", GoodsIds.Syrup, 20, 20),
			(Extra.Coffee, "More coffee", GoodsIds.Beans, 9, 15),
			(Extra.Milk, "More milk", GoodsIds.Milk, 100, 10),
		};

		public static string NameOf(Extra extra) => Extras[(int)extra].Name;

		/// <summary>The same drink stays the same object: orders and visits point to it.</summary>
		readonly Dictionary<string, Drink> _ownDrinks = new Dictionary<string, Drink>();

		static bool IsSnack(string id) => KindOfLine(id) != Snack.None;
		static Snack KindOfLine(string id) => id == DessertLine ? Snack.Dessert : id == SandwichLine ? Snack.Sandwich : id == DishLine ? Snack.Dish : Snack.None;

		/// <summary>What can be added to a common thing: syrup to a drink, coffee where there is coffee, milk where there is milk.</summary>
		public static List<Extra> ExtrasFor(string like)
		{
			var list = new List<Extra> { Extra.None };
			var drink = Catalog.DrinkOf(like);
			if (drink == null) return list;
			if (!Has(drink, GoodsIds.Syrup)) list.Add(Extra.Syrup);
			if (drink.Beans) list.Add(Extra.Coffee);
			if (Has(drink, GoodsIds.Milk)) list.Add(Extra.Milk);
			return list;
		}

		static bool Has(Drink drink, string goods)
		{
			var at = Catalog.GoodsAt(goods);
			return Array.Exists(drink.Recipe, p => p.Goods == at);
		}

		Drink DrinkFor(OwnItem item)
		{
			if (_ownDrinks.TryGetValue(item.Id, out var made)) return made;
			var like = Catalog.DrinkOf(item.Like);
			var extra = Extras[(int)item.Extra];
			return _ownDrinks[item.Id] = new Drink
			{
				Id = item.Id, Name = item.Name, Like = like, Price = like.Price + extra.Price, Taste = like.Taste * OwnTaste, Morning = like.Morning, Noon = like.Noon, Evening = like.Evening,
				Effort = like.Effort + (extra.Goods != null ? 0.1 : 0), Cold = like.Cold, Seasonal = like.Seasonal, Recipe = RecipeOf(like, item.Extra),
			};
		}

		static Part[] RecipeOf(Drink like, Extra added)
		{
			var extra = Extras[(int)added];
			var recipe = new List<Part>(like.Recipe);
			if (extra.Goods == null) return recipe.ToArray();
			var goods = Catalog.GoodsAt(extra.Goods);
			var at = recipe.FindIndex(p => p.Goods == goods);
			if (at < 0) recipe.Add(new Part(extra.Goods, extra.Amount));
			else recipe[at] = new Part(extra.Goods, recipe[at].Amount + extra.Amount);
			return recipe.ToArray();
		}

		/// <summary>The goods of a new thing.</summary>
		public double CostOfNew(string like, Extra extra)
		{
			var drink = Catalog.DrinkOf(like);
			return drink == null ? CostOf(like) : Catalog.CostOf(RecipeOf(drink, extra));
		}

		/// <summary>What people expect to pay for a new thing.</summary>
		public static int UsualPriceOf(string like, Extra extra) => UsualPrice(like) + Extras[(int)extra].Price;

		/// <summary>The name on the menu and on receipts, in the language of the player.</summary>
		public string ItemName(string id)
		{
			var own = State.OwnItems.Find(i => i.Id == id);
			if (own != null) return own.Name;
			var drink = Catalog.DrinkOf(id);
			return Texts.It(drink != null ? drink.Name : id == SandwichLine ? "Sandwich" : id == DishLine ? "Hot dish" : "Dessert");
		}

		/// <summary>A drink in the language of the player; one of their own stays as they typed it.</summary>
		public static string NameOf(Drink drink) => drink.Like != null ? drink.Name : Texts.It(drink.Name);

		public OwnItem OwnItemOf(string id) => State.OwnItems.Find(i => i.Id == id && !i.Gone);

		public int OwnItemsLeft => MostOwnItems - State.OwnItems.FindAll(i => !i.Gone).Count;

		static string Clean(string name)
		{
			name = (name ?? "").Replace("<", "").Replace(">", "").Trim();
			return name.Length > LongestItemName ? name.Substring(0, LongestItemName).Trim() : name;
		}

		/// <summary>Null when it can be added, or why not.</summary>
		public string WhyNotAdd(string name)
		{
			name = Clean(name);
			if (name.Length == 0) return "Type a name first";
			if (OwnItemsLeft <= 0) return "The menu is full";
			foreach (var line in _menu)
				if (string.Equals(ItemName(line.Id), name, StringComparison.OrdinalIgnoreCase)) return "It is on the menu already";
			return null;
		}

		/// <summary>A new thing on the menu. It is sold as soon as its goods are here.</summary>
		public string AddItem(string name, string like, Extra extra, int price)
		{
			var problem = WhyNotAdd(name);
			if (problem != null) return problem;
			if (Catalog.DrinkOf(like) == null && !IsSnack(like) || !ExtrasFor(like).Contains(extra)) return "Unknown item";
			if (like == DishLine && Count(RoleIds.Chef) == 0) return NoChef;
			var item = new OwnItem { Id = "own-" + ++State.LastOwnItem, Name = Clean(name), Like = like, Extra = extra };
			State.OwnItems.Add(item);
			State.Menu.Add(new MenuLine { Id = item.Id, On = true, Price = Math.Max(5, Math.Min(UsualPriceOf(like, extra) * 3, price)) });
			ItemsChanged();
			return null;
		}

		public bool RemoveItem(string id)
		{
			var item = OwnItemOf(id);
			if (item == null) return false;
			// One drink has to stay.
			if (OnMenu(id).On && SetOnMenu(id, false) != null) return false;
			item.Gone = true;
			State.Menu.RemoveAll(m => m.Id == id);
			ItemsChanged();
			return true;
		}

		bool IsOnReceipts(string id)
		{
			foreach (var receipt in State.Receipts.Latest)
				foreach (var line in receipt.Lines)
					if (line.Id == id) return true;
			return false;
		}

		void ItemsChanged()
		{
			State.OwnItems.RemoveAll(i => i.Gone && SoldLately(i.Id) == 0 && !IsOnReceipts(i.Id) && !State.Regulars.Exists(r => r.Drink == i.Id));
			SetUpMenu();
			MenuChanged();
			CheckGoodsOfMenu();
		}
	}
}

using System.Collections.Generic;
using System.Linq;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What is on the menu, for how much, what it costs and how it sells.</summary>
	public sealed class MenuPanel
	{
		const float RowHeight = 31f;
		/// <summary>As many as the common menu has.</summary>
		const int Lines = 14;
		const int Step = 5;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public MenuPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		/// <summary>The line under the title of the panel.</summary>
		public string About() => Texts.It("{0} things, prices {1}% of the usual ones. 10 to 12 things are best.", Business.MenuLength, Math.Round(Business.PriceOfMenu * 100));

		bool _adding;
		int _page;
		string _name = "", _like = "latte";
		Extra _extra;
		int _price;

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			if (_adding) return Form(panel, x, y, width, rebuild);
			void Head(string text, float at, float wide) => _kit.Text(panel, text, x + at, y, wide, 26, 17, Palette.Muted, TextAnchor.MiddleRight, false, false);
			Head("Price", 336, 90);
			Head("Goods", 478, 70);
			Head("Stays", 552, 70);
			Head("Sold, 7 days", 626, 110);
			y += 26f;
			var live = new List<Action>();
			// Nobody cooks without a chef, so there is nothing to switch on.
			var menu = Business.Menu.Where(l => l.Id != Business.DishLine || Business.Count(RoleIds.Chef) > 0).ToList();
			var pages = (menu.Count + Lines - 1) / Lines;
			_page = Mathf.Clamp(_page, 0, pages - 1);
			for (var i = _page * Lines; i < Math.Min(menu.Count, (_page + 1) * Lines); i++) live.Add(Row(panel, menu[i], x, y + i % Lines * RowHeight, width));
			y += Lines * RowHeight + 6f;

			// ---- The player's own, and the other page ----
			var other = pages > 1 ? 150f : 0f;
			var add = _kit.Button(panel, "Add your own item", x, y, width - other, 38, UiKit.Look.Accent, () =>
			{
				(_adding, _name, _extra) = (true, "", Extra.None);
				_price = Business.UsualPriceOf(_like, _extra);
				rebuild();
			}, 20);
			add.name = "Add item";
			if (Business.OwnItemsLeft <= 0) Texts.SetState(add, false, UiKit.Look.Quiet, "The menu is full");
			if (pages > 1) _kit.Button(panel, Texts.It("Page {0} of {1}", _page + 1, pages), x + width - other + 6f, y, other - 6f, 38, UiKit.Look.Quiet, () =>
			{
				_page = (_page + 1) % pages;
				rebuild();
			}, 18).name = "Menu page";
			y += 37f;
			y += 6f;
			var third = (width - 12f) / 3f;
			for (var i = 0; i < Catalog.PriceNames.Length; i++)
			{
				var level = i;
				_kit.Button(panel, new[] { "All cheap", "All normal", "All expensive" }[i], x + i * (third + 6f), y, third, 38, UiKit.Look.Quiet, () => _game.SetPriceLevel(level), 19).name = "Prices " + i;
			}
			y += 43f;
			var half = (width - 6f) / 2f;
			var state = Business.State;
			_kit.Button(panel, "Drink and dessert: 10% less for it", x, y, half, 38, state.Combo ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetCombo(!state.Combo), 18).name = "Combo";
			_kit.Button(panel, "Happy hours 14 to 16: 20% less", x + half + 6f, y, half, 38, state.HappyHour ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetHappyHour(!state.HappyHour), 18).name = "Happy hour";
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		/// <summary>A new thing: its name, the common one it is made like, what is added, and the price.</summary>
		Action Form(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			void Title(string text, float at) => _kit.Text(panel, text, x, at, width, 32, 22, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			Title("Name", y);
			_kit.Input(panel, "Item name", "For example: Lavender raf", _name, x, y + 34, width, 54, 24, text => _name = text).characterLimit = Business.LongestItemName;

			y += 98f;
			Title("Made like", y);
			var common = new List<string>();
			foreach (var drink in Catalog.Drinks) common.Add(drink.Id);
			common.Add(Business.DessertLine);
			common.Add(Business.SandwichLine);
			if (Business.Count(RoleIds.Chef) > 0) common.Add(Business.DishLine);
			const int columns = 4;
			var part = (width - 8f * (columns - 1)) / columns;
			for (var i = 0; i < common.Count; i++)
			{
				var id = common[i];
				_kit.Button(panel, Business.ItemName(id), x + i % columns * (part + 8f), y + 36 + i / columns * 50, part, 43, id == _like ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					(_like, _extra) = (id, Extra.None);
					_price = Business.UsualPriceOf(_like, _extra);
					rebuild();
				}, 19).name = "Like " + id;
			}

			y += 244f;
			Title("Added to it", y);
			var extras = Business.ExtrasFor(_like);
			for (var i = 0; i < extras.Count; i++)
			{
				var extra = extras[i];
				_kit.Button(panel, Business.NameOf(extra), x + i * (part + 8f), y + 36, part, 43, extra == _extra ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_extra = extra;
					_price = Business.UsualPriceOf(_like, _extra);
					rebuild();
				}, 19).name = "Extra " + extra;
			}

			y += 94f;
			var card = _kit.Card("Price of it", panel, x, y, width, 82, Palette.Oat);
			var usual = Business.UsualPriceOf(_like, _extra);
			var cost = Business.CostOfNew(_like, _extra);
			_kit.Text(card, "Price", 20, 0, 90, 82, 22, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			void Change(int by)
			{
				_price = Math.Max(5, Math.Min(usual * 3, _price + by));
				rebuild();
			}
			_kit.Button(card, "-", 116, 18, 48, 46, UiKit.Look.Quiet, () => Change(-Step), 26).name = "New cheaper";
			_kit.Text(card, UiKit.Money(_price), 168, 18, 90, 46, 26, _price > usual * 1.2 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_kit.Button(card, "+", 262, 18, 48, 46, UiKit.Look.Quiet, () => Change(Step), 26).name = "New dearer";
			_kit.Text(card, Texts.It("People expect {0}", UiKit.Money(usual)), 336, 8, width - 356, 32, 20, Palette.Muted, TextAnchor.MiddleRight, false, false);
			_kit.Text(card, Texts.It("Goods {0}, {1}% stays", UiKit.Money(cost), Math.Round((1 - cost / _price) * 100)), 336, 40, width - 356, 32, 20, Palette.Ink, TextAnchor.MiddleRight, true, false);

			y += 96f;
			_kit.Button(panel, "Back", x, y, 180, 58, UiKit.Look.Quiet, () =>
			{
				_adding = false;
				rebuild();
			}, 23).name = "Menu back";
			var add = _kit.Button(panel, "", x + 190, y, width - 190, 58, UiKit.Look.Primary, () =>
			{
				if (Business.WhyNotAdd(_name) != null) return;
				_adding = false;
				_game.AddItem(_name, _like, _extra, _price);
			}, 24);
			add.name = "Add to the menu";
			return () =>
			{
				var problem = Business.WhyNotAdd(_name);
				Texts.SetState(add, problem == null, UiKit.Look.Primary, problem ?? "Add to the menu");
			};
		}

		Action Row(RectTransform panel, MenuLine line, float x, float y, float width)
		{
			var usual = Business.UsualPriceHere(line.Id);
			var cost = Business.CostOf(line.Id);
			var on = _kit.Button(panel, line.On ? "On" : "Off", x, y, 54, RowHeight - 4f, line.On ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetOnMenu(line.Id, !line.On), 17);
			on.name = "Menu " + line.Id;
			_kit.Raw(panel, Business.ItemName(line.Id), x + 64, y, 180, RowHeight - 4f, 20, line.On ? Palette.Ink : Palette.Muted, TextAnchor.MiddleLeft, line.On, false);
			var own = Business.OwnItemOf(line.Id) != null;
			if (own) _kit.Button(panel, "X", x + 306, y, 30, RowHeight - 4f, UiKit.Look.Quiet, () => _game.RemoveItem(line.Id), 17).name = "Remove " + line.Id;
			var note = _kit.Text(panel, "", x + 244, y, own ? 60 : 96, RowHeight - 4f, 15, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			void Change(int by) => _game.SetPrice(line.Id, line.Price + by);
			_kit.Button(panel, "-", x + 342, y, 32, RowHeight - 4f, UiKit.Look.Quiet, () => Change(-Step), 22).name = "Cheaper " + line.Id;
			_kit.Text(panel, UiKit.Money(line.Price), x + 374, y, 64, RowHeight - 4f, 20, line.Price > usual * 1.2 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_kit.Button(panel, "+", x + 438, y, 32, RowHeight - 4f, UiKit.Look.Quiet, () => Change(Step), 22).name = "Dearer " + line.Id;
			_kit.Text(panel, UiKit.Money(cost), x + 478, y, 70, RowHeight - 4f, 19, Palette.Muted, TextAnchor.MiddleRight, false, false);
			var stays = Math.Round((1 - cost / line.Price) * 100);
			_kit.Text(panel, stays + "%", x + 552, y, 70, RowHeight - 4f, 19, stays < 40 ? Palette.Danger : Palette.Good, TextAnchor.MiddleRight, true, false);
			var sold = _kit.Text(panel, "", x + 626, y, 110, RowHeight - 4f, 20, Palette.Ink, TextAnchor.MiddleRight, true, false);
			return () =>
			{
				UiBuilder.SetText(sold, UiKit.Whole(Business.SoldLately(line.Id)));
				UiBuilder.SetText(note, line.On && !line.Ready ? Texts.It("goods come") : "");
			};
		}
	}
}

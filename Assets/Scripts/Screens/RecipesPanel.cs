using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What goes into everything on the menu, and how much of it: to look up an amount, not to learn the work.</summary>
	public sealed class RecipesPanel
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public RecipesPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, string roleId)
		{
			var cards = new List<(string Name, string Parts)>();
			if (roleId == RoleIds.PastryCook) cards.Add((Business.ItemName(Business.DessertLine), Amounts(Catalog.DessertRecipe)));
			else if (roleId == RoleIds.Chef) cards.AddRange(ChefJob.Cards());
			else
				foreach (var drink in Business.DrinksOnBoard) cards.Add((Business.NameOf(drink), Amounts(drink.Recipe)));
			if (roleId == RoleIds.Owner)
			{
				cards.Add((Business.ItemName(Business.DessertLine), Amounts(Catalog.DessertRecipe)));
				cards.AddRange(ChefJob.Cards());
			}
			// Everything of the shop needs two columns.
			var columns = cards.Count > 8 && width > 640f ? 2 : 1;
			var rows = Mathf.Max(1, Mathf.CeilToInt(cards.Count / (float)columns));
			var row = Mathf.Min(92f, (panel.sizeDelta.y - y - 16f) / rows);
			width = (width - (columns - 1) * 8f) / columns;
			for (var i = 0; i < cards.Count; i++)
			{
				var (name, parts) = cards[i];
				var high = row - 8f;
				var card = _kit.Card("Recipe", panel, x + i / rows * (width + 8f), y + i % rows * row, width, high, Palette.Oat);
				_kit.Raw(card, name, 18, 2, width - 36, high * 0.46f, 25, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(card, parts, 18, high * 0.47f, width - 36, high * 0.48f, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			}
			return null;
		}

		static string Amounts(Part[] parts)
		{
			var text = new List<string>();
			foreach (var part in parts)
				if (Catalog.Ingredients[part.Goods].Id != GoodsIds.Cups) text.Add(Texts.It(Catalog.Ingredients[part.Goods].Name) + " " + Small(part));
			return string.Join(", ", text);
		}

		/// <summary>Grams and millilitres, as it is measured, not the kilograms it is bought in.</summary>
		static string Small(Part part)
		{
			var goods = Catalog.Ingredients[part.Goods];
			var unit = goods.Unit == "kg" ? "g" : goods.Unit == "l" ? "ml" : goods.Unit;
			return part.Amount + " " + Texts.It(unit);
		}
	}
}

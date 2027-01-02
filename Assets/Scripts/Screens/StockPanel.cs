using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The goods of the shop: how long each lasts, what is on its way, and the rule it is ordered by.</summary>
	public sealed class StockPanel
	{
		/// <summary>All rows together; the rule of the chosen goods is below.</summary>
		const float RowsHeight = 400f;
		float _row = 40f;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		string _chosen = GoodsIds.Milk;

		Business Business => _game.Business;

		public StockPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var live = new List<Action>();
			// Only what the menu needs or what is still there.
			var shown = new List<Ingredient>();
			foreach (var goods in Catalog.Ingredients)
				if (Business.UsedPerDay(goods.Id) > 0 || Business.Left(goods.Id) > 0) shown.Add(goods);
			if (!shown.Exists(g => g.Id == _chosen)) _chosen = GoodsIds.Cups;
			_row = Mathf.Min(40f, RowsHeight / shown.Count);
			foreach (var goods in shown)
			{
				live.Add(Row(panel, goods, x, y, width, rebuild));
				y += _row;
			}
			live.Add(Rule(panel, Catalog.Ingredients[Catalog.GoodsAt(_chosen)], x, y + 8f, width, Narrow(width)));
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		/// <summary>On a phone.</summary>
		static bool Narrow(float width) => width < 600f;

		Action Row(RectTransform panel, Ingredient goods, float x, float y, float width, Action rebuild)
		{
			var id = goods.Id;
			var small = _row < 36f;
			var high = _row - (small ? 2f : 4f);
			var row = _kit.Button(panel, "", x, y, width, high, UiKit.Look.Quiet, () =>
			{
				_chosen = id;
				rebuild();
			}, 20);
			row.name = "Goods " + id;
			row.GetComponent<Image>().color = _chosen == id ? CrmLook.Pale : Color.white;
			var name = _kit.Text(row.transform, goods.Name, 14, 0, 190, high, small ? 18 : 22, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var narrow = Narrow(width);
			var barWidth = narrow ? 80f : 130f;
			_kit.Card("Back", row.transform, 206, high / 2 - 6, barWidth, 12, Palette.Line, 0.25f);
			var bar = _kit.Card("Bar", row.transform, 206, high / 2 - 6, barWidth, 12, CrmLook.Primary, 0.25f);
			var left = _kit.Text(row.transform, "", narrow ? 292 : 346, 0, 100, high, small ? 17 : 20, Palette.Ink, TextAnchor.MiddleRight, false, false);
			var days = _kit.Text(row.transform, "", narrow ? 400 : 452, 0, narrow ? width - 412 : 116, high, small ? 17 : 20, Palette.Ink, TextAnchor.MiddleRight, true, false);
			var next = _kit.Text(row.transform, "", 574, 0, 150, high, small ? 16 : 18, Palette.Muted, TextAnchor.MiddleRight, false, false);
			next.gameObject.SetActive(!narrow);
			return () =>
			{
				var amount = Business.Left(id);
				var used = Business.UsedPerDay(id);
				var lasts = used > 0 ? amount / used : 0;
				var danger = amount == 0 && used > 0 || Business.RunsOutToday(id);
				bar.sizeDelta = new Vector2(Mathf.Max(4f, barWidth * Mathf.Clamp01((float)(used > 0 ? lasts / Business.RuleOf(id).Days : amount > 0 ? 1 : 0))), 12f);
				bar.GetComponent<Image>().color = danger ? CrmLook.Danger : CrmLook.Primary;
				name.color = danger ? Palette.Danger : Palette.Ink;
				days.color = danger ? Palette.Danger : Palette.Ink;
				UiBuilder.SetText(left, GoodsTexts.Amount(goods, amount));
				UiBuilder.SetText(days, used <= 0 ? "-" : danger ? Texts.It("Runs out") : lasts >= 30 ? Texts.It("30+ days") : Texts.It("{0} days", lasts.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)));
				var delivery = Business.NextDelivery(id);
				UiBuilder.SetText(next, delivery == null ? "" : "+" + GoodsTexts.Amount(goods, Business.Ordered(id)) + ", " + When(delivery.At));
			};
		}

		string When(long at)
		{
			var days = at / Business.DayTicks + 1 - Business.Day;
			return days <= 0 ? Texts.It("today") : days == 1 ? Texts.It("tomorrow") : Texts.It("in {0} d", days);
		}

		Action Rule(RectTransform panel, Ingredient goods, float x, float y, float width, bool narrow)
		{
			var id = goods.Id;
			var card = _kit.Card("Rule", panel, x, y, width, narrow ? 336 : 200, Palette.Oat);
			_kit.Text(card, Texts.It(goods.Name) + ", " + Texts.It("{0} for 1 {1}", UiKit.Money(goods.Price), Texts.It(goods.Unit)), 20, 6, narrow ? width - 40 : 440, 38, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var auto = _kit.Button(card, "", narrow ? 20 : width - 246, narrow ? 146 : 8, 230, 40, UiKit.Look.Primary, () => _game.OrderAutomatically(id), 20);
			auto.name = "Order automatically";

			Text Stepper(string text, string name, float top, Func<OrderRule, int> value, Action<OrderRule, int> change)
			{
				_kit.Text(card, text, 20, top, 270, 40, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				void Step(int by)
				{
					var rule = Business.RuleOf(id);
					change(rule, by);
					_game.SetOrderRule(id, rule.Level, rule.Days);
				}
				_kit.Button(card, "-", 296, top, 44, 40, UiKit.Look.Quiet, () => Step(-1), 26).name = name + " less";
				_kit.Button(card, "+", 410, top, 44, 40, UiKit.Look.Quiet, () => Step(1), 26).name = name + " more";
				return _kit.Text(card, Texts.It("{0} d", value(Business.RuleOf(id))), 342, top, 66, 40, 22, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			}
			Stepper("Order when less is left than", "Level", 52, r => r.Level, (r, by) =>
			{
				r.Level = Math.Max(1, r.Level + by);
				r.Days = Math.Max(r.Days, r.Level);
			});
			Stepper("Order enough for", "Days", 98, r => r.Days, (r, by) =>
			{
				r.Days = Math.Max(1, r.Days + by);
				r.Level = Math.Min(r.Level, r.Days);
			});
			var courier = _kit.Button(card, "", narrow ? 262 : width - 246, narrow ? 146 : 56, narrow ? width - 282 : 230, 78, UiKit.Look.Accent, () => _game.OrderNow(id), 20);
			courier.name = "Order now";

			var suppliers = new List<(Button Button, string Id)>();
			_kit.Text(card, "Supplier", 20, narrow ? 190 : 148, 120, 40, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			var at = narrow ? 20f : 146f;
			var wide = narrow ? (width - 46f) / 2f : 284f;
			foreach (var supplier in Catalog.Suppliers)
			{
				if (supplier.Days == 0) continue;
				var button = _kit.Button(card, supplier.Name, at, narrow ? 236 : 146, wide, 44, UiKit.Look.Quiet, () => _game.ChooseSupplier(supplier.Id), 19);
				button.name = "Supplier " + supplier.Id;
				suppliers.Add((button, supplier.Id));
				at += wide + 6f;
			}
			return () =>
			{
				var own = Business.State.OrderRules.ContainsKey(id);
				Texts.SetState(auto, own, own ? UiKit.Look.Primary : UiKit.Look.Quiet, own ? "Order by itself again" : "Ordered by itself");
				var problem = Business.WhyNotOrderNow(id);
				Texts.SetState(courier, problem == null, UiKit.Look.Accent, problem != null && problem != "Not enough money" ? Texts.It(problem) : Texts.It("Courier in an hour") + "\n" + GoodsTexts.Amount(goods, Business.ExpressAmount(id)) + ", " + UiKit.Money(Business.ExpressPrice(id)));
				var manager = Business.Count(RoleIds.Purchasing) > 0;
				foreach (var (button, supplier) in suppliers)
				{
					var chosen = supplier == (manager ? SupplierIds.Maker : Business.State.SupplierId);
					Texts.SetState(button, !manager, chosen ? UiKit.Look.Primary : UiKit.Look.Quiet, Catalog.Supplier(supplier).Name);
				}
			};
		}

		/// <summary>The line under the title of the panel.</summary>
		public string About()
		{
			var days = Business.State.Days;
			var chosen = Catalog.Supplier(Business.Count(RoleIds.Purchasing) > 0 ? SupplierIds.Maker : Business.State.SupplierId);
			return Texts.It("Goods for {0}. Thrown away yesterday: {1}.", UiKit.Money(Business.StockValue), UiKit.Money(days.Count > 0 ? days[days.Count - 1].Waste : 0)) + " " + Texts.It(chosen.About);
		}
	}
}

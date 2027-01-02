using System.Collections.Generic;
using System.Linq;
using System;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The first page of the CRM: the numbers of today, the hours, what sells, what runs low and what happened last.</summary>
	public sealed class DashboardPanel
	{
		const int Rows = 6, Best = 5;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public DashboardPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		/// <summary><paramref name="owner"/>: money is for the owner, the manager sees the work.</summary>
		public Action Fill(RectTransform panel, float x, float y, float width, bool owner, Action rebuild, Action stock)
		{
			var business = Business;
			var state = business.State;
			var (receipt, record, drawn) = (state.Receipts.LastNumber, state.Journal.LastId, Time.unscaledTime);
			var part = (width - 30f) / 4f;
			var live = new List<Action>();
			void Number(int place, string name, Func<string> value)
			{
				var text = MmKit.Stat(_kit, panel, name, x + place * (part + 10f), y, part, 88);
				live.Add(() => UiBuilder.SetText(text, value()));
			}
			if (owner)
			{
				Number(0, "Sales today", () => UiKit.Money(state.Today.Sales));
				Number(1, "Receipts", () => UiKit.Whole(state.Today.Served));
				Number(2, "Average receipt", () => UiKit.Money(state.Today.Served > 0 ? state.Today.Sales / state.Today.Served : 0));
				Number(3, "Profit today", () => UiKit.Signed(state.Today.Profit));
			}
			else
			{
				Number(0, "Served", () => UiKit.Whole(state.Today.Served));
				Number(1, "In the queue", () => UiKit.Whole(state.Queue));
				Number(2, "On shift", () => UiKit.Whole(business.PeopleHere));
				Number(3, "Rating", () => state.Rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
			}

			y += 100f;
			var left = Mathf.Round(width * 0.58f);
			var right = width - left - 12f;
			Hours(Section(panel, owner ? "Sales by hour" : "Busy hours", x, y, left, 240), left);
			Sellers(Section(panel, "Best sellers, a week", x + left + 12f, y, right, 240), right);
			y += 252f;
			var high = panel.sizeDelta.y - y - 20f;
			if (owner) Receipts(Section(panel, "Last receipts", x, y, left, high), left, high);
			else Records(Section(panel, "Last records", x, y, left, high), left, high);
			Low(Section(panel, "Runs low", x + left + 12f, y, right, high), right, high, stock);
			return () =>
			{
				foreach (var action in live) action();
				if (Time.unscaledTime - drawn > 4f && (state.Receipts.LastNumber != receipt || state.Journal.LastId != record)) rebuild();
			};
		}

		RectTransform Section(RectTransform panel, string title, float x, float y, float width, float height)
		{
			var card = _kit.Card("Section", panel, x, y, width, height, Palette.Oat);
			_kit.Text(card, title, 18, 8, width - 36, 34, 22, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			return card;
		}

		void Hours(RectTransform card, float width)
		{
			var hours = Business.State.Today.ByHour ?? new int[Business.OpenHours];
			var top = Math.Max(1, hours.Max());
			var step = (width - 36f) / hours.Length;
			for (var i = 0; i < hours.Length; i++)
			{
				var size = Mathf.Max(4f, 146f * hours[i] / top);
				_kit.Card("Hour", card, 18 + i * step, 204 - size, step - 6f, size, hours[i] == 0 ? CrmLook.Border : CrmLook.Primary, 0.18f);
				if (i % 3 == 0) _kit.Text(card, UiKit.Clock(Business.OpeningHour + i), 14 + i * step, 207, 80, 26, 16, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			}
		}

		void Sellers(RectTransform card, float width)
		{
			var sellers = Business.BestSellers();
			if (sellers.Count == 0) _kit.Text(card, "No sales yet.", 18, 48, width - 36, 34, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			for (var i = 0; i < Math.Min(Best, sellers.Count); i++)
			{
				var y = 44 + i * 38;
				_kit.Raw(card, Business.ItemName(sellers[i].Key), 18, y, width - 110, 24, 18, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, UiKit.Whole(sellers[i].Value), width - 88, y, 70, 24, 18, Palette.Ink, TextAnchor.MiddleRight, true, false);
				CrmLook.Progress(_kit.Engine, card, 18, y + 25, width - 36, sellers[i].Value / (float)Math.Max(1, sellers[0].Value));
			}
		}

		void Receipts(RectTransform card, float width, float height)
		{
			var latest = Business.State.Receipts.Latest;
			if (latest.Count == 0) _kit.Text(card, "No sales yet.", 18, 48, width - 36, 34, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var step = (height - 56f) / Rows;
			for (var i = 0; i < Math.Min(Rows, latest.Count); i++)
			{
				var receipt = latest[latest.Count - 1 - i];
				var y = 46 + i * step;
				if (i > 0) _kit.Card("Line", card, 18, y, width - 36, 1.5f, CrmLook.Border, 0.05f);
				_kit.Text(card, "№" + receipt.Number, 18, y, 84, step, 17, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Raw(card, string.Join(", ", receipt.Lines.Select(l => Business.ItemName(l.Id))), 106, y, width - 216, step, 18, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, UiKit.Money(receipt.Total), width - 108, y, 90, step, 19, Palette.Ink, TextAnchor.MiddleRight, true, false);
			}
		}

		void Records(RectTransform card, float width, float height)
		{
			var latest = Business.State.Journal.Latest;
			if (latest.Count == 0) _kit.Text(card, "Nothing is recorded yet.", 18, 48, width - 36, 34, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var step = (height - 56f) / Rows;
			for (var i = 0; i < Math.Min(Rows, latest.Count); i++)
			{
				var activity = latest[latest.Count - 1 - i];
				var y = 46 + i * step;
				if (i > 0) _kit.Card("Line", card, 18, y, width - 36, 1.5f, CrmLook.Border, 0.05f);
				_kit.Text(card, JournalTexts.Title(activity), 18, y, width - 36, step, 18, activity.Negative ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, activity.Negative, false);
			}
		}

		void Low(RectTransform card, float width, float height, Action stock)
		{
			var low = Business.RunsLow();
			if (low.Count == 0) _kit.Text(card, "There is enough of everything.", 18, 48, width - 36, 34, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var room = Mathf.FloorToInt((height - 60f - (stock == null ? 0f : 58f)) / 40f);
			for (var i = 0; i < Math.Min(room, low.Count); i++)
			{
				var y = 48 + i * 40;
				_kit.Text(card, low[i].Name, 18, y, width - 150, 34, 19, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				MmKit.Pill(_kit, card, GoodsTexts.Amount(low[i], Business.Left(low[i].Id)), width - 128, y + 2, 110, 30, true);
			}
			if (stock != null) _kit.Button(card, "Open the stock", 18, height - 60, width - 36, 44, UiKit.Look.Quiet, stock, 20).name = "Open the stock";
		}
	}
}

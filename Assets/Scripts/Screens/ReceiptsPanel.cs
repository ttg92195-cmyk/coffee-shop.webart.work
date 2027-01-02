using System.Linq;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Till;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What the till knows: the last receipts, how people pay, what sells best and when.</summary>
	public sealed class ReceiptsPanel
	{
		const int Rows = 7;
		const int Best = 5;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public ReceiptsPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var state = Business.State;
			var last = state.Receipts.LastNumber;
			var drawn = Time.unscaledTime;
			var day = state.Today.Served > 0 || state.Days.Count == 0 ? state.Today : state.Days[state.Days.Count - 1];
			var part = (width - 24f) / 4f;
			void Number(int place, string name, string value)
			{
				var card = _kit.Card(name, panel, x + place * (part + 8f), y, part, 84, Palette.Oat);
				_kit.Text(card, name, 14, 6, part - 20, 30, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, value, 14, 36, part - 20, 40, 27, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			}
			Number(0, "Average receipt", UiKit.Money(day.Served > 0 ? day.Sales / day.Served : 0));
			Number(1, "Paid by card", (day.Sales > 0 ? Math.Round(100 * day.CardSales / day.Sales) : 0) + "%");
			Number(2, "Card money tomorrow", UiKit.Money(Business.CardMoneyOnTheWay));
			Number(3, "In the drawer", UiKit.Money(state.Drawer.Money));

			const float left = 404f;
			_kit.Text(panel, "Sales by hour", x, y + 92, left, 32, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var chart = _kit.Card("Hours", panel, x, y + 126, left, 178, Palette.Oat);
			var hours = day.ByHour ?? new int[Business.OpenHours];
			var top = Math.Max(1, hours.Max());
			var step = (left - 24f) / hours.Length;
			for (var i = 0; i < hours.Length; i++)
			{
				var size = Mathf.Max(3f, 128f * hours[i] / top);
				_kit.Card("Hour", chart, 12 + i * step, 144 - size, step - 6f, size, hours[i] == 0 ? CrmLook.Border : CrmLook.Primary, 0.15f);
				if (i % 3 == 0) _kit.Text(chart, UiKit.Clock(Business.OpeningHour + i), 6 + i * step, 146, 80, 28, 17, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			}

			var right = x + left + 16f;
			var rest = width - left - 16f;
			_kit.Text(panel, "Best sellers, a week", right, y + 92, rest, 32, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var best = _kit.Card("Best", panel, right, y + 126, rest, 178, Palette.Oat);
			var sellers = Business.BestSellers();
			for (var i = 0; i < Math.Min(Best, sellers.Count); i++)
			{
				_kit.Raw(best, Business.ItemName(sellers[i].Key), 14, 6 + i * 33, rest - 110, 32, 21, Palette.Ink, TextAnchor.MiddleLeft, i == 0, false);
				_kit.Text(best, UiKit.Whole(sellers[i].Value), rest - 100, 6 + i * 33, 86, 32, 21, Palette.Ink, TextAnchor.MiddleRight, i == 0, false);
			}

			_kit.Text(panel, "Last receipts", x, y + 310, width, 32, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var latest = state.Receipts.Latest;
			for (var i = 0; i < Math.Min(Rows, latest.Count); i++) Row(panel, latest[latest.Count - 1 - i], x, y + 344 + i * 37, width);
			if (latest.Count == 0) _kit.Text(panel, "No sales yet.", x, y + 350, width, 40, 22, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			return () =>
			{
				// New receipts come every few seconds; drawing them all the time would only flicker.
				if (Business.State.Receipts.LastNumber != last && Time.unscaledTime - drawn > 3f) rebuild();
			};
		}

		void Row(RectTransform panel, Receipt receipt, float x, float y, float width)
		{
			var row = _kit.Card("Receipt", panel, x, y, width, 34, Palette.Oat, 0.3f);
			var minutes = Math.Min(receipt.Tick % Business.DayTicks, Business.OpenTicks);
			_kit.Text(row, "№" + receipt.Number, 12, 0, 92, 34, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Text(row, UiKit.Clock(Business.OpeningHour + minutes / 60.0), 106, 0, 66, 34, 19, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Raw(row, string.Join(", ", receipt.Lines.Select(l => Business.ItemName(l.Id))), 176, 0, 238, 34, 19, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var person = Business.PersonOn(receipt);
			_kit.Text(row, person != null ? Texts.It(person) : receipt.PersonId == Business.OwnerId ? Texts.It("you") : "", 418, 0, 98, 34, 18, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var bad = receipt.Payment == PaymentKind.None || receipt.Refunded > 0;
			var paid = receipt.Refunded > 0 ? "Returned" : receipt.Payment == PaymentKind.Card ? "Card" : receipt.Payment == PaymentKind.Cash ? "Cash" : "Not paid";
			_kit.Text(row, paid, 518, 0, 110, 34, 19, bad ? Palette.Danger : Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Text(row, UiKit.Money(receipt.Total), width - 112, 0, 100, 34, 20, bad ? Palette.Danger : Palette.Ink, TextAnchor.MiddleRight, true, false);
		}
	}
}

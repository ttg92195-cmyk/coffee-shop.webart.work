using ITKamianets.Engine.Business;
using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What comes in and what must be paid in the next 30 days, and the taxes of the year.</summary>
	public sealed class BillsPanel
	{
		const int Rows = 8;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public BillsPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var business = Business;
			var state = business.State;
			var payments = business.NextPayments();
			var ahead = business.CashAhead(payments);
			var lowest = 0;
			for (var i = 1; i < ahead.Length; i++)
				if (ahead[i] < ahead[lowest]) lowest = i;
			var sum = 0.0;
			foreach (var payment in payments) sum -= payment.Amount;

			var part = (width - 24f) / 4f;
			void Number(int place, string name, string value, bool bad)
			{
				var card = _kit.Card(name, panel, x + place * (part + 8f), y, part, 80, Palette.Oat);
				_kit.Text(card, name, 14, 5, part - 20, 28, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, value, 14, 34, part - 20, 40, 26, bad ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, true, false);
			}
			Number(0, "Cash now", UiKit.Money(state.Cash), state.Cash < 0);
			Number(1, "Comes in, 30 days", UiKit.Money(business.IncomePerDay * Business.MonthDays), false);
			Number(2, "To pay, 30 days", UiKit.Money(sum), false);
			Number(3, Texts.It("Lowest, {0}", business.Written(business.Day + lowest)), UiKit.Money(ahead[lowest]), ahead[lowest] < 0);

			Ahead(_kit.Card("Ahead", panel, x, y + 88, width, 96, Palette.Oat), ahead, width);

			_kit.Text(panel, "What must be paid", x, y + 190, width, 30, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < Math.Min(Rows, payments.Count); i++) Row(panel, payments[i], i, x, y + 222 + i * 34, width);
			if (payments.Count == 0) _kit.Text(panel, "Nothing yet. The first bills come next month.", x, y + 226, width, 32, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			Taxes(panel, x, y + 222 + Rows * 34 + 8, width);
			var (day, bills, group) = (business.Day, state.Bills.Count, state.TaxGroup);
			return () =>
			{
				if (business.Day != day || state.Bills.Count != bills || state.TaxGroup != group) rebuild();
			};
		}

		/// <summary>The cash of each day, red below zero.</summary>
		void Ahead(RectTransform chart, double[] ahead, float width)
		{
			const float height = 96f, edge = 10f;
			double top = 1, bottom = 0;
			foreach (var cash in ahead)
			{
				top = Math.Max(top, cash);
				bottom = Math.Min(bottom, cash);
			}
			var scale = (height - edge * 2) / (top - bottom);
			var zero = edge + (float)(top * scale);
			var step = (width - edge * 2) / ahead.Length;
			for (var i = 0; i < ahead.Length; i++)
			{
				var size = Mathf.Max(2f, (float)(Math.Abs(ahead[i]) * scale));
				_kit.Card("Cash", chart, edge + i * step, ahead[i] >= 0 ? zero - size : zero, step - 5f, size, ahead[i] >= 0 ? Palette.Good : Palette.Danger, 0.15f);
			}
		}

		void Row(RectTransform panel, Payment payment, int number, float x, float y, float width)
		{
			if (number % 2 == 0) _kit.Stripe(panel, x - 10, y, width + 20, 34);
			_kit.Text(panel, Name(payment.Kind), x, y, 280, 34, 20, payment.Late ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, payment.Late, false);
			_kit.Text(panel, payment.Late ? Texts.It("Late since {0}", Business.Written(payment.Day)) : Business.Written(payment.Day), x + 284, y, 170, 34, 19, payment.Late ? Palette.Danger : Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Text(panel, payment.Guess ? Texts.It("about {0}", UiKit.Money(-payment.Amount)) : UiKit.Money(-payment.Amount), x + 440, y, 168, 34, 20, Palette.Ink, TextAnchor.MiddleRight, !payment.Guess, false);
			if (payment.Guess) return;
			var pay = _kit.Button(panel, "Pay now", x + width - 116, y + 2, 116, 30, UiKit.Look.Primary, () => _game.PayBill(payment.Kind), 18);
			pay.name = "Pay " + payment.Kind;
			Texts.SetState(pay, Business.State.Cash >= -payment.Amount, payment.Late ? UiKit.Look.Danger : UiKit.Look.Primary, "Pay now");
		}

		public static string Name(string kind)
		{
			switch (kind)
			{
				case BillIds.Rent: return "Rent";
				case BillIds.Power: return "Electricity";
				case BillIds.Software: return "CRM";
				case BillIds.Tax: return "Taxes";
				case BillIds.Social: return "Social tax for the team";
				case BillIds.Fine: return "Fine of the tax office";
				case BillIds.Equipment: return "Machines and service";
				case BillIds.Loan: return "Loan of the bank";
				case BillIds.Partner: return "Your partner";
				default: return "Wages";
			}
		}

		void Taxes(RectTransform panel, float x, float y, float width)
		{
			var state = Business.State;
			var card = _kit.Card("Taxes", panel, x, y, width, 128, Palette.Oat);
			var second = state.TaxGroup == 2;
			var limit = Taxes2026.LimitOf(state.TaxGroup);
			_kit.Text(card, Texts.It("Sole trader, tax group {0}", state.TaxGroup), 18, 6, 460, 32, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, second ? Texts.It("{0} a month, whatever you sell. At most {1} people.", UiKit.Money(Taxes2026.Group2Tax + Taxes2026.Group2Levy + Taxes2026.OwnerSocial), Taxes2026.Group2People) : Texts.It("{0}% of all sales and {1} a month.", (Taxes2026.Group3Tax + Taxes2026.Group3Levy) * 100, UiKit.Money(Taxes2026.OwnerSocial)), 18, 38, width - 36, 28, 19, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			var part = Mathf.Clamp01((float)(state.YearSales / limit));
			_kit.Card("Limit", card, 18, 72, width - 36, 14, Palette.Cream, 0.2f);
			if (part > 0.01f) _kit.Card("Year", card, 18, 72, (width - 36) * part, 14, part > 0.85f ? Palette.Danger : Palette.Good, 0.2f);
			_kit.Text(card, Texts.It("Sales of this year: {0} of {1}", UiKit.Money(state.YearSales), UiKit.Money(limit)), 18, 90, 500, 30, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var group = _kit.Button(card, Texts.It("Choose group {0}", second ? 3 : 2), width - 216, 6, 200, 36, UiKit.Look.Quiet, () => _game.ChooseTaxGroup(second ? 3 : 2), 19);
			group.name = "Tax group";
		}
	}
}

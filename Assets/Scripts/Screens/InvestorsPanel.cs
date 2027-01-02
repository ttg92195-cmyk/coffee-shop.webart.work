using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Money for the shop: from the pocket of the owner, who keeps everything, or from an investor, who gets a part.</summary>
	public sealed class InvestorsPanel
	{
		static readonly double[] Sums = { 5000, 10000, 25000 };

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public InvestorsPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			// The owner and the partners share the first shop.
			var first = _game.Company.Shops[0];
			var state = first.State;
			var here = !Business.State.Branch;

			var card = _kit.Card("Parts", panel, x, y, width, 138, Palette.Oat);
			_kit.Text(card, Business.NeedsMoney ? "The account is below zero: the shop needs money" : "Who gets the profit", 20, 6, width - 40, 36, 24, Business.NeedsMoney ? Palette.Danger : Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var others = (float)first.PartOfOthers;
			_kit.Card("You", card, 20, 50, width - 40, 30, Palette.Brand, 0.2f);
			if (others > 0) _kit.Card("Others", card, 20 + (width - 40) * (1 - others), 50, (width - 40) * others, 30, Palette.Terracotta, 0.2f);
			_kit.Text(card, Texts.It("You: {0}%", Math.Round(first.PartOfOwner * 100)), 20, 86, 260, 34, 23, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, others > 0 ? Texts.It("Investors: {0}%, gave {1}", Math.Round(others * 100), UiKit.Money(state.PartnerMoney)) : Texts.It("Nobody else has a part"), 280, 86, width - 300, 34, 23, others > 0 ? Palette.Terracotta : Palette.Muted, TextAnchor.MiddleRight, true, false);

			// ---- Own money ----
			y += 150;
			card = _kit.Card("Pocket", panel, x, y, width, 176, Palette.Oat);
			_kit.Text(card, "Your own money: the shop stays yours", 20, 6, width - 40, 34, 23, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, Texts.It("In your pocket: {0}", UiKit.Money(state.Pocket)), 20, 40, width - 40, 30, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Text(card, "Put in", 20, 76, 130, 40, 21, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, "Take home", 20, 124, 130, 40, 21, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var part = (width - 176f) / Sums.Length;
			for (var i = 0; i < Sums.Length; i++)
			{
				var sum = Sums[i];
				var give = _kit.Button(card, "+" + UiKit.Money(sum), 156 + i * part, 76, part - 8, 42, UiKit.Look.Primary, () => _game.PutIn(sum), 21);
				give.name = "Put in " + sum;
				Texts.SetState(give, here && state.Pocket >= sum, UiKit.Look.Primary, "+" + UiKit.Money(sum));
				var take = _kit.Button(card, "-" + UiKit.Money(sum), 156 + i * part, 124, part - 8, 42, UiKit.Look.Quiet, () => _game.TakeOut(sum), 21);
				take.name = "Take out " + sum;
				Texts.SetState(take, here && state.OpeningPaid && Math.Min(state.Cash, first.OwnMoney) >= sum, UiKit.Look.Quiet, "-" + UiKit.Money(sum));
			}

			// ---- Investors ----
			y += 188;
			_kit.Text(panel, "Investors: money now for a part of the profit of every month", x, y, width, 34, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			y += 38;
			var why = first.WhyNoInvestors;
			var offers = first.InvestorOffers();
			if (offers.Count == 0)
			{
				_kit.Text(panel, why ?? "Nobody wants to give money now.", x, y, width, 34, 22, Palette.Muted, TextAnchor.UpperLeft);
				y += 42;
			}
			foreach (var offer in offers)
			{
				card = _kit.Card("Investor", panel, x, y, width, 66, Palette.Oat);
				_kit.Text(card, offer.Who, 20, 4, 380, 32, 21, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, Texts.It("Gives {0} for {1}% of the shop", UiKit.Money(offer.Amount), Math.Round(offer.Part * 100)), 20, 34, 440, 28, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				var agree = _kit.Button(card, "Agree", width - 176, 10, 160, 46, UiKit.Look.Accent, () => _game.TakeInvestor(offer), 22);
				agree.name = "Agree " + offer.Who;
				Texts.SetState(agree, here, UiKit.Look.Accent, "Agree");
				y += 74;
			}
			if (others > 0)
			{
				var price = state.PartnerMoney * Business.PartnerPrice;
				var can = here && state.OpeningPaid && state.Cash >= price;
				var pay = _kit.Button(panel, "", x, y + 2, width, 44, UiKit.Look.Primary, () => _game.BuyOut(), 20);
				pay.name = "Buy the parts back";
				Texts.SetState(pay, can, can ? UiKit.Look.Primary : UiKit.Look.Quiet, Texts.It("Buy all parts back  {0}", UiKit.Money(price)));
			}
			var shown = (Business.Day, Business.NeedsMoney, Terms(offers));
			return () =>
			{
				if (shown != (Business.Day, Business.NeedsMoney, Terms(first.InvestorOffers()))) rebuild();
			};
		}

		/// <summary>Changes when any offer does: nobody agrees to numbers that are not on the screen.</summary>
		static double Terms(List<InvestorOffer> offers)
		{
			var sum = 0.0;
			foreach (var offer in offers) sum = sum * 31 + offer.Amount + offer.Part;
			return sum;
		}
	}
}

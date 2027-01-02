using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>How known the shop is, what holds it there, and what the owner can do: a name, a logo, signs, cups and campaigns.</summary>
	public sealed class BrandPanel
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public BrandPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var live = new List<Action>();
			// On a phone everything stands below each other.
			var phone = width < 600f;
			Known(_kit.Card("Known", panel, x, y, width, phone ? 192 : 176, Palette.Oat), width, phone, live);

			// ---- Name and colour ----
			y += phone ? 202 : 186;
			var brand = Business.State.Brand;
			BrandView.Logo(_kit, panel, Business, x, y + 2, 66);
			_kit.Card("Field", panel, x + 75, y + 1, phone ? width - 75 : 306, 66, Palette.Oat, 0.7f);
			var field = _kit.Input(panel, "Brand name", "Name of your coffee shop", brand.Name, x + 78, y + 4, phone ? width - 81 : 300, 60, 23, text => Business.NameBrand(text));
			field.characterLimit = Business.LongestName;
			field.onEndEdit.AddListener(_ => _game.BrandChanged());
			if (phone) y += 68;
			for (var i = 0; i < BrandView.Colours.Length; i++)
			{
				var colour = i;
				var chosen = brand.Colour == i;
				var button = _kit.Button(panel, chosen ? "+" : "", phone ? x + i * (width + 8f) / BrandView.Colours.Length : x + 392 + i * 58, y + (phone ? 4 : 9), phone ? (width + 8f) / BrandView.Colours.Length - 8f : 50, phone ? 46 : 50, UiKit.Look.Primary, () =>
				{
					Business.ColourBrand(colour);
					_game.BrandChanged();
				}, 28);
				button.name = "Brand colour " + i;
				button.image.color = BrandView.Colours[i];
			}

			// ---- What stays ----
			y += phone ? 60 : 78;
			var high = phone ? 138f : 106f;
			var half = (width - 10f) / 2f;
			for (var i = 0; i < Business.BrandItems.Count; i++)
			{
				var item = Business.BrandItems[i];
				var card = _kit.Card("Brand " + item.Id, panel, x + i % 2 * (half + 10f), y + i / 2 * (high + 10f), half, high, Palette.Oat);
				_kit.Text(card, item.Name, 16, 6, half - 32, 32, 22, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, item.About, 16, 38, phone ? half - 28 : half - 176, phone ? 46 : 62, 18, Palette.Muted, TextAnchor.UpperLeft);
				var buy = _kit.Button(card, "", phone ? 12 : half - 152, phone ? 88 : 46, phone ? half - 24 : 138, phone ? 42 : 48, UiKit.Look.Primary, () => _game.BuyBrand(item.Id), 20);
				buy.name = "Brand buy " + item.Id;
				live.Add(() =>
				{
					var problem = Business.WhyNotBrand(item.Id);
					if (item.Id == BrandIds.Cups && problem == null) Texts.SetState(buy, true, brand.Cups ? UiKit.Look.Primary : UiKit.Look.Quiet, brand.Cups ? "On" : "Off");
					else if (problem == "Yours") Texts.SetState(buy, false, UiKit.Look.Quiet, "Yours");
					else Panels.Offer(buy, problem, item.Price);
				});
			}

			// ---- Campaigns ----
			y += high * 2f + 24f;
			_kit.Text(panel, "Campaigns: more people hear about you for some days", x, y, width, 30, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			y += 34;
			var third = (width - 16f) / 3f;
			for (var i = 0; i < Business.Campaigns.Count; i++)
			{
				var item = Business.Campaigns[i];
				var card = phone ? _kit.Card("Campaign " + item.Id, panel, x, y + i * 66f, width, 60, Palette.Oat) : _kit.Card("Campaign " + item.Id, panel, x + i * (third + 8f), y, third, 132, Palette.Oat);
				var text = phone ? width - 200f : third - 28f;
				_kit.Text(card, item.Name, 14, phone ? 0 : 4, text, 30, 21, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, Texts.It(item.About) + " " + Texts.It("Days: {0}", item.Days), 14, phone ? 28 : 34, text, phone ? 28 : 44, 17, Palette.Muted, TextAnchor.UpperLeft);
				var start = _kit.Button(card, "", phone ? width - 180 : 12, phone ? 9 : 82, phone ? 168 : third - 24, 42, UiKit.Look.Accent, () => _game.StartCampaign(item.Id), 20);
				start.name = "Start " + item.Id;
				live.Add(() =>
				{
					var problem = Business.WhyNotCampaign(item.Id);
					if (brand.Campaign == item.Id) Texts.SetState(start, false, UiKit.Look.Quiet, Texts.It("Until {0}", Business.Written(brand.CampaignUntil)));
					else Panels.Offer(start, problem, item.Price);
				});
			}
			return () => { foreach (var action in live) action(); };
		}

		void Known(RectTransform card, float width, bool phone, List<Action> live)
		{
			var known = _kit.Text(card, "", 20, 8, width - 40, 40, 29, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Card("Way", card, 20, 52, width - 40, 22, _kit.IsCrm ? Palette.Line : Palette.Cream, 0.3f);
			var bar = _kit.Card("Part", card, 20, 52, 22, 22, Palette.Brand, 0.3f);
			var goal = _kit.Card("Goal", card, 20, 48, 5, 30, Palette.Terracotta, 0.1f);
			var effect = _kit.Text(card, "", 20, 80, width - 40, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			var names = new[] { "Rating", "Brand" };
			var parts = new UnityEngine.UI.Text[names.Length];
			var third = (width - 40f) / names.Length;
			for (var i = 0; i < names.Length; i++) parts[i] = _kit.Text(card, "", 20 + i * third, 112, third, 28, 20, Palette.Good, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, "The red line is where it goes by itself. Good reviews and a brand move it to the right.", 20, 140, width - 40, phone ? 46 : 28, 18, Palette.Muted, TextAnchor.MiddleLeft, false, phone);
			live.Add(() =>
			{
				var business = Business;
				UiBuilder.SetText(known, Texts.It("People who know the shop: {0}%", Math.Round(business.State.Popularity * 100)));
				bar.sizeDelta = new Vector2(Mathf.Max(22f, (width - 40f) * (float)business.State.Popularity), 22f);
				goal.anchoredPosition = new Vector2(20f + (width - 45f) * (float)business.PopularityGoal, -48f);
				var more = Math.Round((business.PopularityFactor - 1) * 100);
				UiBuilder.SetText(effect, more >= 0 ? Texts.It("{0}% more guests than usual, because people know you.", more) : Texts.It("{0}% fewer guests than usual: not everybody knows you yet.", -more));
				effect.color = more >= 0 ? Palette.Good : Palette.Danger;
				var values = new[] { business.KnownByRating, business.KnownByBrand };
				for (var i = 0; i < names.Length; i++) UiBuilder.SetText(parts[i], Texts.It(names[i]) + ": +" + Math.Round(values[i] * 100) + "%");
			});
		}
	}
}

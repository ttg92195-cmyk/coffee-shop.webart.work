using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The two phases of a new interior on the screen: looking at it with what it costs, and the workers who build it.</summary>
	public sealed class WorksCard
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		readonly RectTransform _safe;
		RectTransform _look, _build;
		Text _state;
		RectTransform _bar;
		Works _shown;
		bool _tell = true;

		Business Business => _game.Business;

		public WorksCard(MmKit kit, CoffeeShopGame game, RectTransform safe)
		{
			_kit = kit;
			_game = game;
			_safe = safe;
		}

		/// <summary>How much room the card of the workers takes on the left.</summary>
		public float Height => _build == null ? 0 : 158;

		public void Rebuild(float top, bool playing)
		{
			if (_look != null) UnityEngine.Object.Destroy(_look.gameObject);
			if (_build != null) UnityEngine.Object.Destroy(_build.gameObject);
			_look = _build = null;
			_shown = null;
			if (playing) return;
			if (_game.Preview != null) Look();
			else if (Business.Renovating) Build(top);
		}

		// ---- Looking ----

		void Look()
		{
			const float width = 1180f, height = 300f;
			var id = _game.Preview;
			var interior = Business.InteriorToBuild(id);
			if (interior == null) return;
			var offer = Business.OfferOf(id);
			var now = Business.CurrentInterior;
			var change = id == Business.State.InteriorId;
			_look = _kit.Card("Preview", _safe, 0, 0, width, height, Palette.Cream);
			_look.anchorMin = _look.anchorMax = _look.pivot = new Vector2(0.5f, 0f);
			_look.anchoredPosition = new Vector2(0f, 24f);
			_kit.Text(_look, "Only a look: nothing is changed yet", 32, 14, 560, 30, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Text(_look, change ? Texts.It("{0}, the new version", Texts.It(interior.Name)) : Texts.It(interior.Name), 32, 44, 560, 48, 36, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var appeal = Math.Round((interior.Appeal - 1) * 100);
			_kit.Text(_look, now == null ? Texts.It("{0} seats", interior.Seats) : Texts.It("{0} seats, now {1}", interior.Seats, now.Seats), 32, 96, 560, 32, 24, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_look, appeal >= 0 ? Texts.It("Brings {0}% more guests than a simple room", appeal) : Texts.It("Brings {0}% fewer guests than a simple room", -appeal), 32, 128, 560, 32, 22, appeal >= 0 ? Palette.Good : Palette.Danger, TextAnchor.MiddleLeft, false, false);
			if (interior is RoomInterior room)
			{
				var (note, bad) = RoomPanel.Note(room);
				if (bad) _kit.Text(_look, note, 32, 160, 560, 44, 20, Palette.Danger, TextAnchor.UpperLeft);
			}

			const float x = 620f, inner = width - x - 32f;
			void Row(int number, string name, string value, bool bold = false)
			{
				_kit.Text(_look, name, x, 16 + number * 34, 360, 34, 22, Palette.Ink, TextAnchor.MiddleLeft, bold, false);
				_kit.Text(_look, value, x + 340, 16 + number * 34, inner - 340, 34, 22, Palette.Ink, TextAnchor.MiddleRight, true, false);
			}
			Row(0, offer.Materials > 0 && Business.State.OwnedInteriors.Contains(id) ? "Bringing and mending furniture" : "Furniture and materials", UiKit.Money(offer.Materials));
			Row(1, "Workers", offer.Days > 0 ? UiKit.Money(offer.Workers) : Texts.It("in the price"));
			Row(2, "Closed doors", offer.Days > 0 ? Texts.It("Days: {0}", offer.Days) : Texts.It("not open yet"));
			Row(3, "Rent and wages in these days", UiKit.Money(offer.WhileClosed));
			Row(4, "To pay now", UiKit.Money(offer.Price), true);

			if (offer.Days > 0) _kit.Button(_look, _tell ? "Tell it on our page: yes" : "Tell it on our page: no", 32, 212, 380, 66, _tell ? UiKit.Look.Accent : UiKit.Look.Quiet, () =>
			{
				_tell = !_tell;
				Rebuild(0, false);
			}, 23).name = "Tell the page";
			_kit.Button(_look, "Back", x, 212, 170, 66, UiKit.Look.Quiet, () => _game.EndPreview(true), 25).name = "Preview back";
			var order = _order = _kit.Button(_look, "", x + 182, 212, inner - 182, 66, UiKit.Look.Primary, () => _game.Renovate(_tell), 26);
			order.name = "Order the work";
			_can = offer.Days > 0 ? "Order the work" : "Buy and set up";
			ShowOrder();
		}

		Button _order;
		string _can;

		/// <summary>Sales go on while the player looks: the money can be there a minute later.</summary>
		void ShowOrder()
		{
			var problem = Business.WhyNotRenovate(_game.Preview);
			Texts.SetState(_order, problem == null, UiKit.Look.Primary, problem ?? _can);
		}

		// ---- Building ----

		void Build(float top)
		{
			_shown = Business.State.Works;
			_build = _kit.Card("Building", _safe, 24, top, 380, 146, Palette.Cream);
			_kit.Text(_build, "The workers are building", 24, 10, 332, 36, 25, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_state = _kit.Text(_build, "", 24, 46, 332, 32, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Card("Way", _build, 24, 88, 332, 16, Palette.Oat, 0.3f);
			_bar = _kit.Card("Done", _build, 24, 88, 16, 16, Palette.Amber, 0.3f);
			_kit.Text(_build, "Rent and wages go on.", 24, 108, 332, 30, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			Update();
		}

		/// <summary>A few times a second.</summary>
		public void Update()
		{
			if (_look != null && _order != null && _game.Preview != null) ShowOrder();
			if (_build == null || _shown == null) return;
			UiBuilder.SetText(_state, Business.State.Open ? Texts.It("The doors open on {0}", Business.Written(_shown.Until)) : Texts.It("The work waits: the shop is closed"));
			_bar.sizeDelta = new Vector2(Mathf.Max(16f, 332f * (float)Business.WorksDone), 16f);
		}
	}
}

using System;
using System.Collections.Generic;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What a tablet and a phone have in common: the shell, the status bar, and apps with icons.</summary>
	public abstract class Handheld
	{
		protected static readonly Color Metal = new Color(0.66f, 0.67f, 0.69f);

		protected readonly UiKit Kit;
		protected RectTransform Screen;
		protected Text Clock;

		protected Handheld(UiKit kit) => Kit = kit;

		public RectTransform Body { get; protected set; }
		/// <summary>Where the page begins, from the corner of the body.</summary>
		public abstract Vector2 Page { get; }
		/// <summary>How large the page is laid out, and how much smaller it is drawn.</summary>
		public abstract Vector2 PageSize { get; }
		public virtual float PageScale => 1f;

		public abstract void AddApp(GameScreens.Place app, bool open, string badge, Action press);
		public abstract void AddPutAway(Action press);
		public void ShowTime(double hours) => UiBuilder.SetText(Clock, UiKit.Clock(hours));

		/// <summary>The edge, the bezel and the buttons of a device of any size.</summary>
		public static RectTransform Shell(UiKit kit, string name, Transform parent, float width, float height, float corner, float edge)
		{
			RectTransform body = null;
			// The body is a thing in the hand, not a screen.
			kit.Crm(false, () => body = Around(kit, name, parent, width, height, corner, edge));
			return body;
		}

		static RectTransform Around(UiKit kit, string name, Transform parent, float width, float height, float corner, float edge)
		{
			var body = kit.Card(name, parent, 0, 0, width, height, Metal, corner);
			Still(kit.Card("Power", body, width - 2f, height * 0.14f, 6f, height * 0.07f, Metal, 0.2f));
			Still(kit.Card("Volume", body, width - 2f, height * 0.25f, 6f, height * 0.13f, Metal, 0.2f));
			Still(kit.Card("Bezel", body, edge, edge, width - edge * 2, height - edge * 2, Palette.Ink, corner * 0.93f));
			return body;
		}

		public static void Dot(string name, Transform parent, float x, float y, float size, Color colour)
		{
			var dot = UiBuilder.Box(name, parent, Vector2.up, Vector2.up, colour);
			dot.GetComponent<Image>().sprite = UiShapes.Circle(true);
			dot.GetComponent<Image>().raycastTarget = false;
			UiKit.Place(dot, x, y, size, size);
		}

		protected static RectTransform Still(RectTransform card)
		{
			card.GetComponent<Image>().raycastTarget = false;
			return card;
		}

		/// <summary>Signal and battery, with the right edge at x.</summary>
		protected void StatusIcons(float x, float y)
		{
			Still(Kit.Card("Battery", Screen, x - 43, y, 38, 18, Palette.Ink, 0.3f));
			Still(Kit.Card("Cap", Screen, x - 4, y + 5, 4, 8, Palette.Ink, 0.1f));
			Still(Kit.Card("Inside", Screen, x - 40, y + 3, 32, 12, Color.white, 0.2f));
			Still(Kit.Card("Charge", Screen, x - 39, y + 4, 24, 10, Palette.Good, 0.2f));
			for (var i = 0; i < 4; i++) Still(Kit.Card("Signal", Screen, x - 85 + i * 8, y + 13 - i * 4, 5, 5 + i * 4, Palette.Ink, 0.1f));
		}

		readonly Dictionary<GameScreens.Place, Text> _badges = new Dictionary<GameScreens.Place, Text>();

		/// <summary>The red number on an app; none for an empty text.</summary>
		public void ShowBadge(GameScreens.Place app, string badge)
		{
			var text = _badges[app];
			UiBuilder.SetText(text, badge);
			var card = text.transform.parent.gameObject;
			if (card.activeSelf != (badge != "")) card.SetActive(badge != "");
		}

		protected void Badge(GameScreens.Place app, Transform parent, string badge, float x, float y)
		{
			var card = Still(Kit.Card("Badge", parent, x, y, 38, 34, Palette.Danger, 1f));
			_badges[app] = Kit.Text(card, "", 0, 0, 38, 34, 21, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			ShowBadge(app, badge);
		}
	}

	/// <summary>The tablet of the manager and the owner: lying, with the apps on the left and the page on the right.</summary>
	public sealed class Tablet : Handheld
	{
		const float Bezel = 27f, Status = 44f, Rail = 326f;
		const float Width = Bezel * 2 + Rail + Panels.Width, Height = Bezel * 2 + Status + Panels.Height;

		float _next = Status + 166f;

		public override Vector2 Page => new Vector2(Bezel + Rail, Bezel + Status);
		public override Vector2 PageSize => new Vector2(Panels.Width, Panels.Height);

		public Tablet(UiKit kit, Transform parent, string person, string shop) : base(kit)
		{
			Body = Shell(kit, "Tablet", parent, Width, Height, 2.6f, 5f);
			Dot("Camera", Body, 11f, Height / 2f - 5f, 10f, Palette.Muted);
			Screen = kit.Card("Screen", Body, Bezel, Bezel, Width - Bezel * 2, Height - Bezel * 2, Color.white);
			Clock = kit.Text(Screen, "", 24, 0, 160, Status, 23, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			StatusIcons(Screen.sizeDelta.x - 22f, 13f);
			kit.Picture(Screen, "Logo", kit.Program().Logo, 20, Status + 8, 52);
			kit.Text(Screen, kit.Program().Name, 84, Status + 8, Rail - 96, 52, 27, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			// The shop and who works with it.
			var card = Still(kit.Card("ShopCard", Screen, 14, Status + 72, Rail - 28, 78, CrmLook.Back));
			kit.Raw(card, shop, 16, 8, Rail - 60, 34, 23, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			kit.Text(card, person, 16, 42, Rail - 60, 28, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
		}

		public override void AddApp(GameScreens.Place app, bool open, string badge, Action press)
		{
			const float high = 58f;
			var row = Kit.Button(Screen, "", 14, _next, Rail - 28, high, open ? UiKit.Look.Primary : UiKit.Look.Quiet, press, 25);
			row.name = "App " + app;
			if (!open) row.GetComponent<Image>().sprite = CrmLook.Full;
			_next += high + 6f;
			CrmLook.Icon(app, row.transform, 16, 14, 30, open ? Color.white : CrmLook.Muted);
			Kit.Text(row.transform, app.ToString(), 62, 0, Rail - 28 - 62 - 56, high, 24, open ? Palette.Cream : Palette.Ink, TextAnchor.MiddleLeft, open, false);
			Badge(app, row.transform, badge, Rail - 28 - 50, 12);
		}

		public override void AddPutAway(Action press) =>
			Kit.Button(Screen, "Put away", 14, Screen.sizeDelta.y - 78, Rail - 28, 58, UiKit.Look.Quiet, press, 23);
	}

	/// <summary>The phone of everybody else: standing and narrow, with the apps in a dock at the bottom.</summary>
	public sealed class Phone : Handheld
	{
		const float Width = 540f, Height = 1040f, Bezel = 15f, Status = 46f, Dock = 124f, Layout = 600f;

		/// <summary>The width of one app; they share the dock with the button to put the phone away.</summary>
		readonly float _step;
		int _apps;

		public override Vector2 Page => new Vector2(Bezel, Bezel + Status);
		public override float PageScale => (Width - Bezel * 2) / Layout;
		public override Vector2 PageSize => new Vector2(Layout, (Height - Bezel * 2 - Status - Dock) / PageScale);

		public Phone(UiKit kit, Transform parent, int apps) : base(kit)
		{
			Body = Shell(kit, "Phone", parent, Width, Height, 3.4f, 4f);
			Screen = kit.Card("Screen", Body, Bezel, Bezel, Width - Bezel * 2, Height - Bezel * 2, Color.white);
			Screen.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / 2.6f;
			Screen.GetComponent<Image>().sprite = CrmLook.Full;
			Dot("Camera", Screen, Screen.sizeDelta.x / 2f - 10f, 13f, 20f, Palette.Ink);
			Clock = kit.Text(Screen, "", 34, 0, 140, Status, 23, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			StatusIcons(Screen.sizeDelta.x - 32f, 14f);
			Still(kit.Card("Home", Screen, Screen.sizeDelta.x / 2f - 80f, Screen.sizeDelta.y - 14f, 160f, 6f, Palette.Ink, 0.2f));
			_step = (Screen.sizeDelta.x - 32f) / (apps + 1);
		}

		public override void AddApp(GameScreens.Place app, bool open, string badge, Action press)
		{
			var place = Add(app, app.ToString(), open, press);
			place.name = "App " + app;
			Badge(app, place.transform, badge, _step / 2f + 14f, 2);
		}

		public override void AddPutAway(Action press) => Add(GameScreens.Place.None, "Put away", false, press).name = "Put away";

		Button Add(GameScreens.Place app, string name, bool open, Action press)
		{
			var wide = _step - 8f;
			var button = Kit.Button(Screen, "", 20f + _apps++ * _step, Screen.sizeDelta.y - Dock + 6f, wide, 98, UiKit.Look.Quiet, press, 20);
			button.GetComponent<Image>().sprite = CrmLook.Full;
			// The open one stands in a pale pill.
			if (open) Still(Kit.Card("Open", button.transform, wide / 2f - 38f, 8, 76, 44, CrmLook.Pale)).GetComponent<Image>().sprite = CrmLook.Full;
			CrmLook.Icon(app, button.transform, wide / 2f - 17f, 13, 34, open ? CrmLook.Primary : CrmLook.Muted);
			Kit.Text(button.transform, name, 2, 58, wide - 4, 28, 19, open ? CrmLook.Primary : CrmLook.Muted, TextAnchor.MiddleCenter, open, false);
			return button;
		}
	}
}

using System;
using System.Globalization;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The look of the game's screens on top of 3d-unity-ui's <see cref="UiBuilder"/>: soft cards, buttons and text placed in
	/// units of a 1080 unit tall screen, from the top left corner.
	/// </summary>
	public sealed class UiKit
	{
		readonly UiBuilder _ui = new UiBuilder();
		static Sprite _soft;

		public enum Look { Primary, Quiet, Accent, Danger }

		/// <summary>Raised by every button before its own action (for the click sound).</summary>
		public Action Clicked;

		public RectTransform Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner = 1f)
		{
			var box = UiBuilder.Box(name, parent, Vector2.up, Vector2.up, colour);
			var image = box.GetComponent<Image>();
			image.sprite = Soft();
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = 1f / corner;
			return Place(box, x, y, width, height);
		}

		public static RectTransform Place(GameObject target, float x, float y, float width, float height)
		{
			var rect = (RectTransform)target.transform;
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
			rect.anchoredPosition = new Vector2(x, -y);
			rect.sizeDelta = new Vector2(width, height);
			return rect;
		}

		public Text Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = true)
		{
			_ui.Font = GameFont.For(Say.Language);
			var label = _ui.Label("Text", parent, Say.It(text), size, anchor, Vector2.up, Vector2.up, colour, wrap);
			if (Say.Language == Language.Myanmar) label = MyanmarText.SwapOn(label);
			label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
			label.lineSpacing = 1.05f;
			Fit(label, size, wrap);
			Place(label.gameObject, x, y, width, height);
			return label;
		}

		public Button Button(Transform parent, string text, float x, float y, float width, float height, Look look, Action onClick, int size = 26)
		{
			_ui.Font = GameFont.For(Say.Language);
			var button = _ui.Button(text, parent, Vector2.up, Vector2.up, () =>
			{
				Clicked?.Invoke();
				onClick();
			});
			var image = button.GetComponent<Image>();
			image.sprite = Soft();
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = 1.4f;
			Place(button.gameObject, x, y, width, height);

			var colours = button.colors;
			colours.normalColor = Color.white;
			colours.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
			colours.selectedColor = Color.white;
			colours.pressedColor = new Color(0.75f, 0.75f, 0.75f);
			colours.disabledColor = Color.white;
			colours.fadeDuration = 0.08f;
			button.colors = colours;

			var label = button.GetComponentInChildren<Text>();
			if (Say.Language == Language.Myanmar) label = MyanmarText.SwapOn(label);
			label.fontSize = size;
			label.fontStyle = FontStyle.Bold;
			label.text = Say.It(text);
			Fit(label, size, true);
			Paint(button, look);
			return button;
		}

		/// <summary>A longer language gets smaller letters, and Myanmar draws its own mesh, so tall signs (် above, ့ below) draw a little past the box instead of being cut off.</summary>
		static void Fit(Text label, int size, bool wrap)
		{
			// English and Ukrainian keep Unity's own best fit with wrapping, so their look never changes.
			// Myanmar honours the label's intent: a row or a cell built for one line stays one line
			// (MyanmarText then shrinks for width), so wrapped lines cannot spill into the rows above
			// and below and pile up.
			label.horizontalOverflow = Say.Language == Language.Myanmar && !wrap ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
			label.verticalOverflow = VerticalWrapMode.Overflow;
			label.resizeTextForBestFit = true;
			label.resizeTextMaxSize = size;
			label.resizeTextMinSize = size / 2;
		}

		public static void Paint(Button button, Look look)
		{
			var enabled = button.interactable;
			Color back, text;
			switch (look)
			{
				case Look.Primary: back = Palette.Brand; text = Palette.Cream; break;
				case Look.Accent: back = Palette.Amber; text = Palette.Ink; break;
				case Look.Danger: back = Palette.Danger; text = Palette.Cream; break;
				default: back = Palette.Line; text = Palette.Ink; break;
			}
			button.GetComponent<Image>().color = enabled ? back : Palette.Disabled;
			button.GetComponentInChildren<Text>().color = enabled ? text : Palette.Muted;
		}

		public static void SetState(Button button, bool enabled, Look look, string text)
		{
			button.interactable = enabled;
			UiBuilder.SetText(button.GetComponentInChildren<Text>(), Say.It(text));
			Paint(button, look);
		}

		/// <summary>A white rounded square cut in nine, so a card of any size keeps its corners.</summary>
		static Sprite Soft()
		{
			if (_soft != null) return _soft;
			const int size = 64;
			const float radius = 22f;
			var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
			for (var y = 0; y < size; y++)
				for (var x = 0; x < size; x++)
				{
					var dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), x + 0.5f - (size - radius)));
					var dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), y + 0.5f - (size - radius)));
					texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
				}
			texture.Apply();
			_soft = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 24f);
			_soft.name = "Soft";
			return _soft;
		}

		static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberGroupSeparator = " ", NumberDecimalSeparator = "." };

		public static string Money(double amount)
		{
			var whole = Math.Round(amount);
			return (whole < 0 ? "-₴" : "₴") + Math.Abs(whole).ToString("#,0", Numbers);
		}

		public static string Signed(double amount) => (Math.Round(amount) > 0 ? "+" : "") + Money(amount);
		public static string Whole(double amount) => Math.Round(amount).ToString("#,0", Numbers);

		public static string Clock(double hours)
		{
			var minutes = (int)(hours * 60 + 0.0001);
			return (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
		}

		/// <summary>Seconds of a step as a clock at work shows them: "27 s", or "4:30" for minutes.</summary>
		public static string Stopwatch(double seconds, bool minutes)
		{
			var whole = (int)seconds;
			return minutes ? whole / 60 + ":" + (whole % 60).ToString("00") : Say.It("{0} s", whole);
		}

		public static string Duration(TimeSpan time)
		{
			if (time.TotalDays >= 1) return Say.It("{0} d {1} h", (int)time.TotalDays, time.Hours);
			if (time.TotalHours >= 1) return Say.It("{0} h {1} min", (int)time.TotalHours, time.Minutes);
			return Say.It("{0} min", Math.Max(1, (int)time.TotalMinutes));
		}
	}
}

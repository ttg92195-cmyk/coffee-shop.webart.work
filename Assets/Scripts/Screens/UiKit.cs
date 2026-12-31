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

		/// <summary>What is drawn now is a screen of the CRM and looks like it.</summary>
		public bool IsCrm { get; private set; }

		/// <summary>Draws a screen of the CRM, or something that is not one inside of it.</summary>
		/// <summary>The CRM of the shop: its colours and its logo.</summary>
		public Func<CrmSoftware> Program = () => SoftwareLibrary.Crm[0];

		public void Crm(bool on, Action draw)
		{
			if (on) CrmLook.Use(Program());
			var before = IsCrm;
			IsCrm = on;
			try { draw(); }
			finally { IsCrm = before; }
		}

		public RectTransform Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner = 1f)
		{
			if (IsCrm)
			{
				colour = CrmLook.Fill(colour);
				corner = Mathf.Min(corner, CrmLook.Corner);
			}
			var box = UiBuilder.Box(name, parent, Vector2.up, Vector2.up, colour);
			var image = box.GetComponent<Image>();
			image.sprite = !IsCrm ? Soft() : CrmLook.NeedsLine(colour) ? CrmLook.Lined : CrmLook.Full;
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = 1f / corner;
			return Place(box, x, y, width, height);
		}

		/// <summary>Every second row of a table.</summary>
		public void Stripe(Transform parent, float x, float y, float width, float height)
		{
			var stripe = Card("Stripe", parent, x, y, width, height, Palette.Oat, 0.4f).GetComponent<Image>();
			if (!IsCrm) return;
			stripe.sprite = CrmLook.Full;
			stripe.color = Color.white;
		}

		public static RectTransform Place(GameObject target, float x, float y, float width, float height)
		{
			var rect = (RectTransform)target.transform;
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
			rect.anchoredPosition = new Vector2(x, -y);
			rect.sizeDelta = new Vector2(width, height);
			return rect;
		}

		/// <summary>A name the player typed, or a text in the language of the player already: it is shown as it is.</summary>
		public Text Raw(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = true)
		{
			var label = Text(parent, "", x, y, width, height, size, colour, anchor, bold, wrap);
			label.text = text;
			return label;
		}

		public static Button Raw(Button button, string text)
		{
			button.GetComponentInChildren<Text>().text = text;
			return button;
		}

		public Text Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = true)
		{
			var label = _ui.Label("Text", parent, Say.It(text), size, anchor, Vector2.up, Vector2.up, IsCrm ? CrmLook.Letters(colour) : colour, wrap);
			label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
			label.lineSpacing = 1.05f;
			Fit(label, size);
			Place(label.gameObject, x, y, width, height);
			return label;
		}

		public Button Button(Transform parent, string text, float x, float y, float width, float height, Look look, Action onClick, int size = 26)
		{
			var button = _ui.Button(text, parent, Vector2.up, Vector2.up, () =>
			{
				Clicked?.Invoke();
				onClick();
			});
			var image = button.GetComponent<Image>();
			image.sprite = IsCrm ? CrmLook.Full : Soft();
			image.type = Image.Type.Sliced;
			image.pixelsPerUnitMultiplier = IsCrm ? 2f : 1.4f;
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
			label.fontSize = size;
			label.fontStyle = FontStyle.Bold;
			label.text = Say.It(text);
			Fit(label, size);
			Paint(button, look);
			return button;
		}

		/// <summary>A square picture from Resources.</summary>
		public void Picture(Transform parent, string name, string resource, float x, float y, float size)
		{
			var picture = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
			picture.transform.SetParent(parent, false);
			picture.texture = Resources.Load<Texture2D>(resource);
			picture.raycastTarget = false;
			Place(picture.gameObject, x, y, size, size);
		}

		/// <summary>One star of a rating, drawn with the letters of the page.</summary>
		public static void Star(Transform parent, float x, float y, float size, Color colour)
		{
			if (_star == null)
			{
				const int side = 96;
				var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
				for (var py = 0; py < side; py++)
					for (var px = 0; px < side; px++)
					{
						var at = new Vector2(px + 0.5f - side / 2f, py + 0.5f - side / 2f + 3f);
						// The edge between a tip and the next inner corner, folded into one tenth of the circle.
						var angle = Mathf.Abs(Mathf.DeltaAngle(Mathf.Round(Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg / 72f) * 72f, Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
						var p = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * at.magnitude;
						var tip = new Vector2(0f, 46f);
						var corner = new Vector2(Mathf.Sin(Mathf.PI / 5f), Mathf.Cos(Mathf.PI / 5f)) * 21f;
						var edge = (corner - tip).normalized;
						texture.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Clamp01(-(edge.y * -(p.x - tip.x) + edge.x * (p.y - tip.y)) + 0.5f)));
					}
				texture.Apply();
				_star = Sprite.Create(texture, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f));
				_star.name = "Star";
			}
			var box = UiBuilder.Box("Star", parent, Vector2.up, Vector2.up, colour);
			box.GetComponent<Image>().sprite = _star;
			Place(box, x, y, size, size);
		}

		static Sprite _star, _arrow;

		/// <summary>An arrow that points up; turn it with its rotation.</summary>
		public static RectTransform Arrow(Transform parent, float size, Color colour)
		{
			if (_arrow == null)
			{
				const int side = 64;
				var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
				for (var y = 0; y < side; y++)
					for (var x = 0; x < side; x++)
					{
						var off = Mathf.Abs(x + 0.5f - side / 2f);
						// A head like a navigation arrow: a triangle with a notch below.
						var inside = Mathf.Min((62f - y) * 0.44f - off, y - 2f - (26f - off) * 0.62f);
						texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(inside)));
					}
				texture.Apply();
				_arrow = Sprite.Create(texture, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f));
				_arrow.name = "Arrow";
			}
			var box = UiBuilder.Box("Arrow", parent, Vector2.one * 0.5f, Vector2.one * 0.5f, colour);
			box.GetComponent<Image>().sprite = _arrow;
			box.GetComponent<Image>().raycastTarget = false;
			var rect = (RectTransform)box.transform;
			rect.pivot = Vector2.one * 0.5f;
			rect.sizeDelta = Vector2.one * size;
			return rect;
		}

		/// <summary>One line to type or paste in.</summary>
		public InputField Input(Transform parent, string name, string hint, string text, float x, float y, float width, float height, int size, Action<string> onChange)
		{
			var box = Card(name, parent, x, y, width, height, Palette.Cream, 0.7f);
			box.GetComponent<Image>().raycastTarget = true;
			var field = box.gameObject.AddComponent<InputField>();
			field.placeholder = Text(box, hint, 16, 0, width - 32, height, size, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var typed = Text(box, "", 16, 0, width - 32, height, size, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			typed.resizeTextForBestFit = false;
			typed.fontSize = size;
			typed.supportRichText = false;
			field.textComponent = typed;
			field.lineType = InputField.LineType.SingleLine;
			field.characterLimit = 300;
			field.text = text ?? "";
			field.onValueChanged.AddListener(value => onChange(value));
			box.gameObject.AddComponent<TypingGuard>().Field = field;
			return field;
		}

		/// <summary>A longer language gets smaller letters, never text outside of its place.</summary>
		static void Fit(Text label, int size)
		{
			label.horizontalOverflow = HorizontalWrapMode.Wrap;
			label.verticalOverflow = VerticalWrapMode.Truncate;
			label.resizeTextForBestFit = true;
			label.resizeTextMaxSize = size;
			label.resizeTextMinSize = size / 2;
		}

		public static void Paint(Button button, Look look)
		{
			if (CrmLook.Has(button))
			{
				CrmLook.Paint(button, look);
				return;
			}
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

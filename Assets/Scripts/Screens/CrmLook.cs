using System.Collections.Generic;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The colours of the CRM of the shop, and the shapes and icons that all of them share, for everything that is one of its screens.</summary>
	public static class CrmLook
	{
		static CrmTheme _theme = new CrmTheme();

		/// <summary>The program whose screens are drawn from now on.</summary>
		public static void Use(CrmSoftware program)
		{
			if (_theme == program.Theme) return;
			_theme = program.Theme;
			// The line around the cards has the colour of the program.
			_lined = null;
		}

		public static Color Primary => _theme.Primary;
		public static Color PrimaryDark => _theme.PrimaryDark;
		public static Color Pale => _theme.Pale;
		public static Color Back => _theme.Back;
		public static Color Soft => _theme.Soft;
		public static Color Border => _theme.Border;
		public static Color Ink => _theme.Ink;
		public static Color Muted => _theme.Muted;
		public static Color Danger => _theme.Danger;
		public static Color DangerPale => _theme.DangerPale;
		public static Color Off => _theme.Off;

		/// <summary>Rounder than this is nothing there.</summary>
		public const float Corner = 0.5f;

		/// <summary>The colour of a card in place of one of the game.</summary>
		public static Color Fill(Color colour)
		{
			if (colour == Palette.Oat) return Color.white;
			if (colour == Palette.Cream) return Soft;
			if (colour == Palette.Brand) return Primary;
			if (colour == Palette.BrandDark) return PrimaryDark;
			if (colour == Palette.Line) return Border;
			if (colour == Palette.Disabled) return Border;
			if (colour == Palette.Danger) return Danger;
			return colour == Palette.Ink ? Ink : colour;
		}

		/// <summary>The colour of letters: titles are dark there, not green.</summary>
		public static Color Letters(Color colour)
		{
			if (colour == Palette.Cream) return Color.white;
			if (colour == Palette.Ink || colour == Palette.Brand) return Ink;
			if (colour == Palette.Muted) return Muted;
			return colour == Palette.Danger ? Danger : colour;
		}

		static Sprite _full, _lined;
		public static Sprite Full => _full != null ? _full : _full = Shape("CrmFull", 0f);
		/// <summary>With a thin line around it, a little darker than the card.</summary>
		public static Sprite Lined => _lined != null ? _lined : _lined = Shape("CrmLined", 2.6f);

		/// <summary>White and almost white cards have a line, as they would not be seen without one.</summary>
		public static bool NeedsLine(Color colour) => colour == Color.white || colour == Soft || colour == Pale || colour == DangerPale;

		static Sprite Shape(string name, float line)
		{
			const int size = 64;
			const float radius = 22f;
			var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
			for (var y = 0; y < size; y++)
				for (var x = 0; x < size; x++)
				{
					var dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), x + 0.5f - (size - radius)));
					var dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), y + 0.5f - (size - radius)));
					var inside = radius - Mathf.Sqrt(dx * dx + dy * dy);
					var edge = Mathf.Min(inside, Mathf.Min(Mathf.Min(x + 0.5f, size - x - 0.5f), Mathf.Min(y + 0.5f, size - y - 0.5f)));
					var colour = line > 0f ? Color.Lerp(Border, Color.white, Mathf.Clamp01(edge - line + 0.5f)) : Color.white;
					colour.a = Mathf.Clamp01(inside + 0.5f);
					texture.SetPixel(x, y, colour);
				}
			texture.Apply();
			var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 24f);
			sprite.name = name;
			return sprite;
		}

		public static bool Has(Button button)
		{
			var sprite = button.GetComponent<Image>().sprite;
			return sprite != null && (sprite == _full || sprite.name == "CrmLined");
		}

		public static void Paint(Button button, UiKit.Look look)
		{
			Color back, text;
			switch (look)
			{
				case UiKit.Look.Primary: (back, text) = (Primary, Color.white); break;
				case UiKit.Look.Accent: (back, text) = (Pale, PrimaryDark); break;
				case UiKit.Look.Danger: (back, text) = (Danger, Color.white); break;
				default: (back, text) = (Color.white, Ink); break;
			}
			if (!button.interactable) (back, text) = (Off, Muted);
			var image = button.GetComponent<Image>();
			image.sprite = NeedsLine(back) ? Lined : Full;
			image.color = back;
			button.GetComponentInChildren<Text>().color = text;
		}

		// ---- Icons: thin lines on a grid of 24, like those of the real one ----

		static readonly Dictionary<GameScreens.Place, Sprite> Icons = new Dictionary<GameScreens.Place, Sprite>();

		/// <summary>Lines as x1, y1, x2, y2 and circles as x, y, radius; y goes down.</summary>
		static (float[] Lines, float[] Circles) Drawing(GameScreens.Place app)
		{
			var none = new float[0];
			switch (app)
			{
				case GameScreens.Place.Dashboard: return (new float[] { 4, 4, 10, 4, 10, 4, 10, 12, 10, 12, 4, 12, 4, 12, 4, 4, 14, 4, 20, 4, 20, 4, 20, 8, 20, 8, 14, 8, 14, 8, 14, 4, 14, 12, 20, 12, 20, 12, 20, 20, 20, 20, 14, 20, 14, 20, 14, 12, 4, 16, 10, 16, 10, 16, 10, 20, 10, 20, 4, 20, 4, 20, 4, 16 }, none);
				case GameScreens.Place.Reports: return (new float[] { 5, 20, 5, 13, 12, 20, 12, 4, 19, 20, 19, 9 }, none);
				case GameScreens.Place.Shop: return (new float[] { 5, 4, 19, 4, 5, 4, 3, 10, 19, 4, 21, 10, 3, 10, 21, 10, 5, 10, 5, 20, 19, 10, 19, 20, 5, 20, 19, 20, 10, 20, 10, 15, 14, 20, 14, 15, 10, 15, 14, 15 }, none);
				case GameScreens.Place.Brand: return (new float[] { 4, 10, 4, 14, 4, 10, 9, 10, 4, 14, 9, 14, 9, 10, 18, 5, 9, 14, 18, 19, 18, 5, 18, 19, 7, 14, 8, 20 }, none);
				case GameScreens.Place.Posts: return (new float[] { 4, 6, 20, 6, 20, 6, 20, 20, 20, 20, 4, 20, 4, 20, 4, 6, 4, 11, 20, 11, 8, 3, 8, 6, 16, 3, 16, 6 }, none);
				case GameScreens.Place.Alerts: return (new float[] { 12, 7, 12, 13, 12, 16.4f, 12, 16.6f }, new float[] { 12, 12, 9 });
				case GameScreens.Place.Service: return (new float[] { 4, 6, 13, 6, 18, 6, 20, 6, 4, 12, 6, 12, 11, 12, 20, 12, 4, 18, 13, 18, 18, 18, 20, 18 }, new float[] { 15.5f, 6, 2.4f, 8.5f, 12, 2.4f, 15.5f, 18, 2.4f });
				case GameScreens.Place.Page: return (new float[] { 4, 4, 20, 4, 20, 4, 20, 20, 20, 20, 4, 20, 4, 20, 4, 4, 5, 18, 10, 12, 10, 12, 13, 15, 13, 15, 16, 12, 16, 12, 19, 16 }, new float[] { 9, 8.5f, 1.4f });
				case GameScreens.Place.Stock: return (new float[] { 4, 8, 12, 4, 12, 4, 20, 8, 20, 8, 20, 17, 20, 17, 12, 21, 12, 21, 4, 17, 4, 17, 4, 8, 4, 8, 12, 12, 12, 12, 20, 8, 12, 12, 12, 21 }, none);
				case GameScreens.Place.Recipes: return (new float[] { 5, 3, 19, 3, 19, 3, 19, 21, 19, 21, 5, 21, 5, 21, 5, 3, 9, 8, 15, 8, 9, 12, 15, 12, 9, 16, 13, 16 }, none);
				case GameScreens.Place.Visit: return (new float[] { 5, 9, 16, 9, 5, 9, 6, 20, 16, 9, 15, 20, 6, 20, 15, 20, 9, 3, 9, 6, 12, 3, 12, 6 }, new float[] { 17, 13, 2.8f });
				default: return (new float[] { 6, 6, 18, 18, 18, 6, 6, 18 }, none);
			}
		}

		public static RectTransform Icon(GameScreens.Place app, Transform parent, float x, float y, float size, Color colour)
		{
			if (!Icons.TryGetValue(app, out var icon) || icon == null) icon = Icons[app] = Draw(app);
			var box = UiBuilder.Box("Icon", parent, Vector2.up, Vector2.up, colour);
			box.GetComponent<Image>().sprite = icon;
			box.GetComponent<Image>().raycastTarget = false;
			return UiKit.Place(box, x, y, size, size);
		}

		static Sprite Draw(GameScreens.Place app)
		{
			const int side = 96;
			const float scale = side / 24f, half = 0.95f;
			var (lines, circles) = Drawing(app);
			var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
			for (var py = 0; py < side; py++)
				for (var px = 0; px < side; px++)
				{
					var at = new Vector2((px + 0.5f) / scale, 24f - (py + 0.5f) / scale);
					var far = 99f;
					for (var i = 0; i < lines.Length; i += 4)
					{
						var from = new Vector2(lines[i], lines[i + 1]);
						var way = new Vector2(lines[i + 2], lines[i + 3]) - from;
						far = Mathf.Min(far, (at - from - way * Mathf.Clamp01(Vector2.Dot(at - from, way) / way.sqrMagnitude)).magnitude);
					}
					for (var i = 0; i < circles.Length; i += 3) far = Mathf.Min(far, Mathf.Abs((at - new Vector2(circles[i], circles[i + 1])).magnitude - circles[i + 2]));
					texture.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Clamp01((half - far) * scale + 0.5f)));
				}
			texture.Apply();
			var sprite = Sprite.Create(texture, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f));
			sprite.name = "Icon" + app;
			return sprite;
		}

		// ---- Parts of its pages ----

		/// <summary>A small name and a large number on a white card.</summary>
		public static Text Stat(UiKit kit, Transform parent, string name, float x, float y, float width, float height)
		{
			var card = kit.Card("Stat", parent, x, y, width, height, Palette.Oat);
			kit.Text(card, name, 14, height * 0.1f, width - 28, height * 0.34f, Mathf.RoundToInt(height * 0.22f), Palette.Muted, TextAnchor.MiddleLeft, false, false);
			return kit.Text(card, "", 14, height * 0.42f, width - 28, height * 0.5f, Mathf.RoundToInt(height * 0.38f), Palette.Ink, TextAnchor.MiddleLeft, true, false);
		}

		public static RectTransform Pill(UiKit kit, Transform parent, string text, float x, float y, float width, float height, bool bad = false)
		{
			var pill = kit.Card("Pill", parent, x, y, width, height, bad ? DangerPale : Pale);
			pill.GetComponent<Image>().pixelsPerUnitMultiplier = 44f / height;
			pill.GetComponent<Image>().sprite = Full;
			kit.Text(pill, text, 10, 0, width - 20, height, Mathf.RoundToInt(height * 0.52f), bad ? Danger : PrimaryDark, TextAnchor.MiddleCenter, true, false);
			return pill;
		}

		/// <summary>A thin bar of which a part is full.</summary>
		public static RectTransform Progress(UiKit kit, Transform parent, float x, float y, float width, float part)
		{
			kit.Card("Back", parent, x, y, width, 8, Border, 0.18f);
			return kit.Card("Bar", parent, x, y, Mathf.Max(8f, width * Mathf.Clamp01(part)), 8, Primary, 0.18f);
		}

		/// <summary>The white bar over a page: a title, a line below it, and on the right who works here.</summary>
		public static void Header(UiKit kit, RectTransform page, float width, float left, string title, string text, string role, float right)
		{
			var bar = kit.Card("Header", page, 0, 0, width, 98, Color.white, 0.1f);
			var pill = role == null ? 0f : 168f;
			kit.Text(bar, title, left, 10, width - left - right - pill - 12, 44, 32, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			kit.Raw(bar, text, left, 55, width - left - right, 32, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			if (role != null) Pill(kit, bar, role, width - right - pill, 15, pill, 34);
		}
	}
}

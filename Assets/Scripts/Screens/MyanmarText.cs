using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// A legacy Text that draws Myanmar correctly. Unity's built-in text has no Myanmar shaping: it places
	/// every sign by its stored order, so the kinzi (င်္) and the stacked letters (သစ္စာ) come out broken.
	/// This component keeps the whole Text API (text, colour, alignment, best fit) but builds the mesh
	/// itself: <see cref="MyanmarShape"/> places the letters, the font atlas supplies each glyph, and the
	/// quads are laid out one by one. It is created only for the Myanmar language; English and Ukrainian
	/// keep the plain Text, so their look never changes.
	/// </summary>
	public class MyanmarText : Text, MyanmarShape.IMetrics
	{
		readonly Dictionary<long, CachedGlyph> _cache = new Dictionary<long, CachedGlyph>();
		readonly List<MyanmarLine> _lines = new List<MyanmarLine>();
		Font _cacheFont;
		FontStyle _cacheStyle;
		int _metricsSize = 24; // the size the metrics are asked for; set before every shape.

		struct CachedGlyph
		{
			public float Advance;
			public float InkLeft;
			public float InkTop;
		}

		/// <summary>Replaces a plain Text on the same GameObject, keeping every property the screens set.</summary>
		public static MyanmarText SwapOn(Text old)
		{
			var go = old.gameObject;
			var text = old.text;
			var font = old.font;
			var fontSize = old.fontSize;
			var alignment = old.alignment;
			var colour = old.color;
			var raycastTarget = old.raycastTarget;
			var horizontal = old.horizontalOverflow;
			var vertical = old.verticalOverflow;
			var bestFit = old.resizeTextForBestFit;
			var minSize = old.resizeTextMinSize;
			var maxSize = old.resizeTextMaxSize;
			var fontStyle = old.fontStyle;
			var lineSpacing = old.lineSpacing;
			Object.DestroyImmediate(old);
			var mine = go.AddComponent<MyanmarText>();
			mine.font = font;
			mine.fontSize = fontSize;
			mine.alignment = alignment;
			mine.color = colour;
			mine.raycastTarget = raycastTarget;
			mine.horizontalOverflow = horizontal;
			mine.verticalOverflow = vertical;
			mine.resizeTextForBestFit = bestFit;
			mine.resizeTextMinSize = minSize;
			mine.resizeTextMaxSize = maxSize;
			mine.fontStyle = fontStyle;
			mine.lineSpacing = lineSpacing;
			mine.text = text;
			return mine;
		}

		static readonly Dictionary<char, string> _singleChars = new Dictionary<char, string>();

		protected override void OnEnable()
		{
			base.OnEnable();
			Font.textureRebuilt += OnFontTextureRebuilt;
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			Font.textureRebuilt -= OnFontTextureRebuilt;
		}

		/// <summary>A dynamic atlas rebuild moves every glyph: the cache must never answer with old numbers.</summary>
		void OnFontTextureRebuilt(Font rebuilt)
		{
			if (rebuilt == _cacheFont) _cache.Clear();
		}

		protected override void OnPopulateMesh(VertexHelper toFill)
		{
			toFill.Clear();
			var font = this.font;
			if (font == null || string.IsNullOrEmpty(m_Text)) return;
			var rect = rectTransform.rect;
			if (rect.width <= 0f || rect.height <= 0f) return;
			_cacheFont = font;
			_cacheStyle = fontStyle;

			var maxSize = resizeTextForBestFit ? Mathf.Max(resizeTextMaxSize, 1) : Mathf.Max(fontSize, 1);
			var minSize = resizeTextForBestFit ? Mathf.Clamp(resizeTextMinSize, 1, maxSize) : maxSize;
			var spacing = Mathf.Max(0.5f, lineSpacing);
			var wrap = horizontalOverflow == HorizontalWrapMode.Wrap;

			if (minSize < 1) return; // a label can never be drawn at zero or negative size.
			var size = ChooseSize(minSize, maxSize, spacing, wrap, rect);
			_metricsSize = size;
			Shape(_lines, size, wrap, rect);
			Place(toFill, _lines, size, spacing, rect, font);
		}

		/// <summary>Best fit: the biggest size whose shaped text fits the box; the minimum when none does.</summary>
		int ChooseSize(int minSize, int maxSize, float spacing, bool wrap, Rect rect)
		{
			for (var s = maxSize; s >= minSize; s--)
			{
				_metricsSize = s;
				Shape(_lines, s, wrap, rect);
				if (Fits(_lines, s, spacing, rect) || s == minSize) return s;
			}
			return minSize;
		}

		/// <summary>
		/// Vertical and horizontal place of every line, in local rect space (y up, pivot relative).
		/// The shaped lines already carry every request: Glyph() rastered each letter at the chosen
		/// size, so nothing asks the font again here and the atlas is never rebuilt mid-mesh.
		/// </summary>
		void Place(VertexHelper toFill, List<MyanmarLine> lines, int size, float spacing, Rect rect, Font font)
		{
			var advanceEm = MyanmarShape.LineHeight * spacing;
			var totalEm = (lines.Count - 1) * advanceEm + MyanmarShape.LineHeight;
			var anchor = (int)alignment;
			var vertical = (anchor / 3) / 2f; // 0 upper, 0.5 middle, 1 lower
			var horizontal = anchor % 3; // 0 left, 1 centre, 2 right
			var boxWEm = rect.width / size;
			var boxHEm = rect.height / size;
			var blockTopEm = boxHEm - (boxHEm - totalEm) * vertical;
			for (var li = 0; li < lines.Count; li++)
			{
				var line = lines[li];
				var startXEm = horizontal == 0 ? 0f : horizontal == 1 ? (boxWEm - line.Width) * 0.5f : boxWEm - line.Width;
				var baseline = (blockTopEm - MyanmarShape.Ascent - li * advanceEm) * size;
				for (var i = 0; i < line.Glyphs.Count; i++)
				{
					var glyph = line.Glyphs[i];
					if (glyph.Letter == ' ' || !font.GetCharacterInfo(glyph.Letter, out var info, size, fontStyle)) continue;
					var scale = glyph.Scale;
					var left = rect.x + (startXEm + glyph.InkLeft) * size - info.minX * scale;
					var right = left + (info.maxX - info.minX) * scale;
					var top = rect.y + baseline + glyph.BaselineDy * size + info.maxY * scale;
					var bottom = top - (info.maxY - info.minY) * scale;
					if (toFill.currentVertCount + 4 > 65000) return; // VertexHelper indices are 16-bit: stop before they overflow.
					if (!Finite(left) || !Finite(top) || !Finite(right) || !Finite(bottom)) continue; // never emit a broken quad.
					AddQuad(toFill, left, top, right, bottom, info.uv, color);
				}
			}
		}

		/// <summary>A quad coordinate the mesh can safely carry: never NaN or infinity.</summary>
		static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

		/// <summary>Shapes the text at one size into lines (wrap on when the label wraps).</summary>
		void Shape(List<MyanmarLine> lines, int size, bool wrap, Rect rect)
		{
			var maxWidth = wrap ? rect.width / size : MyanmarShape.SignWidthEm * 4f;
			MyanmarShape.Layout(m_Text, this, wrap, maxWidth, lines);
		}

		bool Fits(List<MyanmarLine> lines, int size, float spacing, Rect rect)
		{
			var advanceEm = MyanmarShape.LineHeight * spacing;
			var totalEm = (lines.Count - 1) * advanceEm + MyanmarShape.LineHeight;
			if (totalEm > rect.height / size * 1.002f) return false;
			var boxWEm = rect.width / size * 1.002f;
			for (var i = 0; i < lines.Count; i++)
				if (lines[i].Width > boxWEm) return false;
			return true;
		}

		static void AddQuad(VertexHelper toFill, float left, float top, float right, float bottom, Rect uv, Color colour)
		{
			var vertex = new UIVertex();
			vertex.color = colour;
			vertex.position = new Vector3(left, top);
			vertex.uv0 = new Vector2(uv.xMin, uv.yMax);
			toFill.AddVert(vertex);
			vertex.position = new Vector3(right, top);
			vertex.uv0 = new Vector2(uv.xMax, uv.yMax);
			toFill.AddVert(vertex);
			vertex.position = new Vector3(right, bottom);
			vertex.uv0 = new Vector2(uv.xMax, uv.yMin);
			toFill.AddVert(vertex);
			vertex.position = new Vector3(left, bottom);
			vertex.uv0 = new Vector2(uv.xMin, uv.yMin);
			toFill.AddVert(vertex);
			var n = toFill.currentVertCount;
			toFill.AddTriangle(n - 4, n - 3, n - 2);
			toFill.AddTriangle(n - 4, n - 2, n - 1);
		}

		// ---- MyanmarShape.IMetrics: the font's own numbers, normalised to em ----

		float MyanmarShape.IMetrics.Advance(char letter) => Glyph(letter).Advance;
		float MyanmarShape.IMetrics.InkLeft(char letter) => Glyph(letter).InkLeft;
		float MyanmarShape.IMetrics.InkTop(char letter) => Glyph(letter).InkTop;

		/// <summary>One cached string per char, so shaping and rastering never allocate the same letter twice.</summary>
		static string Single(char letter)
		{
			if (!_singleChars.TryGetValue(letter, out var text))
			{
				text = letter.ToString();
				_singleChars[letter] = text;
			}
			return text;
		}

		/// <summary>Looks the letter up in the font atlas, filling the dynamic atlas on demand.</summary>
		CachedGlyph Glyph(char letter)
		{
			var key = ((long)letter << 20) | (uint)_metricsSize;
			if (_cacheFont != font || _cacheStyle != fontStyle)
			{
				_cache.Clear();
				_cacheFont = font;
				_cacheStyle = fontStyle;
			}
			if (_cache.TryGetValue(key, out var cached)) return cached;
			CachedGlyph glyph;
			if (_cacheFont != null)
			{
				_cacheFont.RequestCharactersInTexture(Single(letter), _metricsSize, _cacheStyle);
				if (_cacheFont.GetCharacterInfo(letter, out var info, _metricsSize, _cacheStyle))
				{
					glyph = new CachedGlyph
					{
						Advance = info.advance / _metricsSize,
						InkLeft = info.minX / _metricsSize,
						InkTop = info.maxY / _metricsSize,
					};
				}
				else
				{
					glyph = new CachedGlyph { Advance = -1f };
				}
			}
			else
			{
				glyph = new CachedGlyph { Advance = -1f };
			}
			_cache[key] = glyph;
			return glyph;
		}
	}
}

using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// A sign in the shop that draws Myanmar: the same layout as the screens (<see cref="MyanmarShape"/>),
	/// one mesh with the font atlas texture, drawn with the depth-tested ITKP/WorldText shader. It takes
	/// over the MeshFilter and MeshRenderer of the TextMesh on the same GameObject while Myanmar is shown,
	/// so the sign keeps its exact place, size and colour.
	/// </summary>
	[RequireComponent(typeof(MeshFilter))]
	public sealed class MyanmarWorldText : MonoBehaviour, MyanmarShape.IMetrics
	{
		const int FontSize = 64; // the TextMesh signs are built with fontSize 64
		readonly List<MyanmarLine> _lines = new List<MyanmarLine>();
		readonly Dictionary<long, CachedGlyph> _cache = new Dictionary<long, CachedGlyph>();
		Font _font;
		Mesh _mesh;

		struct CachedGlyph
		{
			public float Advance;
			public float InkLeft;
			public float InkTop;
		}

		/// <summary>Draws the text. The material must already carry the font atlas texture.</summary>
		public void SetText(string text, Font font, float characterSize, Material material)
		{
			_font = font;
			if (_mesh == null)
			{
				_mesh = new Mesh { name = "MyanmarSign" };
				GetComponent<MeshFilter>().sharedMesh = _mesh;
			}
			if (material != null && font.material != null) material.mainTexture = font.material.mainTexture;

			MyanmarShape.Layout(text ?? "", this, false, MyanmarShape.SignWidthEm * 4f, _lines);
			var scale = Mathf.Max(0.0001f, characterSize / 10f); // world units per font pixel (TextMesh rule)
			var advanceEm = MyanmarShape.LineHeight;
			var widthEm = 0f;
			for (var i = 0; i < _lines.Count; i++) widthEm = Mathf.Max(widthEm, _lines[i].Width);
			var totalEm = (_lines.Count - 1) * advanceEm + MyanmarShape.LineHeight;

			foreach (var letter in text ?? "")
			{
				if (letter == '\n' || letter == ' ') continue;
				font.RequestCharactersInTexture(letter.ToString(), FontSize, FontStyle.Normal);
			}
			var index = 0;
			var vertices = new List<Vector3>();
			var uvs = new List<Vector2>();
			var triangles = new List<int>();
			for (var li = 0; li < _lines.Count; li++)
			{
				var line = _lines[li];
				var startX = -line.Width * 0.5f; // TextAlignment.Center
				var baseline = (totalEm * 0.5f - MyanmarShape.Ascent - li * advanceEm); // TextAnchor.MiddleCenter
				for (var i = 0; i < line.Glyphs.Count; i++)
				{
					var glyph = line.Glyphs[i];
					if (glyph.Letter == ' ' || !font.GetCharacterInfo(glyph.Letter, out var info, FontSize, FontStyle.Normal)) continue;
					var s = glyph.Scale;
					var left = (startX + glyph.InkLeft - info.minX * s) * scale;
					var right = left + (info.maxX - info.minX) * s * scale;
					var top = (baseline + glyph.BaselineDy + info.maxY * s) * scale;
					var bottom = top - (info.maxY - info.minY) * s * scale;
					var uv = info.uv;
					vertices.Add(new Vector3(left, top, 0f));
					vertices.Add(new Vector3(right, top, 0f));
					vertices.Add(new Vector3(right, bottom, 0f));
					vertices.Add(new Vector3(left, bottom, 0f));
					uvs.Add(new Vector2(uv.xMin, uv.yMax));
					uvs.Add(new Vector2(uv.xMax, uv.yMax));
					uvs.Add(new Vector2(uv.xMax, uv.yMin));
					uvs.Add(new Vector2(uv.xMin, uv.yMin));
					triangles.Add(index);
					triangles.Add(index + 1);
					triangles.Add(index + 2);
					triangles.Add(index);
					triangles.Add(index + 2);
					triangles.Add(index + 3);
					index += 4;
				}
			}
			_mesh.Clear();
			if (vertices.Count > 0)
			{
				_mesh.SetVertices(vertices);
				_mesh.SetUVs(0, uvs);
				_mesh.SetTriangles(triangles, 0);
				_mesh.RecalculateBounds();
			}
		}

		float MyanmarShape.IMetrics.Advance(char letter) => Glyph(letter).Advance;
		float MyanmarShape.IMetrics.InkLeft(char letter) => Glyph(letter).InkLeft;
		float MyanmarShape.IMetrics.InkTop(char letter) => Glyph(letter).InkTop;

		CachedGlyph Glyph(char letter)
		{
			var key = ((long)letter << 20) | (uint)FontSize;
			if (_cache.TryGetValue(key, out var cached)) return cached;
			CachedGlyph glyph;
			if (_font != null)
			{
				_font.RequestCharactersInTexture(letter.ToString(), FontSize, FontStyle.Normal);
				if (_font.GetCharacterInfo(letter, out var info, FontSize, FontStyle.Normal))
				{
					glyph = new CachedGlyph
					{
						Advance = info.advance / FontSize,
						InkLeft = info.minX / FontSize,
						InkTop = info.maxY / FontSize,
					};
				}
				else glyph = new CachedGlyph { Advance = -1f };
			}
			else glyph = new CachedGlyph { Advance = -1f };
			_cache[key] = glyph;
			return glyph;
		}
	}
}

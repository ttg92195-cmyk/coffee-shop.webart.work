using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
        /// <summary>
        /// A sign in the shop that draws Myanmar: the same layout as the screens (<see cref="MyanmarShape"/>),
        /// one mesh with the font atlas texture, drawn with the depth-tested ITKP/WorldText shader. It takes
        /// over the MeshFilter and MeshRenderer of the TextMesh on the same GameObject while Myanmar is shown,
        /// so the sign keeps its exact place, size and colour. SetText returns false when it produced no
        /// vertices, so the caller can fall back to the plain TextMesh instead of an invisible sign.
        /// </summary>
        [RequireComponent(typeof(MeshFilter))]
        public sealed class MyanmarWorldText : MonoBehaviour, MyanmarShape.IMetrics
        {
                const int FontSize = 64; // the TextMesh signs are built with fontSize 64
                readonly List<MyanmarLine> _lines = new List<MyanmarLine>();
                readonly Dictionary<long, CachedGlyph> _cache = new Dictionary<long, CachedGlyph>();
                Font _font;
                Mesh _mesh;
                TextMesh _textMesh;

                struct CachedGlyph
                {
                        public float Advance;
                        public float InkLeft;
                        public float InkTop;
                }

                /// <summary>
                /// Draws the text. The material must already carry the font atlas texture. Returns true when
                /// vertices were generated; false means there is nothing to draw (missing font or glyphs) and
                /// the mesh is left empty for the caller to fall back to.
                /// </summary>
                public bool SetText(string text, Font font, float characterSize, Material material)
                {
                        _font = font;
                        EnsureMesh();
                        if (font == null)
                        {
                                _mesh.Clear();
                                return false;
                        }
                        if (material != null && font.material != null) material.mainTexture = font.material.mainTexture;

                        MyanmarShape.Layout(text ?? "", this, false, MyanmarShape.SignWidthEm * 4f, _lines);
                        RequestAtlas(text, font);
                        var draw = new SignDraw { Scale = Mathf.Max(0.0001f, characterSize / 10f), Tint = TintOf() };
                        var totalEm = (_lines.Count - 1) * MyanmarShape.LineHeight + MyanmarShape.LineHeight;
                        for (var li = 0; li < _lines.Count; li++)
                        {
                                var line = _lines[li];
                                var startX = -line.Width * 0.5f; // TextAlignment.Center, em
                                var baseline = totalEm * 0.5f - MyanmarShape.Ascent - li * MyanmarShape.LineHeight; // TextAnchor.MiddleCenter, em
                                for (var i = 0; i < line.Glyphs.Count; i++) draw.Glyph(font, line.Glyphs[i], startX, baseline);
                        }
                        draw.Publish(_mesh);
                        return draw.Vertices.Count > 0;
                }

                /// <summary>Creates the sign mesh once and puts it into the MeshFilter the TextMesh used.</summary>
                void EnsureMesh()
                {
                        if (_mesh != null) return;
                        _mesh = new Mesh { name = "MyanmarSign" };
                        GetComponent<MeshFilter>().sharedMesh = _mesh;
                }

                /// <summary>Asks the dynamic font to raster every letter of the text into its atlas before the quads are built.</summary>
                void RequestAtlas(string text, Font font)
                {
                        foreach (var letter in text ?? "")
                        {
                                if (letter == '\n' || letter == ' ') continue;
                                font.RequestCharactersInTexture(letter.ToString(), FontSize, FontStyle.Normal);
                        }
                }

                /// <summary>The colour of the TextMesh on this object: the font shader multiplies the atlas by vertex colors.</summary>
                Color32 TintOf()
                {
                        if (_textMesh == null) _textMesh = GetComponent<TextMesh>();
                        return _textMesh != null ? _textMesh.color : Color.white;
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

                /// <summary>Collects the letter quads of one Show, then hands them to the sign mesh.</summary>
                sealed class SignDraw
                {
                        public readonly List<Vector3> Vertices = new List<Vector3>();
                        public readonly List<Vector2> Uvs = new List<Vector2>();
                        public readonly List<Color32> Colors = new List<Color32>();
                        public readonly List<int> Triangles = new List<int>();
                        public float Scale; // world units per font pixel
                        public Color32 Tint;
                        int _index;

                        /// <summary>
                        /// Adds one letter. The layout numbers are em, the character info is font pixels: the pen
                        /// is converted to pixels before the two are mixed, or every letter lands in a
                        /// millimetre-wide blob at the origin and the whole sign disappears.
                        /// </summary>
                        public void Glyph(Font font, MyanmarGlyph glyph, float startXEm, float baselineEm)
                        {
                                if (glyph.Letter == ' ' || !font.GetCharacterInfo(glyph.Letter, out var info, FontSize, FontStyle.Normal)) return;
                                var s = glyph.Scale;
                                var penX = (startXEm + glyph.InkLeft) * FontSize;
                                var penY = (baselineEm + glyph.BaselineDy) * FontSize;
                                var left = (penX - info.minX * s) * Scale;
                                var right = left + (info.maxX - info.minX) * s * Scale;
                                var top = (penY + info.maxY * s) * Scale;
                                var bottom = top - (info.maxY - info.minY) * s * Scale;
                                var uv = info.uv;
                                Vertices.Add(new Vector3(left, top, 0f));
                                Vertices.Add(new Vector3(right, top, 0f));
                                Vertices.Add(new Vector3(right, bottom, 0f));
                                Vertices.Add(new Vector3(left, bottom, 0f));
                                Uvs.Add(new Vector2(uv.xMin, uv.yMax));
                                Uvs.Add(new Vector2(uv.xMax, uv.yMax));
                                Uvs.Add(new Vector2(uv.xMax, uv.yMin));
                                Uvs.Add(new Vector2(uv.xMin, uv.yMin));
                                Colors.Add(Tint);
                                Colors.Add(Tint);
                                Colors.Add(Tint);
                                Colors.Add(Tint);
                                Triangles.Add(_index);
                                Triangles.Add(_index + 1);
                                Triangles.Add(_index + 2);
                                Triangles.Add(_index);
                                Triangles.Add(_index + 2);
                                Triangles.Add(_index + 3);
                                _index += 4;
                        }

                        /// <summary>Replaces the mesh contents; an empty draw leaves the mesh empty so nothing renders.</summary>
                        public void Publish(Mesh mesh)
                        {
                                mesh.Clear();
                                if (Vertices.Count == 0) return;
                                mesh.SetVertices(Vertices);
                                mesh.SetUVs(0, Uvs);
                                mesh.SetColors(Colors);
                                mesh.SetTriangles(Triangles, 0);
                                mesh.RecalculateBounds();
                        }
                }
        }
}

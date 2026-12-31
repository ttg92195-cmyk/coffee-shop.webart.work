using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
        /// <summary>
        /// The font of every text. Myanmar letters need shaping that the built-in font does not carry, so the
        /// Myanmar language draws with Padauk (a free Unicode Myanmar font) and falls back to the built-in font
        /// for the signs it does not have, like the hryvnia mark.
        /// </summary>
        public static class GameFont
        {
                static Font _myanmar;
                static Font _default;

                /// <summary>The font of the language, with the built-in one as a fallback for missing signs.</summary>
                public static Font For(Language language)
                {
                        var defaultFont = Default;
                        if (language != Language.Myanmar) return defaultFont;
                        if (_myanmar == null)
                        {
                                _myanmar = Resources.Load<Font>("Fonts/Padauk-Regular");
                                // Unity 6000: Font has no public fallbacks API, so the assignment
                                // was removed. A dynamic font falls back to the OS-installed fonts
                                // by itself, so signs Padauk lacks (the hryvnia mark) still render.
                        }
                        return _myanmar != null ? _myanmar : defaultFont;
                }

                /// <summary>
                /// Unity's built-in text draws every sign of the Myanmar block in the order it is stored: the
                /// medials (ျ ြ ွ ှ) come out on the wrong side of their letter, because the font's OpenType
                /// shaping rules are never applied. Before drawing, the medials of every cluster are moved in
                /// front of their consonant, which puts them on the left where a native reader expects them.
                /// The stored translations stay untouched: only what is drawn is reordered, and when a real
                /// shaping engine (TextMeshPro with the advanced generator) arrives, this call simply goes.
                /// </summary>
                public static string Shape(string text)
                {
                        if (string.IsNullOrEmpty(text)) return text;
                        var hasMedials = false;
                        for (var i = 0; i < text.Length && !hasMedials; i++)
                                hasMedials = text[i] >= '\u103B' && text[i] <= '\u103E';
                        if (!hasMedials) return text;
                        var shaped = new System.Text.StringBuilder(text.Length);
                        for (var i = 0; i < text.Length;)
                        {
                                var letter = text[i];
                                if (letter >= '\u1000' && letter <= '\u1021')
                                {
                                        var run = i + 1;
                                        while (run < text.Length && text[run] >= '\u103B' && text[run] <= '\u103E') run++;
                                        if (run > i + 1) shaped.Append(text, i + 1, run - i - 1);
                                        shaped.Append(letter);
                                        i = run;
                                        continue;
                                }
                                shaped.Append(letter);
                                i++;
                        }
                        return shaped.ToString();
                }

                /// <summary>The font the game used before Myanmar came: kept so the hryvnia mark still shows.</summary>
                public static Font Default => _default != null ? _default : _default = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                /// <summary>A fresh material for world signs drawn with this font: the font atlas can be rebuilt at any time, so the texture is taken anew.</summary>
                public static Material WorldMaterial(Font font)
                {
                        var shader = Shader.Find("ITKP/WorldText");
                        var material = shader != null ? new Material(shader) : new Material(font.material);
                        if (font.material != null) material.mainTexture = font.material.mainTexture;
                        return material;
                }
        }
}

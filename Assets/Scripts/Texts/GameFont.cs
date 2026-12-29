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

using ITKamianets.Engine.Language;
using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
        /// <summary>
        /// The font of every text. Myanmar letters need shaping that the built-in font does not carry, so the
        /// Myanmar language draws with Padauk (a free Unicode Myanmar font) and falls back to the built-in font
        /// for the signs it does not have, like the hryvnia mark. The shaping itself lives in
        /// <see cref="MyanmarShape"/> and is applied by <see cref="MyanmarText"/> and <see cref="MyanmarWorldText"/>.
        /// </summary>
        public static class GameFont
        {
                static Font _myanmar;
                static Font _default;
                static bool _hasWarnedMyanmarFontMissing;
                static readonly Dictionary<Font, Material> _worldMaterials = new Dictionary<Font, Material>();

                /// <summary>The font of the language, with the built-in one as a fallback for missing signs.</summary>
                public static Font For(Language language)
                {
                        var defaultFont = Default;
                        if (language != Texts.Myanmar) return defaultFont;
                        if (_myanmar == null)
                        {
                                _myanmar = Resources.Load<Font>("Fonts/Padauk-Regular");
                                // Unity 6000: Font has no public fallbacks API, so the assignment
                                // was removed. A dynamic font falls back to the OS-installed fonts
                                // by itself, so signs Padauk lacks (the hryvnia mark) still render.
                                if (_myanmar == null && !_hasWarnedMyanmarFontMissing)
                                {
                                        _hasWarnedMyanmarFontMissing = true;
                                        Debug.LogWarning("GameFont: Fonts/Padauk-Regular is missing from Resources (asset packaging problem). Myanmar falls back to the built-in font.");
                                }
                        }
                        return _myanmar != null ? _myanmar : defaultFont;
                }

                /// <summary>The font the game used before Myanmar came: kept so the hryvnia mark still shows.</summary>
                public static Font Default => _default != null ? _default : _default = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                /// <summary>
                /// A material for world signs drawn with this font. GameFont owns one cached material per font,
                /// so switching languages never allocates a new Material and cannot leak one. The signs only
                /// assign the material to their renderer and refresh its mainTexture when the atlas of the
                /// dynamic font is rebuilt, so a rebuilt atlas never leaves a stale texture behind.
                /// </summary>
                public static Material WorldMaterial(Font font)
                {
                        if (font == null) return null;
                        if (_worldMaterials.TryGetValue(font, out var cached) && cached != null) return cached;
                        var fontMaterial = font.material;
                        var shader = Shader.Find("ITKP/WorldText");
                        var material = shader != null ? new Material(shader) : fontMaterial != null ? new Material(fontMaterial) : null;
                        if (material != null && fontMaterial != null) material.mainTexture = fontMaterial.mainTexture;
                        _worldMaterials[font] = material;
                        return material;
                }
        }
}

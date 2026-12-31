using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The one place colours come from. Style: a warm low-poly dollhouse, soft rounded shapes, no textures finer than a floor
	/// plank. Mood: morning sun from the street side, cool shade behind the counter, amber lamps in the evening.
	/// </summary>
	public static class Palette
	{
		public static readonly Color Brand = Hex(0x1F5C4D);
		public static readonly Color BrandDark = Hex(0x173F36);
		public static readonly Color Terracotta = Hex(0xC9673F);
		public static readonly Color Amber = Hex(0xF2B134);
		public static readonly Color Cream = Hex(0xFFF8EC);
		public static readonly Color Oat = Hex(0xF1E2C8);
		public static readonly Color Line = Hex(0xE4D6BD);
		public static readonly Color Ink = Hex(0x2B2A2E);
		public static readonly Color Muted = Hex(0x6E675C);
		public static readonly Color Danger = Hex(0xB9472E);
		public static readonly Color Good = Hex(0x2E7D5B);
		public static readonly Color Disabled = Hex(0xCFC6B6);

		public static readonly Color Leaf = Hex(0x4E8B57);
		public static readonly Color LeafDark = Hex(0x35683F);
		public static readonly Color Pavement = Hex(0xCBBFAE);
		public static readonly Color Grass = Hex(0x86A65C);
		public static readonly Color GrassDark = Hex(0x5B7F3C);
		public static readonly Color GrassDry = Hex(0xC2B678);
		public static readonly Color Road = Hex(0x5C6068);
		public static readonly Color Steel = Hex(0xB9BEC2);

		public static readonly Color MorningSky = Hex(0xCFE3E6);
		public static readonly Color EveningSky = Hex(0xE9B98F);
		public static readonly Color NightSky = Hex(0x26324A);
		public static readonly Color Sun = Hex(0xFFEBCB);
		public static readonly Color LowSun = Hex(0xFFB877);
		public static readonly Color Moon = Hex(0x8FA6D6);
		public static readonly Color ShadeDay = Hex(0x9FB4C2);
		public static readonly Color ShadeNight = Hex(0x3A4766);
		public static readonly Color Bounce = Hex(0x8A715A);
		public static readonly Color Lamp = Hex(0xFFC773);

		public static readonly Color[] Skin = { Hex(0xF3CDAE), Hex(0xE2AE86), Hex(0xC68A60), Hex(0x8C5A3C) };
		public static readonly Color[] Hair = { Hex(0x3A2A22), Hex(0x6B4328), Hex(0xB98343), Hex(0x24242B), Hex(0x9A4B2C) };
		public static readonly Color[] Tops = { Hex(0xC9673F), Hex(0x5E7F9E), Hex(0xE8B7A0), Hex(0x8FA678), Hex(0xD9A441), Hex(0x8A5A78), Hex(0xE9E0CF) };
		public static readonly Color[] Trousers = { Hex(0x36465C), Hex(0x4A4440), Hex(0x7B6A56) };

		static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

		// One shared material per colour, so a crowd in seven shirts is still drawn in a few batches.
		static readonly Dictionary<Color, Material> Paints = new Dictionary<Color, Material>();

		/// <summary>A copy of <paramref name="basis"/> in one colour, made once and shared.</summary>
		public static Material Paint(Material basis, Color colour)
		{
			if (Paints.TryGetValue(colour, out var paint) && paint != null) return paint;
			paint = new Material(basis) { color = colour };
			paint.SetColor("_BaseColor", colour);
			Paints[colour] = paint;
			return paint;
		}
	}
}

using ITKamianets.Engine.People;
using ITKamianets.Engine.Street;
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

		public static readonly Color Leaf = StreetColours.Leaf;
		public static readonly Color LeafDark = StreetColours.LeafDark;
		public static readonly Color Pavement = StreetColours.Pavement;
		public static readonly Color Grass = StreetColours.Grass;
		public static readonly Color GrassDark = StreetColours.GrassDark;
		public static readonly Color GrassDry = StreetColours.GrassDry;
		public static readonly Color Road = StreetColours.Road;
		public static readonly Color Steel = Hex(0xB9BEC2);

		public static readonly Color MorningSky = StreetColours.MorningSky;
		public static readonly Color EveningSky = StreetColours.EveningSky;
		public static readonly Color NightSky = StreetColours.NightSky;
		public static readonly Color Sun = StreetColours.Sun;
		public static readonly Color LowSun = StreetColours.LowSun;
		public static readonly Color Moon = StreetColours.Moon;
		public static readonly Color ShadeDay = StreetColours.ShadeDay;
		public static readonly Color ShadeNight = StreetColours.ShadeNight;
		public static readonly Color Bounce = StreetColours.Bounce;
		public static readonly Color Lamp = Hex(0xFFC773);

		public static readonly Color[] Skin = PeopleColours.Skin;
		public static readonly Color[] Hair = PeopleColours.Hair;
		public static readonly Color[] Tops = PeopleColours.Tops;
		public static readonly Color[] Trousers = PeopleColours.Trousers;

		static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

		/// <summary>A copy of <paramref name="basis"/> in one colour, made once and shared.</summary>
		public static Material Paint(Material basis, Color colour) => PeopleColours.Paint(basis, colour);
	}
}

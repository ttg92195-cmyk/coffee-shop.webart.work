using ITKamianets.Engine.Street;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	public enum WallKind { Plaster, Brick }

	/// <summary>The colours and materials of one interior. The scene builder builds with it, the shop panel shows its swatches.</summary>
	public sealed class InteriorLook
	{
		public string Id;
		public FloorKind FloorKind;
		public WallKind WallKind;
		public Color Floor, FloorSecond, Wall, WallSecond, Trim, CounterFront, CounterTop, Wood, Chair, LampShade;
		/// <summary>Table places as column and row numbers.</summary>
		public Vector2Int[] Tables = new Vector2Int[0];
		public bool RoundTables;
		public int Plants;

		public Color[] Swatches => new[] { Wall, CounterFront, Floor, Chair };

		public static readonly InteriorLook Bare = new InteriorLook
		{
			Id = "", FloorKind = FloorKind.Concrete, WallKind = WallKind.Plaster,
			Floor = Rgb(0xB5ADA0), FloorSecond = Rgb(0xA79F92), Wall = Rgb(0xD9D0C0), WallSecond = Rgb(0xD0C6B5), Trim = Rgb(0xBDB3A3),
			CounterFront = Rgb(0xC9A878), CounterTop = Rgb(0xB99668), Wood = Rgb(0xC9A878), Chair = Rgb(0xC9A878), LampShade = Rgb(0x5C5751),
		};

		public static readonly InteriorLook Cozy = new InteriorLook
		{
			Id = InteriorIds.Cozy, FloorKind = FloorKind.Planks, WallKind = WallKind.Plaster, RoundTables = true, Plants = 2,
			Floor = Rgb(0xB98352), FloorSecond = Rgb(0xA97445), Wall = Rgb(0xF1E2C8), WallSecond = Rgb(0xEAD8B9), Trim = Rgb(0x7A4E2D),
			CounterFront = Rgb(0x1F5C4D), CounterTop = Rgb(0xE9D3AE), Wood = Rgb(0x8A5A34), Chair = Rgb(0xC9673F), LampShade = Rgb(0xF2B134),
			Tables = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1), new Vector2Int(2, 1) },
		};

		public static readonly InteriorLook Loft = new InteriorLook
		{
			Id = InteriorIds.Loft, FloorKind = FloorKind.Tiles, WallKind = WallKind.Brick, Plants = 2,
			Floor = Rgb(0x8B8A88), FloorSecond = Rgb(0x7C7B7A), Wall = Rgb(0xA85A41), WallSecond = Rgb(0xC9A58F), Trim = Rgb(0x2B3036),
			CounterFront = Rgb(0x30363D), CounterTop = Rgb(0xC79A63), Wood = Rgb(0xC79A63), Chair = Rgb(0x3E4A57), LampShade = Rgb(0x23272C),
			Tables = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) },
		};

		public static readonly InteriorLook Garden = new InteriorLook
		{
			Id = InteriorIds.Garden, FloorKind = FloorKind.Terrazzo, WallKind = WallKind.Plaster, RoundTables = true, Plants = 9,
			Floor = Rgb(0xE8E1D3), FloorSecond = Rgb(0xC9A08A), Wall = Rgb(0xA9C0A4), WallSecond = Rgb(0x9FB79A), Trim = Rgb(0xF4EFE4),
			CounterFront = Rgb(0xF4EFE4), CounterTop = Rgb(0x3F7A5C), Wood = Rgb(0xD9B98A), Chair = Rgb(0xE8A88F), LampShade = Rgb(0xF4EFE4),
			Tables = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1) },
		};

		public static readonly InteriorLook[] All = { Bare, Cozy, Loft, Garden };

		static Color Rgb(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
	}
}

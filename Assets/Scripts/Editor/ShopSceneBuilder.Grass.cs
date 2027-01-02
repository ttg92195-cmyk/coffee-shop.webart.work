using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using ITKamianets.Engine.Street.EditorTools;
using UnityEngine.Rendering;
using UnityEngine;
using static ITKamianets.Engine.Street.EditorTools.StreetBuilder;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>
	/// The place of the shop in its street. Every square of grass has an id, so a room of VRoom makes place for itself between them.
	/// </summary>
	public static partial class ShopSceneBuilder
	{
		static readonly StreetBuilder Outside = new StreetBuilder
		{
			DryHalf = new Vector2(W + 0.6f, D + 0.6f),
			GrassId = RoomLibrary.GrassId,
			// The rubber ground of the playground: no blades grow through it on that street.
			Bare = Rect.MinMaxRect(8.4f, 4.6f, 16.6f, 11f), BareIn = LocationIds.Estate,
			Trees = new[]
			{
				(-13f, 1.5f, "chestnut", 1.1f),
				(-9.5f, 1.5f, "maple", 1f),
				(10.5f, 2.5f, "maple", 1.1f),
				(14f, 2.5f, "chestnut", 1.2f),
				(-10.5f, 7.5f, "chestnut", 1.3f),
				(3f, 9f, "maple", 1.3f),
				(-3.5f, 8.5f, "chestnut", 1.15f),
			},
		};

		static readonly Dictionary<string, (string[] Houses, float Gap)> Rows = new Dictionary<string, (string[] Houses, float Gap)>
		{
			[LocationIds.Estate] = (new[] { "block-of-flats" }, 3f),
			[LocationIds.Office] = (new[] { "office-steel", "office-glass" }, 1.6f),
			[LocationIds.Mall] = (new[] { "block-of-flats", "office-steel" }, 2.4f),
			[LocationIds.OldTown] = (new[] { "old-house-flat", "old-house-gable" }, 0.15f),
			[LocationIds.Kiosk] = (new[] { "old-house-gable", "old-house-flat", "block-of-flats" }, 2f),
		};
	}
}

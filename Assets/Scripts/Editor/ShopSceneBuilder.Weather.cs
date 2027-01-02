using System.Collections.Generic;
using ITKamianets.Engine.Street.EditorTools;
using UnityEngine;
using static ITKamianets.Engine.Street.EditorTools.StreetBuilder;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>Rain, snow and the summer terrace.</summary>
	public static partial class ShopSceneBuilder
	{

		static GameObject BuildTerrace(Transform world)
		{
			var terrace = ShapeKit.Group(world, "Terrace", default, 0f, "props/terrace");
			foreach (var x in new[] { 1.4f, 4.8f })
			{
				StreetModels.Place(ShapeKit.Group(terrace, "TerraceTable", new Vector3(x, 0f, -7.05f), 0f, "furniture/terrace-table"), "terrace-table");
			}
			terrace.gameObject.SetActive(false);
			return terrace.gameObject;
		}
	}
}

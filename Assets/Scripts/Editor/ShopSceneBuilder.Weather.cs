using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>Rain, snow and the summer terrace.</summary>
	public static partial class ShopSceneBuilder
	{
		static WeatherView BuildWeather(Transform world)
		{
			var group = ShapeKit.Group(world, "Weather");
			var view = group.gameObject.AddComponent<WeatherView>();
			var random = new System.Random(5);
			Vector3 Place(int i)
			{
				while (true)
				{
					var place = new Vector3((float)random.NextDouble() * 32f - 16f, i * 0.31f % 9f, (float)random.NextDouble() * 24f - 13f);
					if (Mathf.Abs(place.x) > W + 0.6f || Mathf.Abs(place.z) > D + 0.6f) return place;
				}
			}
			var rain = new List<Transform>();
			var snow = new List<Transform>();
			for (var i = 0; i < 90; i++)
			{
				var drop = ShapeKit.Soft(group, "Drop", Place(i), new Vector3(0.03f, 0.55f, 0.03f), Palette.MorningSky, 0.01f, 0.5f);
				var flake = ShapeKit.Ball(group, "Flake", Place(i), Vector3.one * 0.11f, Color.white);
				foreach (var thing in new[] { drop, flake })
				{
					thing.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
					thing.SetActive(false);
				}
				rain.Add(drop.transform);
				snow.Add(flake.transform);
			}
			view.Rain = rain.ToArray();
			view.Snow = snow.ToArray();
			// Around the shop, a little above the ground: white on the pavement, thin with grass in it on the lawns.
			var cover = ShapeKit.Group(group, "SnowCover");
			GameObject Lie(string name, float left, float right, float front, float back) =>
				ShapeKit.Soft(cover, name, new Vector3((left + right) * 0.5f, -0.08f, (front + back) * 0.5f), new Vector3(right - left, 0.2f, back - front), Color.white, 0.02f);
			var thin = ShapeKit.SnowyLawn();
			Lie("LawnBack", -30f, 30f, PavementBack, 24f).GetComponent<Renderer>().sharedMaterial = thin;
			Lie("LawnLeft", -30f, -LawnFrom, LawnFront, PavementBack).GetComponent<Renderer>().sharedMaterial = thin;
			Lie("LawnRight", LawnFrom, 30f, LawnFront, PavementBack).GetComponent<Renderer>().sharedMaterial = thin;
			Lie("PavementLeft", -30f, -7.4f, -8.2f, LawnFront);
			Lie("PavementRight", 7.4f, 30f, -8.2f, LawnFront);
			Lie("WallLeft", -LawnFrom, -7.4f, LawnFront, PavementBack);
			Lie("WallRight", 7.4f, LawnFrom, LawnFront, PavementBack);
			view.Cover = cover.gameObject;
			cover.gameObject.SetActive(false);
			return view;
		}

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

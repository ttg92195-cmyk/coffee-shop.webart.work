using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using UnityEngine;
using UnityEngine.Rendering;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>
	/// The lawns: ground with a drawn picture, squares of short blades, and taller tufts between them.
	/// Snow lies thin on it, so the lawns are green in winter too. Every square has an id, so a room of VRoom makes place for itself between them.
	/// </summary>
	public static partial class ShopSceneBuilder
	{
		const float LawnHeight = -0.03f;
		/// <summary>From here to the side the ground beside the shop is lawn; the pavement stays in front and around the walls.</summary>
		const float LawnFrom = 8.4f;
		const float LawnFront = -4.2f;
		const float PavementBack = 5.1f;
		const float Square = 2f;
		const int Kinds = 3;

		/// <summary>The rubber ground of the playground: no blades grow through it on that street.</summary>
		static readonly Rect PlaygroundArea = Rect.MinMaxRect(8.4f, 4.6f, 16.6f, 11f);

		static void BuildLawns(Transform street)
		{
			var lawn = ShapeKit.Lawn();
			void Bed(string name, float left, float right, float front, float back)
			{
				var bed = ShapeKit.Soft(street, name, new Vector3((left + right) * 0.5f, LawnHeight - 0.1f, (front + back) * 0.5f), new Vector3(right - left, 0.2f, back - front), Palette.Grass, 0.02f);
				bed.GetComponent<Renderer>().sharedMaterial = lawn;
			}
			Bed("LawnBack", -30f, 30f, PavementBack, 24f);
			Bed("LawnLeft", -30f, -LawnFrom, LawnFront, PavementBack);
			Bed("LawnRight", LawnFrom, 30f, LawnFront, PavementBack);
		}

		/// <summary>Blades on all lawns, and tufts between them.</summary>
		static void BuildGrass(Transform world, PlaceView[] places)
		{
			var random = new System.Random(11);
			var everywhere = ShapeKit.Group(world, "Grass");
			var tufts = ShapeKit.Group(world, "Tufts");
			var ownBlades = new List<Transform>();
			var ownTufts = new List<Transform>();
			foreach (var place in places)
			{
				if (place.LocationId == LocationIds.Estate) continue;
				ownBlades.Add(ShapeKit.Group(place.transform, "Grass"));
				ownTufts.Add(ShapeKit.Group(place.transform, "Tufts"));
			}

			foreach (var at in Squares())
			{
				var taken = PlaygroundArea.Overlaps(new Rect(at.x - Square * 0.5f, at.y - Square * 0.5f, Square, Square));
				int kind = random.Next(Kinds), turn = random.Next(4);
				foreach (var parent in taken ? ownBlades : new List<Transform> { everywhere })
					Blades(parent, "Blades", ShapeKit.GrassSquare(kind, Square), new Vector3(at.x, LawnHeight, at.y), turn * 90f);
				if (random.NextDouble() > 0.55) continue;
				var spot = new Vector3(at.x + (float)random.NextDouble() * 1.4f - 0.7f, LawnHeight, at.y + (float)random.NextDouble() * 1.4f - 0.7f);
				var yaw = (float)random.NextDouble() * 360f;
				foreach (var parent in taken ? ownTufts : new List<Transform> { tufts })
					Blades(parent, "Tuft", ShapeKit.GrassTuft(kind), spot, yaw);
			}
		}

		static IEnumerable<Vector2> Squares()
		{
			for (var z = LawnFront + Square * 0.5f; z < 13f; z += Square)
			{
				for (var x = LawnFrom + Square * 0.5f; x < 21f; x += Square)
				{
					yield return new Vector2(-x, z);
					yield return new Vector2(x, z);
				}
				// Behind the shop.
				if (z - Square * 0.5f < PavementBack) continue;
				for (var i = 0; i < 8; i++) yield return new Vector2((i - 3.5f) * LawnFrom / 4f, z);
			}
		}

		static void Blades(Transform parent, string name, Mesh mesh, Vector3 position, float yaw)
		{
			var blades = ShapeKit.Group(parent, name, position, yaw, RoomLibrary.GrassId).gameObject;
			blades.AddComponent<MeshFilter>().sharedMesh = mesh;
			var look = blades.AddComponent<MeshRenderer>();
			look.sharedMaterial = ShapeKit.GrassBlades();
			look.shadowCastingMode = ShadowCastingMode.Off;
			blades.isStatic = true;
		}
	}
}

using System.Collections.Generic;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.CharacterView;
using ITKamianets.Engine.Graybox.EditorTools;
using ITKamianets.Engine.Graybox;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Street.EditorTools;
using ITKamianets.Engine.TopDown;
using UnityEngine.Rendering;
using UnityEngine;
using static ITKamianets.Engine.Street.EditorTools.StreetBuilder;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>The part of the scene for playing a role: the back of the shop, the places of work, what blocks the way and the player.</summary>
	public static partial class ShopSceneBuilder
	{
		const float BackZ = 4.72f;
		const float BackTop = 0.94f;
		static readonly Vector3 CounterStand = new Vector3(0f, 0f, ShopPlaces.StaffZ);
		static readonly Vector3 BackStand = new Vector3(0f, 0f, 3.95f);

		static void WorkPlaces(Transform shop, InteriorLook look, ShopLayout layout)
		{
			var work = ShapeKit.Group(shop, "Work");
			var spots = new List<WorkSpot>();

			void Place(Spot id, float x, float y, float z, Vector3 stand, float reach = 1.05f, int index = 0) =>
				spots.Add(MakeSpot(work, id, new Vector3(x, y, z), stand.x == 0f ? new Vector3(x, 0f, stand.z) : stand, reach, index));

			// ---- The counter from behind ----
			CounterTools(work);
			Place(Spot.Cups, 3.62f, 1.25f, 2.6f, CounterStand);
			Place(Spot.Grinder, 3.05f, 1.3f, 2.65f, CounterStand);
			Place(Spot.Machine, 2.2f, 1.32f, 2.85f, CounterStand);
			Place(Spot.Steamer, 1.33f, 1.2f, 2.65f, CounterStand);
			Place(Spot.HandOver, 0.72f, 1.12f, 2.5f, CounterStand);
			Place(Spot.Till, 0.2f, 1.34f, 2.65f, CounterStand);
			Place(Spot.Display, 5.15f, 1.36f, 2.7f, CounterStand);

			// ---- The kitchen along the back wall ----
			Kitchen(work, look);
			Place(Spot.Kettle, 3.42f, 1.08f, BackZ, BackStand);
			Place(Spot.Flour, 3.92f, 1.08f, BackZ, BackStand);
			Place(Spot.Eggs, 4.28f, 1.03f, BackZ, BackStand);
			Place(Spot.Butter, 4.62f, 1.03f, BackZ, BackStand);
			Place(Spot.Sugar, 4.96f, 1.08f, BackZ, BackStand);
			Place(Spot.Bowl, 5.4f, 1.06f, BackZ, BackStand);
			Place(Spot.Oven, 6.05f, 0.62f, 4.5f, BackStand);

			// ---- The stock under the menu board ----
			layout.Beans = StockShelf(work, look, out layout.Milk, out layout.CupStock);
			Place(Spot.Beans, -0.3f, 0.78f, BackZ, BackStand);
			Place(Spot.Milk, 0.65f, 0.78f, BackZ, BackStand);
			Place(Spot.CupStock, 1.6f, 0.78f, BackZ, BackStand);
			Sweets(work);
			Place(Spot.IceCream, -0.35f, 1.16f, BackZ, BackStand);
			Place(Spot.Pastries, 0.35f, 1.12f, BackZ, BackStand);
			Place(Spot.Cake, 1.0f, 1.12f, BackZ, BackStand);
			Place(Spot.Cream, 1.6f, 1.14f, BackZ, BackStand);

			// ---- Cleaning, the shift board and the desks ----
			CleaningCorner(work);
			Place(Spot.Cleaning, -1.75f, 0.8f, 4.7f, new Vector3(-1.75f, 0f, 3.85f));
			ShiftBoard(work, look);
			Place(Spot.ShiftBoard, 6.9f, 1.65f, 0.92f, new Vector3(6.0f, 0f, 0.92f), 1.2f);
			var desks = new[] { Spot.AccountantDesk, Spot.MarketingDesk, Spot.PurchasingDesk };
			for (var i = 0; i < desks.Length; i++) Place(desks[i], ShopPlaces.Desks[i].x, 1.08f, 3.55f, ShopPlaces.Desks[i], 0.9f);

			// ---- The room of the guests ----
			Place(Spot.Sign, -4.4f, 2.35f, D - 0.15f, new Vector3(-4.4f, 0f, 0.9f));
			for (var i = 0; i < look.Tables.Length; i++)
			{
				var x = -1.9f + look.Tables[i].x * 2.5f;
				var z = look.Tables[i].y == 0 ? -1.35f : -3.45f;
				Place(Spot.Table, x, 0.8f, z, new Vector3(x, 0f, z + 0.85f), 1.2f, i);
				Block(work, "TableBlock", new Vector3(x, 0.4f, z), new Vector3(2.0f, 0.8f, 0.86f));
			}
			if (look == InteriorLook.Loft) Block(work, "BarBlock", new Vector3(6.3f, 0.5f, -2.2f), new Vector3(1.2f, 1f, 3.4f));
			if (look == InteriorLook.Cozy) Block(work, "ShelfBlock", new Vector3(6.72f, 0.5f, -1.7f), new Vector3(0.5f, 1f, 1.7f));
			// A desk blocks the way only while it stands there.
			foreach (var desk in layout.Desks) desk.AddComponent<BoxCollider>().size = new Vector3(1.2f, 1.9f, 0.56f);

			layout.Spots = spots.ToArray();
		}

		static WorkSpot MakeSpot(Transform parent, Spot id, Vector3 position, Vector3 stand, float reach, int index)
		{
			var spot = new GameObject("Spot " + id + (index > 0 ? " " + index : "")).AddComponent<WorkSpot>();
			spot.transform.SetParent(parent, false);
			spot.transform.localPosition = position;
			spot.Id = id;
			spot.Index = index;
			spot.Stand = stand;
			spot.Reach = reach;
			return spot;
		}

		/// <summary>Something to bump into, without a look of its own.</summary>
		static void Block(Transform parent, string name, Vector3 position, Vector3 size)
		{
			var block = new GameObject(name).AddComponent<BoxCollider>();
			block.transform.SetParent(parent, false);
			block.transform.localPosition = position;
			block.size = size;
		}

		/// <summary>What only the staff sees: the working side of the coffee machine and of the tills.</summary>
		static void CounterTools(Transform work)
		{
			var tools = ShapeKit.Group(work, "CounterTools", new Vector3(0f, 1.065f, ShopPlaces.CounterZ), 0f, "equipment/counter-tools");
			ShapeKit.Soft(tools, "MachinePanel", new Vector3(2.2f, 0.47f, 0.27f), new Vector3(0.96f, 0.17f, 0.04f), Palette.Steel, 0.015f, 0.6f);
			ShapeKit.Soft(tools, "MachineBack", new Vector3(2.2f, 0.25f, 0.265f), new Vector3(0.94f, 0.24f, 0.03f), Palette.Ink, 0.01f);
			foreach (var x in new[] { 1.98f, 2.42f })
			{
				ShapeKit.Round(tools, "Group", new Vector3(x, 0.335f, 0.33f), 0.15f, 0.07f, Palette.Steel, 0.6f);
				ShapeKit.Round(tools, "Basket", new Vector3(x, 0.275f, 0.33f), 0.13f, 0.05f, Palette.Ink, 0.4f);
				ShapeKit.Soft(tools, "Handle", new Vector3(x, 0.275f, 0.47f), new Vector3(0.045f, 0.045f, 0.2f), InteriorLook.Cozy.Trim, 0.018f);
				ShapeKit.Ball(tools, "Gauge", new Vector3(x, 0.48f, 0.295f), new Vector3(0.1f, 0.1f, 0.015f), Palette.Cream);
				for (var i = 0; i < 2; i++) ShapeKit.Ball(tools, "Button", new Vector3(x + 0.1f + i * 0.05f - (x > 2.2f ? 0.24f : 0f), 0.48f, 0.295f), Vector3.one * 0.03f, i == 0 ? Palette.Good : Palette.Amber);
			}
			ShapeKit.Soft(tools, "DripTray", new Vector3(2.2f, 0.07f, 0.37f), new Vector3(0.94f, 0.05f, 0.2f), Palette.Muted, 0.015f, 0.5f);
			ShapeKit.Round(tools, "WaitingCup", new Vector3(1.98f, 0.14f, 0.37f), 0.1f, 0.09f, Palette.Cream);

			ShapeKit.Round(tools, "Spout", new Vector3(3.05f, 0.16f, 0.17f), 0.07f, 0.06f, Palette.Steel, 0.6f);
			ShapeKit.Soft(tools, "GrinderTray", new Vector3(3.05f, 0.015f, 0.2f), new Vector3(0.22f, 0.03f, 0.16f), Palette.Muted, 0.01f);

			// The milk: a jug under a steam pipe.
			ShapeKit.Soft(tools, "SteamBase", new Vector3(1.33f, 0.02f, 0.05f), new Vector3(0.3f, 0.04f, 0.34f), Palette.Muted, 0.015f, 0.5f);
			ShapeKit.Round(tools, "Jug", new Vector3(1.33f, 0.12f, 0.1f), 0.14f, 0.16f, Palette.Steel, 0.7f);
			ShapeKit.Round(tools, "Milk", new Vector3(1.33f, 0.196f, 0.1f), 0.115f, 0.012f, Palette.Cream);
			ShapeKit.Round(tools, "Pipe", new Vector3(1.33f, 0.3f, 0.1f), 0.022f, 0.3f, Palette.Steel, 0.7f);
			ShapeKit.Soft(tools, "PipeArm", new Vector3(1.33f, 0.44f, 0f), new Vector3(0.05f, 0.05f, 0.24f), Palette.Steel, 0.015f, 0.7f);
			ShapeKit.Soft(tools, "PipeStand", new Vector3(1.33f, 0.23f, -0.1f), new Vector3(0.06f, 0.44f, 0.05f), Palette.Steel, 0.015f, 0.7f);

			ShapeKit.Soft(tools, "HandOverTray", new Vector3(0.72f, 0.012f, -0.08f), new Vector3(0.36f, 0.024f, 0.28f), Palette.Brand, 0.01f);
			ShapeKit.Soft(tools, "HandOverMat", new Vector3(0.72f, 0.028f, -0.08f), new Vector3(0.28f, 0.012f, 0.2f), Palette.Oat, 0.005f);

			foreach (var x in new[] { 0.2f, -0.95f })
			{
				var screen = ShapeKit.Group(tools, "TillScreen", new Vector3(x, 0.28f, 0.02f));
				screen.localRotation = Quaternion.Euler(18f, 0f, 0f);
				ShapeKit.Soft(screen, "Glass", new Vector3(0f, 0f, 0.028f), new Vector3(0.4f, 0.28f, 0.01f), Palette.BrandDark, 0.004f, 0.5f);
				for (var i = 0; i < 6; i++) ShapeKit.Soft(screen, "Key", new Vector3(-0.12f + i % 3 * 0.12f, 0.055f - i / 3 * 0.1f, 0.036f), new Vector3(0.1f, 0.075f, 0.008f), i % 2 == 0 ? Palette.Amber : Palette.Cream, 0.003f);
			}
		}

		static void Kitchen(Transform work, InteriorLook look)
		{
			var kitchen = ShapeKit.Group(work, "Kitchen", default, 0f, "furniture/kitchen");
			ShapeKit.Soft(kitchen, "Body", new Vector3(4.42f, 0.44f, BackZ), new Vector3(2.5f, 0.88f, 0.5f), look.CounterFront, 0.03f);
			for (var i = 0; i < 4; i++)
			{
				ShapeKit.Soft(kitchen, "Door", new Vector3(3.5f + i * 0.61f, 0.46f, BackZ - 0.255f), new Vector3(0.57f, 0.72f, 0.03f), Color.Lerp(look.CounterFront, look.CounterTop, 0.25f), 0.01f);
				ShapeKit.Round(kitchen, "Knob", new Vector3(3.7f + i * 0.61f, 0.7f, BackZ - 0.285f), 0.035f, 0.035f, Palette.Steel, 0.6f);
			}
			ShapeKit.Soft(kitchen, "Top", new Vector3(4.76f, BackTop - 0.03f, BackZ), new Vector3(3.22f, 0.06f, 0.56f), look.CounterTop, 0.02f, 0.4f);

			var oven = ShapeKit.Group(kitchen, "Oven", new Vector3(6.03f, 0f, BackZ), 0f, "equipment/oven");
			ShapeKit.Soft(oven, "Body", new Vector3(0f, 0.44f, 0f), new Vector3(0.66f, 0.88f, 0.5f), Palette.Steel, 0.03f, 0.5f);
			ShapeKit.Soft(oven, "Door", new Vector3(0f, 0.38f, -0.26f), new Vector3(0.56f, 0.5f, 0.03f), Palette.Ink, 0.015f, 0.5f);
			GrayboxBuilder.Prim(PrimitiveType.Cube, "Glow", oven, new Vector3(0f, 0.38f, -0.279f), new Vector3(0.4f, 0.28f, 0.006f), ShapeKit.Glow(Palette.Amber, 0.5f));
			ShapeKit.Soft(oven, "Handle", new Vector3(0f, 0.67f, -0.31f), new Vector3(0.46f, 0.035f, 0.035f), Palette.Cream, 0.015f);
			for (var i = 0; i < 3; i++) ShapeKit.Ball(oven, "Dial", new Vector3(-0.18f + i * 0.18f, 0.79f, -0.255f), new Vector3(0.07f, 0.07f, 0.04f), Palette.Ink);

			var kettle = ShapeKit.Group(kitchen, "Kettle", new Vector3(3.42f, BackTop, BackZ), 0f, "equipment/kettle");
			ShapeKit.Round(kettle, "Body", new Vector3(0f, 0.12f, 0f), 0.2f, 0.24f, Palette.Terracotta, 0.5f);
			ShapeKit.Ball(kettle, "Lid", new Vector3(0f, 0.25f, 0f), new Vector3(0.18f, 0.07f, 0.18f), Palette.Ink);
			ShapeKit.Soft(kettle, "Handle", new Vector3(0.14f, 0.14f, 0f), new Vector3(0.04f, 0.18f, 0.05f), Palette.Ink, 0.015f);

			Sack(kitchen, "Flour", 3.92f, Palette.Cream, Palette.Brand);
			var eggs = ShapeKit.Group(kitchen, "Eggs", new Vector3(4.28f, BackTop, BackZ), 0f, "props/eggs");
			ShapeKit.Soft(eggs, "Box", new Vector3(0f, 0.03f, 0f), new Vector3(0.26f, 0.06f, 0.2f), Palette.Muted, 0.01f);
			for (var i = 0; i < 6; i++) ShapeKit.Ball(eggs, "Egg", new Vector3(-0.08f + i % 3 * 0.08f, 0.075f, i / 3 * 0.09f - 0.045f), new Vector3(0.06f, 0.08f, 0.06f), i % 2 == 0 ? Palette.Cream : Palette.Skin[1]);
			var butter = ShapeKit.Group(kitchen, "Butter", new Vector3(4.62f, BackTop, BackZ), 8f, "props/butter");
			ShapeKit.Soft(butter, "Plate", new Vector3(0f, 0.01f, 0f), new Vector3(0.28f, 0.02f, 0.2f), Palette.Cream, 0.008f);
			ShapeKit.Soft(butter, "Piece", new Vector3(0f, 0.06f, 0f), new Vector3(0.2f, 0.08f, 0.1f), Palette.Amber, 0.015f);
			Sack(kitchen, "Sugar", 4.96f, Palette.Oat, Palette.Terracotta);
			var bowl = ShapeKit.Group(kitchen, "Bowl", new Vector3(5.4f, BackTop, BackZ), 0f, "props/mixing-bowl");
			ShapeKit.Round(bowl, "Foot", new Vector3(0f, 0.03f, 0f), 0.18f, 0.06f, Palette.Steel, 0.6f);
			ShapeKit.Round(bowl, "Side", new Vector3(0f, 0.11f, 0f), 0.34f, 0.12f, Palette.Steel, 0.6f);
			ShapeKit.Round(bowl, "Dough", new Vector3(0f, 0.168f, 0f), 0.3f, 0.012f, Palette.Oat);
			var spoon = ShapeKit.Soft(bowl, "Spoon", new Vector3(0.09f, 0.24f, 0f), new Vector3(0.03f, 0.3f, 0.03f), look.Wood, 0.012f);
			spoon.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
		}

		static void Sack(Transform parent, string name, float x, Color bag, Color label)
		{
			var sack = ShapeKit.Group(parent, name, new Vector3(x, BackTop, BackZ), 0f, "props/" + name.ToLowerInvariant());
			ShapeKit.Soft(sack, "Bag", new Vector3(0f, 0.13f, 0f), new Vector3(0.2f, 0.26f, 0.14f), bag, 0.04f);
			ShapeKit.Soft(sack, "Label", new Vector3(0f, 0.13f, -0.072f), new Vector3(0.13f, 0.1f, 0.008f), label, 0.003f);
		}

		static GameObject[] StockShelf(Transform work, InteriorLook look, out GameObject[] milk, out GameObject[] cups)
		{
			var shelf = ShapeKit.Group(work, "StockShelf", new Vector3(0.65f, 0f, BackZ), 0f, "furniture/stock-shelf");
			foreach (var y in new[] { 0.12f, 0.56f, 1.0f }) ShapeKit.Soft(shelf, "Board", new Vector3(0f, y, 0f), new Vector3(2.9f, 0.05f, 0.46f), look.Wood, 0.015f);
			foreach (var x in new[] { -1.44f, -0.48f, 0.48f, 1.44f }) ShapeKit.Soft(shelf, "Side", new Vector3(x, 0.52f, 0f), new Vector3(0.05f, 1.04f, 0.46f), look.Trim, 0.015f);

			// Six of each, three in a row, so they are easy to count.
			GameObject[] Six(float centre, System.Func<Transform, Transform> make)
			{
				var things = new GameObject[PurchasingJob.MostOnShelf];
				for (var i = 0; i < things.Length; i++)
				{
					var place = ShapeKit.Group(shelf, "Stock", new Vector3(centre - 0.28f + i % 3 * 0.28f, i < 3 ? 0.585f : 0.145f, -0.06f), 0f, "props/stock");
					make(place);
					things[i] = place.gameObject;
				}
				return things;
			}

			var beans = Six(-0.95f, place =>
			{
				ShapeKit.Soft(place, "Bag", new Vector3(0f, 0.15f, 0f), new Vector3(0.21f, 0.3f, 0.16f), InteriorLook.Cozy.Trim, 0.045f);
				ShapeKit.Soft(place, "Label", new Vector3(0f, 0.15f, -0.082f), new Vector3(0.13f, 0.11f, 0.008f), Palette.Amber, 0.003f);
				return place;
			});
			milk = Six(0f, place =>
			{
				ShapeKit.Soft(place, "Carton", new Vector3(0f, 0.14f, 0f), new Vector3(0.14f, 0.28f, 0.14f), Palette.Cream, 0.012f);
				ShapeKit.Soft(place, "Label", new Vector3(0f, 0.12f, -0.072f), new Vector3(0.12f, 0.12f, 0.006f), Palette.Tops[2], 0.002f);
				return place;
			});
			cups = Six(0.95f, place =>
			{
				ShapeKit.Round(place, "Cups", new Vector3(0f, 0.15f, 0f), 0.14f, 0.3f, Palette.Oat);
				ShapeKit.Round(place, "Band", new Vector3(0f, 0.12f, 0f), 0.146f, 0.09f, Palette.Brand);
				return place;
			});
			return beans;
		}

		/// <summary>On the top board: what the pastry cook finishes.</summary>
		static void Sweets(Transform work)
		{
			const float top = 1.025f;
			var ice = ShapeKit.Group(work, "IceCream", new Vector3(-0.35f, top, BackZ), 0f, "props/ice-cream");
			ShapeKit.Soft(ice, "Tub", new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.16f, 0.26f), Palette.Steel, 0.02f, 0.5f);
			for (var i = 0; i < 3; i++) ShapeKit.Ball(ice, "Scoop", new Vector3(-0.11f + i * 0.11f, 0.17f, -0.02f), new Vector3(0.11f, 0.1f, 0.13f), new[] { Palette.Cream, Palette.Terracotta, Palette.Amber }[i]);
			var pastries = ShapeKit.Group(work, "Pastries", new Vector3(0.35f, top, BackZ), 0f, "props/croissants");
			ShapeKit.Soft(pastries, "Tray", new Vector3(0f, 0.015f, 0f), new Vector3(0.44f, 0.03f, 0.3f), Palette.Steel, 0.01f, 0.5f);
			for (var i = 0; i < 6; i++)
			{
				var croissant = ShapeKit.Ball(pastries, "Croissant", new Vector3(-0.14f + i % 3 * 0.14f, 0.065f, i / 3 * 0.13f - 0.065f), new Vector3(0.12f, 0.07f, 0.075f), Palette.Amber);
				croissant.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
			}
			var cake = ShapeKit.Group(work, "Cake", new Vector3(1.0f, top, BackZ), 0f, "props/cake");
			ShapeKit.Round(cake, "Plate", new Vector3(0f, 0.01f, 0f), 0.36f, 0.02f, Palette.Cream);
			ShapeKit.Round(cake, "Base", new Vector3(0f, 0.04f, 0f), 0.3f, 0.04f, Palette.Amber);
			ShapeKit.Round(cake, "Cheese", new Vector3(0f, 0.1f, 0f), 0.29f, 0.08f, Palette.Oat);
			var cream = ShapeKit.Group(work, "Cream", new Vector3(1.6f, top, BackZ), 0f, "props/cream");
			for (var i = 0; i < 3; i++)
			{
				ShapeKit.Round(cream, "Jar", new Vector3(-0.13f + i * 0.13f, 0.08f, 0f), 0.11f, 0.16f, new[] { Palette.Cream, Palette.Danger, Palette.Terracotta }[i]);
				ShapeKit.Round(cream, "Lid", new Vector3(-0.13f + i * 0.13f, 0.17f, 0f), 0.115f, 0.025f, Palette.Brand);
			}
		}

		static void CleaningCorner(Transform work)
		{
			var corner = ShapeKit.Group(work, "CleaningCorner", new Vector3(-1.75f, 0f, 4.72f), 0f, "props/cleaning");
			ShapeKit.Round(corner, "Bucket", new Vector3(-0.16f, 0.17f, -0.1f), 0.34f, 0.34f, Palette.Amber);
			ShapeKit.Round(corner, "Water", new Vector3(-0.16f, 0.335f, -0.1f), 0.3f, 0.012f, Palette.MorningSky);
			var mop = ShapeKit.Group(corner, "Mop", new Vector3(0.24f, 0f, 0.02f));
			mop.localRotation = Quaternion.Euler(6f, 0f, 0f);
			MopShape(mop);
			ShapeKit.Soft(corner, "Shelf", new Vector3(-0.08f, 1.05f, 0.12f), new Vector3(0.5f, 0.04f, 0.2f), Palette.Cream, 0.01f);
			for (var i = 0; i < 3; i++)
			{
				ShapeKit.Round(corner, "Bottle", new Vector3(-0.24f + i * 0.16f, 1.17f, 0.12f), 0.09f, 0.2f, new[] { Palette.Good, Palette.Terracotta, Palette.Tops[2] }[i]);
				ShapeKit.Round(corner, "BottleCap", new Vector3(-0.24f + i * 0.16f, 1.29f, 0.12f), 0.04f, 0.05f, Palette.Cream);
			}
		}

		static void MopShape(Transform mop)
		{
			ShapeKit.Round(mop, "Stick", new Vector3(0f, 0.75f, 0f), 0.035f, 1.3f, InteriorLook.Cozy.Wood);
			ShapeKit.Soft(mop, "Head", new Vector3(0f, 0.07f, 0f), new Vector3(0.3f, 0.12f, 0.16f), Palette.Cream, 0.04f);
			ShapeKit.Soft(mop, "Clamp", new Vector3(0f, 0.14f, 0f), new Vector3(0.18f, 0.05f, 0.08f), Palette.Brand, 0.015f);
		}

		static void ShiftBoard(Transform work, InteriorLook look)
		{
			var board = ShapeKit.Group(work, "ShiftBoard", new Vector3(W - 0.09f, 1.65f, 0.92f), 0f, "props/shift-board");
			ShapeKit.Soft(board, "Frame", Vector3.zero, new Vector3(0.05f, 0.66f, 0.62f), look.Trim, 0.015f);
			ShapeKit.Soft(board, "Paper", new Vector3(-0.025f, 0f, 0f), new Vector3(0.02f, 0.58f, 0.54f), Palette.Cream, 0.006f);
			for (var row = 0; row < 4; row++)
				for (var day = 0; day < 4; day++)
					ShapeKit.Soft(board, "Shift", new Vector3(-0.038f, 0.2f - row * 0.13f, -0.19f + day * 0.127f), new Vector3(0.008f, 0.09f, 0.1f), (row + day) % 3 == 0 ? Palette.Amber : (row * 2 + day) % 4 == 1 ? Palette.Terracotta : (row + day) % 2 == 0 ? Palette.Brand : Palette.Line, 0.003f);
		}

		// ---- The player ----

		static RolePlay BuildPlay(GameObject root, CoffeeShopGame game, Camera lens)
		{
			var play = root.AddComponent<RolePlay>();
			play.Game = game;
			play.Lens = lens;
			play.Overhead = lens.GetComponent<OverheadCamera>();
			BuildBlocks();
			BuildOutdoors();
			play.Room = BuildRoom();
			play.Across = Outside.Across(Rows, game.Places, game.Weather.Cover.transform, lens);

			var view = lens.gameObject.AddComponent<CharacterViewCamera>();
			view.enabled = false;
			view.Settings.AllowToggle = false;
			view.Settings.FieldOfView = 68f;
			view.Settings.Sensitivity = 0.85f;
			view.Settings.MinPitch = -60f;
			view.Settings.MaxPitch = 75f;
			play.View = view;

			var player = new GameObject("Player");
			player.SetActive(false);
			var motor = player.AddComponent<CharacterMotor>();
			var body = motor.Settings;
			body.WalkSpeed = 2.7f;
			body.SprintSpeed = 4.2f;
			body.JumpHeight = 0f;
			body.Radius = 0.24f;
			body.StandingHeight = 1.65f;
			body.StandingEyeHeight = 1.5f;
			var controls = player.AddComponent<CharacterViewControls>();
			controls.View = view;
			controls.Settings.AimWithSecondary = false;
			play.Motor = motor;

			play.Hands = BuildHands(lens.transform, out play.Items);
			play.Stains = BuildStains();
			var guests = new GameObject("GuestPlaces").transform;
			play.Guests = new[]
			{
				MakeSpot(guests, Spot.Guest, new Vector3(-3.6f, 1.35f, -0.3f), new Vector3(-3.6f, 0f, -0.3f), 2f, 0),
				MakeSpot(guests, Spot.Guest, new Vector3(1.9f, 1.35f, 0.15f), new Vector3(1.9f, 0f, 0.15f), 2f, 1),
				MakeSpot(guests, Spot.Guest, new Vector3(3.9f, 1.35f, 0.4f), new Vector3(3.9f, 0f, 0.4f), 2f, 2),
			};
			// Talking is done from in front of somebody, not from the same place.
			foreach (var guest in play.Guests) guest.Stand += new Vector3(guest.Index == 2 ? -1.2f : 1.2f, 0f, 0f);
			return play;
		}

		/// <summary>Floor, walls and the counter: the same in every interior.</summary>
		static void BuildBlocks()
		{
			var blocks = new GameObject("Blocks").transform;
			Block(blocks, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(W * 2f + 2f, 1f, D * 2f + 2f));
			Block(blocks, "Back", new Vector3(0f, 1.5f, D + 0.25f), new Vector3(W * 2f + 1f, 3f, 0.5f));
			// Open where the door is.
			const float doorLeft = ShopPlaces.DoorX - 0.88f, doorRight = ShopPlaces.DoorX + 0.88f;
			Block(blocks, "Front1", new Vector3((-W - 0.5f + doorLeft) / 2f, 1.5f, -D - 0.12f), new Vector3(doorLeft + W + 0.5f, 3f, 0.24f));
			Block(blocks, "Front2", new Vector3((doorRight + W + 0.5f) / 2f, 1.5f, -D - 0.12f), new Vector3(W + 0.5f - doorRight, 3f, 0.24f));
			Block(blocks, "Left", new Vector3(-W - 0.25f, 1.5f, 0f), new Vector3(0.5f, 3f, D * 2f + 1f));
			Block(blocks, "Right", new Vector3(W + 0.25f, 1.5f, 0f), new Vector3(0.5f, 3f, D * 2f + 1f));
			Block(blocks, "Counter", new Vector3(2.3f, 1f, ShopPlaces.CounterZ), new Vector3(8.16f, 2f, 0.8f));
			Block(blocks, "Kitchen", new Vector3(4.76f, 0.5f, BackZ), new Vector3(3.3f, 1f, 0.58f));
			Block(blocks, "Stock", new Vector3(0.65f, 0.5f, BackZ), new Vector3(2.95f, 1f, 0.5f));
			Block(blocks, "Cleaning", new Vector3(-1.75f, 0.5f, 4.75f), new Vector3(0.9f, 1f, 0.45f));
		}

		/// <summary>The street in front of the door, for every interior and every room from VRoom. Whoever goes farther has left.</summary>
		static void BuildOutdoors()
		{
			var outdoors = new GameObject("Outdoors").transform;
			Block(outdoors, "Ground", new Vector3(ShopPlaces.DoorX, -0.5f, -D - 6f), new Vector3(24f, 1f, 12f));
			Block(outdoors, "PavementSign", new Vector3(-2.6f, 0.6f, -5.9f), new Vector3(0.6f, 1.2f, 0.5f));
		}

		/// <summary>From above the shop has no ceiling and two low walls. From inside it needs the rest, with big windows to the street.</summary>
		static GameObject BuildRoom()
		{
			var room = new GameObject("Room").transform;
			var parts = new List<GameObject>
			{
				ShapeKit.Soft(room, "Ceiling", new Vector3(0f, WallHeight + 0.05f, 0f), new Vector3(W * 2f + 0.5f, 0.1f, D * 2f + 0.5f), Palette.Cream, 0.01f),
				ShapeKit.Soft(room, "FrontTop", new Vector3(0f, WallHeight - 0.28f, -D - 0.12f), new Vector3(W * 2f + 0.48f, 0.56f, 0.24f), Palette.Oat, 0.02f),
				ShapeKit.Soft(room, "LeftTop", new Vector3(-W - 0.12f, WallHeight - 0.28f, 0f), new Vector3(0.24f, 0.56f, D * 2f + 0.48f), Palette.Oat, 0.02f),
			};
			foreach (var x in new[] { -6.98f, -2.2f, 0.9f, 4f, 7.1f }) parts.Add(ShapeKit.Soft(room, "FrontPost", new Vector3(x, 1.5f, -D - 0.12f), new Vector3(0.12f, 2.9f, 0.16f), Palette.Ink, 0.02f));
			foreach (var z in new[] { -1.7f, 1.7f, 5.05f }) parts.Add(ShapeKit.Soft(room, "LeftPost", new Vector3(-W - 0.12f, 1.5f, z), new Vector3(0.16f, 2.9f, 0.12f), Palette.Ink, 0.02f));
			// The sun still comes in, or the shop would be a cave.
			foreach (var part in parts) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
			room.gameObject.SetActive(false);
			return room.gameObject;
		}

		static WorkSpot[] BuildStains()
		{
			var stains = new GameObject("Stains").transform;
			var places = new[]
			{
				new Vector2(-2.6f, 0.1f), new Vector2(0.7f, 0.4f), new Vector2(3.3f, 0.3f), new Vector2(-4.7f, -2.4f),
				new Vector2(-5.2f, 0.9f), new Vector2(4.9f, 0.9f), new Vector2(-0.2f, -0.2f), new Vector2(-4.2f, -0.8f),
			};
			var spots = new WorkSpot[CleanerJob.Stains];
			for (var i = 0; i < spots.Length; i++)
			{
				var at = new Vector3(places[i].x, 0.03f, places[i].y);
				var spot = MakeSpot(stains, Spot.Stain, at, new Vector3(at.x, 0f, at.z + 0.7f), 1.35f, i);
				var colour = i % 2 == 0 ? InteriorLook.Cozy.Trim : Palette.Cream;
				for (var part = 0; part < 4; part++)
					ShapeKit.Round(spot.transform, "Puddle", new Vector3(Mathf.Cos(part * 1.9f + i) * 0.17f * (part > 0 ? 1f : 0f), part * 0.0015f - 0.012f, Mathf.Sin(part * 1.9f + i) * 0.15f * (part > 0 ? 1f : 0f)), 0.4f - part * 0.07f, 0.012f, colour, 0.7f);
				spot.gameObject.SetActive(false);
				spots[i] = spot;
			}
			return spots;
		}

		static GameObject BuildHands(Transform lens, out GameObject[] items)
		{
			var hands = ShapeKit.Group(lens, "Hands", new Vector3(0.3f, -0.3f, 0.62f));
			items = new GameObject[System.Enum.GetValues(typeof(Item)).Length];

			Transform Held(Item item)
			{
				var held = ShapeKit.Group(hands, item.ToString());
				// A sleeve and a hand hold every item.
				var arm = ShapeKit.Soft(held, "Sleeve", new Vector3(0.13f, -0.16f, -0.16f), new Vector3(0.11f, 0.11f, 0.34f), Palette.Cream, 0.045f);
				arm.transform.localRotation = Quaternion.Euler(-28f, -22f, 0f);
				ShapeKit.Ball(held, "Hand", new Vector3(0.06f, -0.07f, 0f), new Vector3(0.11f, 0.11f, 0.12f), Palette.Skin[1]);
				return held;
			}

			void Cup(Transform held, bool full)
			{
				ShapeKit.Round(held, "Paper", Vector3.zero, 0.1f, 0.15f, Palette.Cream);
				ShapeKit.Round(held, "Band", new Vector3(0f, -0.01f, 0f), 0.106f, 0.06f, Palette.Brand);
				ShapeKit.Round(held, "Inside", new Vector3(0f, 0.0755f, 0f), 0.088f, 0.004f, full ? Palette.Terracotta : Palette.Muted);
			}

			Cup(Held(Item.Cup), false);
			Cup(Held(Item.Coffee), true);
			var dessert = Held(Item.Dessert);
			ShapeKit.Round(dessert, "Plate", new Vector3(0f, -0.02f, 0f), 0.24f, 0.015f, Palette.Cream);
			ShapeKit.Round(dessert, "Cake", new Vector3(0f, 0.025f, 0f), 0.13f, 0.07f, Palette.Terracotta);
			ShapeKit.Round(dessert, "Icing", new Vector3(0f, 0.065f, 0f), 0.135f, 0.015f, Palette.Cream);
			ShapeKit.Ball(dessert, "Cherry", new Vector3(0f, 0.09f, 0f), Vector3.one * 0.04f, Palette.Danger);
			var mop = ShapeKit.Group(Held(Item.Mop), "MopShape", new Vector3(-0.05f, -0.62f, 0.42f));
			mop.localRotation = Quaternion.Euler(-32f, 8f, 0f);
			MopShape(mop);
			var phone = Held(Item.Phone);
			ShapeKit.Soft(phone, "Phone", new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.12f, 0.015f), Palette.Ink, 0.006f);
			ShapeKit.Soft(phone, "Glass", new Vector3(0f, 0.03f, -0.009f), new Vector3(0.2f, 0.105f, 0.004f), Palette.MorningSky, 0.001f);
			var papers = Held(Item.Papers);
			for (var i = 0; i < 3; i++)
			{
				var paper = ShapeKit.Soft(papers, "Paper", new Vector3(i * 0.008f, 0.04f + i * 0.004f, i * 0.004f), new Vector3(0.17f, 0.23f, 0.003f), i == 0 ? Palette.Cream : Palette.Oat, 0.001f);
				paper.transform.localRotation = Quaternion.Euler(38f, 0f, i * -4f);
			}
			for (var i = 0; i < 4; i++)
			{
				var line = ShapeKit.Soft(papers, "Line", new Vector3(-0.01f, 0.095f - i * 0.026f, -0.035f + i * -0.02f + 0.075f), new Vector3(0.12f, 0.007f, 0.003f), Palette.Muted, 0.001f);
				line.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);
			}
			var bowl = Held(Item.Bowl);
			ShapeKit.Round(bowl, "Side", Vector3.zero, 0.26f, 0.11f, Palette.Steel, 0.6f);
			ShapeKit.Round(bowl, "Dough", new Vector3(0f, 0.054f, 0f), 0.23f, 0.008f, Palette.Oat);

			foreach (Transform held in hands)
			{
				items[(int)System.Enum.Parse(typeof(Item), held.name)] = held.gameObject;
				held.gameObject.SetActive(false);
				foreach (var part in held.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
			}
			hands.gameObject.SetActive(false);
			return hands.gameObject;
		}
	}
}

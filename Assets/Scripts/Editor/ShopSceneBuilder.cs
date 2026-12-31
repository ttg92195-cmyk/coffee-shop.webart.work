using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using ITKamianets.Engine.Synth;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.Update;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>
	/// Builds <c>Assets/Scenes/Main.unity</c> from scratch: the street, the shop in every interior, the people prefab, the
	/// camera, the light and the game objects. Menu: Coffee Shop > Build Scene. Do not edit the scene by hand.
	/// </summary>
	public static partial class ShopSceneBuilder
	{
		public const string ScenePath = "Assets/Scenes/Main.unity";
		public const string Version = "0.1.0";
		const string Id = "work.webart.coffeeshop";
		const float W = ShopPlaces.HalfWidth;
		const float D = ShopPlaces.HalfDepth;
		const float WallHeight = 3.1f;

		[MenuItem("Coffee Shop/Build Scene")]
		public static void Build()
		{
			ApplySettings();
			ShapeKit.Begin();
			var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

			var world = new GameObject("World").transform;
			BuildStreet(world);
			var places = Places(world);
			var layouts = new List<ShopLayout>();
			foreach (var look in InteriorLook.All) layouts.Add(BuildShop(world, look));
			var person = BuildPerson();
			var lens = BuildCamera();
			var sun = BuildSun();
			BuildVolume();

			var root = new GameObject("Game");
			var game = root.AddComponent<CoffeeShopGame>();
			game.Layouts = layouts.ToArray();
			game.Places = places;
			game.Weather = BuildWeather(world);
			BuildGrass(world, places);
			game.Terrace = BuildTerrace(world);
			var basis = ShapeKit.Paint(Palette.Cream);

			game.Crowd = new GameObject("Crowd").AddComponent<CrowdView>();
			game.Crowd.PersonPrefab = person;
			game.Crowd.Basis = basis;
			game.Staff = new GameObject("Staff").AddComponent<StaffView>();
			game.Staff.PersonPrefab = person;
			game.Staff.Basis = basis;
			game.DayLight = sun.gameObject.AddComponent<DayLight>();
			game.DayLight.Sun = sun;
			game.DayLight.Camera = lens;
			root.AddComponent<SoundBoard>();
			game.Sounds = root.AddComponent<ShopSounds>();
			game.Updater = root.AddComponent<AutoUpdater>();

			var screens = root.AddComponent<GameScreens>();
			screens.Game = game;
			screens.Lens = lens;
			screens.Overhead = lens.GetComponent<OverheadCamera>();
			game.Play = BuildPlay(root, game, lens);

			foreach (var layout in layouts) layout.gameObject.SetActive(layout.InteriorId == "");
			EditorSceneManager.SaveScene(scene, ScenePath);
			EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
			AssetDatabase.SaveAssets();
			Debug.Log("[CoffeeShop] Scene built: " + ScenePath);
		}

		static void ApplySettings()
		{
			PlayerSettings.companyName = "Web Art Work";
			PlayerSettings.productName = "Coffee Shop Business Simulator";
			PlayerSettings.bundleVersion = Version;
			foreach (var target in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS }) PlayerSettings.SetApplicationIdentifier(target, Id);
			var parts = System.Version.Parse(Version);
			PlayerSettings.Android.bundleVersionCode = parts.Major * 10000 + parts.Minor * 100 + parts.Build;
			PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
			PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
			PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
			PlayerSettings.Android.forceInternetPermission = true;
			PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
			PlayerSettings.allowedAutorotateToPortrait = false;
			PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
			PlayerSettings.allowedAutorotateToLandscapeLeft = true;
			PlayerSettings.allowedAutorotateToLandscapeRight = true;
			PlayerSettings.runInBackground = true;
			PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
			PlayerSettings.resizableWindow = true;
			PlayerSettings.colorSpace = ColorSpace.Linear;

			var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
			if (icon == null) return;
			PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
		}

		// ---- Outside ----

		static void BuildStreet(Transform world)
		{
			var street = ShapeKit.Group(world, "Street", default, 0f, "environment/street");
			ShapeKit.Soft(street, "Grass", new Vector3(0f, -0.36f, 4f), new Vector3(60f, 0.4f, 40f), Palette.Grass, 0.02f);
			ShapeKit.Soft(street, "Pavement", new Vector3(0f, -0.2f, (LawnFront - 8.3f) * 0.5f), new Vector3(60f, 0.36f, LawnFront + 8.3f), Palette.Pavement, 0.03f);
			ShapeKit.Soft(street, "PavementShop", new Vector3(0f, -0.2f, (LawnFront + PavementBack) * 0.5f), new Vector3(LawnFrom * 2f, 0.36f, PavementBack - LawnFront), Palette.Pavement, 0.03f);
			BuildLawns(street);
			ShapeKit.Soft(street, "Road", new Vector3(0f, -0.3f, -13f), new Vector3(60f, 0.3f, 9f), Palette.Road, 0.02f);
			for (var x = -28; x <= 28; x += 4) ShapeKit.Soft(street, "Line", new Vector3(x, -0.145f, -13f), new Vector3(1.8f, 0.02f, 0.16f), Palette.Oat, 0.005f);
			Tree(street, new Vector3(-13f, 0f, 1.5f), "chestnut", 1.1f);
			Tree(street, new Vector3(-9.5f, 0f, 1.5f), "maple", 1f);
			Tree(street, new Vector3(10.5f, 0f, 2.5f), "maple", 1.1f);
			Tree(street, new Vector3(14f, 0f, 2.5f), "chestnut", 1.2f);
			Tree(street, new Vector3(-10.5f, 0f, 7.5f), "chestnut", 1.3f);
			Tree(street, new Vector3(3f, 0f, 9f), "maple", 1.3f);
			Tree(street, new Vector3(-3.5f, 0f, 8.5f), "chestnut", 1.15f);
			foreach (var x in new[] { -9.3f, 9.3f }) StreetLamp(street, new Vector3(x, 0f, -8f));

			// A small terrace, so the street belongs to the shop.
			Board(street, new Vector3(-2.6f, 0f, -5.9f));
			Planter(street, new Vector3(1.2f, 0f, -5.6f), 2.6f);
			Planter(street, new Vector3(5f, 0f, -5.6f), 2.6f);
		}

		static void Tree(Transform parent, Vector3 position, string id, float size) =>
			StreetModels.Place(ShapeKit.Group(parent, "Tree", position, 0f, "nature/" + id), id, size: size, yaw: position.x * 40f, smoothness: 0.05f);

		static void StreetLamp(Transform parent, Vector3 position)
		{
			var lamp = ShapeKit.Group(parent, "StreetLamp", position, 0f, "props/street-lamp");
			StreetModels.Place(lamp, "street-lamp", smoothness: 0.3f, light: 0.7f);
		}

		static void Board(Transform parent, Vector3 position)
		{
			var board = ShapeKit.Group(parent, "PavementSign", position, 0f, "props/pavement-sign");
			StreetModels.Place(board, "pavement-sign");
			// The slate leans back.
			Sign(board, "COFFEE\nOPEN\nDAILY", new Vector3(0f, 0.58f, -0.21f), 0.014f, Palette.Cream).transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
		}

		static void Planter(Transform parent, Vector3 position, float length)
		{
			var planter = ShapeKit.Group(parent, "Planter", position, 0f, "props/planter");
			StreetModels.Place(planter, "planter", size: length / 2.6f);
			for (var i = 0; i < 4; i++)
				StreetModels.Place(planter, "bush", size: 0.72f, yaw: i * 100f, smoothness: 0.05f).transform.localPosition = new Vector3((i - 1.5f) * length * 0.235f, 0.45f, 0f);
		}

		static SignText Sign(Transform parent, string text, Vector3 position, float size, Color colour)
		{
			var sign = GrayboxBuilder.Text(parent, "Sign", text, position, Quaternion.identity, size, colour, ShapeKit.Folder + "/Materials").gameObject.AddComponent<SignText>();
			sign.English = text;
			return sign;
		}

		// ---- The shop ----

		static ShopLayout BuildShop(Transform world, InteriorLook look)
		{
			var shop = ShapeKit.Group(world, look.Id == "" ? "Shop bare" : "Shop " + look.Id, default, 0f, "interiors/" + (look.Id == "" ? "bare" : look.Id));
			var layout = shop.gameObject.AddComponent<ShopLayout>();
			layout.InteriorId = look.Id;

			var floor = GrayboxBuilder.Prim(PrimitiveType.Quad, "Floor", shop, new Vector3(0f, 0.005f, 0f), new Vector3(W * 2f, D * 2f, 1f), ShapeKit.Floor(look, W * 2f, D * 2f));
			floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			BuildWalls(shop, look);

			if (look.Id == "")
			{
				Boxes(shop, look);
				return layout;
			}

			Counter(shop, look, layout);
			layout.Tables = ShapeKit.Group(shop, "Tables").gameObject;
			layout.Seats = Tables(layout.Tables.transform, look);
			layout.Lamps = Lamps(shop, look);
			layout.Desks = Desks(shop, look);
			Decorate(shop, look);
			WorkPlaces(shop, look, layout);
			layout.Cakes = Cakes(shop);
			return layout;
		}

		static void BuildWalls(Transform shop, InteriorLook look)
		{
			const float thick = 0.24f;
			var walls = ShapeKit.Group(shop, "Walls");
			var back = ShapeKit.Soft(walls, "Back", new Vector3(thick / 2f, WallHeight / 2f, D + thick / 2f), new Vector3(W * 2f + thick, WallHeight, thick), look.Wall, 0.03f);
			var side = ShapeKit.Soft(walls, "Side", new Vector3(W + thick / 2f, WallHeight / 2f, 0f), new Vector3(thick, WallHeight, D * 2f), look.Wall, 0.03f);
			if (look.WallKind == WallKind.Brick)
			{
				var bricks = GrayboxBuilder.Prim(PrimitiveType.Quad, "Bricks", walls, new Vector3(0f, WallHeight / 2f, D - 0.005f), new Vector3(W * 2f, WallHeight, 1f), ShapeKit.Bricks(look, W * 2f, WallHeight));
				bricks.transform.localRotation = Quaternion.identity;
				side.GetComponent<Renderer>().sharedMaterial = ShapeKit.Paint(look.WallSecond);
				back.GetComponent<Renderer>().sharedMaterial = ShapeKit.Paint(look.WallSecond);
			}
			else if (look.Id != "")
			{
				// A darker lower half keeps the big walls from looking empty.
				ShapeKit.Soft(walls, "PanelBack", new Vector3(0f, 0.55f, D - 0.03f), new Vector3(W * 2f, 1.1f, 0.06f), look.WallSecond, 0.02f);
				ShapeKit.Soft(walls, "PanelSide", new Vector3(W - 0.03f, 0.55f, 0f), new Vector3(0.06f, 1.1f, D * 2f), look.WallSecond, 0.02f);
				ShapeKit.Soft(walls, "RailBack", new Vector3(0f, 1.12f, D - 0.05f), new Vector3(W * 2f, 0.06f, 0.1f), look.Trim, 0.02f);
				ShapeKit.Soft(walls, "RailSide", new Vector3(W - 0.05f, 1.12f, 0f), new Vector3(0.1f, 0.06f, D * 2f), look.Trim, 0.02f);
			}
			ShapeKit.Soft(walls, "SkirtingBack", new Vector3(0f, 0.08f, D - 0.05f), new Vector3(W * 2f, 0.16f, 0.1f), look.Trim, 0.02f);
			ShapeKit.Soft(walls, "SkirtingSide", new Vector3(W - 0.05f, 0.08f, 0f), new Vector3(0.1f, 0.16f, D * 2f), look.Trim, 0.02f);

			// The two walls towards the camera are only a low edge, open where the door is.
			const float doorHalf = 0.95f;
			const float doorLeft = ShopPlaces.DoorX - doorHalf;
			const float doorRight = ShopPlaces.DoorX + doorHalf;
			ShapeKit.Soft(walls, "EdgeLeft", new Vector3(-W - thick / 2f, 0.16f, thick / 2f), new Vector3(thick, 0.36f, D * 2f + thick), look.Trim, 0.04f);
			ShapeKit.Soft(walls, "EdgeFront1", new Vector3((-W - thick + doorLeft) / 2f, 0.16f, -D - thick / 2f), new Vector3(doorLeft + W + thick, 0.36f, thick), look.Trim, 0.04f);
			ShapeKit.Soft(walls, "EdgeFront2", new Vector3((doorRight + W + thick) / 2f, 0.16f, -D - thick / 2f), new Vector3(W + thick - doorRight, 0.36f, thick), look.Trim, 0.04f);
			foreach (var x in new[] { doorLeft, doorRight }) ShapeKit.Soft(walls, "DoorPost", new Vector3(x, 1.2f, -D - thick / 2f), new Vector3(0.14f, 2.4f, 0.2f), look.Trim, 0.03f);
			ShapeKit.Soft(walls, "DoorTop", new Vector3(ShopPlaces.DoorX, 2.42f, -D - thick / 2f), new Vector3(doorHalf * 2f + 0.14f, 0.16f, 0.2f), look.Trim, 0.03f);
			ShapeKit.Soft(walls, "Mat", new Vector3(ShopPlaces.DoorX, 0.02f, -4.3f), new Vector3(1.5f, 0.03f, 0.9f), Palette.BrandDark, 0.01f);

			// Windows on the side wall.
			foreach (var z in new[] { -2.9f, -0.3f })
			{
				ShapeKit.Soft(walls, "WindowFrame", new Vector3(W - 0.04f, 1.95f, z), new Vector3(0.12f, 1.35f, 1.7f), look.Trim, 0.03f);
				GrayboxBuilder.Prim(PrimitiveType.Cube, "Glass", walls, new Vector3(W - 0.08f, 1.95f, z), new Vector3(0.08f, 1.15f, 1.5f), ShapeKit.Glow(Palette.MorningSky, 0.25f));
				ShapeKit.Soft(walls, "Bar", new Vector3(W - 0.12f, 1.95f, z), new Vector3(0.05f, 1.15f, 0.05f), look.Trim, 0.01f);
			}
		}

		static void Boxes(Transform shop, InteriorLook look)
		{
			var places = new[] { new Vector3(3.4f, 0f, 2.7f), new Vector3(4.6f, 0f, 3.1f), new Vector3(3.9f, 0.8f, 2.9f), new Vector3(5.4f, 0f, 1.6f), new Vector3(-4.8f, 0f, 3.6f), new Vector3(1f, 0f, -2.2f) };
			for (var i = 0; i < places.Length; i++)
			{
				var box = ShapeKit.Group(shop, "MovingBox", places[i], i * 23f, "props/moving-box");
				ShapeKit.Soft(box, "Box", new Vector3(0f, 0.4f, 0f), new Vector3(1f, 0.8f, 0.8f), look.Wood, 0.03f);
				ShapeKit.Soft(box, "Tape", new Vector3(0f, 0.405f, 0f), new Vector3(0.14f, 0.81f, 0.81f), Palette.Oat, 0.03f);
			}
			var ladder = ShapeKit.Group(shop, "Ladder", new Vector3(-1.5f, 0f, 4.4f), 0f, "props/ladder");
			ladder.localRotation = Quaternion.Euler(-14f, 0f, 0f);
			foreach (var x in new[] { -0.28f, 0.28f }) ShapeKit.Soft(ladder, "Rail", new Vector3(x, 1.2f, 0f), new Vector3(0.07f, 2.4f, 0.07f), Palette.Amber, 0.02f);
			for (var i = 0; i < 6; i++) ShapeKit.Soft(ladder, "Step", new Vector3(0f, 0.3f + i * 0.38f, 0f), new Vector3(0.56f, 0.05f, 0.08f), Palette.Amber, 0.02f);
			Sign(shop, "COMING SOON", new Vector3(1.5f, 2f, D - 0.02f), 0.09f, Palette.Muted);
		}

		static void Counter(Transform shop, InteriorLook look, ShopLayout layout)
		{
			var counter = ShapeKit.Group(shop, "Counter", default, 0f, "furniture/counter");
			const float left = -1.7f;
			const float right = 6.3f;
			const float z = ShopPlaces.CounterZ;
			ShapeKit.Soft(counter, "Front", new Vector3((left + right) / 2f, 0.49f, z), new Vector3(right - left, 0.98f, 0.62f), look.CounterFront, 0.05f);
			for (var x = left + 0.5f; x < right; x += 0.5f) ShapeKit.Soft(counter, "Slat", new Vector3(x, 0.5f, z - 0.31f), new Vector3(0.05f, 0.8f, 0.04f), Color.Lerp(look.CounterFront, look.CounterTop, 0.25f), 0.01f);
			ShapeKit.Soft(counter, "Top", new Vector3((left + right) / 2f, 1.02f, z), new Vector3(right - left + 0.16f, 0.09f, 0.8f), look.CounterTop, 0.04f, 0.4f);

			Till(counter, new Vector3(0.2f, 1.065f, z), look);
			Till(counter, new Vector3(-0.95f, 1.065f, z), look);
			var at = new Vector3(2.2f, 1.065f, z + 0.02f);
			// Used, one group, two groups, three groups.
			layout.Machines = new[]
			{
				Machine(counter, at, 0.8f, 1, Palette.Muted, Palette.Steel),
				Machine(counter, at, 0.95f, 1, Palette.Terracotta, Palette.Steel),
				Machine(counter, at, 1.15f, 2, Palette.Brand, Palette.Cream),
				Machine(counter, at, 1.34f, 3, Palette.Cream, Palette.Amber),
			};
			for (var i = 1; i < layout.Machines.Length; i++) layout.Machines[i].SetActive(false);
			layout.Broken = BrokenSign(counter, at);
			Grinder(counter, new Vector3(3.05f, 1.065f, z));
			CupStack(counter, new Vector3(3.55f, 1.065f, z));
			Display(counter, new Vector3(5.15f, 1.065f, z), look);

			// Shelves with cups and jars on the back wall, and the board with the menu.
			for (var row = 0; row < 2; row++)
			{
				var y = 1.55f + row * 0.62f;
				ShapeKit.Soft(counter, "Shelf", new Vector3(4.6f, y, D - 0.2f), new Vector3(3.4f, 0.06f, 0.36f), look.Wood, 0.02f);
				for (var i = 0; i < 9; i++)
				{
					var x = 3.1f + i * 0.375f;
					var kind = (i + row) % 3;
					if (kind == 0) ShapeKit.Round(counter, "Jar", new Vector3(x, y + 0.17f, D - 0.2f), 0.18f, 0.28f, i % 2 == 0 ? Palette.Terracotta : Palette.Amber);
					else if (kind == 1) ShapeKit.Round(counter, "Cup", new Vector3(x, y + 0.1f, D - 0.2f), 0.15f, 0.14f, Palette.Cream);
					else ShapeKit.Soft(counter, "Bag", new Vector3(x, y + 0.17f, D - 0.2f), new Vector3(0.18f, 0.28f, 0.13f), look.CounterFront == InteriorLook.Garden.CounterFront ? Palette.Leaf : Palette.Brand, 0.03f);
				}
			}
			ShapeKit.Soft(counter, "MenuBoard", new Vector3(1f, 2.05f, D - 0.06f), new Vector3(3f, 1.4f, 0.1f), Palette.Ink, 0.03f);
			var menu = "";
			for (var i = 0; i < 5; i++) menu += (i > 0 ? "\n" : "") + Catalog.Drinks[i].Name + "   " + Catalog.Drinks[i].Price;
			Sign(counter, menu, new Vector3(1f, 1.95f, D - 0.12f), 0.032f, Palette.Cream).gameObject.AddComponent<MenuBoard>();
			Sign(counter, "MENU", new Vector3(1f, 2.6f, D - 0.12f), 0.032f, Palette.Amber);
		}

		static void Till(Transform parent, Vector3 position, InteriorLook look)
		{
			var till = ShapeKit.Group(parent, "Till", position, 0f, "equipment/till");
			ShapeKit.Soft(till, "Base", new Vector3(0f, 0.05f, 0.05f), new Vector3(0.42f, 0.1f, 0.36f), Palette.Ink, 0.03f);
			var screen = ShapeKit.Group(till, "Screen", new Vector3(0f, 0.28f, 0.02f));
			screen.localRotation = Quaternion.Euler(18f, 0f, 0f);
			ShapeKit.Soft(screen, "Back", Vector3.zero, new Vector3(0.44f, 0.32f, 0.05f), Palette.Cream, 0.02f);
			ShapeKit.Soft(till, "CardReader", new Vector3(-0.34f, 0.05f, -0.12f), new Vector3(0.12f, 0.08f, 0.2f), Palette.Muted, 0.02f);
		}

		static GameObject Machine(Transform parent, Vector3 position, float width, int groups, Color body, Color badge)
		{
			var machine = ShapeKit.Group(parent, "EspressoMachine", position, 0f, "equipment/espresso-machine-" + groups);
			ShapeKit.Soft(machine, "Body", new Vector3(0f, 0.34f, 0f), new Vector3(width, 0.5f, 0.5f), body, 0.08f, 0.5f);
			ShapeKit.Soft(machine, "Top", new Vector3(0f, 0.62f, 0f), new Vector3(width - 0.05f, 0.08f, 0.48f), Palette.Steel, 0.03f, 0.6f);
			ShapeKit.Soft(machine, "Tray", new Vector3(0f, 0.05f, 0.05f), new Vector3(width - 0.05f, 0.1f, 0.6f), Palette.Steel, 0.03f, 0.6f);
			var cups = groups + 2;
			for (var i = 0; i < cups; i++) ShapeKit.Round(machine, "Cup", new Vector3(((i + 0.5f) / cups - 0.5f) * (width - 0.15f), 0.72f, 0f), 0.13f, 0.11f, Palette.Cream);
			for (var i = 0; i < groups; i++) ShapeKit.Round(machine, "Group", new Vector3(((i + 0.5f) / groups - 0.5f) * (width - 0.2f), 0.2f, 0.28f), 0.14f, 0.08f, Palette.Ink, 0.6f);
			ShapeKit.Ball(machine, "Badge", new Vector3(0f, 0.36f, -0.25f), new Vector3(0.2f, 0.2f, 0.04f), badge);
			return machine.gameObject;
		}

		static GameObject BrokenSign(Transform parent, Vector3 position)
		{
			var broken = ShapeKit.Group(parent, "Broken", position + new Vector3(0f, 0.8f, 0f), 0f, "props/broken-sign");
			ShapeKit.Soft(broken, "Plate", new Vector3(0f, -0.42f, -0.3f), new Vector3(0.7f, 0.26f, 0.03f), Palette.Danger, 0.02f);
			Sign(broken, "BROKEN", new Vector3(0f, -0.42f, -0.325f), 0.019f, Palette.Cream);
			var puffs = new Transform[4];
			for (var i = 0; i < puffs.Length; i++) puffs[i] = ShapeKit.Ball(broken, "Puff", new Vector3(0f, i * 0.2f, 0f), Vector3.one * 0.2f, Palette.Steel).transform;
			broken.gameObject.AddComponent<Smoke>().Puffs = puffs;
			broken.gameObject.SetActive(false);
			return broken.gameObject;
		}

		static void Grinder(Transform parent, Vector3 position)
		{
			var grinder = ShapeKit.Group(parent, "Grinder", position, 0f, "equipment/grinder");
			ShapeKit.Soft(grinder, "Body", new Vector3(0f, 0.18f, 0f), new Vector3(0.24f, 0.36f, 0.28f), Palette.Ink, 0.04f);
			ShapeKit.Round(grinder, "Beans", new Vector3(0f, 0.47f, 0f), 0.22f, 0.22f, InteriorLook.Cozy.Trim, 0.5f);
		}

		static void CupStack(Transform parent, Vector3 position)
		{
			var stack = ShapeKit.Group(parent, "CupsToGo", position, 0f, "props/cups-to-go");
			for (var i = 0; i < 2; i++)
			{
				ShapeKit.Round(stack, "Cups", new Vector3(i * 0.2f, 0.2f - i * 0.05f, 0f), 0.15f, 0.4f - i * 0.1f, Palette.Cream);
				ShapeKit.Round(stack, "Band", new Vector3(i * 0.2f, 0.12f, 0f), 0.155f, 0.08f, Palette.Brand);
			}
		}

		static void Display(Transform parent, Vector3 position, InteriorLook look)
		{
			var display = ShapeKit.Group(parent, "CakeDisplay", position, 0f, "equipment/cake-display");
			ShapeKit.Soft(display, "Base", new Vector3(0f, 0.04f, 0f), new Vector3(1.7f, 0.08f, 0.62f), look.Trim, 0.02f);
			ShapeKit.Soft(display, "Shelf", new Vector3(0f, 0.3f, 0.06f), new Vector3(1.6f, 0.03f, 0.4f), Palette.Cream, 0.01f);
			ShapeKit.Soft(display, "Top", new Vector3(0f, 0.55f, 0.03f), new Vector3(1.7f, 0.05f, 0.5f), look.Trim, 0.02f);
			foreach (var x in new[] { -0.82f, 0.82f }) ShapeKit.Soft(display, "Side", new Vector3(x, 0.3f, 0.03f), new Vector3(0.04f, 0.5f, 0.5f), look.Trim, 0.01f);
			var cakes = new[] { Palette.Terracotta, Palette.Amber, Palette.Tops[2], InteriorLook.Cozy.Trim, Palette.Tops[5] };
			for (var row = 0; row < 2; row++)
				for (var i = 0; i < 5; i++)
				{
					var at = new Vector3(-0.62f + i * 0.31f, row == 0 ? 0.13f : 0.36f, row == 0 ? -0.08f : 0f);
					var cake = ShapeKit.Group(display, "Dessert", at);
					ShapeKit.Round(cake, "Cake", Vector3.zero, 0.22f, 0.1f, cakes[(i + row * 2) % cakes.Length]);
					ShapeKit.Ball(cake, "Cherry", new Vector3(0f, 0.07f, 0f), Vector3.one * 0.07f, i % 2 == 0 ? Palette.Cream : Palette.Danger);
				}
		}

		/// <summary>What disappears from the display when desserts are sold out.</summary>
		static GameObject[] Cakes(Transform shop)
		{
			var cakes = new List<GameObject>();
			foreach (var part in shop.GetComponentsInChildren<Transform>(true))
				if (part.name == "Dessert") cakes.Add(part.gameObject);
			return cakes.ToArray();
		}

		static Transform[] Tables(Transform shop, InteriorLook look)
		{
			var seats = new List<Transform>();
			foreach (var place in look.Tables)
			{
				var table = ShapeKit.Group(shop, "Table", new Vector3(-1.9f + place.x * 2.5f, 0f, place.y == 0 ? -1.35f : -3.45f), 0f, "furniture/table");
				if (look.RoundTables) ShapeKit.Round(table, "Top", new Vector3(0f, 0.74f, 0f), 0.86f, 0.06f, look.Wood, 0.35f);
				else ShapeKit.Soft(table, "Top", new Vector3(0f, 0.74f, 0f), new Vector3(0.8f, 0.07f, 0.8f), look.Wood, 0.03f, 0.35f);
				ShapeKit.Round(table, "Leg", new Vector3(0f, 0.37f, 0f), 0.1f, 0.72f, look.Trim == InteriorLook.Garden.Trim ? look.CounterTop : look.Trim);
				ShapeKit.Round(table, "Foot", new Vector3(0f, 0.03f, 0f), 0.5f, 0.05f, look.Trim == InteriorLook.Garden.Trim ? look.CounterTop : look.Trim);
				ShapeKit.Round(table, "Vase", new Vector3(0f, 0.85f, 0.12f), 0.09f, 0.16f, Palette.Cream);
				ShapeKit.Ball(table, "Flower", new Vector3(0f, 0.98f, 0.12f), Vector3.one * 0.13f, (place.x + place.y) % 2 == 0 ? Palette.Amber : Palette.Terracotta);
				foreach (var side in new[] { -1f, 1f })
				{
					var chair = ShapeKit.Group(table, "Chair", new Vector3(side * 0.76f, 0f, 0f), -side * 90f, "furniture/chair");
					ShapeKit.Soft(chair, "Seat", new Vector3(0f, 0.44f, 0f), new Vector3(0.46f, 0.08f, 0.46f), look.Chair, 0.04f);
					ShapeKit.Soft(chair, "Back", new Vector3(0f, 0.72f, -0.21f), new Vector3(0.44f, 0.46f, 0.07f), look.Chair, 0.035f);
					foreach (var x in new[] { -0.17f, 0.17f })
						foreach (var z in new[] { -0.17f, 0.17f }) ShapeKit.Round(chair, "Leg", new Vector3(x, 0.21f, z), 0.045f, 0.42f, look.Wood);
					var seat = new GameObject("Seat").transform;
					seat.SetParent(chair, false);
					seat.localPosition = new Vector3(0f, -0.06f, 0f);
					seats.Add(seat);
				}
			}
			return seats.ToArray();
		}

		static Light[] Lamps(Transform shop, InteriorLook look)
		{
			var lights = new List<Light>();
			var places = new[] { new Vector3(-0.6f, 2.35f, -2.3f), new Vector3(3.2f, 2.35f, -2.3f), new Vector3(2.2f, 2.35f, 2.2f) };
			foreach (var place in places)
			{
				var lamp = ShapeKit.Group(shop, "Pendant", place, 0f, "lighting/pendant");
				ShapeKit.Round(lamp, "Cord", new Vector3(0f, 0.55f, 0f), 0.025f, 0.8f, Palette.Ink);
				if (look.RoundTables) ShapeKit.Ball(lamp, "Shade", new Vector3(0f, 0.12f, 0f), new Vector3(0.52f, 0.34f, 0.52f), look.LampShade);
				else ShapeKit.Round(lamp, "Shade", new Vector3(0f, 0.12f, 0f), 0.6f, 0.2f, look.LampShade);
				GrayboxBuilder.Prim(PrimitiveType.Sphere, "Bulb", lamp, new Vector3(0f, -0.05f, 0f), Vector3.one * 0.2f, ShapeKit.Glow(Palette.Lamp, 1.6f));
				var light = new GameObject("Light").AddComponent<Light>();
				light.transform.SetParent(lamp, false);
				light.transform.localPosition = new Vector3(0f, -0.25f, 0f);
				light.type = LightType.Point;
				light.color = Palette.Lamp;
				light.range = 6.5f;
				light.intensity = 0.6f;
				light.shadows = LightShadows.None;
				lights.Add(light);
			}
			return lights.ToArray();
		}

		static GameObject[] Desks(Transform shop, InteriorLook look)
		{
			var desks = new List<GameObject>();
			foreach (var place in ShopPlaces.Desks)
			{
				var desk = ShapeKit.Group(shop, "Desk", place + new Vector3(0f, 0f, -0.62f), 0f, "furniture/desk");
				ShapeKit.Soft(desk, "Top", new Vector3(0f, 0.92f, 0f), new Vector3(1.2f, 0.07f, 0.56f), look.Wood, 0.03f);
				foreach (var x in new[] { -0.52f, 0.52f }) ShapeKit.Soft(desk, "Side", new Vector3(x, 0.45f, 0f), new Vector3(0.07f, 0.9f, 0.5f), look.CounterFront, 0.02f);
				ShapeKit.Soft(desk, "LaptopBase", new Vector3(0f, 0.97f, 0.04f), new Vector3(0.44f, 0.03f, 0.28f), Palette.Steel, 0.01f);
				var lid = ShapeKit.Soft(desk, "LaptopLid", new Vector3(0f, 1.11f, -0.13f), new Vector3(0.44f, 0.28f, 0.03f), Palette.Steel, 0.01f);
				lid.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
				ShapeKit.Soft(desk, "Papers", new Vector3(0.42f, 0.98f, 0.04f), new Vector3(0.22f, 0.06f, 0.3f), Palette.Cream, 0.01f);
				desk.gameObject.SetActive(false);
				desks.Add(desk.gameObject);
			}
			return desks.ToArray();
		}

		static void Decorate(Transform shop, InteriorLook look)
		{
			var plants = new[]
			{
				new Vector3(6.4f, 0f, -4.4f), new Vector3(-6.5f, 0f, -4.4f), new Vector3(6.45f, 0f, 0.4f), new Vector3(-6.5f, 0f, 0.9f), new Vector3(-3.1f, 0f, -4.5f),
				new Vector3(-6.5f, 0f, -0.9f), new Vector3(1.85f, 0f, -4.5f), new Vector3(4.35f, 0f, -4.5f), new Vector3(-0.65f, 0f, -4.5f),
			};
			for (var i = 0; i < Mathf.Min(look.Plants, plants.Length); i++) Plant(shop, plants[i], 0.85f + i % 3 * 0.18f, i * 37f);

			ShapeKit.Soft(shop, "SignBoard", new Vector3(-4.4f, 2.35f, D - 0.07f), new Vector3(3.6f, 0.82f, 0.12f), look.CounterFront == InteriorLook.Garden.CounterFront ? Palette.Brand : look.CounterFront, 0.05f);
			Sign(shop, "COFFEE SHOP", new Vector3(-4.4f, 2.35f, D - 0.15f), 0.068f, Palette.Amber);

			if (look == InteriorLook.Cozy)
			{
				ShapeKit.Round(shop, "Rug", new Vector3(5.55f, 0.02f, -2.3f), 2.2f, 0.02f, Palette.Terracotta);
				ShapeKit.Round(shop, "RugInner", new Vector3(5.55f, 0.027f, -2.3f), 1.7f, 0.02f, Palette.Oat);
				Bookshelf(shop, new Vector3(6.72f, 0f, -1.7f), look);
				Pictures(shop, look);
			}
			else if (look == InteriorLook.Loft)
			{
				// Beams and pipes make it a loft.
				ShapeKit.Soft(shop, "Beam", new Vector3(0f, WallHeight - 0.1f, D - 0.2f), new Vector3(W * 2f, 0.2f, 0.24f), look.Trim, 0.03f);
				ShapeKit.Soft(shop, "BeamSide", new Vector3(W - 0.2f, WallHeight - 0.1f, 0f), new Vector3(0.24f, 0.2f, D * 2f), look.Trim, 0.03f);
				ShapeKit.Soft(shop, "BarTop", new Vector3(6.55f, 1.04f, -2.2f), new Vector3(0.5f, 0.07f, 3.4f), look.Wood, 0.03f);
				ShapeKit.Soft(shop, "BarLeg", new Vector3(6.6f, 0.5f, -3.75f), new Vector3(0.3f, 1f, 0.07f), look.Trim, 0.02f);
				ShapeKit.Soft(shop, "BarLeg", new Vector3(6.6f, 0.5f, -0.65f), new Vector3(0.3f, 1f, 0.07f), look.Trim, 0.02f);
				for (var i = 0; i < 4; i++)
				{
					var stool = ShapeKit.Group(shop, "Stool", new Vector3(5.95f, 0f, -3.45f + i * 0.82f), 0f, "furniture/stool");
					ShapeKit.Round(stool, "Seat", new Vector3(0f, 0.72f, 0f), 0.38f, 0.08f, Palette.Terracotta);
					ShapeKit.Round(stool, "Leg", new Vector3(0f, 0.36f, 0f), 0.07f, 0.7f, look.Trim);
					ShapeKit.Round(stool, "Foot", new Vector3(0f, 0.03f, 0f), 0.36f, 0.05f, look.Trim);
				}
			}
			else
			{
				// Greenery along the walls.
				for (var i = 0; i < 9; i++) Hanging(shop, new Vector3(W - 0.16f, 2.85f, -4.4f + i * 0.62f), i);
				// Left and right of the sign, never over it.
				foreach (var x in new[] { -6.75f, -2.3f, -1.75f }) Hanging(shop, new Vector3(x, 2.95f, D - 0.18f), 1);
			}
		}

		static void Plant(Transform parent, Vector3 position, float size, float yaw)
		{
			var plant = ShapeKit.Group(parent, "Plant", position, yaw, "props/plant");
			plant.localScale = Vector3.one * size;
			ShapeKit.Round(plant, "Pot", new Vector3(0f, 0.2f, 0f), 0.42f, 0.4f, Palette.Terracotta);
			for (var i = 0; i < 7; i++)
			{
				var leaf = ShapeKit.Ball(plant, "Leaf", Vector3.zero, new Vector3(0.2f, 0.85f, 0.07f), i % 2 == 0 ? Palette.Leaf : Palette.LeafDark);
				leaf.transform.localRotation = Quaternion.Euler(0f, i * 51f, 0f) * Quaternion.Euler(20f + i % 3 * 12f, 0f, 0f);
				leaf.transform.localPosition = new Vector3(0f, 0.4f, 0f) + leaf.transform.localRotation * new Vector3(0f, 0.4f, 0f);
			}
		}

		static void Hanging(Transform parent, Vector3 position, int number)
		{
			var vine = ShapeKit.Group(parent, "HangingPlant", position, 0f, "props/hanging-plant");
			for (var i = 0; i < 2 + number % 3; i++) ShapeKit.Ball(vine, "Leaves", new Vector3(0f, -i * 0.24f, 0f), Vector3.one * (0.42f - i * 0.07f), (i + number) % 2 == 0 ? Palette.Leaf : Palette.LeafDark);
		}

		static void Bookshelf(Transform parent, Vector3 position, InteriorLook look)
		{
			var shelf = ShapeKit.Group(parent, "Bookshelf", position, 0f, "furniture/bookshelf");
			for (var row = 0; row < 3; row++)
			{
				ShapeKit.Soft(shelf, "Board", new Vector3(0f, 0.1f + row * 0.42f, 0f), new Vector3(0.36f, 0.05f, 1.6f), look.Wood, 0.02f);
				if (row == 2) break;
				for (var i = 0; i < 9; i++) ShapeKit.Soft(shelf, "Book", new Vector3(0f, 0.27f + row * 0.42f, -0.66f + i * 0.165f), new Vector3(0.24f, 0.26f + i % 3 * 0.03f, 0.09f), Palette.Tops[(i + row * 2) % Palette.Tops.Length], 0.01f);
			}
			foreach (var z in new[] { -0.8f, 0.8f }) ShapeKit.Soft(shelf, "Side", new Vector3(0f, 0.5f, z), new Vector3(0.36f, 1f, 0.05f), look.Wood, 0.02f);
		}

		static void Pictures(Transform parent, InteriorLook look)
		{
			for (var i = 0; i < 3; i++)
			{
				var picture = ShapeKit.Group(parent, "Picture", new Vector3(W - 0.05f, 2f, 1.6f + i * 0.95f), 0f, "props/picture");
				ShapeKit.Soft(picture, "Frame", Vector3.zero, new Vector3(0.08f, 0.8f, 0.64f), look.Trim, 0.02f);
				ShapeKit.Soft(picture, "Paper", new Vector3(-0.03f, 0f, 0f), new Vector3(0.05f, 0.66f, 0.5f), Palette.Cream, 0.01f);
				ShapeKit.Ball(picture, "Art", new Vector3(-0.05f, 0f, 0f), new Vector3(0.04f, 0.32f, 0.32f), i == 0 ? Palette.Terracotta : i == 1 ? Palette.Amber : Palette.Brand);
			}
		}

		// ---- People, camera, light ----

		static PersonView BuildPerson()
		{
			var root = new GameObject("Person");
			var view = root.AddComponent<PersonView>();
			view.Body = ShapeKit.Group(root.transform, "Body");
			var top = Palette.Tops[0];
			var skin = Palette.Skin[0];
			var hair = Palette.Hair[0];
			var trousers = Palette.Trousers[0];

			var torso = ShapeKit.Soft(view.Body, "Torso", new Vector3(0f, 0.86f, 0f), new Vector3(0.46f, 0.56f, 0.3f), top, 0.13f);
			view.Head = ShapeKit.Group(view.Body, "Head", new Vector3(0f, 1.36f, 0f));
			var face = ShapeKit.Ball(view.Head, "Face", Vector3.zero, new Vector3(0.4f, 0.42f, 0.4f), skin);
			var crown = ShapeKit.Ball(view.Head, "Hair", new Vector3(0f, 0.06f, -0.035f), new Vector3(0.44f, 0.42f, 0.42f), hair);
			var bun = ShapeKit.Ball(view.Head, "Bun", new Vector3(0f, 0.12f, -0.22f), Vector3.one * 0.17f, hair);
			foreach (var x in new[] { -0.075f, 0.075f }) ShapeKit.Ball(view.Head, "Eye", new Vector3(x, -0.01f, 0.187f), new Vector3(0.045f, 0.06f, 0.03f), Palette.Ink);
			var nose = ShapeKit.Ball(view.Head, "Nose", new Vector3(0f, -0.05f, 0.205f), Vector3.one * 0.06f, skin);

			view.Cap = ShapeKit.Group(view.Head, "Cap").gameObject;
			var capTop = ShapeKit.Ball(view.Cap.transform, "Top", new Vector3(0f, 0.13f, -0.01f), new Vector3(0.46f, 0.3f, 0.46f), Palette.Brand);
			var peak = ShapeKit.Soft(view.Cap.transform, "Peak", new Vector3(0f, 0.13f, 0.24f), new Vector3(0.3f, 0.035f, 0.18f), Palette.Brand, 0.015f);

			view.Apron = ShapeKit.Group(view.Body, "Apron").gameObject;
			var bib = ShapeKit.Soft(view.Apron.transform, "Bib", new Vector3(0f, 0.86f, 0.14f), new Vector3(0.32f, 0.46f, 0.05f), Palette.Brand, 0.02f);
			var skirt = ShapeKit.Soft(view.Apron.transform, "Skirt", new Vector3(0f, 0.56f, 0.13f), new Vector3(0.42f, 0.3f, 0.06f), Palette.Brand, 0.025f);

			view.LeftLeg = Limb(view.Body, "LeftLeg", new Vector3(-0.115f, 0.62f, 0f), 0.52f, 0.17f, trousers, out var leftLeg);
			view.RightLeg = Limb(view.Body, "RightLeg", new Vector3(0.115f, 0.62f, 0f), 0.52f, 0.17f, trousers, out var rightLeg);
			foreach (var leg in new[] { view.LeftLeg, view.RightLeg }) ShapeKit.Soft(leg, "Shoe", new Vector3(0f, -0.57f, 0.04f), new Vector3(0.16f, 0.1f, 0.27f), Palette.Ink, 0.045f);
			view.LeftArm = Limb(view.Body, "LeftArm", new Vector3(-0.29f, 1.06f, 0f), 0.38f, 0.125f, top, out var leftArm);
			view.RightArm = Limb(view.Body, "RightArm", new Vector3(0.29f, 1.06f, 0f), 0.38f, 0.125f, top, out var rightArm);
			var leftHand = ShapeKit.Ball(view.LeftArm, "Hand", new Vector3(0f, -0.42f, 0f), Vector3.one * 0.13f, skin);
			var rightHand = ShapeKit.Ball(view.RightArm, "Hand", new Vector3(0f, -0.42f, 0f), Vector3.one * 0.13f, skin);

			view.Cup = ShapeKit.Group(view.RightArm, "Cup", new Vector3(0f, -0.48f, 0.05f)).gameObject;
			// The arm is held forward, so the cup is turned back to stand upright.
			view.Cup.transform.localRotation = Quaternion.Euler(62f, 0f, 0f);
			ShapeKit.Round(view.Cup.transform, "Paper", new Vector3(0f, 0.04f, 0f), 0.12f, 0.19f, Palette.Cream);
			ShapeKit.Round(view.Cup.transform, "Band", new Vector3(0f, 0.03f, 0f), 0.127f, 0.07f, Palette.Brand);
			ShapeKit.Round(view.Cup.transform, "Lid", new Vector3(0f, 0.145f, 0f), 0.13f, 0.025f, Palette.Ink);

			view.SkinParts = Renderers(face, nose, leftHand, rightHand);
			view.HairParts = Renderers(crown, bun);
			view.TopParts = Renderers(torso, leftArm, rightArm);
			view.TrouserParts = Renderers(leftLeg, rightLeg);
			view.ApronParts = Renderers(bib, skirt, capTop, peak);

			var prefab = PrefabUtility.SaveAsPrefabAsset(root, ShapeKit.Folder + "/Person.prefab");
			Object.DestroyImmediate(root);
			return prefab.GetComponent<PersonView>();
		}

		static Transform Limb(Transform parent, string name, Vector3 joint, float length, float width, Color colour, out GameObject shape)
		{
			var limb = ShapeKit.Group(parent, name, joint);
			shape = ShapeKit.Soft(limb, "Shape", new Vector3(0f, -length / 2f, 0f), new Vector3(width, length + width * 0.5f, width), colour, width * 0.45f);
			return limb;
		}

		static Renderer[] Renderers(params GameObject[] shapes)
		{
			var list = new Renderer[shapes.Length];
			for (var i = 0; i < shapes.Length; i++) list[i] = shapes[i].GetComponent<Renderer>();
			return list;
		}

		static Camera BuildCamera()
		{
			var holder = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
			var lens = holder.GetComponent<Camera>();
			lens.fieldOfView = 26f;
			lens.nearClipPlane = 1f;
			lens.farClipPlane = 120f;
			lens.clearFlags = CameraClearFlags.SolidColor;
			lens.backgroundColor = Palette.MorningSky;
			lens.allowHDR = true;
			var data = lens.GetUniversalAdditionalCameraData();
			data.renderPostProcessing = true;
			data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

			// The free view of a management game, turned to a corner so the shop reads like a dollhouse.
			var overhead = holder.AddComponent<OverheadCamera>();
			overhead.Pitch = 40f;
			overhead.Yaw = 38f;
			overhead.Distance = 31f;
			overhead.MinDistance = 11f;
			overhead.MaxDistance = 42f;
			overhead.Focus = new Vector3(0.6f, 0f, -0.2f);
			overhead.Bounds = new Rect(-9f, -8f, 18f, 14f);
			overhead.EdgePan = false;
			overhead.PanSpeed = 16f;
			overhead.ZoomStep = 2.5f;
			return lens;
		}

		static Light BuildSun()
		{
			var sun = new GameObject("Sun").AddComponent<Light>();
			sun.type = LightType.Directional;
			sun.color = Palette.Sun;
			sun.intensity = 1.35f;
			sun.shadows = LightShadows.Soft;
			sun.shadowStrength = 0.72f;
			sun.transform.rotation = Quaternion.Euler(50f, -20f, 0f);
			RenderSettings.sun = sun;
			RenderSettings.skybox = null;
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = Palette.ShadeDay;
			RenderSettings.ambientEquatorColor = Palette.Oat;
			RenderSettings.ambientGroundColor = Palette.Bounce;
			RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
			RenderSettings.reflectionIntensity = 0f;
			RenderSettings.fog = false;

			foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
			{
				var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
				// The camera stands about 30 m away: the default distance would cut the shadows off.
				pipeline.shadowDistance = 60f;
				pipeline.shadowCascadeCount = 1;
				pipeline.supportsHDR = true;
				EditorUtility.SetDirty(pipeline);
			}
			return sun;
		}

		static void BuildVolume()
		{
			const string path = ShapeKit.Folder + "/ShopLook.asset";
			AssetDatabase.DeleteAsset(path);
			var profile = ScriptableObject.CreateInstance<VolumeProfile>();
			AssetDatabase.CreateAsset(profile, path);
			Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
			var bloom = Add<Bloom>(profile);
			bloom.intensity.Override(0.3f);
			bloom.threshold.Override(1.1f);
			Add<Vignette>(profile).intensity.Override(0.2f);
			var colours = Add<ColorAdjustments>(profile);
			colours.saturation.Override(10f);
			colours.contrast.Override(8f);
			colours.postExposure.Override(0.12f);
			EditorUtility.SetDirty(profile);

			var volume = new GameObject("Look").AddComponent<Volume>();
			volume.isGlobal = true;
			volume.sharedProfile = profile;
		}

		static T Add<T>(VolumeProfile profile) where T : VolumeComponent
		{
			var component = profile.Add<T>();
			component.name = typeof(T).Name;
			AssetDatabase.AddObjectToAsset(component, profile);
			return component;
		}
	}
}

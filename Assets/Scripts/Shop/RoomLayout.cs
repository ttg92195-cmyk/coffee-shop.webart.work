using System.Collections.Generic;
using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Makes a shop of a room from VRoom: seats, lamps, places to work at, goods on the shelf and cakes in the display. Small
	/// things that only the game has (cups, the kettle, stock) are copied from an interior of the scene.
	/// </summary>
	public sealed class RoomLayout
	{
		readonly VRoomRoom _room;
		readonly RoomPlan _plan;
		readonly Transform _shop, _work, _copies;
		readonly List<WorkSpot> _spots = new List<WorkSpot>();
		readonly List<(Vector2 At, float Radius)> _used = new List<(Vector2, float)>();

		RoomLayout(VRoomRoom room, ShopLayout shop, ShopLayout copies)
		{
			_room = room;
			_shop = shop.transform;
			_copies = copies.transform;
			_plan = new RoomPlan(room);
			_work = new GameObject("Work").transform;
			_work.SetParent(_shop, false);
			shop.Plan = _plan;
			shop.VRoom = room;
		}

		/// <summary>Fills <paramref name="shop"/> and returns what the rules need to know. The furniture is loaded already.</summary>
		public static RoomInterior Fill(ShopLayout shop, VRoomRoom room, ShopLayout copies)
		{
			var layout = new RoomLayout(room, shop, copies);
			layout.Guests(shop);
			layout.Counter(shop);
			layout.Kitchen();
			layout.Stock(shop);
			layout.Rest();
			layout.Blocks();
			shop.Spots = layout._spots.ToArray();
			return layout.Facts(shop);
		}

		RoomInterior Facts(ShopLayout shop)
		{
			var decor = 0;
			foreach (var thing in _room.Things)
				if (RoomTags.Of(thing.Model) == null) decor++;
			var project = _room.Project;
			var name = string.IsNullOrWhiteSpace(project.Name) ? RoomInterior.SoftwareOf(shop.InteriorId).Name : project.Name.Trim();
			var facts = new RoomInterior
			{
				Id = shop.InteriorId, Name = name.Length > 40 ? name.Substring(0, 40) : name, Look = "", Revision = project.Revision, Seats = shop.Seats.Length, Decor = decor,
				HasTill = _plan.HasTill, HasMachine = _plan.HasMachine, HasStock = shop.Beans.Length > 0, HasWorktop = _plan.Reachable(RoomTags.Worktop).Count > 0,
				Desks = _plan.Reachable(RoomTags.Desk).Count,
			};
			facts.Rate(VRoomGeometry.Area(project));
			return facts;
		}

		// ---- Tools ----

		static Vector2 Flat(Vector3 place) => new Vector2(place.x, place.z);
		static Vector3 Up(Vector2 place, float y) => new Vector3(place.x, y, place.y);

		WorkSpot Spot(Spot id, Vector3 at, Vector2 stand, float reach = 1.05f, int index = 0)
		{
			var spot = new GameObject("Spot " + id + (index > 0 ? " " + index : "")).AddComponent<WorkSpot>();
			spot.transform.SetParent(_work, false);
			spot.transform.position = at;
			spot.Id = id;
			spot.Index = index;
			spot.Stand = Up(stand, 0f);
			spot.Reach = reach;
			_spots.Add(spot);
			return spot;
		}

		/// <summary>A place to work at without a thing for it: in front of somebody who stands there.</summary>
		void Spot(Spot id, Stand stand, float reach = 1.05f)
		{
			var look = Quaternion.Euler(0f, stand.Yaw, 0f) * Vector3.forward;
			Spot(id, stand.At + look * 0.6f + Vector3.up * 1.1f, Flat(stand.At), reach);
		}

		static Transform Find(Transform parent, string name)
		{
			foreach (var child in parent.GetComponentsInChildren<Transform>(true))
				if (child.name == name) return child;
			return null;
		}

		/// <summary>A copy of a small thing of the game. Its back is where the back of <paramref name="yaw"/> is.</summary>
		GameObject Copy(string name, Vector3 at, float yaw, float size = 1f)
		{
			var source = Find(_copies, name);
			if (source == null) return null;
			var copy = Object.Instantiate(source.gameObject, _work);
			copy.name = name;
			// Things of the game are made with their front to the street.
			copy.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw + 180f, 0f));
			copy.transform.localScale = Vector3.one * size;
			copy.SetActive(true);
			return copy;
		}

		/// <summary>The piece this place is on, when it is free: the counter or a worktop under it, and nothing else there.</summary>
		VRoomThing FreeTop(Vector2 at, float radius)
		{
			foreach (var (place, reach) in _used)
				if ((place - at).magnitude < radius + reach) return null;
			VRoomThing under = null;
			foreach (var thing in _room.Things)
			{
				var tag = RoomTags.Of(thing.Model);
				var local = Local(thing, at);
				var inside = Mathf.Abs(local.x) < thing.Size.x / 2f && Mathf.Abs(local.y) < thing.Size.z / 2f;
				if (tag == RoomTags.Counter || tag == RoomTags.Worktop)
				{
					if (inside) under = thing;
				}
				else if (thing.Top > 0.95f && thing.Piece.Y < 1.6f && Mathf.Abs(local.x) < thing.Size.x / 2f + radius && Mathf.Abs(local.y) < thing.Size.z / 2f + radius) return null;
			}
			return under;
		}

		static Vector2 Local(VRoomThing thing, Vector2 at)
		{
			var d = at - thing.Floor;
			var right = new Vector2(thing.Front.y, -thing.Front.x);
			return new Vector2(Vector2.Dot(d, right), Vector2.Dot(d, thing.Front));
		}

		static Vector2 Right(VRoomThing thing) => new Vector2(thing.Front.y, -thing.Front.x);

		/// <summary>Free counter next to a thing: first on the side towards <paramref name="towards"/>.</summary>
		bool Beside(VRoomThing thing, Vector2 towards, float radius, out Vector3 at)
		{
			var side = Vector2.Dot(towards - thing.Floor, Right(thing)) >= 0f ? 1f : -1f;
			for (var step = 0.02f; step < 0.5f; step += 0.08f)
				foreach (var way in new[] { side, -side })
				{
					var place = thing.Floor + Right(thing) * way * (thing.Size.x / 2f + radius + step);
					var top = FreeTop(place, radius);
					if (top == null) continue;
					_used.Add((place, radius));
					at = Up(place, top.Top);
					return true;
				}
			at = default;
			return false;
		}

		// ---- The room of the guests ----

		void Guests(ShopLayout shop)
		{
			var tables = new GameObject("Tables").transform;
			tables.SetParent(_shop, false);
			shop.Tables = tables.gameObject;
			var seats = new List<Transform>();
			foreach (var thing in _room.Things)
			{
				var tag = RoomTags.Of(thing.Model);
				if (tag != RoomTags.Table && tag != RoomTags.Seat && tag != RoomTags.Sofa) continue;
				thing.Root.SetParent(tables, true);
				if (tag == RoomTags.Table) continue;
				foreach (var x in tag == RoomTags.Sofa ? new[] { -0.35f, 0.35f } : new[] { 0f })
				{
					var place = thing.Floor + Right(thing) * x;
					if (_plan.BesideSeat(place, thing.Front) == null) continue;
					var height = 0.48f;
					foreach (var level in thing.Levels(x, 0.03f))
						if (level > 0.3f && level < 0.8f) { height = level; break; }
					var seat = new GameObject("Seat").transform;
					seat.SetParent(tables, false);
					// A person of the game sits right on a seat of 0.48 m when it is 0.06 m lower.
					seat.position = Up(place, thing.Piece.Y + height - 0.54f);
					seat.rotation = Quaternion.Euler(0f, thing.Piece.Angle, 0f);
					seats.Add(seat);
				}
			}
			shop.Seats = seats.ToArray();

			var all = _plan.All(RoomTags.Table).FindAll(table => (_plan.StandNear(table.Floor) - table.Floor).magnitude < Mathf.Max(table.Size.x, table.Size.z) / 2f + 0.8f);
			for (var i = 0; i < CleanerJob.Tables; i++)
			{
				if (all.Count == 0)
				{
					Spot(CoffeeShop.Spot.Table, _plan.Stains[i].At + Vector3.up * 0.8f, Flat(_plan.Stains[i].Stand), 1.35f, i);
					continue;
				}
				var table = all[i % all.Count];
				Spot(CoffeeShop.Spot.Table, Up(table.Floor, table.Top), _plan.StandNear(table.Floor), 1.35f, i);
			}

			// ---- Lamps ----
			var lamps = new List<Light>();
			foreach (var lamp in _plan.All(RoomTags.Lamp))
				if (lamps.Count < 6) lamps.Add(Lamp(new Vector3(lamp.Piece.X, Mathf.Max(1.6f, lamp.Piece.Y - 0.05f), lamp.Piece.Z)));
			if (lamps.Count == 0)
			{
				var area = _plan.Area;
				foreach (var part in new[] { 0.3f, 0.7f }) lamps.Add(Lamp(new Vector3(Mathf.Lerp(area.xMin, area.xMax, area.width > area.height ? part : 0.5f), 2.3f, Mathf.Lerp(area.yMin, area.yMax, area.width > area.height ? 0.5f : part))));
			}
			shop.Lamps = lamps.ToArray();
		}

		Light Lamp(Vector3 at)
		{
			var light = new GameObject("Lamp").AddComponent<Light>();
			light.transform.SetParent(_work, false);
			light.transform.position = at;
			light.type = LightType.Point;
			light.range = 6.5f;
			light.color = Palette.Lamp;
			light.shadows = LightShadows.None;
			return light;
		}

		// ---- The counter ----

		void Counter(ShopLayout shop)
		{
			var tills = _plan.Reachable(RoomTags.Till);
			var machines = _plan.Reachable(RoomTags.Machine);
			var cashier = _plan.Cashiers[0];
			var barista = _plan.Baristas[0];

			if (tills.Count > 0)
			{
				var till = tills[0];
				Spot(CoffeeShop.Spot.Till, Up(till.Floor, till.Piece.Y + till.Size.y * 0.7f), Flat(cashier.At));
				var near = machines.Count > 0 ? machines[0].Floor : till.Floor;
				if (Beside(till, near, 0.17f, out var tray))
				{
					Spot(CoffeeShop.Spot.HandOver, tray + Vector3.up * 0.06f, _plan.StandAt(till, Flat(tray)));
					// These lie in one group with the tools of the counter, with places of their own.
					foreach (var part in new[] { "HandOverTray", "HandOverMat" }) Copy(part, tray + Vector3.up * (part == "HandOverMat" ? 0.028f : 0.012f), till.Piece.Angle);
				}
				else Spot(CoffeeShop.Spot.HandOver, Up(till.Floor - till.Front * 0.1f, till.Piece.Y + 0.1f), Flat(cashier.At));
			}
			else
			{
				Spot(CoffeeShop.Spot.Till, cashier);
				Spot(CoffeeShop.Spot.HandOver, cashier);
			}

			if (machines.Count > 0)
			{
				var machine = machines[0];
				var (front, half) = (machine.Front * machine.Size.z * 0.35f, machine.Size.x * 0.3f);
				Spot(CoffeeShop.Spot.Machine, Up(machine.Floor + front, machine.Piece.Y + machine.Size.y * 0.5f), Flat(barista.At));
				Spot(CoffeeShop.Spot.Steamer, Up(machine.Floor + front + Right(machine) * half, machine.Piece.Y + machine.Size.y * 0.35f), Flat(barista.At));
				if (Beside(machine, machine.Floor + Right(machine), 0.14f, out var cups))
				{
					Copy("CupsToGo", cups, machine.Piece.Angle, 0.8f);
					Spot(CoffeeShop.Spot.Cups, cups + Vector3.up * 0.2f, _plan.StandAt(machine, Flat(cups)));
				}
				else Spot(CoffeeShop.Spot.Cups, Up(machine.Floor, machine.Top + 0.05f), Flat(barista.At));
				var broken = Copy("Broken", Up(machine.Floor, machine.Top + 0.15f), machine.Piece.Angle);
				if (broken != null)
				{
					broken.SetActive(false);
					shop.Broken = broken;
				}
			}
			else
				foreach (var id in new[] { CoffeeShop.Spot.Machine, CoffeeShop.Spot.Steamer, CoffeeShop.Spot.Cups }) Spot(id, barista);

			var grinders = _plan.Reachable(RoomTags.Grinder);
			if (grinders.Count > 0) Spot(CoffeeShop.Spot.Grinder, Up(grinders[0].Floor, grinders[0].Piece.Y + grinders[0].Size.y * 0.6f), _plan.InFront(grinders[0], 1f).Value);
			else if (machines.Count > 0) Spot(CoffeeShop.Spot.Grinder, Up(machines[0].Floor - Right(machines[0]) * machines[0].Size.x * 0.35f, machines[0].Piece.Y + machines[0].Size.y * 0.7f), Flat(barista.At));
			else Spot(CoffeeShop.Spot.Grinder, barista);

			var displays = _plan.All(RoomTags.Display);
			if (displays.Count == 0)
			{
				Spot(CoffeeShop.Spot.Display, cashier);
				return;
			}
			var display = displays[0];
			// The team takes a cake from behind, where the front of the glass is not.
			Spot(CoffeeShop.Spot.Display, Up(display.Floor, display.Piece.Y + display.Size.y * 0.75f), _plan.InFront(display, -1f) ?? _plan.InFront(display, 1f) ?? _plan.StandNear(display.Floor), 1.3f);
			shop.Cakes = Cakes(display);
		}

		/// <summary>Heights of the model where something of this height fits, from the best to reach down.</summary>
		static List<float> Shelves(VRoomThing thing, float height)
		{
			var levels = thing.Levels(0.01f, 0.01f);
			var good = new List<float>();
			for (var i = 0; i < levels.Count; i++)
			{
				var next = i + 1 < levels.Count ? levels[i + 1] : float.MaxValue;
				if (levels[i] > 0.03f && next - levels[i] > height && thing.Piece.Y + levels[i] < 1.7f) good.Add(levels[i]);
			}
			good.Reverse();
			return good;
		}

		const int CakesPerDisplay = 10;

		GameObject[] Cakes(VRoomThing display)
		{
			var source = Find(_copies, "CakeDisplay");
			var looks = new List<GameObject>();
			if (source != null)
				foreach (Transform child in source)
					if (child.name == "Dessert") looks.Add(child.gameObject);
			if (looks.Count == 0) return new GameObject[0];
			var levels = Shelves(display, 0.17f);
			// The top of the glass is not a place for cakes when there is one under it.
			if (levels.Count > 1 && levels[0] > display.Size.y - 0.08f) levels.RemoveAt(0);
			if (levels.Count == 0) levels.Add(display.Size.y);
			var rows = Mathf.Min(2, levels.Count);
			var perRow = CakesPerDisplay / 2;
			var cakes = new List<GameObject>();
			var gap = Mathf.Min(0.3f, (display.Size.x - 0.16f) / perRow);
			for (var i = 0; i < CakesPerDisplay; i++)
			{
				var row = i / perRow;
				var z = rows == 1 ? (row - 0.5f) * Mathf.Min(0.28f, display.Size.z * 0.4f) : 0f;
				var at = display.Floor + Right(display) * ((i % perRow - (perRow - 1) / 2f) * gap) + display.Front * z;
				var cake = Object.Instantiate(looks[i % looks.Count], _work);
				var size = Mathf.Min(1f, gap / 0.24f);
				cake.transform.position = Up(at, display.Piece.Y + levels[Mathf.Min(row, rows - 1)] + 0.05f * size);
				cake.transform.localScale = Vector3.one * size;
				cakes.Add(cake);
			}
			return cakes.ToArray();
		}

		// ---- The kitchen ----

		void Kitchen()
		{
			var cook = _plan.PastryCook;
			var ovens = _plan.Reachable(RoomTags.Oven);
			if (ovens.Count > 0)
			{
				Spot(CoffeeShop.Spot.Oven, Up(ovens[0].Floor + ovens[0].Front * ovens[0].Size.z * 0.4f, ovens[0].Piece.Y + ovens[0].Size.y * 0.5f), _plan.InFront(ovens[0], 1f).Value);
			}
			else Spot(CoffeeShop.Spot.Oven, cook);

			var places = new List<(VRoomThing Top, Vector2 At)>();
			foreach (var top in _plan.Reachable(RoomTags.Worktop))
				for (var x = -top.Size.x / 2f + 0.16f; x <= top.Size.x / 2f - 0.14f; x += 0.28f)
				{
					var at = top.Floor + Right(top) * x;
					if (FreeTop(at, 0.1f) != null) places.Add((top, at));
				}
			var things = new[] { CoffeeShop.Spot.Bowl, CoffeeShop.Spot.Flour, CoffeeShop.Spot.Eggs, CoffeeShop.Spot.Butter, CoffeeShop.Spot.Sugar, CoffeeShop.Spot.Kettle, CoffeeShop.Spot.Pastries, CoffeeShop.Spot.Cake, CoffeeShop.Spot.Cream, CoffeeShop.Spot.IceCream };
			for (var i = 0; i < things.Length; i++)
			{
				if (i < places.Count)
				{
					var (top, at) = places[i];
					Copy(things[i].ToString(), Up(at, top.Top), top.Piece.Angle, things[i] == CoffeeShop.Spot.Bowl ? 0.8f : 1f);
					Spot(things[i], Up(at, top.Top + 0.12f), _plan.StandAt(top, at));
				}
				// Tea is also made without a kitchen.
				else Spot(things[i], things[i] == CoffeeShop.Spot.Kettle ? _plan.Baristas[0] : cook);
			}
		}

		// ---- The stock ----

		void Stock(ShopLayout shop)
		{
			var shelves = _plan.Reachable(RoomTags.Stock);
			var ids = new[] { CoffeeShop.Spot.Beans, CoffeeShop.Spot.Milk, CoffeeShop.Spot.CupStock };
			if (shelves.Count == 0)
			{
				foreach (var id in ids) Spot(id, new Stand(Up(_plan.StandNear(Flat(_plan.PastryCook.At)), 0f), _plan.PastryCook.Yaw));
				return;
			}
			var shelf = shelves[0];
			var from = Find(_copies, "StockShelf");
			var looks = new List<GameObject>();
			if (from != null)
				foreach (Transform child in from)
					if (child.name == "Stock") looks.Add(child.gameObject);
			var most = PurchasingJob.MostOnShelf;
			if (looks.Count < most * 3) return;
			var levels = Shelves(shelf, 0.3f);
			if (levels.Count == 0) levels.Add(shelf.Size.y);
			// One kind on each board when there are three; else side by side.
			var boards = levels.Count >= 3;
			for (var kind = 0; kind < 3; kind++)
			{
				var things = new GameObject[most];
				var width = (shelf.Size.x - 0.12f) / (boards ? 1f : 3f);
				var rows = boards ? 1 : Mathf.Min(2, levels.Count);
				var perRow = most / rows;
				var gap = Mathf.Min(0.28f, width / perRow);
				var middle = boards ? 0f : (kind - 1) * width;
				var size = Mathf.Min(1f, gap / 0.23f);
				for (var i = 0; i < most; i++)
				{
					var x = middle + (i % perRow - (perRow - 1) / 2f) * gap;
					var y = levels[boards ? kind : i / perRow];
					// The first to go is counted from the left of whoever stands in front.
					var thing = Object.Instantiate(looks[kind * most], _work);
					thing.transform.SetPositionAndRotation(Up(shelf.Floor - Right(shelf) * x, shelf.Piece.Y + y), Quaternion.Euler(0f, shelf.Piece.Angle + 180f, 0f));
					thing.transform.localScale = Vector3.one * size;
					things[i] = thing;
				}
				if (kind == 0) shop.Beans = things;
				else if (kind == 1) shop.Milk = things;
				else shop.CupStock = things;
				var at = shelf.Floor - Right(shelf) * middle + shelf.Front * 0.1f;
				Spot(ids[kind], Up(at, shelf.Piece.Y + levels[boards ? kind : 0] + 0.15f), _plan.StandAt(shelf, shelf.Floor - Right(shelf) * middle), 1.3f);
			}
		}

		// ---- Desks, cleaning, boards ----

		void Rest()
		{
			var desks = _plan.Reachable(RoomTags.Desk);
			var ids = new[] { CoffeeShop.Spot.AccountantDesk, CoffeeShop.Spot.MarketingDesk, CoffeeShop.Spot.PurchasingDesk };
			for (var i = 0; i < ids.Length; i++)
			{
				if (desks.Count == 0)
				{
					Spot(ids[i], _plan.Desks[i]);
					continue;
				}
				var desk = desks[Mathf.Min(i, desks.Count - 1)];
				Spot(ids[i], Up(desk.Floor, desk.Top + 0.12f), _plan.InFront(desk, 1f).Value);
			}

			var corners = _plan.Reachable(RoomTags.Cleaning);
			if (corners.Count > 0) Spot(CoffeeShop.Spot.Cleaning, Up(corners[0].Floor, corners[0].Piece.Y + Mathf.Min(1f, corners[0].Size.y * 0.6f)), _plan.InFront(corners[0], 1f).Value);
			else if (OnWall(Flat(_plan.PastryCook.At), 0.5f, 1.2f, out var corner, out var cornerYaw))
			{
				var stand = _plan.StandNear(Flat(corner) + Ahead(cornerYaw) * 0.8f);
				Copy("CleaningCorner", new Vector3(corner.x, 0f, corner.z) + Up(Ahead(cornerYaw) * 0.25f, 0f), cornerYaw);
				Spot(CoffeeShop.Spot.Cleaning, new Vector3(corner.x, 0.8f, corner.z), stand, 1.3f);
			}
			else Spot(CoffeeShop.Spot.Cleaning, _plan.PastryCook);

			var boards = _plan.Reachable(RoomTags.Shifts);
			if (boards.Count > 0) Spot(CoffeeShop.Spot.ShiftBoard, Up(boards[0].Floor, boards[0].Piece.Y + boards[0].Size.y / 2f), _plan.InFront(boards[0], 1f).Value, 1.3f);
			else if (OnWall(Flat(_plan.Manager.At), 0.4f, 2.1f, out var board, out var boardYaw))
			{
				// The board of the game looks to the left, not to the street.
				Copy("ShiftBoard", new Vector3(board.x, 1.65f, board.z) + Up(Ahead(boardYaw) * 0.04f, 0f), boardYaw - 90f);
				Spot(CoffeeShop.Spot.ShiftBoard, new Vector3(board.x, 1.65f, board.z), _plan.StandNear(Flat(board) + Ahead(boardYaw) * 0.8f), 1.3f);
			}
			else Spot(CoffeeShop.Spot.ShiftBoard, _plan.Manager);

			var menus = _plan.All(RoomTags.Menu);
			foreach (var menu in menus) Write(menu);
			if (menus.Count > 0) Spot(CoffeeShop.Spot.Sign, Up(menus[0].Floor, menus[0].Piece.Y + menus[0].Size.y / 2f), _plan.StandNear(menus[0].Floor + menus[0].Front * 2.2f));
			else if (OnWall(Flat(_plan.Till), 0.9f, 2.6f, out var wall, out var wallYaw)) Spot(CoffeeShop.Spot.Sign, new Vector3(wall.x, 2f, wall.z), _plan.StandNear(Flat(wall) + Ahead(wallYaw) * 2f));
			else Spot(CoffeeShop.Spot.Sign, _plan.OwnerFree);
		}

		static Vector2 Ahead(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

		/// <summary>The menu with today's prices on an empty board.</summary>
		void Write(VRoomThing menu)
		{
			var source = _copies.GetComponentInChildren<MenuBoard>(true);
			if (source == null) return;
			var text = Object.Instantiate(source.gameObject, _work);
			text.name = "MenuText";
			text.transform.SetPositionAndRotation(Up(menu.Floor + menu.Front * (menu.Size.z / 2f + 0.01f), menu.Piece.Y + menu.Size.y / 2f), Quaternion.Euler(0f, menu.Piece.Angle + 180f, 0f));
			// Written for a board of 3 by 1.4 metres with a title over the lines.
			text.transform.localScale = Vector3.one * Mathf.Min(menu.Size.x / 3f, menu.Size.y / 1.05f);
		}

		/// <summary>A free piece of a wall near a place, that can be reached and is seen from above. Yaw is where it looks.</summary>
		bool OnWall(Vector2 near, float half, float height, out Vector3 at, out float yaw)
		{
			(at, yaw) = (default, 0f);
			var least = float.MaxValue;
			foreach (var wall in _room.Project.Walls)
			{
				if (!wall.Outside || wall.Height < height) continue;
				var inward = -VRoomGeometry.Outward(_room.Project, wall);
				if (Vector2.Dot(inward, RoomLibrary.View) > 0.1f) continue;
				var length = VRoomGeometry.Length(wall);
				for (var x = half + 0.2f; x < length - half - 0.2f; x += 0.25f)
				{
					var place = VRoomGeometry.At(wall, x) + inward * (wall.Thickness / 2f + 0.01f);
					var distance = (place - near).magnitude;
					if (distance >= least || (_plan.StandNear(place + inward * 0.6f) - place).magnitude > 1f || Taken(place, half, height)) continue;
					var open = false;
					foreach (var opening in wall.Openings) open |= Mathf.Abs(opening.At - x) < opening.Width / 2f + half;
					if (open) continue;
					least = distance;
					at = Up(place, 0f);
					yaw = Mathf.Atan2(inward.x, inward.y) * Mathf.Rad2Deg;
				}
			}
			return least < float.MaxValue;
		}

		bool Taken(Vector2 place, float half, float height)
		{
			foreach (var thing in _room.Things)
				if (thing.Top > (height > 1.3f ? 1.2f : 0.1f) && thing.Piece.Y < height && (thing.Floor - place).magnitude < half + Mathf.Max(thing.Size.x, thing.Size.z) / 2f) return true;
			return false;
		}

		// ---- What the player bumps into ----

		void Blocks()
		{
			foreach (var thing in _room.Things)
			{
				// Chairs would only be in the way.
				if (thing.Piece.Y > 0.9f || thing.Top < 0.3f || RoomTags.Of(thing.Model) == RoomTags.Seat) continue;
				var block = new GameObject("Block").AddComponent<BoxCollider>();
				block.transform.SetParent(thing.Root, false);
				var height = Mathf.Max(1.2f, thing.Size.y);
				block.center = new Vector3(0f, height / 2f, 0f);
				block.size = new Vector3(thing.Size.x, height, thing.Size.z);
			}
		}
	}
}

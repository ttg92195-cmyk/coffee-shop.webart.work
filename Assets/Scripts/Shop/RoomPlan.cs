using System.Collections.Generic;
using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The tags that say what a piece of a VRoom project is for the shop. The same words are in the brief for the templates.</summary>
	public static class RoomTags
	{
		public const string Counter = "coffee:counter", Till = "coffee:till", Machine = "coffee:machine", Grinder = "coffee:grinder", Display = "coffee:display",
			Stock = "coffee:stock", Worktop = "coffee:worktop", Table = "coffee:table", Seat = "coffee:seat", Sofa = "coffee:seat-2", Menu = "coffee:menu", Oven = "coffee:oven",
			Cleaning = "coffee:cleaning", Shifts = "coffee:shifts", Lamp = "coffee:lamp", Desk = "coffee:desk", DeskChair = "coffee:desk-chair";

		/// <summary>Home furniture that also works in a shop, while the catalog has no tags for it.</summary>
		static readonly Dictionary<string, string> Known = new Dictionary<string, string>
		{
			["obidniy-stilets"] = Seat, ["obidniy-stil"] = Table, ["white-dining-table"] = Table, ["minimalistychnyy-stil-z-marmurovoyu-stilnytseyu"] = Table,
			["coffee-table"] = Table, ["white-desk"] = Desk, ["office-chair"] = DeskChair,
		};

		static readonly Dictionary<string, Vector3> Sizes = new Dictionary<string, Vector3>
		{
			[Counter] = new Vector3(1.2f, 1.05f, 0.7f), [Till] = new Vector3(0.35f, 0.4f, 0.3f), [Machine] = new Vector3(0.75f, 0.5f, 0.55f), [Grinder] = new Vector3(0.22f, 0.55f, 0.4f),
			[Display] = new Vector3(1.2f, 1.25f, 0.7f), [Stock] = new Vector3(1.2f, 1.8f, 0.5f), [Worktop] = new Vector3(1.2f, 0.9f, 0.6f), [Table] = new Vector3(0.6f, 0.75f, 0.6f),
			[Seat] = new Vector3(0.45f, 0.85f, 0.5f), [Sofa] = new Vector3(1.4f, 0.8f, 0.8f), [Menu] = new Vector3(1.8f, 0.9f, 0.05f), [Oven] = new Vector3(0.6f, 0.45f, 0.6f),
			[Cleaning] = new Vector3(0.6f, 1.5f, 0.5f), [Shifts] = new Vector3(0.8f, 0.6f, 0.05f), [Lamp] = new Vector3(0.35f, 0.9f, 0.35f), [Desk] = new Vector3(1.2f, 0.75f, 0.6f), [DeskChair] = new Vector3(0.6f, 1f, 0.6f),
		};

		/// <summary>The tag of a piece; null for decoration.</summary>
		public static string Of(VRoomModel model)
		{
			if (model == null) return null;
			foreach (var tag in model.Tags)
				if (tag.StartsWith("coffee:", System.StringComparison.Ordinal)) return tag;
			return Known.TryGetValue(model.Slug ?? "", out var known) ? known : null;
		}

		/// <summary>How big a piece is before, or without, its model.</summary>
		public static Vector3 SizeOf(VRoomPiece piece, VRoomModel model) => Sizes.TryGetValue(Of(model) ?? "", out var size) ? size : new Vector3(0.6f, 0.8f, 0.6f);
	}

	/// <summary>
	/// Works out the places and ways of a shop from the furniture of a VRoom project. What is missing gets the nearest free
	/// floor instead, so people always have somewhere to stand; what cannot be done then is in <see cref="HasTill"/> and the like.
	/// </summary>
	public sealed class RoomPlan : ShopPlan
	{
		/// <summary>The middle of the entrance is always here, so the street in front fits every room.</summary>
		public static readonly Vector2 Entrance = new Vector2(ShopPlaces.DoorX, -ShopPlaces.HalfDepth);
		const float Person = 0.17f;
		const float QueueGap = 0.72f;

		static readonly Vector3 DoorOutside = new Vector3(Entrance.x, 0f, Entrance.y - 1.3f);
		readonly Vector2 _inside = Entrance + new Vector2(0f, 0.75f);
		readonly WalkMap _map;
		readonly List<Vector2> _outline;
		readonly RoomGrid _rooms;
		readonly Dictionary<string, List<VRoomThing>> _things = new Dictionary<string, List<VRoomThing>>();
		readonly List<Vector2> _taken = new List<Vector2>();
		readonly List<(Vector2 At, float Yaw)> _queue = new List<(Vector2, float)>();
		readonly Vector2 _toStaff = new Vector2(0f, 1f);
		readonly Vector2 _counter;
		readonly Vector2 _stock;

		/// <summary>Somebody can stand at it and guests can come to it.</summary>
		public bool HasTill { get; }
		public bool HasMachine { get; }

		public RoomPlan(VRoomRoom room)
		{
			var project = room.Project;
			Area = VRoomGeometry.Bounds(project);
			_outline = VRoomGeometry.Outline(project);
			if (VRoomGeometry.Entrance(project, out var front, out var door)) Door = new Vector2(door.Width, Mathf.Min(door.Height, front.Height));
			_rooms = new RoomGrid(project);
			_map = MapOf(room);
			_map.Reach(_inside);
			foreach (var thing in room.Things)
			{
				var tag = RoomTags.Of(thing.Model);
				if (tag == null) continue;
				if (!_things.TryGetValue(tag, out var list)) _things[tag] = list = new List<VRoomThing>();
				list.Add(thing);
			}

			// ---- The till, and the queue in front of it ----
			var tills = Reachable(RoomTags.Till);
			var machines = Reachable(RoomTags.Machine);
			HasMachine = machines.Count > 0;
			var middle = _map.StandNear(Area.center, 20f) ?? _inside;
			Vector2 guest;
			if (tills.Count > 0)
			{
				_toStaff = tills[0].Front;
				_counter = tills[0].Floor;
				var across = InFront(tills[0], -1f);
				HasTill = across != null;
				guest = across ?? middle;
			}
			else
			{
				var counters = All(RoomTags.Counter);
				var stand = counters.Count > 0 ? InFront(counters[counters.Count / 2], 1f) : null;
				if (stand != null) _toStaff = -counters[counters.Count / 2].Front;
				_counter = counters.Count > 0 ? counters[counters.Count / 2].Floor : middle;
				guest = stand ?? middle;
			}
			Till = Up(guest);
			LineUp(guest);
			BesideTill = Near(Till, 1f, false);

			// ---- The team ----
			Cashiers = new[] { StandAt(tills, 0, _counter + _toStaff * 0.8f), StandAt(tills, 1, _counter + _toStaff * 0.8f) };
			var bar = new List<VRoomThing>(machines);
			bar.AddRange(Reachable(RoomTags.Grinder));
			Baristas = new Stand[3];
			for (var i = 0; i < 3; i++) Baristas[i] = StandAt(bar, i, Flat(Cashiers[0].At));
			var kitchen = new List<VRoomThing>(Reachable(RoomTags.Worktop));
			kitchen.AddRange(Reachable(RoomTags.Oven));
			PastryCook = StandAt(kitchen, 0, Flat(Baristas[0].At));
			Chef = StandAt(kitchen, 1, Flat(PastryCook.At));
			var desks = Reachable(RoomTags.Desk);
			Desks = new Stand[3];
			for (var i = 0; i < 3; i++) Desks[i] = StandAt(desks, i, Flat(PastryCook.At));
			var shelves = Reachable(RoomTags.Stock);
			_stock = (shelves.Count > 0 ? InFront(shelves[0], 1f) : null) ?? Free(Flat(PastryCook.At), 0.3f, null);

			// ---- The side of the guests ----
			var displays = All(RoomTags.Display);
			Display = Up((displays.Count > 0 ? InFront(displays[0], 1f) : null) ?? Free(guest, 0.6f, InHall));
			Pickup = PickupAt(guest);
			PickupInside = Up(StandNear(Flat(Pickup.At) + _toStaff * 0.8f));
			var manager = Take(Free(guest - _toStaff * 0.6f, 1.3f, InHall));
			Manager = new Stand(Up(manager), Look(manager, _counter));
			var owner = Take(Free(_inside, 1.1f, InHall));
			OwnerFree = new Stand(Up(owner), Look(owner, Area.center));
			Rest = Up(Free(Flat(Cashiers[0].At), 0.6f, null));

			// ---- The floor ----
			var spots = new List<Vector2>();
			Vector2 Next(Vector2 near, float apart)
			{
				for (var space = apart; space > 0.1f; space -= 0.3f)
				{
					var found = _map.StandWhere(near, 40f, at => InHall(at) && !Close(spots, at, space) && (_inside - at).magnitude > 1f && !(space > 0.6f && Close(_taken, at, 0.5f)));
					if (found == null) continue;
					spots.Add(found.Value);
					return found.Value;
				}
				return near;
			}
			Guests = new SpotPlace[CashierGuests];
			for (var i = 0; i < Guests.Length; i++)
			{
				var at = Next(guest - _toStaff * 1.5f, 1.4f);
				Guests[i] = new SpotPlace(Up(at, 1.35f), Up(Around(at, 1.2f, _inside)));
			}
			Stains = new SpotPlace[CleanerJob.Stains];
			for (var i = 0; i < Stains.Length; i++)
			{
				var at = Next(Vector2.Lerp(guest, _inside, i / (Stains.Length - 1f)), 1.1f);
				Stains[i] = new SpotPlace(Up(at, 0.03f), Up(Around(at, 0.7f, _inside)));
			}
			CleanerStops = System.Array.ConvertAll(Stains, stain => new Vector3(stain.At.x, 0f, stain.At.z));
		}

		const int CashierGuests = 3;

		static WalkMap MapOf(VRoomRoom room)
		{
			var area = VRoomGeometry.Bounds(room.Project);
			var map = new WalkMap(area);
			foreach (var wall in room.Project.Walls)
			{
				var reach = wall.Thickness / 2f + Person + 0.03f;
				// Nobody walks out through the plan: the street has its own way.
				if (wall.Outside) map.BlockLine(VRoomGeometry.Start(wall), VRoomGeometry.End(wall), reach);
				else
					foreach (var part in VRoomGeometry.Solid(wall, wall.Height, 0f))
						if (part.yMin < 1.5f && part.yMax > 0.1f) map.BlockLine(VRoomGeometry.At(wall, part.xMin), VRoomGeometry.At(wall, part.xMax), reach);
			}
			var outline = VRoomGeometry.Outline(room.Project);
			map.BlockWhere(point => !VRoomGeometry.Inside(outline, point));
			foreach (var thing in room.Things)
			{
				// People step on a rug and walk under a lamp.
				if (thing.Piece.Y > 0.9f || thing.Top < 0.07f) continue;
				map.BlockBox(thing.Floor, new Vector2(thing.Size.x, thing.Size.z), thing.Piece.Angle, RoomTags.Of(thing.Model) == RoomTags.Seat ? 0.08f : Person);
			}
			return map;
		}

		/// <summary>On the piece of the counter that is far enough from the till; without one, next to the till.</summary>
		SpotPlace PickupAt(Vector2 guest)
		{
			VRoomThing best = null;
			var nearest = float.MaxValue;
			foreach (var counter in All(RoomTags.Counter))
			{
				if (!(InFront(counter, 1f) is Vector2 stand) || !InHall(stand)) continue;
				var far = (stand - guest).magnitude;
				if (far < 0.9f || far >= nearest) continue;
				(best, nearest) = (counter, far);
			}
			if (best == null) return new SpotPlace(Up(guest + _toStaff * 0.55f + new Vector2(_toStaff.y, -_toStaff.x) * 0.45f, 1.08f), BesideTill);
			return new SpotPlace(Up(best.Floor + best.Front * Mathf.Max(0f, best.Size.z / 2f - 0.18f), best.Top + 0.01f), Up(InFront(best, 1f).Value));
		}

		// ---- Finding places ----

		public List<VRoomThing> All(string tag) => _things.TryGetValue(tag, out var list) ? list : new List<VRoomThing>();

		/// <summary>The pieces of a kind with free floor in front of them.</summary>
		public List<VRoomThing> Reachable(string tag) => All(tag).FindAll(thing => InFront(thing, 1f) != null);

		static Vector2 Flat(Vector3 place) => new Vector2(place.x, place.z);
		static Vector3 Up(Vector2 place, float y = 0f) => new Vector3(place.x, y, place.y);

		static float Look(Vector2 from, Vector2 to) => Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;

		static bool Close(List<Vector2> places, Vector2 at, float space)
		{
			foreach (var place in places)
				if ((place - at).sqrMagnitude < space * space) return true;
			return false;
		}

		/// <summary>The first free floor before a thing (side 1) or behind it (-1). A thing on a counter is reached over the counter.</summary>
		public Vector2? InFront(VRoomThing thing, float side)
		{
			for (var far = thing.Size.z / 2f + Person; far < thing.Size.z / 2f + 1.2f; far += 0.05f)
			{
				var at = thing.Floor + thing.Front * side * far;
				if (_map.CanStand(at)) return at + (_map.CanStand(at + thing.Front * side * 0.08f) ? thing.Front * side * 0.08f : Vector2.zero);
			}
			return null;
		}

		/// <summary>The nearest free floor to a place, for somebody who works there.</summary>
		public Vector2 StandNear(Vector2 place) => _map.StandNear(place, 40f) ?? _inside;

		/// <summary>Free floor before a point of a piece, on its front.</summary>
		public Vector2 StandAt(VRoomThing thing, Vector2 place)
		{
			for (var far = thing.Size.z / 2f + Person; far < thing.Size.z / 2f + 1f; far += 0.05f)
				if (_map.CanStand(place + thing.Front * (far + 0.08f))) return place + thing.Front * (far + 0.08f);
			return InFront(thing, 1f) ?? StandNear(place);
		}

		/// <summary>On the side of the counter where guests are, in the room with the entrance.</summary>
		bool InHall(Vector2 at) => _rooms.RoomAt(at) == _rooms.RoomAt(_inside) && Vector2.Dot(at - _counter, _toStaff) < -0.4f;

		Vector2 Take(Vector2 at)
		{
			_taken.Add(at);
			return at;
		}

		/// <summary>The nearest free floor that is not right next to somebody else.</summary>
		Vector2 Free(Vector2 near, float apart, System.Func<Vector2, bool> good)
		{
			for (var space = apart; space > 0f; space -= 0.25f)
				if (_map.StandWhere(near, 40f, at => !Close(_taken, at, space) && (good == null || good(at))) is Vector2 found) return found;
			return _map.StandNear(near, 40f) ?? near;
		}

		Stand StandAt(List<VRoomThing> things, int index, Vector2 otherwise)
		{
			if (index < things.Count && InFront(things[index], 1f) is Vector2 front && !Close(_taken, front, 0.4f)) return new Stand(Up(Take(front)), Look(front, things[index].Floor));
			// Behind the counter if there is room, then anywhere.
			var at = _map.StandWhere(otherwise, 2.5f, place => !Close(_taken, place, 0.6f) && Vector2.Dot(place - _counter, _toStaff) > 0.3f) ?? Free(otherwise, 0.6f, null);
			Take(at);
			return new Stand(Up(at), Look(Vector2.zero, -_toStaff));
		}

		/// <summary>A free place so far from a point, with nothing between them, as near to <paramref name="towards"/> as possible.</summary>
		Vector2 Around(Vector2 at, float far, Vector2 towards)
		{
			var best = at;
			var least = float.MaxValue;
			for (var i = 0; i < 16; i++)
			{
				var turn = i * Mathf.PI / 8f;
				var place = at + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * far;
				if (!_map.Clear(at, place) || (place - towards).sqrMagnitude >= least) continue;
				least = (place - towards).sqrMagnitude;
				best = place;
			}
			return best;
		}

		/// <summary>Along the counter to the side with more room, then towards the door.</summary>
		void LineUp(Vector2 first)
		{
			var along = new Vector2(_toStaff.y, -_toStaff.x);
			int Room(Vector2 way)
			{
				var count = 0;
				while (count < Business.QueueLimit && _map.Clear(first + way * QueueGap * count, first + way * QueueGap * (count + 1))) count++;
				return count;
			}
			var (one, two) = (Room(along), Room(-along));
			if (two > one || (two == one && Vector2.Dot(_inside - first, along) < 0f)) (along, one) = (-along, two);
			_queue.Add((first, Look(Vector2.zero, _toStaff)));
			for (var i = 1; i <= one && i < Business.QueueLimit; i++) _queue.Add((first + along * QueueGap * i, Look(Vector2.zero, -along)));
			// The rest of the queue follows the way to the door.
			var at = _queue[_queue.Count - 1].At;
			var way = new List<Vector2>(_map.Way(at, _inside)) { Entrance - new Vector2(0f, 6f) };
			var left = QueueGap;
			foreach (var point in way)
			{
				while (_queue.Count < Business.QueueLimit + 2 && (point - at).magnitude >= left)
				{
					var before = at;
					at += (point - at).normalized * left;
					left = QueueGap;
					_queue.Add((at, Look(at, before)));
				}
				left -= (point - at).magnitude;
				at = point;
			}
			foreach (var (place, _) in _queue) _taken.Add(place);
		}

		// ---- Ways ----

		public override Vector3 Queue(int n) => Up(_queue[Mathf.Min(n, _queue.Count - 1)].At);
		public override float QueueYaw(int n) => _queue[Mathf.Min(n, _queue.Count - 1)].Yaw;
		public override bool Outside(Vector3 place) => place.z < Entrance.y + 0.4f;
		public override bool InShop(Vector3 place) => VRoomGeometry.Inside(_outline, new Vector2(place.x, place.z));

		public override List<Vector3> Way(Vector3 from, Vector3 to)
		{
			var way = new List<Vector3>();
			foreach (var point in _map.Way(Flat(from), Flat(to))) way.Add(Up(point));
			return way;
		}

		public override Vector3[] ToQueue(int n) => Enter(Queue(n));
		public override Vector3[] MoveUp(Vector3 from, int n) => Way(from, Queue(n)).ToArray();
		public override Vector3[] LookIn() => new[] { DoorOutside, Up(_inside) };

		public override Vector3[] Enter(Vector3 place)
		{
			if (Outside(place)) return new[] { place };
			var way = Way(Up(_inside), place);
			way.InsertRange(0, LookIn());
			return way.ToArray();
		}

		public override Vector3[] Leave(Vector3 from)
		{
			var way = Way(from, Up(_inside));
			way.Add(DoorOutside);
			return way.ToArray();
		}

		public override Vector3[] LeaveTill() => Leave(Till);
		public override Vector3[] ToSeat(Transform seat) => Way(Till, Beside(seat)).ToArray();

		public override Vector3[] LeaveSeat(Transform seat)
		{
			var side = Beside(seat);
			var way = new List<Vector3> { side };
			way.AddRange(Leave(side));
			return way.ToArray();
		}

		Vector3 Beside(Transform seat) => Up(BesideSeat(Flat(seat.position), Flat(seat.forward)) ?? Flat(seat.position));

		/// <summary>Where a guest stands before sitting down; null when nobody can get to the seat.</summary>
		public Vector2? BesideSeat(Vector2 seat, Vector2 forward) => _map.StandNear(seat - forward * 0.5f, 0.9f);

		public override Vector3[] ToStock() => Enter(Up(_stock));
		public override Vector3[] LeaveStock() => Leave(Up(_stock));
		public override Vector3[] Clean(Vector3 from, int stop) => Way(from, CleanerStops[stop]).ToArray();

		public override Vector3 Near(Vector3 stand, float side, bool atWork)
		{
			var at = Flat(stand);
			var along = new Vector2(_toStaff.y, -_toStaff.x) * side;
			return Up(_map.StandWhere(at + along * 0.8f, 2.5f, place => (place - at).sqrMagnitude > 0.42f) ?? at);
		}

		public override Vector3 NearGuest(Vector3 stand) => Near(stand, 1f, false);

		public override Vector3 PhotoStand(WorkSpot spot)
		{
			var at = Flat(spot.transform.position);
			var from = Flat(spot.Stand);
			var best = from;
			var most = float.MinValue;
			// Two metres away, on the side where somebody can also see it, best from the hall.
			for (var i = 0; i < 24; i++)
				foreach (var far in new[] { 2.2f, 1.7f, 1.3f })
				{
					var turn = i * Mathf.PI / 12f;
					var place = at + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * far;
					if (!_map.CanStand(place)) continue;
					var good = far + (InHall(place) ? 1f : 0f) - Vector2.Angle(place - at, InHall(from) ? from - at : -_toStaff) / 60f;
					if (good <= most) continue;
					most = good;
					best = place;
				}
			return Up(best);
		}

		public override Vector3 Start(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista: return Baristas[0].At;
				case RoleIds.Cashier: return Cashiers[0].At;
				case RoleIds.PastryCook: return PastryCook.At;
				case RoleIds.Chef: return Chef.At;
				case RoleIds.Manager: return Manager.At;
				case RoleIds.Accountant: return Desks[0].At;
				case RoleIds.Marketing: return Desks[1].At;
				case RoleIds.Purchasing: return Desks[2].At;
				default: return OwnerFree.At;
			}
		}

		public override Vector3 Aside(string roleId, Vector3 start) => Near(start, -1f, false);
	}
}

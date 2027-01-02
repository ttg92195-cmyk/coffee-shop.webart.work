using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A place to stand, and the way a person looks there.</summary>
	public readonly struct Stand
	{
		public readonly Vector3 At;
		public readonly float Yaw;
		public Stand(Vector3 at, float yaw) { At = at; Yaw = yaw; }
	}

	/// <summary>Where a thing to work at is, and where to stand for it.</summary>
	public readonly struct SpotPlace
	{
		public readonly Vector3 At, Stand;
		public SpotPlace(Vector3 at, Vector3 stand) { At = at; Stand = stand; }
	}

	/// <summary>
	/// The places and ways of one shop. The views ask it and know no coordinates of their own, so the same guests and the same
	/// team work in any room.
	/// </summary>
	public abstract class ShopPlan
	{
		/// <summary>Where the first guest of the queue stands.</summary>
		public Vector3 Till;
		/// <summary>Within reach of the money, next to whoever pays.</summary>
		public Vector3 BesideTill;
		/// <summary>In front of the desserts, on the side of the guests.</summary>
		public Vector3 Display;
		public Vector3 StreetLeft = ShopPlaces.StreetLeft, StreetRight = ShopPlaces.StreetRight;
		public Stand[] Cashiers, Baristas, Desks;
		public Stand PastryCook, Chef, Manager, OwnerFree;
		/// <summary>The shelf for orders from the phone, on the counter, and where a guest stands to take one.</summary>
		public SpotPlace Pickup;
		/// <summary>And where the team stands to put one there.</summary>
		public Vector3 PickupInside;
		public Vector3[] CleanerStops;
		/// <summary>Where a colleague waits who only watches.</summary>
		public Vector3 Rest;
		/// <summary>Places on the floor for the first person view; null when those of the scene are right.</summary>
		public SpotPlace[] Guests, Stains;
		/// <summary>The floor, from above.</summary>
		public Rect Area = Rect.MinMaxRect(-ShopPlaces.HalfWidth, -ShopPlaces.HalfDepth, ShopPlaces.HalfWidth, ShopPlaces.HalfDepth);

		public abstract Vector3 Queue(int n);
		public abstract float QueueYaw(int n);
		/// <summary>Still on the street or in the door.</summary>
		public abstract bool Outside(Vector3 place);
		/// <summary>Between the walls: the player there has not left yet.</summary>
		public virtual bool InShop(Vector3 place) => Area.Contains(new Vector2(place.x, place.z));
		/// <summary>The opening of the entrance, in metres. Its middle is at the same place in every shop.</summary>
		public Vector2 Door = new Vector2(1.76f, 2.34f);
		/// <summary>From the street to a place in the queue.</summary>
		public abstract Vector3[] ToQueue(int n);
		/// <summary>From somewhere in the shop to another place in the queue.</summary>
		public virtual Vector3[] MoveUp(Vector3 from, int n) => new[] { Queue(n) };
		/// <summary>From the street one step in, to see the queue.</summary>
		public abstract Vector3[] LookIn();
		/// <summary>From the street to a place on the side of the guests.</summary>
		public abstract Vector3[] Enter(Vector3 place);
		/// <summary>From a place on the side of the guests out to the street.</summary>
		public abstract Vector3[] Leave(Vector3 from);
		/// <summary>From the till, with an order in the hand.</summary>
		public abstract Vector3[] LeaveTill();
		public abstract Vector3[] ToSeat(Transform seat);
		public abstract Vector3[] LeaveSeat(Transform seat);
		/// <summary>From the street to the stock shelf, with a box.</summary>
		public abstract Vector3[] ToStock();
		public abstract Vector3[] LeaveStock();
		public abstract Vector3[] Clean(Vector3 from, int stop);
		/// <summary>Between any two places in the shop.</summary>
		public abstract List<Vector3> Way(Vector3 from, Vector3 to);
		/// <summary>Next to somebody who works at a place; <paramref name="side"/> is 1 or -1.</summary>
		public abstract Vector3 Near(Vector3 stand, float side, bool atWork);
		/// <summary>Next to a guest and the player who talk, not between them.</summary>
		public abstract Vector3 NearGuest(Vector3 stand);
		/// <summary>Where the camera of the player stands for a photo of this.</summary>
		public abstract Vector3 PhotoStand(WorkSpot spot);
		/// <summary>Where the player starts a shift.</summary>
		public abstract Vector3 Start(string roleId);
		/// <summary>Where a new player watches a colleague from.</summary>
		public abstract Vector3 Aside(string roleId, Vector3 start);
	}

	/// <summary>The interiors built with the game: one counter, one aisle along it and tables in front.</summary>
	public sealed class StandardPlan : ShopPlan
	{
		public static readonly StandardPlan Shared = new StandardPlan();

		static readonly Vector3 BackGate = new Vector3(-2.25f, 0f, 4f);
		static readonly Vector3 HallGate = new Vector3(-2.25f, 0f, ShopPlaces.AisleZ);

		StandardPlan()
		{
			Till = ShopPlaces.Till;
			BesideTill = ShopPlaces.Till + new Vector3(0.75f, 0f, 0f);
			Display = ShopPlaces.Display;
			Cashiers = Facing(ShopPlaces.Cashiers);
			Baristas = Facing(ShopPlaces.Baristas);
			Desks = Facing(ShopPlaces.Desks);
			PastryCook = new Stand(ShopPlaces.PastryCook, 180f);
			Chef = new Stand(ShopPlaces.Chef, 0f);
			Manager = new Stand(ShopPlaces.Manager, 235f);
			OwnerFree = new Stand(ShopPlaces.OwnerFree, 60f);
			// Between the cups and the desserts, where the counter is free and the queue does not stand.
			Pickup = new SpotPlace(new Vector3(4.05f, 1.07f, 2.44f), new Vector3(4.05f, 0f, 1.6f));
			PickupInside = new Vector3(4.05f, 0f, ShopPlaces.StaffZ);
			// Behind the counter, next to the way out, where nobody works.
			Rest = new Vector3(-1.3f, 0f, 3.6f);
			CleanerStops = new[]
			{
				Aisle(-0.6f), Aisle(1.85f), new Vector3(1.85f, 0f, -2.3f), Aisle(1.85f), Aisle(4.35f), new Vector3(4.35f, 0f, -2.3f),
				Aisle(4.35f), Aisle(-3.2f), new Vector3(-3.2f, 0f, -3.4f), Aisle(-3.2f),
			};
		}

		static Stand[] Facing(Vector3[] places) => System.Array.ConvertAll(places, place => new Stand(place, 180f));
		static Vector3 Aisle(float x) => new Vector3(x, 0f, ShopPlaces.AisleZ);

		public override Vector3 Queue(int n) => ShopPlaces.QueueSpot(n);
		public override float QueueYaw(int n) => n == 0 ? 0f : 90f;
		public override bool Outside(Vector3 place) => place.z < -4f;
		public override Vector3[] ToQueue(int n) => new[] { ShopPlaces.DoorOutside, ShopPlaces.DoorInside, new Vector3(ShopPlaces.DoorInside.x, 0f, 0.2f), Queue(n) };
		public override Vector3[] LookIn() => new[] { ShopPlaces.DoorOutside, ShopPlaces.DoorInside };
		public override Vector3[] Enter(Vector3 place) => new[] { ShopPlaces.DoorOutside, ShopPlaces.DoorInside, Aisle(ShopPlaces.DoorInside.x), Aisle(place.x), place };
		public override Vector3[] Leave(Vector3 from) => new[] { Aisle(from.x), Aisle(ShopPlaces.DoorLeaving.x), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside };
		static Vector3 AwayFromTill => ShopPlaces.Till + new Vector3(0.75f, 0f, -0.45f);
		public override Vector3[] LeaveTill() => new[] { AwayFromTill, Aisle(AwayFromTill.x), Aisle(ShopPlaces.DoorLeaving.x), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside };

		public override Vector3[] ToSeat(Transform seat)
		{
			var side = Behind(seat);
			return new[] { AwayFromTill, Aisle(AwayFromTill.x), Aisle(side.x), side };
		}

		public override Vector3[] LeaveSeat(Transform seat)
		{
			var side = Behind(seat);
			return new[] { side, Aisle(side.x), Aisle(ShopPlaces.DoorLeaving.x), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside };
		}

		/// <summary>The free spot behind a chair, on the side away from its table.</summary>
		static Vector3 Behind(Transform seat)
		{
			var spot = seat.position - seat.forward * 0.5f;
			spot.y = 0f;
			return spot;
		}

		public override Vector3[] ToStock()
		{
			var way = ShopPlaces.ToStock;
			return new[] { ShopPlaces.DoorOutside, ShopPlaces.DoorInside, way[0], way[1], way[2], way[3] };
		}

		public override Vector3[] LeaveStock() => new[] { ShopPlaces.ToStock[2], ShopPlaces.ToStock[1], Aisle(ShopPlaces.DoorLeaving.x), ShopPlaces.DoorLeaving, ShopPlaces.DoorOutside };
		public override Vector3[] Clean(Vector3 from, int stop) => new[] { CleanerStops[stop] };
		public override Vector3 Start(string roleId) => ShopPlaces.Start(roleId);
		public override Vector3 NearGuest(Vector3 stand) => stand + new Vector3(0f, 0f, 0.85f);
		public override Vector3 PhotoStand(WorkSpot spot) => new Vector3(spot.transform.position.x, 0f, Mathf.Min(spot.transform.position.z - 2.2f, 0.9f));

		public override Vector3 Aside(string roleId, Vector3 start)
		{
			if (start.z > 3f && start.x > -1f) return roleId == RoleIds.PastryCook || roleId == RoleIds.Chef ? new Vector3(start.x, 0f, 3.25f) : new Vector3(start.x - 0.55f, 0f, 4.1f);
			return roleId == RoleIds.Cleaner ? new Vector3(-2.4f, 0f, 2.6f) : start;
		}

		static bool Back(Vector3 place) => place.z > 2.9f;

		public override Vector3 Near(Vector3 stand, float side, bool atWork)
		{
			var back = Back(stand);
			var desks = back && stand.x < BackGate.x;
			// At the counter behind the row, at the kitchen before it; between two desks exactly in the middle.
			var off = desks ? new Vector2(0.72f, 0f) : !back ? new Vector2(0.95f, 0f) : stand.z > 3.7f ? new Vector2(0.75f, -0.5f) : new Vector2(0.75f, atWork ? 0f : 0.65f);
			var least = back && !desks ? -1.4f : -6.5f;
			if (stand.x + side * off.x > 6.4f || stand.x + side * off.x < least) side = -side;
			return stand + new Vector3(side * off.x, 0f, off.y);
		}

		/// <summary>Around the counter, the desks and the tables.</summary>
		public override List<Vector3> Way(Vector3 from, Vector3 to)
		{
			var way = new List<Vector3>();
			if (Back(from) && Back(to))
			{
				if ((from.x < BackGate.x) != (to.x < BackGate.x)) way.Add(BackGate);
			}
			else
			{
				if (Back(from))
				{
					way.Add(BackGate);
					way.Add(HallGate);
				}
				else if ((to - from).magnitude > 1.3f) AddAisle(way, from, false);
				if (Back(to))
				{
					way.Add(HallGate);
					way.Add(BackGate);
				}
				else if ((to - from).magnitude > 1.3f) AddAisle(way, to, true);
			}
			way.Add(to);
			return way;
		}

		/// <summary>Between the tables people walk where no table stands, then along the counter.</summary>
		static void AddAisle(List<Vector3> way, Vector3 place, bool towards)
		{
			if (place.z > -0.7f)
			{
				way.Add(Aisle(place.x));
				return;
			}
			var x = Mathf.Min(place.x + 1.25f, 6.3f);
			var near = new Vector3(x, 0f, place.z);
			way.Add(towards ? Aisle(x) : near);
			way.Add(towards ? near : Aisle(x));
		}
	}
}

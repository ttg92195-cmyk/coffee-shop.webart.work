using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>One interior in the scene: what is switched on when the player chooses it.</summary>
	public sealed class ShopLayout : MonoBehaviour
	{
		/// <summary>The id from <see cref="Catalog.Interiors"/>; empty for the bare room before the first purchase.</summary>
		public string InteriorId;
		/// <summary>Where people sit, turned the way they look.</summary>
		public Transform[] Seats = new Transform[0];
		/// <summary>All of them together: a kiosk has none.</summary>
		public GameObject Tables;
		public Light[] Lamps = new Light[0];
		/// <summary>Desks that appear when the accountant, the marketing specialist and the purchasing manager are hired.</summary>
		public GameObject[] Desks = new GameObject[0];
		/// <summary>Where the roles work, for the first person view.</summary>
		public WorkSpot[] Spots = new WorkSpot[0];
		/// <summary>What stands on the stock shelf, from the first to the last.</summary>
		public GameObject[] Beans = new GameObject[0];
		public GameObject[] Milk = new GameObject[0];
		public GameObject[] CupStock = new GameObject[0];
		/// <summary>The desserts in the display.</summary>
		public GameObject[] Cakes = new GameObject[0];

		public void ShowStock(int beans, int milk, int cups)
		{
			ShowSome(Beans, beans);
			ShowSome(Milk, milk);
			ShowSome(CupStock, cups);
		}

		/// <summary>The looks of the coffee machine, and the sign and smoke of a broken one.</summary>
		public GameObject[] Machines = new GameObject[0];
		public GameObject Broken;

		/// <summary>Where people stand and walk. The built interiors share one plan; a room from VRoom brings its own.</summary>
		public ShopPlan Plan
		{
			get => _plan ??= StandardPlan.Shared;
			set => _plan = value;
		}
		ShopPlan _plan;
		/// <summary>The room when it comes from VRoom; null for the interiors of the scene.</summary>
		[System.NonSerialized] public VRoomRoom VRoom;
		/// <summary>The version of the project it was built from: two shops can be in the same room, one of them renovated.</summary>
		[System.NonSerialized] public long Revision;

		/// <summary>The ceiling and the walls that only somebody inside sees. The built interiors share those of the scene.</summary>
		public void ShowInside(GameObject shared, bool on)
		{
			if (VRoom != null) VRoom.Inside = on;
			shared.SetActive(on && VRoom == null);
		}

		public void ShowMachine(int look, bool broken)
		{
			for (var i = 0; i < Machines.Length; i++)
				if (Machines[i].activeSelf != (i == look)) Machines[i].SetActive(i == look);
			if (Broken != null && Broken.activeSelf != broken) Broken.SetActive(broken);
		}

		public void ShowCakes(int count) => ShowSome(Cakes, count);

		static void ShowSome(GameObject[] things, int count)
		{
			for (var i = 0; i < things.Length; i++)
				if (things[i].activeSelf != i < count) things[i].SetActive(i < count);
		}
	}

	/// <summary>The places people use in the interiors built with the game: the same in each, so only the look changes.</summary>
	public static class ShopPlaces
	{
		public const float HalfWidth = 7f;
		public const float HalfDepth = 5f;
		public const float DoorX = -4.8f;
		public const float CounterZ = 2.6f;
		public const float StaffZ = 3.45f;
		public const float AisleZ = 0.55f;
		public const float QueueZ = 1.7f;

		public static readonly Vector3 Till = new Vector3(0.2f, 0f, QueueZ);
		/// <summary>In front of the desserts, on the side of the guests.</summary>
		public static readonly Vector3 Display = new Vector3(5.2f, 0f, QueueZ);
		public static readonly Vector3 DoorOutside = new Vector3(DoorX, 0f, -6.3f);
		public static readonly Vector3 DoorInside = new Vector3(DoorX - 0.35f, 0f, -4.2f);
		public static readonly Vector3 DoorLeaving = new Vector3(DoorX + 0.45f, 0f, -4.2f);
		public static readonly Vector3 StreetLeft = new Vector3(-17f, 0f, -6.9f);
		public static readonly Vector3 StreetRight = new Vector3(17f, 0f, -7.5f);

		/// <summary>The way of a supplier with a box: from the door around the counter to the stock shelf.</summary>
		public static readonly Vector3[] ToStock = { new Vector3(DoorX - 0.35f, 0f, AisleZ), new Vector3(-2.25f, 0f, AisleZ), new Vector3(-2.25f, 0f, 4f), new Vector3(-0.75f, 0f, 4.05f) };

		public static readonly Vector3[] Cashiers = { new Vector3(0.2f, 0f, StaffZ), new Vector3(-0.95f, 0f, StaffZ) };
		public static readonly Vector3[] Baristas = { new Vector3(1.7f, 0f, StaffZ), new Vector3(2.75f, 0f, StaffZ), new Vector3(3.8f, 0f, StaffZ) };
		public static readonly Vector3 PastryCook = new Vector3(5.5f, 0f, StaffZ);
		public static readonly Vector3 Chef = new Vector3(4.9f, 0f, 4.05f);
		public static readonly Vector3 Manager = new Vector3(6.35f, 0f, 1.35f);
		public static readonly Vector3 OwnerFree = new Vector3(-6.2f, 0f, -2.9f);
		public static readonly Vector3[] Desks = { new Vector3(-6.0f, 0f, 4.2f), new Vector3(-4.55f, 0f, 4.2f), new Vector3(-3.1f, 0f, 4.2f) };

		/// <summary>Where the player starts a shift.</summary>
		public static Vector3 Start(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista: return Baristas[0];
				case RoleIds.Cashier: return Cashiers[0];
				case RoleIds.Chef:
				case RoleIds.PastryCook: return new Vector3(4.6f, 0f, 3.6f);
				case RoleIds.Manager: return new Vector3(5.6f, 0f, 1.2f);
				case RoleIds.Accountant: return Desks[0];
				case RoleIds.Marketing: return Desks[1];
				case RoleIds.Purchasing: return Desks[2];
				default: return new Vector3(-2f, 0f, 3.6f);
			}
		}

		/// <summary>Where the n-th person in the queue stands: along the counter, then down towards the door.</summary>
		public static Vector3 QueueSpot(int n)
		{
			const float gap = 0.72f;
			const int row = 8;
			return n < row
				? new Vector3(Till.x - gap * n, 0f, QueueZ)
				: new Vector3(Till.x - gap * (row - 1), 0f, Mathf.Max(-3.4f, QueueZ - gap * (n - row + 1)));
		}
	}
}

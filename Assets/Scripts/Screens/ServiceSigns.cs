using System.Collections.Generic;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Work;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// What the ways to order look like in the room: the shelf for orders at the bar, a card with a QR code on each table and a
	/// sign on the table that is kept. Made while the game runs, so it stands in every interior.
	/// </summary>
	public sealed class ServiceSigns
	{
		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		Transform _root;
		GameObject _shelf, _order, _bag, _cup, _kept;
		readonly List<GameObject> _codes = new List<GameObject>();
		readonly List<(Vector3 At, int Index, Vector3 Way)> _tables = new List<(Vector3, int, Vector3)>();
		MountedScreen _tent;
		ShopLayout _layout;
		ShopPlan _plan;
		Language _language;
		float _next;
		static readonly Color Wood = new Color(0.62f, 0.44f, 0.28f);
		static Texture2D _code;

		public ServiceSigns(UiKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		Material Paint(Color colour) => Palette.Paint(_game.Crowd.Basis, colour);

		public void Update()
		{
			if (Time.unscaledTime < _next) return;
			_next = Time.unscaledTime + 0.25f;
			if (_game.Layout != _layout || (_layout != null && _layout.Plan != _plan) || _language != Say.Language) Build();
			if (_layout == null) return;
			var business = _game.Business;
			var play = _game.Play;
			var works = business.State.InteriorId != null;
			Switch(_shelf, works && (business.Offers(ServiceOption.PhoneOrders) || business.WaiterIsHere || play.RoleId == RoleIds.Waiter));
			foreach (var code in _codes) Switch(code, works && business.Seats > 0 && business.Offers(ServiceOption.TableOrders));

			var visit = business.Visit;
			var onShelf = false;
			if (play.Job != null)
				for (var i = play.Job.At; i < play.Job.Steps.Count; i++) onShelf |= play.Job.Steps[i].Spot == Spot.Shelf && play.Job.Steps[i].Kind == StepKind.Do;
			var client = play.Job as ClientJob;
			var ready = onShelf && (client == null || visit?.State == VisitState.Served);
			Switch(_order, ready && !(client != null && visit.TakeAway));
			Switch(_bag, ready && client != null && visit.TakeAway);

			var table = client != null && visit != null && visit.Reserved ? PlaceOf(client.Table, 0.17f, 0.12f) : null;
			Switch(_kept, table != null);
			if (table is Vector3 at) _tent.Put(at + Vector3.up * 0.06f, play.Motor.transform.position, -14f);
			var served = client != null && client.Way == VisitWay.Table && visit?.State == VisitState.Served ? PlaceOf(client.Table, 0f, 0.24f) : null;
			Switch(_cup, served != null);
			if (served is Vector3 cup) _cup.transform.position = cup;
		}

		/// <summary>A place on the table, seen by who comes to it: so far to the right and to the front.</summary>
		Vector3? PlaceOf(int index, float right, float front)
		{
			foreach (var table in _tables)
				if (table.Index == index) return table.At + table.Way * front + Vector3.Cross(table.Way, Vector3.up) * -right;
			return null;
		}

		static void Switch(GameObject thing, bool on)
		{
			if (thing != null && thing.activeSelf != on) thing.SetActive(on);
		}

		void Build()
		{
			if (_root != null) Object.Destroy(_root.gameObject);
			_codes.Clear();
			_tables.Clear();
			_shelf = _order = _bag = _cup = _kept = null;
			_layout = _game.Layout;
			_plan = _layout != null ? _layout.Plan : null;
			_language = Say.Language;
			if (_layout == null) return;
			_root = new GameObject("ServiceSigns").transform;
			_root.SetParent(_game.transform, false);

			LieFlat();

			// ---- The shelf ----
			var (at, stand) = (_plan.Pickup.At, _plan.Pickup.Stand);
			var ahead = at - stand;
			ahead.y = 0f;
			var turn = ahead.sqrMagnitude < 0.01f ? Quaternion.identity : Quaternion.LookRotation(ahead);
			_shelf = new GameObject("PickupShelf");
			_shelf.transform.SetParent(_root, false);
			_shelf.transform.SetPositionAndRotation(at, turn);
			Block("Foot", new Vector3(0f, 0.01f, 0f), new Vector3(0.4f, 0.02f, 0.26f), Wood);
			Block("Top", new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, 0.02f, 0.26f), Wood);
			Block("Left", new Vector3(-0.19f, 0.155f, 0f), new Vector3(0.02f, 0.29f, 0.26f), Wood);
			Block("Right", new Vector3(0.19f, 0.155f, 0f), new Vector3(0.02f, 0.29f, 0.26f), Wood);
			var sign = MountedScreen.Create("PickupSign", _shelf.transform, 0.4f, new Vector2(540f, 130f), Paint(Palette.BrandDark));
			sign.Put(at + Vector3.up * 0.4f + turn * new Vector3(0f, -0.02f, -0.05f), stand);
			var face = _kit.Card("Face", sign.Page, 0, 0, 540, 130, Palette.BrandDark, 0.3f);
			_kit.Text(face, "Orders from the phone", 16, 8, 508, 66, 44, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			_kit.Text(face, "without the queue", 16, 72, 508, 46, 32, Palette.Amber, TextAnchor.MiddleCenter, false, false);

			_order = Cup("ReadyOrder", _shelf.transform);
			_order.transform.localPosition = new Vector3(0f, 0.02f, -0.02f);
			_bag = new GameObject("ReadyBag");
			_bag.transform.SetParent(_shelf.transform, false);
			_bag.transform.localPosition = new Vector3(0f, 0.02f, -0.02f);
			Part(PrimitiveType.Cube, "Bag", _bag.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.24f, 0.13f), Palette.Oat);
			Part(PrimitiveType.Cube, "Label", _bag.transform, new Vector3(0f, 0.12f, -0.067f), new Vector3(0.1f, 0.1f, 0.004f), Palette.Brand);

			// ---- The tables ----
			_cup = Cup("CupOnTable", _root);
			_kept = new GameObject("KeptSign");
			_kept.transform.SetParent(_root, false);
			var tent = _tent = MountedScreen.Create("Kept", _kept.transform, 0.22f, new Vector2(220f, 90f), Paint(Palette.Terracotta));
			_kit.Text(_kit.Card("Face", tent.Page, 0, 0, 220, 90, Palette.Terracotta, 0.2f), "Reserved", 8, 0, 204, 90, 40, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			foreach (var spot in _layout.Spots)
			{
				if (spot.Id != Spot.Table) continue;
				var place = spot.transform.position;
				var known = _tables.Exists(t => (t.At - place).sqrMagnitude < 0.01f);
				var way = spot.Stand - place;
				way.y = 0f;
				way.Normalize();
				_tables.Add((place, spot.Index, way));
				if (known) continue;
				var card = MountedScreen.Create("QrCard", _root, 0.13f, new Vector2(130f, 170f), Paint(Palette.Brand));
				// Beside the flowers, turned to whoever comes to the table.
				card.Put(PlaceOf(spot.Index, -0.17f, 0.1f).Value + Vector3.up * 0.095f, spot.Stand, -14f);
				var front = _kit.Card("Face", card.Page, 0, 0, 130, 170, Color.white, 0.2f);
				var picture = new GameObject("Code", typeof(RectTransform), typeof(RawImage));
				picture.transform.SetParent(front, false);
				picture.GetComponent<RawImage>().texture = Code();
				picture.GetComponent<RawImage>().raycastTarget = false;
				var rect = (RectTransform)picture.transform;
				rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
				rect.anchoredPosition = new Vector2(11f, -11f);
				rect.sizeDelta = Vector2.one * 108f;
				_kit.Text(front, Say.It("Table {0}", spot.Index + 1), 4, 122, 122, 42, 26, Palette.Ink, TextAnchor.MiddleCenter, true, false);
				_codes.Add(card.gameObject);
			}
			foreach (var thing in new[] { _shelf, _order, _bag, _cup, _kept }) thing.SetActive(false);
		}

		/// <summary>The tills of the shop stand up like a wall between the guest and the cashier: laid back, both see a face.</summary>
		void LieFlat()
		{
			foreach (var part in _layout.GetComponentsInChildren<Transform>(true))
			{
				if (part.name != "TillScreen" && (part.name != "Screen" || part.parent == null || part.parent.name != "Till")) continue;
				var at = part.localPosition;
				part.localPosition = new Vector3(at.x, 0.17f, at.z);
				part.localRotation = Quaternion.Euler(-58f, 0f, 0f);
			}
		}

		void Block(string name, Vector3 at, Vector3 size, Color colour) => Part(PrimitiveType.Cube, name, _shelf.transform, at, size, colour);

		void Part(PrimitiveType shape, string name, Transform parent, Vector3 at, Vector3 size, Color colour)
		{
			var part = GameObject.CreatePrimitive(shape);
			part.name = name;
			Object.Destroy(part.GetComponent<Collider>());
			part.transform.SetParent(parent, false);
			part.transform.localPosition = at;
			part.transform.localScale = size;
			part.GetComponent<Renderer>().sharedMaterial = Paint(colour);
		}

		GameObject Cup(string name, Transform parent)
		{
			var cup = new GameObject(name);
			cup.transform.SetParent(parent, false);
			Part(PrimitiveType.Cylinder, "Cup", cup.transform, new Vector3(0f, 0.055f, 0f), new Vector3(0.08f, 0.055f, 0.08f), Palette.Cream);
			Part(PrimitiveType.Cylinder, "Sleeve", cup.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.084f, 0.022f, 0.084f), Palette.Brand);
			Part(PrimitiveType.Cylinder, "Lid", cup.transform, new Vector3(0f, 0.113f, 0f), new Vector3(0.086f, 0.006f, 0.086f), Palette.Ink);
			return cup;
		}

		/// <summary>Looks like a QR code and leads nowhere: the three corners are real, the rest is noise.</summary>
		static Texture2D Code()
		{
			if (_code != null) return _code;
			const int size = 21;
			_code = new Texture2D(size, size, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "QrCode" };
			var noise = new System.Random(7);
			for (var y = 0; y < size; y++)
				for (var x = 0; x < size; x++)
				{
					var dark = noise.Next(2) == 0;
					foreach (var (cx, cy) in new[] { (3, 3), (3, 17), (17, 17) })
					{
						var far = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(y - cy));
						if (far <= 4) dark = far == 3 || far <= 1;
					}
					_code.SetPixel(x, y, dark ? Color.black : Color.white);
				}
			_code.Apply();
			return _code;
		}
	}
}

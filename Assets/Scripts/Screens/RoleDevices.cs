using System.Collections.Generic;
using System;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.VRoom;
using ITKamianets.Engine.Work;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The CRM where a person at work really looks: an order screen on the coffee machine, a till, a kitchen screen on the
	/// wall, a watch for the cleaner, a tablet for the manager and the owner, and a phone for the others. It shows the business: orders, tables,
	/// goods, bills. How the work is done is never written here: a colleague says it, or the player thinks it.
	/// </summary>
	public sealed class RoleDevices
	{
		public enum Kind { Screen, Watch, Tablet, Phone }

		const float TabletWidth = 435f, TabletHeight = 580f, WatchSize = 320f, TabletEdge = 22f, PhoneWidth = 330f, PhoneHeight = 640f, PhoneEdge = 11f, Strap = 12f;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		readonly Camera _lens;
		readonly RectTransform _safe;
		readonly TillPad _pad;
		int _padVersion;
		readonly HeldDevice _held = new HeldDevice();
		/// <summary>What changes while a page is open, a few times a second.</summary>
		readonly List<Action> _live = new List<Action>();

		MountedScreen _screen;
		Transform _stand;
		RectTransform _hand, _arrow, _page;
		Text _far;
		object _step;
		string _waiting, _alert;
		bool _guided, _drawnAlert;
		float _alertUntil, _nextLive;

		RolePlay Play => _game.Play;
		RoleJob Job => Play.Job;
		Business Business => _game.Business;

		public RoleDevices(MmKit kit, CoffeeShopGame game, Camera lens, RectTransform safe, TillPad pad)
		{
			_pad = pad;
			_kit = kit;
			_game = game;
			_lens = lens;
			_safe = safe;
			_held.Buzzed += () => _game.Sounds.Play(ShopSound.Buzz);
			game.FailureHappened += (activity, recorded) =>
			{
				if (recorded && Play.Playing && HasAlerts(Play.RoleId)) Alert(JournalTexts.Title(activity) + "  " + UiKit.Money(activity.Money));
			};
		}

		/// <summary>The manager and the owner have a tablet, everybody else takes out a phone.</summary>
		/// <summary>The owner has the tablet with them, whatever they do.</summary>
		Kind InHand => Play.AsOwner && Of(Play.RoleId) == Kind.Phone ? Kind.Tablet : Of(Play.RoleId);

		public static bool HasTablet(string roleId) => Of(roleId) == Kind.Tablet;

		/// <summary>Whose tablet tells what went wrong.</summary>
		public static bool HasAlerts(string roleId) => roleId == RoleIds.Manager || roleId == RoleIds.Owner;

		public static Kind Of(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista:
				case RoleIds.Cashier:
				case RoleIds.PastryCook:
				case RoleIds.Chef: return Kind.Screen;
				case RoleIds.Cleaner: return Kind.Watch;
				case RoleIds.Manager:
				case RoleIds.Owner: return Kind.Tablet;
				default: return Kind.Phone;
			}
		}

		/// <summary>The name of the page on the device of the role.</summary>
		public static string PageOf(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista: return "Orders";
				case RoleIds.Cashier: return "Till";
				case RoleIds.PastryCook: return "Display";
				case RoleIds.Chef: return "Kitchen";
				case RoleIds.Purchasing: return "Stock";
				case RoleIds.Accountant: return "Bills";
				case RoleIds.Marketing: return "Posts";
				case RoleIds.Manager: return "Shop";
				case RoleIds.Owner: return "Today";
				case RoleIds.Client: return "Your order";
				case RoleIds.Waiter: return "Tables";
				default: return "Cleaning";
			}
		}

		public MountedScreen Screen => _screen;
		/// <summary>The right edge of what is in the hand, so other cards stay beside it; 0 when nothing is up.</summary>
		public float Edge => _hand == null ? 0f : _held.Up * (24f + _hand.sizeDelta.x + 12f);

		void Alert(string text)
		{
			_alert = text;
			_alertUntil = Time.time + 9f;
			_held.Notice(9f);
		}

		public void Open()
		{
			Close();
			switch (InHand)
			{
				case Kind.Screen: Mount(); break;
				case Kind.Watch: _hand = Hand("Watch", WatchSize, WatchSize, 2.6f); break;
				case Kind.Tablet: 
					_hand = Hand("TabletInHand", TabletWidth, TabletHeight, 1.6f);
					HandDevice.Dot("Camera", _hand, _hand.sizeDelta.x / 2f - 4f, 9f, 8f, Palette.Muted);
					break;
				default: _hand = Hand("PhoneInHand", PhoneWidth, PhoneHeight, 2.4f); break;
			}
			Draw();
			_held.Notice(6f);
		}

		public void Close()
		{
			_held.PutAway();
			_live.Clear();
			if (_replaced != null && _replaced.Root != null) _replaced.Root.gameObject.SetActive(true);
			_replaced = null;
			if (_stand != null) UnityEngine.Object.Destroy(_stand.gameObject);
			_stand = null;
			if (_hand != null) UnityEngine.Object.Destroy(_hand.gameObject);
			_screen = null;
			_hand = _arrow = _page = null;
			_far = null;
			_alert = null;
			_alertUntil = 0f;
		}

		// ---- In the room ----

		/// <summary>The rail with the cups on top of the coffee machine ends here.</summary>
		const float MachineTop = 1.73f;

		/// <summary>The till from VRoom has a picture of a program on it, which nobody can use. While the player works there, a real one stands in its place.</summary>
		VRoomThing _replaced;

		/// <summary>The piece of a room from VRoom that belongs to this place; null in the interiors of the game.</summary>
		VRoomThing PieceAt(string tag, Vector3 place)
		{
			VRoomThing nearest = null;
			if (_game.Layout.VRoom == null) return null;
			foreach (var thing in _game.Layout.VRoom.Things)
				if (RoomTags.Of(thing.Model) == tag && (nearest == null || (thing.Root.position - place).sqrMagnitude < (nearest.Root.position - place).sqrMagnitude)) nearest = thing;
			return nearest;
		}

		/// <summary>A part of the stand, in metres from the counter at <paramref name="floor"/>; it looks where the screen looks.</summary>
		Transform Stand(string name, Vector3 at, Quaternion turn, Vector3 size, Color colour)
		{
			var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
			part.name = name;
			UnityEngine.Object.Destroy(part.GetComponent<Collider>());
			part.GetComponent<Renderer>().sharedMaterial = Palette.Paint(_game.Crowd.Basis, colour);
			part.transform.SetParent(_stand);
			part.transform.SetPositionAndRotation(at, turn);
			part.transform.localScale = size;
			return part.transform;
		}

		/// <summary>A foot for the screen of the till and the card reader for guests next to it, on a counter of this height.</summary>
		void TillStand(Vector3 screen, Vector3 way, float counter)
		{
			var turn = Quaternion.LookRotation(way);
			var right = Vector3.Cross(Vector3.up, way);
			var under = new Vector3(screen.x, counter, screen.z) + way * 0.05f;
			Stand("Foot", under + Vector3.up * 0.01f, turn, new Vector3(0.26f, 0.02f, 0.2f), Palette.Muted);
			var high = Mathf.Max(0.02f, screen.y - counter - 0.03f);
			Stand("Neck", under + Vector3.up * (high / 2f), turn, new Vector3(0.05f, high, 0.03f), Palette.Muted);
			// It lies on the side of the guests and looks at them.
			var reader = under + right * 0.33f + way * 0.08f;
			Stand("Reader", reader + Vector3.up * 0.04f, turn * Quaternion.Euler(-18f, 0f, 0f), new Vector3(0.09f, 0.03f, 0.17f), Palette.Ink);
			Stand("ReaderScreen", reader + Vector3.up * 0.057f, turn * Quaternion.Euler(-18f, 0f, 0f), new Vector3(0.07f, 0.004f, 0.06f), Palette.MorningSky);
		}
		static readonly Vector2 Units = new Vector2(720f, 520f);

		void Mount()
		{
			var role = Play.RoleId;
			var body = Palette.Paint(_game.Crowd.Basis, Palette.Ink);
			var spot = Array.Find(_game.Layout.Spots, s => s.Id == (role == RoleIds.Barista ? Spot.Machine : role == RoleIds.Cashier ? Spot.Till : Spot.Butter));
			var eye = spot.Stand + Vector3.up * 1.6f;
			var way = spot.transform.position - spot.Stand;
			way.y = 0f;
			way = way.sqrMagnitude < 0.01f ? Vector3.forward : way.normalized;
			_stand = new GameObject("RoleScreenStand").transform;
			_stand.SetParent(_game.transform, false);
			_screen = MountedScreen.Create("RoleScreen", _stand, role == RoleIds.Barista ? 0.66f : role == RoleIds.Cashier ? 0.47f : 0.48f, Units, body);
			Vector3 place;
			var lean = 0f;
			var top = PieceAt(RoomTags.Machine, spot.transform.position)?.Top ?? MachineTop;
			switch (role)
			{
				case RoleIds.Barista:
					// Fixed on the rail of the machine and tilted down to the face: it never turns, and the hands stay free under it. In a room of VRoom the place is at the front already.
					place = spot.transform.position - way * (_game.Layout.Plan is StandardPlan ? 0.2f : 0f);
					place.y = top + _screen.Size.y / 2f + 0.02f;
					lean = 24f;
					break;
				case RoleIds.Cashier:
					// The till itself, under the face of the guest and leaned back like a tablet on its foot.
					place = spot.transform.position - way * 0.09f;
					place.y = Mathf.Max(spot.transform.position.y - 0.05f, 1.2f);
					lean = -56f;
					_replaced = PieceAt(RoomTags.Till, spot.transform.position);
					if (_replaced == null) break;
					_replaced.Root.gameObject.SetActive(false);
					place.y = _replaced.Piece.Y + 0.2f;
					TillStand(place, way, _replaced.Piece.Y);
					break;
				default:
					// On the wall over the ingredients and under the shelf, where every bowl and bag is in reach.
					place = MountedScreen.PlaceFor(eye, way, 1.2f, out _);
					place.y = 1.33f;
					break;
			}
			_screen.Put(place, role == RoleIds.Cashier ? spot.Stand : place - way, lean);
			if (role != RoleIds.Barista) return;
			{
				// Two short feet between the machine and the screen.
				for (var side = -1; side <= 1; side += 2)
				{
					var foot = GameObject.CreatePrimitive(PrimitiveType.Cube);
					foot.name = "Foot";
					UnityEngine.Object.Destroy(foot.GetComponent<Collider>());
					foot.GetComponent<Renderer>().sharedMaterial = body;
					foot.transform.SetParent(_stand);
					foot.transform.SetPositionAndRotation(new Vector3(place.x, top + 0.03f, place.z) + Vector3.Cross(Vector3.up, way) * (side * 0.2f) + way * 0.13f, Quaternion.LookRotation(way));
					foot.transform.localScale = new Vector3(0.05f, 0.08f, 0.05f);
				}
			}
		}

		// ---- In the hand ----

		RectTransform Hand(string name, float width, float height, float corner)
		{
			var body = name == "Watch" ? _kit.Card(name, _safe, 0, 0, width, height, Palette.Ink, corner) : HandDevice.Shell(_kit.Engine, name, _safe, width, height, corner, 4f);
			body.anchorMin = body.anchorMax = body.pivot = Vector2.zero;
			body.GetComponent<Image>().raycastTarget = false;
			body.anchoredPosition = new Vector2(24f, -height - 40f);
			return body;
		}

		// ---- The pages ----

		void Draw()
		{
			_step = Job.Step;
			_waiting = Job.Waiting;
			_guided = Play.Guided;
			_drawnAlert = _alert != null;
			_live.Clear();
			_arrow = null;
			_far = null;
			if (_page != null) UnityEngine.Object.Destroy(_page.gameObject);
			_kit.Crm(true, DrawPage);
		}

		/// <summary>The program may have a page of its own.</summary>
		bool DrawnByProgram(RectTransform page, Rect area)
		{
			var own = new CrmPage { Kit = _kit, Game = _game, Panel = page, Area = area, RoleId = Play.RoleId, Rebuild = Draw };
			if (!Business.Program.Device(Play.RoleId, own)) return false;
			if (own.Live != null) _live.Add(own.Live);
			return true;
		}

		void DrawPage()
		{
			_posts = PostsNow;
			if (_screen != null)
			{
				_page = _kit.Card("DevicePage", _screen.Page, 0, 0, Units.x, Units.y, CrmLook.Back, 0.4f);
				_padVersion = _pad.Version;
				if (Play.RoleId == RoleIds.Cashier)
				{
					if (!DrawnByProgram(_page, new Rect(0f, 0f, Units.x, Units.y))) _pad.Draw(_page, Units.x, Units.y, false, false);
					return;
				}
				Task(_page, Units.x, Units.y, 30);
				return;
			}
			var kind = InHand;
			var watch = kind == Kind.Watch;
			var edge = watch ? Strap : kind == Kind.Tablet ? TabletEdge : PhoneEdge;
			var size = _hand.sizeDelta - Vector2.one * edge * 2f;
			_page = _kit.Card("DevicePage", _hand, edge, edge, size.x, size.y, watch ? CrmLook.Ink : CrmLook.Back);
			_page.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / (watch ? 2.2f : kind == Kind.Tablet ? 0.8f : 1.9f);
			if (watch)
			{
				if (!DrawnByProgram(_page, new Rect(Vector2.zero, size))) Watch(_page, size.x);
			}
			else if (kind == Kind.Tablet)
			{
				// The pages of a phone are long lists: smaller words, so that all of it is on the tablet too.
				Task(_page, size.x, size.y, Of(Play.RoleId) == Kind.Phone ? 20 : 24);
			}
			else
			{
				Task(_page, size.x, size.y, 22);
				HandDevice.Dot("Camera", _page, size.x / 2f - 7f, 9f, 14f, Color.black);
				var home = _kit.Card("Home", _page, size.x / 2f - 50f, size.y - 11f, 100f, 5f, Palette.Ink, 0.2f);
				home.GetComponent<Image>().raycastTarget = false;
			}
		}

		bool Asking => Job.Asking;
		/// <summary>The guest ordered with the phone: it says how the order goes. In the queue there is nothing to look at.</summary>
		bool HasOrder => Business.Visit != null && Business.Visit.Asked && Business.Visit.Way != VisitWay.Queue;

		/// <summary>The page of the role: the same data the program would show.</summary>
		void Task(RectTransform page, float width, float height, int size)
		{
			const float edge = 22f;
			var inner = width - edge * 2f;
			// A phone has its camera and the time above the title.
			var phone = InHand == Kind.Phone;
			var above = phone ? 26f : 0f;
			var bar = size * 2.2f;
			var header = _kit.Card("Header", page, 0, 0, width, bar + above, Color.white);
			if (phone) header.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / 1.9f;
			_kit.Picture(header, "Logo", _kit.Program().Logo, phone ? 20 : 12, 7 + above, bar - 14);
			_kit.Text(header, PageOf(Play.RoleId), bar + (phone ? 16 : 8), above, width * (phone ? 0.7f : 0.5f), bar, size, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var corner = phone ? _kit.Text(header, "", 28, 4, 90, 28, 18, Palette.Ink, TextAnchor.MiddleLeft, true, false) : _kit.Text(header, "", width * 0.5f, 0, width * 0.5f - edge, bar, size - 3, CrmLook.Primary, TextAnchor.MiddleRight, true, false);
			_live.Add(() => UiBuilder.SetText(corner, UiKit.Clock(Business.ClockHours)));

			var y = bar + above + 14f;
			if (_alert != null)
			{
				var alert = _kit.Card("DeviceAlert", page, 12, y, width - 24, 78, Palette.Danger, 0.6f);
				_kit.Text(alert, _alert, 14, 4, width - 52, 70, size, Palette.Cream, TextAnchor.MiddleLeft, true);
				y += 88f;
			}
			var room = height - y - (phone ? 26f : 14f);
			if (DrawnByProgram(page, new Rect(edge, y, inner, room))) return;
			switch (Play.RoleId)
			{
				case RoleIds.Barista: Bar(page, edge, y, inner, room); break;
				case RoleIds.PastryCook: Display(page, edge, y, inner, room); break;
				case RoleIds.Chef: Kitchen(page, edge, y, inner, room); break;
				case RoleIds.Waiter: Tables(page, edge, y, inner, size); break;
				case RoleIds.Purchasing: Goods(page, edge, y, inner, size); break;
				case RoleIds.Accountant: Bills(page, edge, y, inner, size); break;
				case RoleIds.Marketing: Posts(page, edge, y, inner, size); break;
				case RoleIds.Client: Visit(page, edge, y, inner, size); break;
				default:
					Numbers(page, edge, y, inner, size);
					if (Play.RoleId == RoleIds.Manager && Job.Note != "") Ticket(page, Texts.It("Request"), Job.Note, "", edge, y + size * 7.4f + 30f, inner, size * 5f);
					break;
			}
		}

		// ---- What each of them looks at ----

		/// <summary>A card with a small name, a large line and a smaller one, all in the language of the player.</summary>
		void Ticket(RectTransform page, string name, string title, string text, float x, float y, float width, float height)
		{
			var card = _kit.Card("Ticket", page, x, y, width, height, Color.white);
			_kit.Raw(card, name, 20, height * 0.06f, width - 40, height * 0.22f, Mathf.RoundToInt(height * 0.13f), Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Raw(card, title, 20, height * 0.28f, width - 40, height * 0.38f, Mathf.RoundToInt(height * 0.23f), Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(card, text, 20, height * 0.66f, width - 40, height * 0.28f, Mathf.RoundToInt(height * 0.15f), CrmLook.PrimaryDark, TextAnchor.MiddleLeft, true, false);
		}

		/// <summary>One line of a list: a name, and what is known about it on the right.</summary>
		Text Line(RectTransform page, string name, float x, ref float y, float width, int size)
		{
			var high = size * 1.9f;
			var card = _kit.Card("Line", page, x, y, width, high, Color.white, 0.8f);
			_kit.Text(card, name, 12, 0, width * 0.56f, high, size - 3, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			y += high + 6f;
			return _kit.Text(card, "", width * 0.5f, 0, width * 0.5f - 12, high, size - 4, CrmLook.PrimaryDark, TextAnchor.MiddleRight, true, false);
		}

		/// <summary>The places where an order can go, the one of this order in colour.</summary>
		void Places(RectTransform page, float x, float y, float width, float height, Spot to, int table)
		{
			var places = new (Spot Spot, string Name)[]
			{
				(Spot.HandOver, Texts.It("Queue")), (Spot.Shelf, Texts.It("Online orders")), (Spot.Table, to == Spot.Table ? Texts.It("Table {0}", table + 1) : Texts.It("Table")),
			};
			var part = (width - 24f) / places.Length;
			for (var i = 0; i < places.Length; i++)
			{
				var on = places[i].Spot == to;
				var card = _kit.Card("Place " + places[i].Spot, page, x + i * (part + 12f), y, part, height, on ? CrmLook.Primary : Color.white);
				_kit.Text(card, (i + 1).ToString(), 0, height * 0.08f, part, height * 0.46f, Mathf.RoundToInt(height * 0.36f), on ? Palette.Cream : Palette.Muted, TextAnchor.MiddleCenter, true, false);
				_kit.Text(card, places[i].Name, 6, height * 0.54f, part - 12, height * 0.34f, Mathf.RoundToInt(height * 0.2f), on ? Palette.Cream : Palette.Muted, TextAnchor.MiddleCenter, true, false);
			}
		}

		/// <summary>What to make, and where to put it.</summary>
		void Bar(RectTransform page, float x, float y, float width, float height)
		{
			var order = Business.MyOrder;
			var to = order != null && Job is BaristaJob job ? job.To : Spot.Till;
			var more = new List<string>();
			if (order != null)
			{
				if (order.PlantMilk) more.Add(Texts.It("Plant milk"));
				if (order.SnackId != null) more.Add(Business.ItemName(order.SnackId));
				if (more.Count == 0 && order.Regular != null) more.Add(Texts.It(order.Regular.Name));
			}
			var high = height * 0.6f;
			Ticket(page, Texts.It(order == null ? "Orders" : "Make now"), order != null ? Business.NameOf(order.Drink) : Job.Steps.Count > 0 ? Job.Note : Texts.It("No orders"), string.Join(", ", more), x, y, width, high);
			var queue = _kit.Text(page, "", x, y + 8, width - 20, 36, 26, CrmLook.Primary, TextAnchor.MiddleRight, true, false);
			_live.Add(() => UiBuilder.SetText(queue, Texts.It("Queue: {0}", Business.State.Queue)));
			Places(page, x, y + high + 12f, width, height - high - 12f, to, (Job as BaristaJob)?.Table ?? 0);
		}

		/// <summary>What to finish next for the display, and how much is there.</summary>
		void Display(RectTransform page, float x, float y, float width, float height)
		{
			var high = height * 0.58f;
			Ticket(page, Texts.It("Make next"), Job.Steps.Count > 0 ? Job.Note : Texts.It(Business.State.FreshDesserts >= Business.MostDesserts ? "The display is full" : "Nothing to make from"), "", x, y, width, high);
			Stats(page, x, y + high + 12f, width, height - high - 12f,
				("In the display", () => Texts.It("{0} of {1}", Business.State.FreshDesserts, Business.MostDesserts)), ("Portions in the stock", () => UiKit.Whole(Business.CanBake)));
		}

		void Kitchen(RectTransform page, float x, float y, float width, float height)
		{
			var high = height * 0.58f;
			var to = Job is ChefJob job && job.Steps.Count > 0 ? job.ToShelf ? Texts.It("For the waiter: online orders") : Texts.It("Table {0}", job.Table + 1) : "";
			Ticket(page, Texts.It("Make now"), Job.Steps.Count > 0 ? Job.Note : Texts.It("No orders"), to, x, y, width, high);
			Stats(page, x, y + high + 12f, width, height - high - 12f,
				("Eggs", () => GoodsTexts.Amount(GoodsIds.Eggs, Business.Left(GoodsIds.Eggs))), ("Flour", () => GoodsTexts.Amount(GoodsIds.Flour, Business.Left(GoodsIds.Flour))), ("Butter", () => GoodsTexts.Amount(GoodsIds.Butter, Business.Left(GoodsIds.Butter))));
		}

		void Stats(RectTransform page, float x, float y, float width, float height, params (string Name, Func<string> Value)[] stats)
		{
			var part = (width - (stats.Length - 1) * 12f) / stats.Length;
			for (var i = 0; i < stats.Length; i++)
			{
				var value = MmKit.Stat(_kit, page, stats[i].Name, x + i * (part + 12f), y, part, height);
				var read = stats[i].Value;
				_live.Add(() => UiBuilder.SetText(value, read()));
			}
		}

		void Tables(RectTransform page, float x, float y, float width, int size)
		{
			for (var i = 0; i < 9 && Play.TablePlace(i) is Vector3 place; i++)
			{
				var table = i;
				var state = Line(page, Texts.It("Table {0}", i + 1), x, ref y, width, size);
				_live.Add(() =>
				{
					var mine = Business.TableOrder != null && Job is WaiterJob job && job.Steps.Count > 0 && job.Table == table;
					UiBuilder.SetText(state, Texts.It(mine ? Job.At < 2 ? "Calls you" : "Ordered" : _game.Crowd.SomebodyAt(place) ? "Guests" : "Empty"));
					state.color = mine ? Palette.Danger : CrmLook.Muted;
				});
			}
		}

		/// <summary>What ends first stands first.</summary>
		void Goods(RectTransform page, float x, float y, float width, int size)
		{
			var goods = new List<Ingredient>();
			foreach (var one in Catalog.Ingredients)
				if (Business.UsedPerDay(one.Id) > 0) goods.Add(one);
			double Days(Ingredient one) => Business.Left(one.Id) / Business.UsedPerDay(one.Id);
			goods.Sort((a, b) => Days(a).CompareTo(Days(b)));
			for (var i = 0; i < goods.Count && i < 10; i++)
			{
				var one = goods[i];
				var left = Line(page, one.Name, x, ref y, width, size);
				_live.Add(() =>
				{
					UiBuilder.SetText(left, GoodsTexts.Amount(one, Business.Left(one.Id)));
					left.color = Business.RunsOutToday(one.Id) ? Palette.Danger : CrmLook.Muted;
				});
			}
		}

		void Bills(RectTransform page, float x, float y, float width, int size)
		{
			var payments = Business.NextPayments();
			for (var i = 0; i < payments.Count && i < 9; i++)
			{
				var payment = payments[i];
				if (payment.Amount >= 0) continue;
				var amount = Line(page, Texts.It(BillsPanel.Name(payment.Kind)), x, ref y, width, size);
				amount.text = UiKit.Money(-payment.Amount);
				amount.color = payment.Late ? Palette.Danger : CrmLook.Muted;
				_kit.Text(page, Business.Written(payment.Day), x + 12, y - 8, width - 24, size, size - 7, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				y += size;
			}
		}

		(int, long, long) _posts;
		(int, long, long) PostsNow => (Business.PlanVersion, Business.Day, Business.State.Page.LastId);

		void Posts(RectTransform page, float x, float y, float width, int size)
		{
			for (var i = 0; i < Business.PlanDays && y + size * 2f < page.sizeDelta.y; i++)
			{
				var day = Business.Day + i;
				var state = Line(page, Business.Written(day).Substring(0, 5), x, ref y, width, size);
				var ready = Business.PlannedOn(day) != null || Business.PostedOn(day) != null;
				state.text = Texts.It(Business.PostedOn(day) != null ? "Online" : ready ? "Ready" : "No post");
				state.color = ready ? CrmLook.PrimaryDark : CrmLook.Muted;
			}
		}

		void Visit(RectTransform page, float x, float y, float width, int size)
		{
			var visit = Business.Visit;
			if (visit == null || visit.Drink == null) return;
			Ticket(page, BrandView.NameOf(Business), VisitTexts.What(visit), visit.Way == VisitWay.Table && Job is ClientJob client ? Texts.It("Table {0}", client.Table + 1) : Texts.It("Online order"), x, y, width, size * 6f);
			var state = _kit.Text(page, "", x, y + size * 6.6f, width, size * 4f, size + 1, CrmLook.PrimaryDark, TextAnchor.UpperLeft, true);
			_live.Add(() => UiBuilder.SetText(state, Business.Visit == null ? "" : VisitTexts.Now(Business)));
		}

		void Numbers(RectTransform page, float x, float y, float width, int size)
		{
			(string Name, Func<string> Value) first = ("Team here", () => UiKit.Whole(Business.PeopleHere));
			if (Play.RoleId == RoleIds.Owner) first = ("Profit today", () => UiKit.Signed(Business.State.Today.Profit));
			var rows = new (string Name, Func<string> Value)[]
			{
				first,
				("Served", () => UiKit.Whole(Business.State.Today.Served)),
				("Rating", () => Business.State.Rating.ToString("0.0")),
				("In the queue", () => UiKit.Whole(Business.State.Queue)),
			};
			for (var i = 0; i < rows.Length; i++)
			{
				var row = rows[i];
				var half = (width - 10f) / 2f;
				var value = MmKit.Stat(_kit, page, row.Name, x + i % 2 * (half + 10f), y + i / 2 * (size * 3.7f + 10f), half, size * 3.7f);
				_live.Add(() => UiBuilder.SetText(value, row.Value()));
			}
		}

		/// <summary>Where it is dirty: an arrow, the way in metres and the place.</summary>
		void Watch(RectTransform page, float size)
		{
			var clock = _kit.Text(page, "", 0, 12, size, 34, 24, CrmLook.Border, TextAnchor.MiddleCenter, true, false);
			_live.Add(() => UiBuilder.SetText(clock, UiKit.Clock(Business.ClockHours)));
			var arrow = _arrow = UiKit.Arrow(page, 92f, Palette.Terracotta);
			arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 1f);
			arrow.anchoredPosition = new Vector2(0f, -100f);
			_far = _kit.Text(page, "", 0, 150, size, 40, 30, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			_kit.Text(page, Job.Step == null ? "" : Job.Step.Spot == Spot.Stain ? "Floor" : Job.Step.Spot == Spot.Table ? Texts.It("Table {0}", Job.Step.Index + 1) : "Cleaning corner", 22, 190, size - 44, 44, 26, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			var clean = _kit.Text(page, "", 0, 236, size, 34, 21, CrmLook.Border, TextAnchor.MiddleCenter, false, false);
			_live.Add(() => UiBuilder.SetText(clean, Texts.It("Clean: {0}%", Math.Round(Business.State.Cleanliness * 100))));
		}

		// ---- Every frame ----

		public void Update()
		{
			if (_page == null) return;
			if (_alert != null && Time.time > _alertUntil) _alert = null;
			var next = _step != Job.Step;
			if (next || (Play.RoleId == RoleIds.Cashier && _padVersion != _pad.Version) || (Play.RoleId == RoleIds.Marketing && _posts != PostsNow) || _waiting != Job.Waiting || _guided != Play.Guided || _drawnAlert != (_alert != null) || (_alert != null && _alertUntil - Time.time > 8.95f))
			{
				Draw();
				if (next && Job.Step != null && !Job.Showing) _held.Notice(5f);
				_nextLive = 0f;
			}
			if (Time.time >= _nextLive)
			{
				_nextLive = Time.time + 0.2f;
				foreach (var action in _live) action();
			}
			if (_hand == null) return;

			// Whoever looks for the next place keeps the hand up. The owner and a guest have nothing else to hold.
			_held.Keep = !Play.OnDevice && !Play.Paused && (Play.RoleId == RoleIds.Client ? HasOrder && !Asking : Play.Guided || Play.RoleId == RoleIds.Owner);
			if (Play.OnDevice || (Play.RoleId == RoleIds.Client && !_held.Keep)) _held.PutAway();
			_held.Update(Time.deltaTime);
			var low = CameraPad.IsTouch ? 312f : 24f;
			var height = _hand.sizeDelta.y;
			_hand.anchoredPosition = new Vector2(24f + _held.Shake * 7f, Mathf.Lerp(-height - 40f, low, _held.Up));
			if (_arrow != null) Point();
		}

		void Point()
		{
			var target = Play.NextSpot();
			_arrow.gameObject.SetActive(target != null);
			if (target == null)
			{
				UiBuilder.SetText(_far, "");
				return;
			}
			var way = new Bearing(Play.Motor.transform.position, _lens.transform.eulerAngles.y, target.transform.position);
			_arrow.localRotation = Quaternion.Euler(0f, 0f, -way.Turn);
			UiBuilder.SetText(_far, Play.Focus == target ? Texts.It("Here") : Texts.It("{0} m", Mathf.Max(1, Mathf.RoundToInt(way.Distance))));
		}
	}
}

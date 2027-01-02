using ITKamianets.Engine.People;
using System.Collections.Generic;
using System;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.CharacterView;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.Work;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What the player did in one shift.</summary>
	public sealed class ShiftSummary
	{
		public string RoleId;
		/// <summary>The owner stays in the shop and does something else now.</summary>
		public bool GoesOn;
		public int Tasks;
		public double Quality;
		public double Money;
		public int Minutes;
		public int Desserts;
		public double Clean;
		/// <summary>The last visit as a guest.</summary>
		public Visit Visit;
		/// <summary>The player went out of the door and away, without a button.</summary>
		public bool WalkedOut;
		/// <summary>What the player can do alone since this shift.</summary>
		public readonly List<Skill> Mastered = new List<Skill>();
	}

	/// <summary>
	/// The player inside the shop: switches between the overhead view and first person, finds what the player looks at and
	/// passes presses to the <see cref="RoleJob"/>. Walking and looking are the Character View constructor's.
	/// </summary>
	public sealed class RolePlay : MonoBehaviour
	{
		const float LookAngle = 26f;
		const float PhotoAngle = 14f;
		const float PhotoDistance = 6.5f;
		const float NearPerson = 0.62f;
		/// <summary>Metres from the door: so far away nobody is at work any more.</summary>
		public const float LeavesAt = 3.4f;
		const float SaysSoAt = 1.9f;

		public CoffeeShopGame Game;
		public CharacterMotor Motor;
		public CharacterViewCamera View;
		public OverheadCamera Overhead;
		public Camera Lens;
		/// <summary>Ceiling and the walls the overhead view leaves out.</summary>
		public GameObject Room;
		/// <summary>The other side of the road: from above it would stand in front of the camera.</summary>
		public GameObject[] Across = new GameObject[0];
		public GameObject Hands;
		/// <summary>In the order of <see cref="Item"/>.</summary>
		public GameObject[] Items = new GameObject[0];
		public WorkSpot[] Stains = new WorkSpot[0];
		public WorkSpot[] Guests = new WorkSpot[0];

		public RoleJob Job { get; private set; }
		public string RoleId { get; private set; }
		/// <summary>The player is the owner, also while they do the work of somebody else.</summary>
		public bool AsOwner { get; private set; }
		/// <summary>Whose phone or tablet is in the pocket.</summary>
		public string DeviceOf => AsOwner ? RoleIds.Owner : RoleId;
		public bool Playing => Job != null;
		/// <summary>The place that is worked at when the player presses now; null when nothing is close enough.</summary>
		public WorkSpot Focus { get; private set; }
		/// <summary>A menu is open over the shift.</summary>
		public bool Paused { get; set; }
		/// <summary>The player looks at the phone or the tablet in the hand: nobody walks, but the shop goes on.</summary>
		public bool OnDevice { get; set; }
		/// <summary>The hands are free for the phone or the tablet.</summary>
		public bool CanTakeDevice => Playing && !Paused && !Job.Running && !Job.Asking && !Job.Showing;
		/// <summary>The colleague who helps while the player is new.</summary>
		public Mentor Mentor { get; private set; }
		/// <summary>Nothing was done for a while: the player may have forgotten what comes next.</summary>
		public bool Stuck => Playing && Job.Step != null && !Job.Running && !Job.Asking && _idle > (Job.Help == Help.Alone ? 15f : 8f);
		/// <summary>The next place is marked and the step is written in the list.</summary>
		public bool Guided => Playing && (Job.Showing || Job.Help == Help.Tell || Stuck);

		/// <summary>
		/// What the player thinks: what to do next when nobody is here to say it. The devices only show the business. Null when
		/// somebody else speaks or there is nothing to think about.
		/// </summary>
		public (string Title, string Text)? Thought
		{
			get
			{
				if (!Playing || Paused || OnDevice) return null;
				if (IsLeaving) return (Texts.It("You think"), Texts.It(Job is ClientJob ? "A few more steps and I go away." : "A few more steps and I leave work."));
				if (Job.Showing) return null;
				var step = Job.Step;
				if (step?.Spot == Spot.Cleaning && Job.Asking) return (Texts.It("You think"), step.Question.Text);
				if (Mentor.Line != null) return null;
				if (step == null) return string.IsNullOrEmpty(Job.Waiting) ? ((string, string)?)null : (Texts.It("You think"), Job.Waiting);
				if (step.Says != null || step.InApp) return null;
				var guest = Job is ClientJob;
				if (guest && step.Kind == StepKind.Choose) return (Texts.It("You think"), step.Question.Text);
				if (Job.Running || Job.Asking || !(guest || Stuck)) return null;
				return (step.Text, step.Tip ?? "");
			}
		}

		public event Action Started;
		public event Action<ShiftSummary> Ended;
		public event Action<WorkResult> TaskFinished;

		readonly List<WorkSpot> _spots = new List<WorkSpot>();
		ShiftSummary _summary;
		PersonView _visitor;
		int _visitorLook = 31;
		float _overheadView, _overheadNear;
		float _nextSound;
		bool _pressed, _held;
		float _idle;
		JobStep _idleStep;

		/// <summary>Called by the game after the business accepted the shift.</summary>
		/// <param name="at">Where the owner stood before taking over this work; null to begin at the usual place.</param>
		public void Begin(string roleId, ShopLayout layout, bool asOwner = false, Vector3? at = null, float yaw = 0f, float pitch = 0f)
		{
			RoleId = roleId;
			AsOwner = asOwner;
			_summary = new ShiftSummary { RoleId = roleId };
			Job = Jobs.Create(roleId, Game.Business, unchecked((int)Game.Business.State.Tick * 397 ^ (int)Game.Business.State.CustomerNumber));
			_idle = 0f;
			if (Mentor == null) Mentor = new Mentor(this);
			Job.Marked += Mentor.Judged;
			if (Job is GuestJob guests)
			{
				guests.GuestIsHere = () => Game.Business.MyOrder?.Way != VisitWay.Queue || Game.Crowd.HeldIsHere;
				guests.PutGuest = table => Game.Crowd.PutHeld(table, TablePlaces());
			}
			if (Job is ClientJob client)
			{
				client.Joined += Game.Crowd.JoinPlayer;
				client.IsHanded = () => !Game.Crowd.PlayerWaits;
				client.IsOutside = () => Outside;
				client.Over += visit =>
				{
					_summary.Visit = visit;
					Game.Crowd.FreeKept();
				};
				client.FreeTable = () => Game.Crowd.KeepTable(TablePlaces());
			}
			if (Job is WaiterJob waiter) waiter.BusyTable = BusyTable;
			if (Job is ChefJob chef) chef.BusyTable = BusyTable;
			Job.StepDone += OnStepDone;
			Job.Finished += OnFinished;
			Arrange(layout.Plan);
			_spots.Clear();
			_spots.AddRange(layout.Spots);
			_spots.AddRange(Stains);
			_spots.AddRange(Guests);
			if (roleId == RoleIds.Client) AddGuestPlaces();
			var staff = roleId == RoleIds.Barista || roleId == RoleIds.Chef;
			if (staff || roleId == RoleIds.Client || roleId == RoleIds.Waiter) AddShelf(layout.Plan, staff);

			_overheadView = Lens.fieldOfView;
			_overheadNear = Lens.nearClipPlane;
			Overhead.enabled = false;
			Lens.nearClipPlane = 0.05f;
			layout.ShowInside(Room, true);
			foreach (var side in Across) side.SetActive(true);
			Hands.SetActive(true);
			Motor.gameObject.SetActive(true);
			var start = roleId == RoleIds.Client ? layout.Plan.LookIn()[0] : roleId == RoleIds.Owner ? layout.Plan.OwnerFree.At : layout.Plan.Start(roleId);
			if (at != null) start = at.Value;
			Motor.Teleport(start, at != null ? yaw : 180f);
			View.Target = Motor;
			View.enabled = true;
			// The colleague waits at the place of work, not in front of the owner's nose.
			Mentor.Begin(roleId, at != null && !Catalog.IsVisitor(roleId) ? layout.Plan.Start(roleId) : start);
			Job.CanBeShown = Mentor.Here;
			if (Mentor.Here && !Game.Business.WasShown(roleId))
			{
				// Out of the way of the colleague, who works at the counter first.
				if (at == null) Motor.Teleport(layout.Plan.Aside(roleId, start), 180f);
				LookAt(Mentor.Place + Vector3.up * 1.3f);
			}
			else if (at != null) View.SetLook(yaw, pitch);
			else if (roleId == RoleIds.Client) View.SetLook(0f, 4f);
			else if (Catalog.IsVisitor(roleId)) LookAt(layout.Plan.Till + Vector3.up * 1.3f);
			else if (layout.VRoom != null && NextSpot() is WorkSpot first) LookAt(first.transform.position);
			else View.SetLook(180f, 12f);
			Paused = OnDevice = false;
			HoldDoor();
			Started?.Invoke();
			Show();
		}

		// ---- The door to the street ----

		static readonly Vector3 DoorAt = new Vector3(ShopPlaces.DoorX, 0f, -ShopPlaces.HalfDepth);
		BoxCollider _door;

		/// <summary>The player is on the street.</summary>
		public bool Outside => Playing && !Game.Layout.Plan.InShop(Motor.transform.position);
		/// <summary>How far away from the door on the street, in metres; 0 inside.</summary>
		public float FromDoor => Outside ? Flat(Motor.transform.position - DoorAt) : 0f;
		/// <summary>A few steps more and the shift is over.</summary>
		public bool IsLeaving => FromDoor > SaysSoAt;
		/// <summary>A guest in front of the closed shop. Whoever is inside can always go out.</summary>
		public bool DoorIsShut => Job is ClientJob && !Game.Business.DoorsAreOpen && _onStreet;

		/// <summary>Clear of the doorway: a door that shuts earlier would catch whoever walks out.</summary>
		bool _onStreet;

		void HoldDoor()
		{
			if (!Outside) _onStreet = false;
			else if (Motor.transform.position.z < DoorAt.z - 0.5f) _onStreet = true;
			if (_door == null)
			{
				_door = new GameObject("ShutDoor").AddComponent<BoxCollider>();
				_door.transform.SetParent(transform, false);
			}
			var size = Game.Layout.Plan.Door;
			_door.transform.position = DoorAt + new Vector3(0f, size.y / 2f, -0.1f);
			_door.size = new Vector3(size.x, size.y, 0.12f);
			if (_door.gameObject.activeSelf != DoorIsShut) _door.gameObject.SetActive(DoorIsShut);
		}

		/// <summary>True when the player went away and the shift is over.</summary>
		bool WentAway()
		{
			// With an order to go the visit ends in the door, not at a button.
			if (Outside && !Job.Running && Job.Step?.Spot == Spot.Exit) Job.Press(Spot.Exit);
			// A step off the edge of the world is a way out too.
			if (FromDoor < LeavesAt && Motor.transform.position.y > -3f) return false;
			_summary.WalkedOut = true;
			Game.EndShift();
			return true;
		}

		/// <summary>Where the places on the floor are in the scene, for the interiors built with it.</summary>
		SpotPlace[] _guestPlaces, _stainPlaces;

		void Arrange(ShopPlan plan)
		{
			_guestPlaces ??= Array.ConvertAll(Guests, spot => new SpotPlace(spot.transform.position, spot.Stand));
			_stainPlaces ??= Array.ConvertAll(Stains, spot => new SpotPlace(spot.transform.position, spot.Stand));
			Move(Guests, plan.Guests ?? _guestPlaces);
			Move(Stains, plan.Stains ?? _stainPlaces);
		}

		WorkSpot _queuePlace, _pickup;

		void AddGuestPlaces()
		{
			if (_queuePlace == null)
			{
				_queuePlace = Make(Spot.Queue);
				_pickup = Make(Spot.Pickup);
			}
			_spots.Add(_queuePlace);
			_spots.Add(_pickup);
			MoveGuestPlaces();
		}

		WorkSpot _shelf, _exit;

		void AddShelf(ShopPlan plan, bool staff)
		{
			if (_shelf == null)
			{
				_shelf = Make(Spot.Shelf);
				_exit = Make(Spot.Exit);
			}
			_shelf.Stand = staff ? plan.PickupInside : plan.Pickup.Stand;
			_shelf.transform.position = plan.Pickup.At + Vector3.up * 0.12f;
			var door = plan.LookIn();
			_exit.Stand = door[1];
			_exit.transform.position = door[0] + Vector3.up * 1.2f;
			_exit.Reach = 1.6f;
			_spots.Add(_shelf);
			_spots.Add(_exit);
		}

		// ---- Tables and the people at them ----

		List<Vector3> TablePlaces()
		{
			var places = new List<Vector3>();
			for (var i = 0; TablePlace(i) is Vector3 place; i++) places.Add(place);
			return places;
		}

		/// <summary>The table with this number; null when there is none.</summary>
		public Vector3? TablePlace(int index)
		{
			foreach (var spot in Game.Layout.Spots)
				if (spot.Id == Spot.Table && spot.Index == index) return spot.transform.position;
			return null;
		}

		int BusyTable()
		{
			var tables = TablePlaces();
			var first = tables.Count == 0 ? 0 : UnityEngine.Random.Range(0, tables.Count);
			for (var i = 0; i < tables.Count; i++)
				if (Game.Crowd.GuestAt(tables[(first + i) % tables.Count]) != null) return (first + i) % tables.Count;
			return -1;
		}

		/// <summary>Over the head of whoever talks to the player now; null when nobody does.</summary>
		public Vector3? Speaker { get; private set; }

		/// <summary>Finds who talks, and puts somebody at the table when the crowd has nobody for it.</summary>
		void FindSpeaker()
		{
			Speaker = null;
			var step = Job.Step;
			var business = Game.Business;
			var up = Vector3.up * 1.85f;
			if (Job is CashierJob) Speaker = (Game.Crowd.HeldPlace ?? Game.Layout.Plan.Till) + up;
			else if (Job is WaiterJob && step != null)
			{
				var index = -1;
				foreach (var other in Job.Steps)
					if (other.Spot == Spot.Table) index = other.Index;
				if (!(TablePlace(index) is Vector3 table)) return;
				// They answer to the back of the waiter too, but only at the table.
				if (Game.Crowd.GuestAt(table) is Vector3 guest) Speaker = guest + Vector3.up * 1.45f;
				else Speaker = StandIn(table, false) + up;
			}
			else if (Job is ClientJob client && step != null)
			{
				if (client.Way == VisitWay.Queue)
				{
					foreach (var spot in Game.Layout.Spots)
						if (spot.Id == Spot.Till) Speaker = spot.Stand + up;
					return;
				}
				var visit = business.Visit;
				var wanted = visit != null && (visit.WaiterAt > 0 && business.State.Tick < visit.WaiterAt + 6 || visit.State == VisitState.Carried || (visit.WaiterAt > 0 && visit.State == VisitState.Seated));
				Game.Staff.WaiterCall = null;
				if (!wanted || !(TablePlace(client.Table) is Vector3 mine)) return;
				var beside = Beside(mine);
				Game.Staff.WaiterCall = beside;
				if (Game.Staff.WaiterPlace is Vector3 waiter) Speaker = waiter + up;
				else if (!business.WaiterComes) Speaker = StandIn(mine, true) + up;
			}
		}

		Vector3 Beside(Vector3 table)
		{
			var stand = table;
			foreach (var spot in Game.Layout.Spots)
				if (spot.Id == Spot.Table && spot.transform.position == table) stand = spot.Stand;
			return Game.Layout.Plan.Near(stand, stand.x >= Motor.transform.position.x ? 1f : -1f, false);
		}

		Vector3 StandIn(Vector3 table, bool staff)
		{
			var at = Beside(table);
			ShowPerson(at, staff);
			return at;
		}

		WorkSpot Make(Spot id)
		{
			var spot = new GameObject("Spot" + id).AddComponent<WorkSpot>();
			spot.transform.SetParent(transform, false);
			spot.Id = id;
			return spot;
		}

		/// <summary>The end of the queue before the player joins, then their own place in it.</summary>
		void MoveGuestPlaces()
		{
			var plan = Game.Layout.Plan;
			var place = Game.Crowd.PlayerPlace;
			_queuePlace.Stand = plan.Queue(place);
			_queuePlace.transform.position = _queuePlace.Stand + Quaternion.Euler(0f, plan.QueueYaw(place), 0f) * Vector3.forward * 0.9f + Vector3.up * 1.25f;
			_pickup.Stand = plan.Till;
			_pickup.transform.position = plan.Till + Quaternion.Euler(0f, plan.QueueYaw(0), 0f) * Vector3.forward * 0.75f + Vector3.up * 1.15f;
		}

		static void Move(WorkSpot[] spots, SpotPlace[] places)
		{
			for (var i = 0; i < spots.Length; i++)
			{
				spots[i].transform.position = places[i].At;
				spots[i].Stand = places[i].Stand;
			}
		}

		/// <param name="goesOn">The owner only changes the work and stays in the shop.</param>
		public void End(bool goesOn = false)
		{
			if (!Playing) return;
			var summary = _summary;
			summary.GoesOn = goesOn;
			summary.Tasks = Job.Done;
			summary.Quality = Job.AverageQuality;
			Job = null;
			RoleId = null;
			AsOwner = false;
			Focus = null;
			Paused = OnDevice = false;
			Mentor.End();
			Game.Business.EndShift();
			Game.Business.EndVisit();
			Game.Crowd.ReleasePlayer();
			Game.Crowd.FreeKept();
			Game.Staff.WaiterCall = null;
			Speaker = null;
			Game.Crowd.ReleaseHeld();

			View.enabled = false;
			Motor.gameObject.SetActive(false);
			if (_door != null) _door.gameObject.SetActive(false);
			Game.Layout.ShowInside(Room, false);
			foreach (var side in Across) side.SetActive(false);
			Hands.SetActive(false);
			foreach (var stain in Stains) stain.gameObject.SetActive(false);
			if (_visitor != null) _visitor.gameObject.SetActive(false);
			foreach (var person in PersonView.All) person.Hide(false);
			Game.ShowGoods();
			EngineInput.Default.PlayerEnabled = true;
			Lens.fieldOfView = _overheadView;
			Lens.nearClipPlane = _overheadNear;
			Overhead.enabled = true;
			Overhead.Snap();
			Ended?.Invoke(summary);
		}

		// ---- The hands of the player ----

		/// <summary>One press on what the player looks at, or stops the running needle.</summary>
		public void Act()
		{
			if (!Playing || Job.Showing) return;
			_idle = 0f;
			if (Job.Running)
			{
				Job.Press(Job.Step.Spot);
				return;
			}
			if (Job.Step == null) return;
			if (Job.Step.Anywhere)
			{
				Job.Press(Job.Step.Spot);
				return;
			}
			if (Focus == null) return;
			var step = Job.Step;
			if (step.Kind == StepKind.Photo && Job is MarketingJob marketing) marketing.Draft.View = PhotoBooth.ViewOf(Lens);
			Job.Press(Focus.Id, step.Kind == StepKind.Photo ? PhotoAim(Focus) : 1);
			if (step.Kind == StepKind.Timing) Hear(step);
			else if (step.Kind == StepKind.Recipe) Game.Sounds.Play(ShopSound.Click);
		}

		/// <summary>Keeps the button down for this frame; the real buttons do the same.</summary>
		public void HoldNow() => _held = true;

		/// <summary>Puts the player in front of a place, looking at it.</summary>
		public void GoTo(WorkSpot spot, bool photo = false)
		{
			Motor.Teleport(photo ? Game.Layout.Plan.PhotoStand(spot) : spot.Stand, 0f);
			LookAt(spot.transform.position);
		}

		public void LookAt(Vector3 point)
		{
			var to = point - (Motor.transform.position + Vector3.up * Motor.Settings.StandingEyeHeight);
			var turn = Quaternion.LookRotation(to).eulerAngles;
			View.SetLook(turn.y, Mathf.DeltaAngle(0f, turn.x));
		}

		/// <summary>Turns to somebody who speaks, so that their face is over the middle of the screen: under it are the buttons.</summary>
		public void Face(Vector3 overHead)
		{
			var eye = Motor.transform.position + Vector3.up * Motor.Settings.StandingEyeHeight;
			var flat = new Vector2(overHead.x - eye.x, overHead.z - eye.z).magnitude;
			var lift = Mathf.Atan2(overHead.y - eye.y, flat) - 20f * Mathf.Deg2Rad;
			LookAt(new Vector3(overHead.x, eye.y + flat * Mathf.Tan(Mathf.Max(lift, -1.2f)), overHead.z));
		}

		/// <summary>The places of the step to do now (several only for a recipe).</summary>
		public IEnumerable<WorkSpot> Targets()
		{
			if (!Playing || Job.Step == null) yield break;
			foreach (var spot in _spots)
				if (Job.Uses(spot.Id, spot.Index)) yield return spot;
		}

		/// <summary>The one place to work at next: of a recipe, what is still missing in the bowl.</summary>
		public WorkSpot NextSpot()
		{
			foreach (var spot in Targets())
			{
				if (Job.Step.Kind != StepKind.Recipe) return spot;
				foreach (var part in Job.Step.Recipe)
					if (part.Spot == spot.Id && Job.InBowl(spot.Id) < part.Count) return spot;
			}
			return null;
		}

		void Update()
		{
			if (!Playing) return;
			if (Game.Business.MyOrder != null) Game.Crowd.HoldFirst();
			if (Job is ClientJob) MoveGuestPlaces();
			if (!Paused)
			{
				Job.Update(Time.deltaTime);
				if (_idleStep != Job.Step) _idle = 0f;
				_idleStep = Job.Step;
				_idle += Time.deltaTime;
				Mentor.Update();
				// A machine is heard as long as it runs.
				if (Job.Running && Time.time >= _nextSound) Hear(Job.Step);
			}

			var input = EngineInput.Default;
			var walking = !Paused && !OnDevice && !Job.Asking;
			if (input.PlayerEnabled != walking) input.PlayerEnabled = walking;
			else if (walking)
			{
				_pressed = input.Player.Interact.WasPressedThisFrame() || input.Player.Primary.WasPressedThisFrame();
				_held |= input.Player.Interact.IsPressed() || input.Player.Primary.IsPressed();
			}
			Focus = walking && !Job.Showing ? Find() : null;
			// A click only looks around while the colleague shows; the key means "let me try".
			if (_pressed && Job.Showing && input.Player.Interact.WasPressedThisFrame()) TakeOver();
			else if (_pressed) Act();
			if (Playing && _held && Focus != null && Job.Step?.Kind == StepKind.Hold)
			{
				if (Time.time >= _nextSound)
				{
					_nextSound = Time.time + 0.45f;
					Game.Sounds.Play(ShopSound.Scrub);
				}
				Job.Hold(Time.deltaTime);
				_idle = 0f;
			}
			_pressed = _held = false;
			HoldDoor();
			if (!Paused && !OnDevice && WentAway()) return;
			Show();
		}

		void Hear(JobStep step)
		{
			if (step.Sound != ShopSound.Pour && step.Sound != ShopSound.Grind) return;
			_nextSound = Time.time + 1.35f;
			Game.Sounds.Play(step.Sound);
		}

		/// <summary>The player has seen enough and does the rest.</summary>
		public void TakeOver()
		{
			if (Playing) Job.TakeOver();
		}

		WorkSpot Find()
		{
			WorkSpot best = null;
			var photo = Job.Step?.Kind == StepKind.Photo;
			var closest = photo ? PhotoAngle : LookAngle;
			var eye = Lens.transform.position;
			foreach (var spot in Targets())
			{
				var to = spot.transform.position - eye;
				if (photo ? to.magnitude > PhotoDistance : Flat(spot.Stand - Motor.transform.position) > spot.Reach) continue;
				var angle = Vector3.Angle(Lens.transform.forward, to);
				if (angle >= closest) continue;
				closest = angle;
				best = spot;
			}
			return best;
		}

		double PhotoAim(WorkSpot spot)
		{
			var to = spot.transform.position - Lens.transform.position;
			var centred = 1f - Mathf.Clamp01((Vector3.Angle(Lens.transform.forward, to) - 3f) / 14f);
			// Too close cuts the subject off, too far makes it tiny.
			var distance = to.magnitude;
			var framed = distance < 1.2f ? 0.5f : distance > 4.5f ? 0.7f : 1f;
			return centred * framed;
		}

		static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

		void OnStepDone(JobStep step)
		{
			if (step.Kind != StepKind.Timing && step.Kind != StepKind.Hold) Game.Sounds.Play(step.Sound);
		}

		void OnFinished(WorkResult result)
		{
			Mentor.TaskFinished(result);
			if (result.Mastered) _summary.Mastered.Add(result.Skill);
			if (!result.Shown) _summary.Money += (result.Sale?.Amount ?? 0) + result.Tip + (result.Failure?.Money ?? 0);
			_summary.Minutes += result.Minutes;
			_summary.Desserts += result.Desserts;
			_summary.Clean += result.Clean;
			if (result.Sale != null) Game.Crowd.ServeHeld(result.Sale.Value);
			else Game.Sounds.Play(ShopSound.Good);
			TaskFinished?.Invoke(result);
		}

		// ---- What the task needs in the scene ----

		void Show()
		{
			var hand = Job.Showing ? Item.None : Job.Step?.Hand ?? Item.None;
			for (var i = 0; i < Items.Length; i++)
				if (Items[i] != null && Items[i].activeSelf != (i == (int)hand)) Items[i].SetActive(i == (int)hand);

			foreach (var stain in Stains) Switch(stain.gameObject, Waits(Spot.Stain, stain.Index));
			WorkSpot place = null;
			foreach (var guest in Guests)
				if (Waits(Spot.Guest, guest.Index)) place = guest;
			_shownPerson = false;
			if (place != null) ShowPerson(place.transform.position, false);
			FindSpeaker();
			if (!_shownPerson && _visitor != null) Switch(_visitor.gameObject, false);
			if (Job is PurchasingJob stock) Game.Layout.ShowStock(stock.Beans, stock.Milk, stock.Cups);

			// Nobody is walked through with open eyes.
			var eye = Motor.transform.position;
			foreach (var person in PersonView.All) person.Hide(Flat(person.transform.position - eye) < NearPerson);
		}

		static void Switch(GameObject target, bool on)
		{
			if (target.activeSelf != on) target.SetActive(on);
		}

		bool Waits(Spot spot, int index)
		{
			for (var i = Job.At; i < Job.Steps.Count; i++)
				if (Job.Steps[i].Spot == spot && Job.Steps[i].Index == index) return true;
			return false;
		}

		bool _shownPerson;

		/// <summary>Somebody who stands here only for this task, and looks at the player.</summary>
		void ShowPerson(Vector3 at, bool staff)
		{
			_shownPerson = true;
			if (_visitor == null) _visitor = Instantiate(Game.Crowd.PersonPrefab, transform);
			at.y = 0f;
			if (!_visitor.gameObject.activeSelf || Flat(_visitor.transform.position - at) > 0.1f)
			{
				_visitor.gameObject.SetActive(true);
				_visitor.Dress(Game.Crowd.Basis, _visitorLook += 5, staff, Palette.Brand);
				_visitor.Place(at, 180f);
			}
			var to = Motor.transform.position - at;
			_visitor.Face(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
		}
	}
}

using ITKamianets.Engine.People;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.VRoom;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>Interiors from VRoom in the real scene. The network is the folder Rooms~, whose make.py draws the rooms.</summary>
	public sealed class RoomPlayTests
	{
		const string Small = "00000000000000000000000000000001", Big = "00000000000000000000000000000002", Empty = "00000000000000000000000000000003";
		static readonly Dictionary<string, string> Files = new Dictionary<string, string> { [Small] = "small", [Big] = "big", [Empty] = "empty" };
		/// <summary>Set to a folder to get pictures of the rooms.</summary>
		static readonly string Shots = Environment.GetEnvironmentVariable("ROOM_SHOTS");

		string _directory;
		long _now;
		CoffeeShopGame _game;
		bool _online;
		string _otherwise;
		/// <summary>So many times the project was saved again in VRoom.</summary>
		int _newer;
		/// <summary>Answers wait until this is over.</summary>
		bool _slow;

		static string Folder => Path.Combine(Application.dataPath, "Tests", "Rooms~");

		[SetUp]
		public void SetUp()
		{
			_directory = Path.Combine(Application.temporaryCachePath, "coffee-shop-rooms-" + Guid.NewGuid().ToString("N"));
			_now = 1_800_000_000_000;
			_online = true;
			_otherwise = null;
			_newer = 0;
			_slow = false;
			CoffeeShopGame.SaveDirectory = _directory;
			CoffeeShopGame.Now = () => _now;
			CoffeeShopGame.NewSeed = () => 0;
			CoffeeShopGame.Today = () => new System.DateTime(2027, 3, 1);
			Say.Fixed = Language.English;
			RoomLibrary.Ask = Answer;
		}

		[TearDown]
		public void TearDown()
		{
			_slow = false;
			if (_game != null) Leave();
			RoomLibrary.Ask = null;
			CoffeeShopGame.SaveDirectory = null;
			Say.Fixed = null;
			Say.Use(Language.English);
			CoffeeShopGame.Now = CoffeeShopGame.RealNow;
			Time.timeScale = 1f;
			if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
		}

		async Task<VRoomClient.Answer> Answer(string address, string body)
		{
			await Task.Yield();
			while (_slow) await Task.Yield();
			if (!_online) return new VRoomClient.Answer(0, null);
			var name = address.Substring(address.LastIndexOf('/') + 1);
			if (body != null) name = "catalog.json";
			else if (Files.TryGetValue(name, out var room)) name = (_otherwise ?? room) + ".json";
			var path = Path.Combine(Folder, name);
			if (_newer > 0 && body == null && name.EndsWith(".json") && File.Exists(path)) return new VRoomClient.Answer(200, Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("\"revision\":{\"integerValue\":\"7\"}", "\"revision\":{\"integerValue\":\"" + (7 + _newer) + "\"}")));
			return File.Exists(path) ? new VRoomClient.Answer(200, File.ReadAllBytes(path)) : new VRoomClient.Answer(404, null);
		}

		IEnumerator Load()
		{
			yield return SceneManager.LoadSceneAsync("Main");
			_game = UnityEngine.Object.FindAnyObjectByType<CoffeeShopGame>();
			yield return null;
			yield return null;
			// The first message is read.
			foreach (var button in UnityEngine.Object.FindObjectsByType<Button>())
				if (button.transform.parent != null && button.transform.parent.name == "Card" && !button.name.StartsWith("Start ")) { button.onClick.Invoke(); break; }
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.None);
			yield return null;
		}

		/// <summary>The game is closed: nobody walks on while the next scene loads.</summary>
		void Leave()
		{
			_game.Crowd.enabled = false;
			foreach (var person in PersonView.All.ToArray()) person.gameObject.SetActive(false);
			UnityEngine.Object.DestroyImmediate(_game.gameObject);
		}

		IEnumerator Arrive()
		{
			for (var end = Time.realtimeSinceStartup + 30f; _game.Rooms.Loading != null && Time.realtimeSinceStartup < end;) yield return null;
			Assert.IsNull(_game.Rooms.Loading, "Still loading");
			yield return null;
		}

		IEnumerator Open(string project, params string[] team)
		{
			yield return Load();
			_game.Business.State.Cash = 1_000_000;
			_game.Rooms.Load(project, true);
			yield return Arrive();
			Assert.IsNull(_game.Rooms.Problem);
			_game.UseInterior(RoomInterior.IdOf(project));
			_game.ChoosePlan(PlanIds.Start);
			foreach (var role in team) _game.Hire(_game.Business.Candidates(role)[0]);
			_game.OpenShop();
			yield return null;
			Assert.AreEqual(RoomInterior.IdOf(project), _game.Layout.InteriorId);
			Assert.IsTrue(_game.Business.State.Open);
			Physics.SyncTransforms();
		}

		/// <summary>The program that drew the room left the game: nobody is asked for it, and the empty shop stands in.</summary>
		[UnityTest]
		public IEnumerator Room_OfAProgramThatLeft_IsNotAskedForAgain()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			var id = "removed:" + Small;
			_game.Business.State.Rooms.Find(room => room.Id == _game.Business.State.InteriorId).Id = id;
			_game.Business.State.InteriorId = id;
			for (var i = 0; i < 5; i++)
			{
				Assert.IsFalse(_game.Rooms.IsHere(id));
				Assert.IsNull(_game.Rooms.Loading);
				_game.RoomLoaded();
				yield return null;
			}
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Interior);
			yield return Press("Tab rooms");
			bool Reads(string text) => UnityEngine.Object.FindObjectsByType<Text>().Any(line => line.text == text);
			Assert.IsTrue(Reads("The program that drew this room is not in the game any more"));
			Assert.IsFalse(Find("Update " + id).interactable, "Another program cannot update it");
			// What is wrong with another project is not hidden by it.
			_game.Rooms.Load("00000000000000000000000000000009", true);
			yield return Arrive();
			const string missing = "VRoom has no project with this id";
			Assert.AreEqual(missing, _game.Rooms.Problem);
			for (var i = 0; i < 30 && !Reads(missing); i++) yield return null;
			Assert.IsTrue(Reads(missing));
			screens.Open(GameScreens.Place.None);
			_game.UseInterior(InteriorIds.Cozy);
			yield return null;
		}

		static Button Find(string name) => UnityEngine.Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);

		static IEnumerator Press(string name)
		{
			var button = Find(name);
			Assert.IsNotNull(button, "No button: " + name);
			Assert.IsTrue(button.interactable, "Cannot press: " + name);
			button.onClick.Invoke();
			yield return null;
			yield return null;
		}

		static void Shot(string name, Camera lens)
		{
			if (string.IsNullOrEmpty(Shots)) return;
			Directory.CreateDirectory(Shots);
			var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
			// The screens as well: they are drawn by the same camera for this picture.
			var screens = UnityEngine.Object.FindObjectsByType<Canvas>().Where(canvas => canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
			lens.targetTexture = target;
			foreach (var canvas in screens)
			{
				canvas.renderMode = RenderMode.ScreenSpaceCamera;
				canvas.worldCamera = lens;
				canvas.planeDistance = lens.nearClipPlane + 0.05f;
			}
			Canvas.ForceUpdateCanvases();
			lens.Render();
			lens.targetTexture = null;
			foreach (var canvas in screens) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			RenderTexture.active = target;
			var picture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
			picture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
			RenderTexture.active = null;
			File.WriteAllBytes(Path.Combine(Shots, name + ".png"), picture.EncodeToPNG());
			UnityEngine.Object.Destroy(picture);
			target.Release();
		}

		/// <summary>From the screen: paste a link, look at the numbers, buy, and guests come in, pay and sit down.</summary>
		[UnityTest]
		public IEnumerator Room_IsOpenedByItsIdAndServesPeople()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			_game.Business.State.Cash = 120_000;
			screens.Open(GameScreens.Place.Interior);
			yield return Press("Tab rooms");
			Assert.IsFalse(Find("Open room").interactable, "Nothing was typed yet");
			UnityEngine.Object.FindAnyObjectByType<InputField>().text = "https://vroom.example/project/" + Small;
			yield return new WaitForSecondsRealtime(0.4f);
			yield return Press("Open room");
			yield return Arrive();
			var room = _game.Business.State.Rooms.Single();
			Assert.AreEqual(6, room.Seats);
			Assert.IsTrue(room.HasTill && room.HasMachine && room.HasStock && room.HasWorktop);
			Assert.AreEqual(7, room.Revision);
			Shot("small-screen", screens.Lens);
			Assert.AreEqual(room.Id, _game.Preview, "First only a look");
			Assert.IsNull(_game.Business.State.InteriorId);
			yield return Press("Order the work");
			Assert.IsNull(_game.Preview);
			screens.Open(GameScreens.Place.None);
			_game.ChoosePlan(PlanIds.Start);
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Cleaner }) _game.Hire(_game.Business.Candidates(role)[0]);
			_game.OpenShop();
			yield return null;
			Assert.AreEqual(6, _game.Layout.Seats.Length);
			foreach (var thing in _game.Layout.VRoom.Things) Assert.IsTrue(thing.Loaded, thing.Piece.Title);

			// Nobody walks through the furniture or a wall.
			var bad = new HashSet<string>();
			var sat = false;
			Time.timeScale = 4f;
			for (var end = Time.realtimeSinceStartup + 25f; Time.realtimeSinceStartup < end;)
			{
				_now += (long)(Time.unscaledDeltaTime * 16000);
				yield return null;
				Physics.SyncTransforms();
				foreach (var person in PersonView.All)
				{
					if (!person.gameObject.activeInHierarchy) continue;
					var at = person.transform.position;
					if (Mathf.Abs(at.y) > 0.2f) continue;
					sat |= !person.Moving && _game.Layout.Seats.Any(seat => new Vector2(seat.position.x - at.x, seat.position.z - at.z).magnitude < 0.05f);
					if (!person.Moving || _game.Layout.Plan.Outside(at)) continue;
					foreach (var hit in Physics.OverlapCapsule(at + Vector3.up * 0.3f, at + Vector3.up * 1.2f, 0.08f))
						bad.Add(hit.transform.parent.name + " at " + at.ToString("0.0"));
				}
			}
			Shot("small-busy", screens.Lens);
			Assert.IsEmpty(bad, string.Join("\n", bad.Take(20)));
			Assert.IsTrue(sat, "Somebody sits");
			Assert.Greater(_game.Business.State.Total.Served, 5);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Every place to work at exists in every room, somebody can stand there, and there is a way between all of them.</summary>
		[UnityTest]
		public IEnumerator EveryPlaceOfWork_CanBeReached([Values(Small, Big, Empty)] string project)
		{
			yield return Open(project);
			var play = _game.Play;
			_game.StartShift(RoleIds.Cleaner);
			yield return null;
			Physics.SyncTransforms();
			var spots = _game.Layout.Spots.Concat(play.Stains).Concat(play.Guests).ToArray();
			foreach (Spot id in Enum.GetValues(typeof(Spot))) if (id != Spot.Queue && id != Spot.Pickup && id != Spot.Shelf && id != Spot.Exit && id != Spot.Phone) Assert.IsTrue(spots.Any(spot => spot.Id == id), id.ToString());
			Assert.AreEqual(CleanerJob.Tables, spots.Count(spot => spot.Id == Spot.Table));

			var bad = new HashSet<string>();
			bool Free(Vector3 at) => !Physics.CheckCapsule(at + Vector3.up * 0.3f, at + Vector3.up * 1.2f, 0.1f);
			foreach (var from in spots)
			{
				if (!Free(from.Stand)) bad.Add("Nobody can stand at " + from.name + " " + from.Stand);
				var reach = new Vector2(from.transform.position.x - from.Stand.x, from.transform.position.z - from.Stand.z).magnitude;
				if (from.Id != Spot.Sign && reach > 1.7f) bad.Add(from.name + " is " + reach + " m away");
				foreach (var to in spots)
				{
					var at = from.Stand;
					foreach (var point in _game.Layout.Plan.Way(from.Stand, to.Stand))
					{
						for (var part = 0f; part <= 1f; part += 0.1f)
						{
							var step = Vector3.Lerp(at, point, part);
							foreach (var hit in Physics.OverlapCapsule(step + Vector3.up * 0.3f, step + Vector3.up * 1.2f, 0.1f))
								if (hit.name != "Player") bad.Add("Through " + hit.name + " of " + hit.transform.root.name + " at " + hit.bounds.center.ToString("0.0") + ", at " + step.ToString("0.0"));
						}
						at = point;
					}
				}
			}
			Assert.IsEmpty(bad, bad.Count + "\n" + string.Join("\n", bad.Take(25)));
			_game.EndShift();
			LogAssert.NoUnexpectedReceived();
		}

		static string[] Roles => Catalog.Roles.Select(role => role.Id).ToArray();

		[UnityTest]
		public IEnumerator EveryRole_CanBePlayedInARoom([Values(Small, Big)] string project, [ValueSource(nameof(Roles))] string roleId)
		{
			yield return Open(project);
			var desk = roleId == RoleIds.Accountant || roleId == RoleIds.Marketing;
			if (project == Small && desk)
			{
				Assert.AreEqual("This interior has no desk", _game.Business.WhyNotWork(roleId));
				yield break;
			}
			_game.Business.MarkShown(roleId);
			_game.StartShift(roleId);
			var play = _game.Play;
			Assert.IsTrue(play.Playing);
			Assert.IsTrue(_game.Layout.VRoom.Inside);
			// The cashier works with a real till, not with the picture of one that stood there.
			var tills = _game.Layout.VRoom.Things.Where(thing => RoomTags.Of(thing.Model) == RoomTags.Till).ToArray();
			Assert.AreEqual(roleId == RoleIds.Cashier ? 1 : 0, tills.Count(thing => !thing.Root.gameObject.activeSelf));
			var end = Time.realtimeSinceStartup + 90f;
			var steps = 0;
			object last = null;
			while (play.Job.Done < 2 && Time.realtimeSinceStartup < end)
			{
				if (play.Job.Step == null && _game.Business.MyOrder == null) _now += 1000;
				AutoWorker.Work(play);
				yield return null;
				if (play.Job.Step == null || play.Job.Step == last || play.Focus == null) continue;
				last = play.Job.Step;
				if (steps++ < 6) Shot(Files[project] + "-" + roleId + "-" + steps, play.Lens);
			}
			Assert.AreEqual(2, play.Job.Done, roleId + " is stuck at: " + play.Job.Step?.Text + " " + play.Job.Waiting);
			Assert.Greater(play.Job.AverageQuality, 0.7);
			_game.EndShift();
			yield return null;
			Assert.IsFalse(_game.Layout.VRoom.Inside);
			Assert.IsTrue(tills.All(thing => thing.Root.gameObject.activeSelf));
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>A guest orders, waits and drinks in a room from VRoom, and the owner can walk in it.</summary>
		[UnityTest]
		public IEnumerator OwnerAndClient_ComeIntoARoom([Values(Small, Big)] string project)
		{
			yield return Open(project, RoleIds.Barista, RoleIds.Cashier);
			var play = _game.Play;
			_game.StartShift(RoleIds.Owner);
			yield return null;
			Assert.AreEqual(RoleIds.Owner, play.RoleId);
			Shot(Files[project] + "-owner", play.Lens);
			// Out of the door and away.
			Physics.SyncTransforms();
			var out0 = _game.Layout.Plan.LookIn()[0];
			Assert.IsFalse(Physics.CheckCapsule(new Vector3(out0.x, 0.4f, -5f), new Vector3(out0.x, 1.5f, -5f), 0.25f), "The entrance is open");
			play.Motor.Teleport(out0, 180f);
			yield return null;
			yield return null;
			Assert.IsTrue(play.Outside);
			Assert.AreEqual(0f, play.Motor.transform.position.y, 0.1f);
			play.Motor.Teleport(out0 + Vector3.back * RolePlay.LeavesAt, 180f);
			yield return null;
			yield return null;
			Assert.IsFalse(play.Playing);
			_game.StartShift(RoleIds.Client);
			var end = Time.realtimeSinceStartup + 90f;
			var frame = 0;
			while (play.Job.Done == 0 && Time.realtimeSinceStartup < end)
			{
				if (++frame % 4 == 0) _now += 1000;
				AutoWorker.Work(play);
				yield return null;
			}
			Assert.AreEqual(1, play.Job.Done, "Stuck at " + play.Job.Step?.Text + " " + play.Job.Waiting);
			Shot(Files[project] + "-client", play.Lens);
			_game.EndShift();
			yield return null;
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The colleague shows the work in a room nobody has planned the ways for.</summary>
		[UnityTest]
		public IEnumerator Colleague_ShowsTheWorkInARoom()
		{
			yield return Open(Big, RoleIds.Barista, RoleIds.Cleaner);
			foreach (var role in new[] { RoleIds.Cleaner, RoleIds.PastryCook })
			{
				_game.StartShift(role);
				var play = _game.Play;
				Assert.IsTrue(play.Mentor.Here);
				Time.timeScale = 6f;
				for (var end = Time.realtimeSinceStartup + 40f; (play.Job.Step == null || play.Job.Showing) && Time.realtimeSinceStartup < end;) yield return null;
				Assert.IsFalse(play.Job.Showing, role);
				Time.timeScale = 1f;
				_game.EndShift();
			}
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator BigRoom_HasTheWholeTeamAndTheStreet()
		{
			var team = Catalog.Roles.Select(role => role.Id).Concat(new[] { RoleIds.Barista, RoleIds.Cashier }).ToArray();
			yield return Open(Big, team);
			Assert.AreEqual(16, _game.Layout.Seats.Length);
			Assert.AreEqual(3, _game.Business.CurrentRoom.Desks);
			// New people come with the next plan of shifts.
			_now += 2 * Business.DayTicks * 1000L;
			for (var i = 0; i < 400; i++)
			{
				_now += 600;
				yield return null;
			}
			var places = PersonView.All.Where(person => person.gameObject.activeInHierarchy && person.transform.IsChildOf(_game.Staff.transform)).Select(person => person.transform.position).ToArray();
			Assert.Greater(places.Length, 5, "The team is here");
			for (var i = 0; i < places.Length; i++)
				for (var j = 0; j < i; j++) Assert.Greater((places[i] - places[j]).magnitude, 0.3f, "Two of the team at one place");
			Shot("big-busy", _game.Play.Lens);

			// Back to an interior of the game: its street, walls and camera are as before.
			_game.UseInterior(InteriorIds.Cozy);
			yield return null;
			Assert.IsNull(_game.Layout.VRoom);
			Assert.AreEqual(31f, _game.Play.Overhead.Distance, 0.01f);
			Assert.IsTrue(SceneManager.GetActiveScene().GetRootGameObjects().Single(root => root.name == "Blocks").activeSelf);
			Shot("back-in-cozy", _game.Play.Lens);
			_game.UseInterior(RoomInterior.IdOf(Big));
			yield return null;
			Assert.IsNotNull(_game.Layout.VRoom, "Still in the scene: nothing to load");
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>A room without a till may be opened. Guests come, get nothing and go.</summary>
		[UnityTest]
		public IEnumerator RoomWithoutATill_OpensAndSellsNothing()
		{
			yield return Open(Empty, RoleIds.Barista, RoleIds.Cashier);
			Assert.IsFalse(_game.Business.CanSell);
			for (var i = 0; i < 500; i++)
			{
				_now += 1000;
				yield return null;
			}
			Shot("no-till", _game.Play.Lens);
			Assert.AreEqual(0, _game.Business.State.Total.Served);
			Assert.Greater(_game.Business.State.Total.Lost, 0);
			_game.StartShift(RoleIds.Barista);
			Assert.IsFalse(_game.Play.Playing);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Loading again does the same as the first time: a till that was added in VRoom is there, for free.</summary>
		[UnityTest]
		public IEnumerator ChangedRoom_IsLoadedAgain()
		{
			yield return Open(Empty);
			var cash = _game.Business.State.Cash;
			_otherwise = "small";
			_game.Rooms.Load(Empty, true);
			yield return Arrive();
			Assert.IsTrue(_game.Business.CanSell);
			Assert.AreEqual(cash, _game.Business.State.Cash);
			Assert.AreEqual(1, _game.Layouts.Count(layout => layout.VRoom != null));
			Assert.IsTrue(_game.Layout.gameObject.activeInHierarchy);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The copy of the paid version is lost: a newer one stands in, and the shop has still what it paid for.</summary>
		[UnityTest]
		public IEnumerator LostVersion_DoesNotChangeTheShop()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			var seats = _game.Business.Seats;
			_game.Business.State.Total.Served = 1;
			_game.Save();
			Leave();
			Directory.Delete(Path.Combine(_directory, "vroom", "projects"), true);
			(_otherwise, _newer) = ("big", 1);
			yield return Load();
			yield return Arrive();
			Assert.IsNull(_game.Rooms.Problem);
			Assert.AreEqual(7, VersionOf(_game.Business.State));
			Assert.AreEqual(seats, _game.Business.Seats);
			Assert.IsNotNull(_game.Layout.VRoom);
			var layout = _game.Layout;
			_game.BrandChanged();
			Assert.IsNull(_game.Rooms.Loading, "It is not loaded again and again");
			_game.StartShift(RoleIds.Barista);
			Assert.IsTrue(_game.Play.Playing);
			Assert.AreSame(layout, _game.Layout);
			_game.EndShift();
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Half of the work is done while the old room is still loading: the new walls are asked for right after it.</summary>
		[UnityTest]
		public IEnumerator LateOldRoom_GivesPlaceToTheNewOne()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			_game.Business.State.Cash = 1_000_000;
			_game.Business.State.Total.Served = 1;
			(_otherwise, _newer) = ("big", 1);
			_game.Rooms.Load(Small, true);
			yield return Arrive();
			_game.Renovate(false);
			_game.Save();
			Leave();
			// Without the copies of the projects both versions come over the slow network; the stand-in is there first.
			File.Delete(Path.Combine(_directory, "vroom", "projects", Small + ".json"));
			File.Delete(Path.Combine(_directory, "vroom", "projects", Small + "@7.json"));
			_slow = true;
			yield return Load();
			Assert.AreEqual(Small, _game.Rooms.Loading);
			while (_game.Business.WorksDone < 0.5) _game.Business.Advance(30);
			yield return null;
			yield return null;
			_slow = false;
			yield return Arrive();
			yield return Arrive();
			Assert.AreEqual(RoomInterior.IdOf(Small) + RoomInterior.NewMark, _game.Layout.InteriorId);
			Assert.AreEqual(8, _game.Layout.Revision);
			LogAssert.NoUnexpectedReceived();
		}

		static int VersionOf(BusinessState shop) => (int)shop.Rooms.Find(room => room.Id == RoomInterior.IdOf(Small)).Revision;

		/// <summary>The game is closed before half of the work is done: the old room is there again. The owner goes out when the new walls come.</summary>
		[UnityTest]
		public IEnumerator OldRoom_IsThereUntilHalfOfTheWork()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			_game.Business.State.Cash = 1_000_000;
			_game.Business.State.Total.Served = 1;
			(_otherwise, _newer) = ("big", 1);
			_game.Rooms.Load(Small, true);
			yield return Arrive();
			_game.Renovate(false);
			Assert.IsTrue(_game.Business.Renovating);
			_game.Save();
			Leave();
			yield return Load();
			yield return Arrive();
			Assert.IsNull(_game.Rooms.Problem);
			Assert.AreEqual(RoomInterior.IdOf(Small), _game.Layout.InteriorId);
			Assert.AreEqual(7, _game.Layout.Revision);

			var old = _game.Layout;
			_game.StartShift(RoleIds.Owner);
			Assert.IsTrue(_game.Play.Playing);
			var works = _game.Business.State.Works;
			while (_game.Business.WorksDone < 0.5) _game.Business.Advance(30);
			yield return null;
			yield return Arrive();
			Assert.IsFalse(_game.Play.Playing);
			Assert.AreNotSame(old, _game.Layout);
			Assert.AreEqual(8, _game.Layout.Revision);
			Assert.AreSame(works, _game.Business.State.Works);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Two shops in the same project, one of them renovated: each keeps and shows the version it paid for.</summary>
		[UnityTest]
		public IEnumerator TwoShops_KeepTheirOwnVersions()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier, RoleIds.Manager);
			var first = _game.Business;
			first.State.Cash = 1_000_000;
			first.State.Total.Served = 1;
			first.State.Goals[GoalIds.FirstProfit] = 1;
			_game.OpenSecond(LocationIds.Office);
			Assert.IsNotNull(_game.Company.Other);
			_game.Company.Other.State.Total.Served = 1;
			(_otherwise, _newer) = ("big", 1);
			_game.Rooms.Load(Small, true);
			yield return Arrive();
			var paid = _game.Company.Other.State.ChangedRoom.Paid;
			_game.Renovate(false);
			first.FinishWorks();
			_game.ChooseLanguage(Language.English);
			_game.EndPreview();
			_game.BrandChanged();
			yield return Arrive();
			Assert.AreEqual((8, 7), (VersionOf(_game.Company.Shops[0].State), VersionOf(_game.Company.Shops[1].State)));
			Assert.AreEqual(8, _game.Layout.Revision);
			Assert.AreEqual(paid, _game.Company.Other.State.ChangedRoom.Paid, "The other shop has not paid");

			_game.GoToOther();
			yield return Arrive();
			Assert.IsNull(_game.Rooms.Problem);
			Assert.AreEqual(7, _game.Layout.Revision);
			Assert.AreEqual(_game.Business.CurrentRoom.Seats, _game.Layout.Seats.Length);

			// The game starts again in the old room: the new one of the first shop is not lost.
			_game.Save();
			Leave();
			yield return Load();
			yield return Arrive();
			Assert.AreEqual(7, _game.Layout.Revision);
			Assert.AreEqual((8, 7), (VersionOf(_game.Company.Shops[0].State), VersionOf(_game.Company.Shops[1].State)));
			_game.GoToOther();
			yield return Arrive();
			Assert.AreEqual(8, _game.Layout.Revision);

			// The player goes to the other shop while the room of this one is still loading.
			_slow = true;
			_game.Rooms.Load(Small, true);
			yield return null;
			Assert.AreEqual(Small, _game.Rooms.Loading);
			_game.GoToOther();
			_slow = false;
			yield return Arrive();
			for (var i = 0; i < 30; i++) yield return null;
			Assert.AreEqual((8, 7), (VersionOf(_game.Company.Shops[0].State), VersionOf(_game.Company.Shops[1].State)));
			Assert.AreEqual(7, _game.Layout.Revision);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>A room that is not built yet is shown empty: the guests and the team stay in the shop they are in.</summary>
		[UnityTest]
		public IEnumerator RoomThatIsOnlyLookedAt_IsEmpty()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			static int People() => PersonView.All.Count(person => person.isActiveAndEnabled);
			for (var i = 0; i < 2000 && _game.Crowd.People < 3; i++)
			{
				_now += 1000;
				yield return null;
			}
			Assert.GreaterOrEqual(_game.Crowd.People, 3);
			Assert.GreaterOrEqual(People(), 5, "The guests and the team");
			_game.Rooms.Load(Big, true);
			yield return Arrive();
			Assert.AreEqual(RoomInterior.IdOf(Big), _game.Preview, "It opens by itself");
			var served = _game.Business.State.Total.Served;
			for (var i = 0; i < 300; i++)
			{
				Assert.AreEqual(0, People(), "Frame " + i);
				_now += 1000;
				yield return null;
			}
			Shot("only-looked-at", _game.Play.Lens);
			Assert.Greater(_game.Business.State.Total.Served, served, "The shop goes on");
			_game.EndPreview(true);
			yield return null;
			Assert.GreaterOrEqual(People(), 2, "Everybody is back");
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The workers build what was paid for, also when the project is changed again. Nobody works in a room that is only looked at.</summary>
		[UnityTest]
		public IEnumerator RoomThatIsBuilt_KeepsTheVersionThatWasPaid()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			business.State.Total.Served = 1;
			_game.StartShift(RoleIds.Manager);
			Assert.IsTrue(_game.Play.Playing);
			(_otherwise, _newer) = ("big", 1);
			_game.Rooms.Load(Small, true);
			yield return Arrive();
			Assert.IsFalse(_game.Play.Playing);
			Assert.AreEqual(RoomInterior.IdOf(Small), _game.Preview);
			var bought = business.State.ChangedRoom.Revision;
			_game.Renovate(false);
			Assert.IsTrue(business.Renovating);

			(_otherwise, _newer) = ("small", 2);
			_game.Rooms.Load(Small, true);
			yield return Arrive();
			Assert.AreEqual("The workers are still building", _game.Rooms.Problem);
			business.FinishWorks();
			_game.ChooseLanguage(Language.English);
			yield return Arrive();
			Assert.AreEqual(bought, business.CurrentRoom.Revision);
			Assert.AreEqual(business.Seats, _game.Layout.Seats.Length);
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator WithoutANetwork_TheRoomOpensFromTheCopy()
		{
			yield return Open(Small);
			_game.Save();
			Leave();
			_online = false;
			_now += 5 * 60_000;
			yield return Load();
			yield return Arrive();
			Assert.IsNull(_game.Rooms.Problem);
			Assert.AreEqual(RoomInterior.IdOf(Small), _game.Layout.InteriorId);
			Assert.IsTrue(_game.Layout.VRoom.Things.All(thing => thing.Loaded));

			// What cannot be loaded says why and spoils nothing.
			foreach (var (id, problem) in new[] { (Big, "VRoom does not answer. Check the internet and try again."), ("cafe", "There is no project id in this text") })
			{
				_game.Rooms.Load(id, true);
				yield return Arrive();
				Assert.AreEqual(problem, _game.Rooms.Problem);
				Assert.IsNotNull(_game.Layout.VRoom);
			}
			_online = true;
			_game.Rooms.Load("ffffffffffffffffffffffffffffffff", true);
			yield return Arrive();
			Assert.AreEqual("VRoom has no project with this id", _game.Rooms.Problem);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The copy is gone and there is no network: the shop goes on with the numbers, and the empty room stands in.</summary>
		[UnityTest]
		public IEnumerator LostCopy_DoesNotStopTheBusiness()
		{
			yield return Open(Small, RoleIds.Barista, RoleIds.Cashier);
			_game.Save();
			Leave();
			Directory.Delete(Path.Combine(_directory, "vroom"), true);
			_online = false;
			_now += 60 * 60_000;
			yield return Load();
			yield return Arrive();
			Assert.AreEqual("", _game.Layout.InteriorId);
			Assert.Greater(_game.Business.State.Total.Served, 10);
			for (var i = 0; i < 100; i++)
			{
				_now += 1000;
				yield return null;
			}
			_game.StartShift(RoleIds.Barista);
			Assert.IsFalse(_game.Play.Playing);
			_online = true;
			_game.Rooms.Load(Small, false);
			yield return Arrive();
			Assert.IsNotNull(_game.Layout.VRoom);
			LogAssert.NoUnexpectedReceived();
		}

		// ---- A second software of each kind ----

		/// <summary>From the screens: the player changes the service for people, the program for rooms and the CRM.</summary>
		[UnityTest]
		public IEnumerator Software_IsChosenFromAList()
		{
			var crm = new SampleCrm();
			using (SoftwareLibrary.With(crm))
			using (SoftwareLibrary.With(new SampleRooms()))
			using (SoftwareLibrary.With(new SampleJobs()))
			{
				yield return Load();
				var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
				_game.Business.State.Cash = 1_000_000;

				screens.Open(GameScreens.Place.Team);
				yield return null;
				Shot("software-team", screens.Lens);
				yield return Press("Other software");
				Shot("software-team-list", screens.Lens);
				yield return Press("Choose software sample-jobs");
				Assert.IsInstanceOf<SampleJobs>(_game.Business.PeopleFrom);
				yield return Press("Role " + RoleIds.Barista);
				var person = _game.Business.Candidates(RoleIds.Barista)[0].Id;
				StringAssert.EndsWith("sample-jobs", person);
				yield return Press("Hire " + person);
				yield return Press("Role " + RoleIds.Chef);
				Assert.IsFalse(UnityEngine.Object.FindObjectsByType<Button>().Any(button => button.name.StartsWith("Hire ")));

				// A room of another program loads, opens and comes back after a start like any other.
				screens.Open(GameScreens.Place.Interior);
				yield return Press("Tab rooms");
				Shot("software-rooms", screens.Lens);
				yield return Press("Other software");
				yield return Press("Choose software sample-rooms");
				UnityEngine.Object.FindAnyObjectByType<InputField>().text = "sample/" + Small;
				yield return new WaitForSecondsRealtime(0.4f);
				yield return Press("Open room");
				yield return Arrive();
				Assert.IsNull(_game.Rooms.Problem);
				var room = "sample-rooms:" + Small;
				Assert.AreEqual(room, _game.Preview);
				yield return Press("Order the work");
				Assert.AreEqual(room, _game.Layout.InteriorId);

				screens.Open(GameScreens.Place.Software);
				yield return null;
				Shot("software-crm", screens.Lens);
				yield return Press("Other software");
				Shot("software-crm-list", screens.Lens);
				yield return Press("Choose software sample-crm");
				Shot("software-crm-other", screens.Lens);
				yield return Press("Choose sample-crm-full");
				Assert.AreSame(crm, _game.Business.Program);
				_game.OpenShop();
				yield return null;
				Assert.IsTrue(_game.Business.State.Open);

				// Its own page on the tablet, and the shared one for everything it does not draw.
				screens.OpenDevice(RoleIds.Owner, GameScreens.Place.Dashboard);
				yield return null;
				Assert.IsNotNull(GameObject.Find("SamplePage"));
				Shot("software-own-page", screens.Lens);
				yield return new WaitForSecondsRealtime(0.6f);
				Assert.Greater(crm.Lives, 0);
				screens.OpenDevice(RoleIds.Owner, GameScreens.Place.Stock);
				yield return null;
				Assert.IsNull(GameObject.Find("SamplePage"));
				screens.Open(GameScreens.Place.None);

				// Its own screen at the coffee machine.
				_game.StartShift(RoleIds.Barista);
				yield return null;
				yield return null;
				Assert.IsNotNull(GameObject.Find("SampleDevice"));
				Shot("software-own-device", screens.Lens);
				_game.Play.End();

				yield return Again();
				Assert.IsInstanceOf<SampleRooms>(_game.Business.RoomsFrom);
				Assert.IsInstanceOf<SampleCrm>(_game.Business.Program);
				yield return Arrive();
				Assert.AreEqual(room, _game.Layout.InteriorId);
				Assert.IsTrue(_game.Layout.VRoom.Things.All(thing => thing.Loaded));
			}
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>With one of each kind there is nothing to choose, and no button that leads nowhere.</summary>
		[UnityTest]
		public IEnumerator Software_HasNoListForOne()
		{
			yield return Load();
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			foreach (var (place, more) in new[] { (GameScreens.Place.Team, SoftwareLibrary.Hiring.Count > 1), (GameScreens.Place.Interior, SoftwareLibrary.Interiors.Count > 1), (GameScreens.Place.Software, SoftwareLibrary.Crm.Count > 1) })
			{
				screens.Open(place);
				yield return null;
				Assert.AreEqual(more, Find("Other software") != null, place.ToString());
			}
		}

		IEnumerator Again()
		{
			Leave();
			yield return Load();
		}

		sealed class SampleCrm : CrmSoftware
		{
			public int Lives;
			public override string Id => "sample-crm";
			public override string Name => "Sample CRM";
			public override string Kind => "The same work in another look";
			public override string About => "A program that is only here for the tests, with a page of its own.";
			public override string Site => "https://example.com";
			public override string Logo => "vroom";
			public override IReadOnlyDictionary<string, string> Ukrainian { get; } = new Dictionary<string, string>();
			public override CrmTheme Theme { get; } = new CrmTheme();
			public override IReadOnlyList<Plan> Plans { get; } = new[]
			{
				new Plan { Id = "sample-crm-free", Name = "Nothing", Adds = "What is left when nobody pays", Parts = new string[0] },
				new Plan { Id = "sample-crm-full", Name = "Full", Adds = "Everything a shop needs", MonthFee = 990, Parts = Catalog.SoftwareList.Select(part => part.Id).ToArray() },
			};

			public override bool Page(GameScreens.Place page, CrmPage on)
			{
				if (page != GameScreens.Place.Dashboard) return false;
				on.Kit.Card("SamplePage", on.Panel, 32, 120, on.Area.width - 64, 200, Palette.Oat);
				var sales = CrmLook.Stat(on.Kit, on.Panel, "Sales today", 32, 340, 300, 120);
				on.Live = () =>
				{
					Lives++;
					sales.text = UiKit.Money(on.Business.State.Today.Sales);
				};
				return true;
			}

			public override bool Device(string roleId, CrmPage on)
			{
				if (roleId != RoleIds.Barista) return false;
				on.Kit.Card("SampleDevice", on.Panel, on.Area.x, on.Area.y, on.Area.width, on.Area.height, Palette.Brand);
				return true;
			}
		}

		sealed class SampleJobs : HiringSoftware
		{
			public override string Id => "sample-jobs";
			public override string Name => "Sample jobs";
			public override string Kind => "Other people";
			public override string About => "A service that is only here for the tests.";
			public override string Site => "https://example.com";
			public override string Logo => "vroom";
			public override IReadOnlyDictionary<string, string> Ukrainian { get; } = new Dictionary<string, string>();
			public override bool Knows(string roleId) => roleId != RoleIds.Chef;
		}

		sealed class SampleRooms : InteriorSoftware
		{
			public override string Id => "sample-rooms";
			public override string Name => "Sample rooms";
			public override string Kind => "Other rooms";
			public override string About => "A program that is only here for the tests.";
			public override string Site => "https://example.com";
			public override string Logo => "vroom";
			public override string Hint => "Paste a link";
			public override IReadOnlyDictionary<string, string> Ukrainian { get; } = new Dictionary<string, string>();
			public override string FindId(string text) => text != null && text.StartsWith("sample/") ? text.Substring(7) : text == Small ? text : null;
			public override RoomSource Open(string folder, Func<string, string, Task<VRoomClient.Answer>> ask) => new VRoomSoftware().Open(folder, ask);
		}
	}
}

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System;
using ITKamianets.Engine.Graybox;
using ITKamianets.Engine.Street;
using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Interiors from a program for rooms (see the folder Software) by their project id. A template of the game and a room somebody made at home go the same way:
	/// read the project, load its furniture, work out the places, tell the rules. Loading it again does exactly the same.
	/// </summary>
	public sealed class RoomLibrary : MonoBehaviour
	{
		/// <summary>The way the camera over the shop looks, from above.</summary>
		public static readonly Vector2 View = new Vector2(0.616f, 0.788f);

		/// <summary>Tests answer instead of the network.</summary>
		public static Func<string, string, Task<VRoomClient.Answer>> Ask;

		/// <summary>The project that is loading now; null when nothing is.</summary>
		public string Loading { get; private set; }
		/// <summary>What went wrong last time, in English; null when nothing did.</summary>
		public string Problem { get; private set; }
		public event Action Changed;

		CoffeeShopGame _game;
		/// <summary>One for each software that was asked already.</summary>
		readonly Dictionary<InteriorSoftware, RoomSource> _sources = new Dictionary<InteriorSoftware, RoomSource>();
		int _turn;
		/// <summary>A room that could not be loaded is not asked for again and again.</summary>
		readonly HashSet<string> _failed = new HashSet<string>();
		/// <summary>When the workers are ready, or in the other shop, it may be another version that is needed.</summary>
		(Business Shop, Works Works) _failedFor;

		public static RoomLibrary Create(CoffeeShopGame game)
		{
			var library = game.gameObject.AddComponent<RoomLibrary>();
			library._game = game;
			return library;
		}

		/// <summary>Each software keeps its copies in a folder with its id.</summary>
		RoomSource SourceOf(InteriorSoftware software)
		{
			if (!_sources.TryGetValue(software, out var source)) source = _sources[software] = software.Open(Path.Combine(CoffeeShopGame.SaveDirectory ?? Application.persistentDataPath, software.Id), Ask);
			return source;
		}

		ShopLayout Find(string interiorId)
		{
			foreach (var layout in _game.Layouts)
				if (layout.InteriorId == interiorId) return layout;
			return null;
		}

		/// <summary>The interior can be shown now. If somebody drew it and it is not there yet, it starts to load.</summary>
		public bool IsHere(string interiorId)
		{
			var project = RoomInterior.ProjectOf(interiorId);
			if (project == null) return true;
			if (RoomInterior.IsLost(interiorId)) return false;
			var software = RoomInterior.SoftwareOf(interiorId);
			var newer = interiorId.EndsWith(RoomInterior.NewMark, StringComparison.Ordinal);
			if (Find(interiorId) is ShopLayout layout && (RevisionOf(RoomInterior.IdOf(project, software), newer) ?? layout.Revision) == layout.Revision) return true;
			var now = (_game.Business, _game.Business.State.Works);
			if (_failedFor != now) _failed.Clear();
			_failedFor = now;
			if (Loading != project && !_failed.Contains(interiorId)) Load(project, false, newer, software);
			return false;
		}

		/// <summary>Reads a project by its id or by a link that has it. <paramref name="fresh"/> asks the software even when there is a copy.
		/// <paramref name="software"/> is the one of the player when it is not given.</summary>
		public async void Load(string text, bool fresh, bool changed = false, InteriorSoftware software = null)
		{
			software = software ?? _game.Business.RoomsFrom;
			var id = software.FindId(text);
			var turn = ++_turn;
			Problem = id == null ? "There is no project id in this text" : null;
			Loading = id;
			if (fresh) _failed.Clear();
			Changed?.Invoke();
			if (id == null) return;
			string problem;
			try { problem = await Read(software, id, fresh, changed || fresh, turn); }
			catch (Exception error)
			{
				Debug.LogException(error);
				problem = "This room cannot be read";
			}
			if (this == null || turn != _turn) return;
			Loading = null;
			Problem = problem;
			if (problem != null)
			{
				_failedFor = (_game.Business, _game.Business.State.Works);
				_failed.Add(RoomInterior.IdOf(id, software) + (changed ? RoomInterior.NewMark : ""));
			}
			// The workers may have come to the new walls while the old ones were loading.
			_game.RoomLoaded();
			Changed?.Invoke();
		}

		/// <summary>The player goes to the other shop: a room that is still loading was for this one.</summary>
		public void Stop()
		{
			_turn++;
			Loading = Problem = null;
			Changed?.Invoke();
		}

		async Task<string> Read(InteriorSoftware software, string id, bool fresh, bool newest, int turn)
		{
			var source = SourceOf(software);
			var interior = RoomInterior.IdOf(id, software);
			var (project, problem) = await source.Read(id, fresh, RevisionOf(interior, newest));
			if (this == null || turn != _turn) return null;
			if (project == null) return problem ?? "This room cannot be read";
			if (VRoomGeometry.Outline(project).Count < 3 || VRoomGeometry.Area(project) < 6f) return "There is no room in this project yet";
			if (!VRoomGeometry.Entrance(project, out _, out _)) return "The room needs a door in an outside wall";

			// New templates come with new furniture.
			var catalog = await source.Catalog(fresh);
			foreach (var piece in project.Pieces)
			{
				if (fresh || catalog.Find(piece.Url) != null) continue;
				catalog = await source.Catalog(true);
				break;
			}
			await FinishCatalog.Prepare(VRoomRoom.FinishesOf(project));
			if (this == null || turn != _turn) return null;

			var shop = new GameObject("Shop " + id).AddComponent<ShopLayout>();
			shop.InteriorId = interior;
			var placed = VRoomGeometry.FaceStreet(project, RoomPlan.Entrance);
			var room = VRoomRoom.Build(placed, catalog, shop.transform, View, RoomTags.SizeOf);
			// Under the ground until it is ready: what is switched off cannot load.
			shop.transform.position = Vector3.down * 200f;
			await room.Furnish(source.Model, catalog, Application.isMobilePlatform);
			if (this == null || shop == null) return null;
			if (turn != _turn)
			{
				Destroy(shop.gameObject);
				return null;
			}
			shop.transform.position = Vector3.zero;
			var facts = RoomLayout.Fill(shop, room, Find(InteriorIds.Cozy));
			shop.gameObject.SetActive(false);
			shop.Revision = facts.Revision;
			ForgetOthers(shop.InteriorId);
			return _game.RoomArrived(facts, shop, newest, fresh);
		}

		/// <summary>The version the shop needs: the one it is in, or the new one that waits or is being built. Null asks for the latest.</summary>
		long? RevisionOf(string interiorId, bool newer)
		{
			var state = _game.Business.State;
			var room = !newer ? state.Rooms.Find(known => known.Id == interiorId) : state.Works?.Room?.Id == interiorId ? state.Works.Room : state.ChangedRoom?.Id == interiorId ? state.ChangedRoom : null;
			return room?.Revision;
		}

		/// <summary>One room at a time besides the one in use: models are big.</summary>
		void ForgetOthers(string id)
		{
			foreach (var layout in _game.Layouts)
				if (layout.VRoom != null && layout.InteriorId != id && layout.InteriorId != id + RoomInterior.NewMark && layout != _game.Layout && layout.InteriorId != _game.Business.State.InteriorId && layout.InteriorId != _game.Business.State.Works?.InteriorId) _game.ReplaceLayout(layout.InteriorId, null);
		}

		// ---- What is around the shop ----

		readonly List<GameObject> _hidden = new List<GameObject>();
		GameObject _blocks;
		bool _known;
		Vector3 _focus;
		Rect _bounds;
		float _distance, _most;

		/// <summary>Makes place on the street for this room and shows all of it from above.</summary>
		public void Surround(ShopLayout layout)
		{
			var camera = _game.Play.Overhead;
			if (!_known)
			{
				_known = true;
				(_focus, _bounds, _distance, _most) = (camera.Focus, camera.Bounds, camera.Distance, camera.MaxDistance);
				foreach (var root in gameObject.scene.GetRootGameObjects())
					if (root.name == "Blocks") _blocks = root;
			}
			foreach (var hidden in _hidden)
				if (hidden != null) hidden.SetActive(true);
			_hidden.Clear();
			var custom = layout != null && layout.VRoom != null;
			if (_blocks != null) _blocks.SetActive(!custom);
			if (!custom)
			{
				if (camera.Bounds == _bounds) return;
				(camera.Focus, camera.Bounds, camera.Distance, camera.MaxDistance) = (_focus, _bounds, _distance, _most);
			}
			else
			{
				var area = layout.Plan.Area;
				(camera.Focus, camera.Bounds) = (new Vector3(area.center.x + 0.6f, 0f, area.center.y - 0.2f), Rect.MinMaxRect(area.xMin - 2f, area.yMin - 3f, area.xMax + 2f, area.yMax + 2f));
				var size = Mathf.Max(area.width / (ShopPlaces.HalfWidth * 2f), area.height / (ShopPlaces.HalfDepth * 2f));
				camera.MaxDistance = Mathf.Max(_most, _distance * size * 1.2f);
				camera.Distance = Mathf.Clamp(_distance * size, camera.MinDistance, camera.MaxDistance);
				Hide(area);
			}
			if (camera.enabled) camera.Snap();
		}

		/// <summary>The id of every square of grass and every tuft.</summary>
		public const string GrassId = "nature/grass";

		/// <summary>Trees, houses and grass that would stand in the room.</summary>
		void Hide(Rect area)
		{
			var world = _game.Places.Length > 0 ? _game.Places[0].transform.parent : null;
			while (world != null && world.parent != null) world = world.parent;
			if (world == null) return;
			var wide = Rect.MinMaxRect(area.xMin - 0.7f, area.yMin + 0.1f, area.xMax + 0.7f, area.yMax + 0.7f);
			// A square of grass reaches a metre to every side.
			var lawn = Rect.MinMaxRect(area.xMin - 1.2f, area.yMin - 1.2f, area.xMax + 1.2f, area.yMax + 1.2f);
			foreach (var thing in world.GetComponentsInChildren<AssetIdTag>(true))
			{
				var at = thing.transform.position;
				if (thing.GetComponentInParent<ShopLayout>(true) != null || thing.GetComponentInParent<PlaceView>(true) is PlaceView place && place.gameObject == thing.gameObject) continue;
				if (at == Vector3.zero || !thing.gameObject.activeSelf || !(thing.Id == GrassId ? lawn : wide).Contains(new Vector2(at.x, at.z))) continue;
				thing.gameObject.SetActive(false);
				_hidden.Add(thing.gameObject);
			}
		}
	}
}

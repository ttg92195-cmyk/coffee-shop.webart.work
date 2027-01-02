using ITKamianets.Engine.People;
using System.Collections.Generic;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// What a renovation looks like: two workers with ladders, boxes and paint, and a sign at the door. The first half of the time they take
	/// the old room apart, in the second half the new one stands already. Made while the game runs, for every interior.
	/// </summary>
	public sealed class WorksView
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		readonly List<PersonView> _workers = new List<PersonView>();
		readonly float[] _next = new float[2];
		readonly int[] _stops = { 0, 0 };
		GameObject _root;
		ShopLayout _layout;
		long _until;
		Language _language;
		float _look;

		public WorksView(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		Material Paint(Color colour) => Palette.Paint(_game.Crowd.Basis, colour);

		public void Update()
		{
			var works = _game.Business.State.Works;
			var on = works != null && _game.Preview == null && _game.Layout != null;
			if (on && (_root == null || _layout != _game.Layout || _until != works.Until || _language != Say.Language)) Build(works);
			if (!on)
			{
				if (_root == null) return;
				Object.Destroy(_root);
				_root = null;
				_workers.Clear();
				return;
			}
			if (Time.time < _look) return;
			_look = Time.time + 0.2f;
			// At night they sleep, and nobody builds in a shop that is closed.
			var busy = _game.Business.State.Open && !_game.Business.IsNight;
			for (var i = 0; i < _workers.Count; i++)
			{
				var worker = _workers[i];
				if (worker.gameObject.activeSelf != busy) worker.gameObject.SetActive(busy);
				if (!busy || worker.Moving || Time.time < _next[i]) continue;
				Send(i);
			}
		}

		void Send(int number)
		{
			var worker = _workers[number];
			var stops = _layout.Plan.CleanerStops;
			_stops[number] = (_stops[number] + 1 + number) % stops.Length;
			worker.Working = false;
			worker.Carrying = _stops[number] % 3 == 0;
			worker.Walk(() =>
			{
				worker.Carrying = false;
				worker.Working = true;
				_next[number] = Time.time + 5f + number * 2f;
			}, _layout.Plan.Way(worker.transform.position, stops[_stops[number]]).ToArray());
		}

		void Build(Works works)
		{
			if (_root != null) Object.Destroy(_root);
			_workers.Clear();
			(_layout, _until, _language) = (_game.Layout, works.Until, Say.Language);
			_root = new GameObject("Works");
			_root.transform.SetParent(_game.transform, false);
			var stops = _layout.Plan.CleanerStops;
			for (var i = 0; i < 2; i++)
			{
				var worker = Object.Instantiate(_game.Staff.PersonPrefab, _root.transform);
				worker.name = "Worker";
				worker.Dress(_game.Staff.Basis, 3 + i * 4, true, Palette.Amber);
				worker.Speed = 1.2f;
				worker.Place(stops[_stops[i] = i * (stops.Length / 2)], 180f);
				worker.Working = true;
				_workers.Add(worker);
			}
			var area = _layout.Plan.Area;
			Ladder(stops[stops.Length / 3] + new Vector3(0.7f, 0f, 0.35f));
			Boxes(new Vector3(area.xMin + 1.1f, 0f, area.yMin + 2.1f));
			Boxes(new Vector3(area.xMax - 1.2f, 0f, area.yMin + 1.3f));
			for (var i = 0; i < 3; i++) Bucket(stops[(i * 2 + 1) % stops.Length] + new Vector3(-0.55f, 0f, -0.3f), i == 0 ? Palette.Terracotta : i == 1 ? Palette.Cream : Palette.Leaf);

			// Before the door: two stands with a board, so nobody comes in.
			var door = new Vector3(RoomPlan.Entrance.x, 0f, RoomPlan.Entrance.y - 0.75f);
			for (var side = -1; side <= 1; side += 2) Part(PrimitiveType.Cube, door + new Vector3(side * 0.75f, 0.5f, 0f), new Vector3(0.07f, 1f, 0.07f), Palette.Ink);
			for (var i = 0; i < 6; i++) Part(PrimitiveType.Cube, door + new Vector3(-0.625f + i * 0.25f, 0.35f, 0f), new Vector3(0.25f, 0.12f, 0.05f), i % 2 == 0 ? Palette.Terracotta : Palette.Cream);
			var board = MountedScreen.Create("WorksSign", _root.transform, 1.6f, new Vector2(640f, 250f), Paint(Palette.Amber));
			board.Put(door + Vector3.up * 0.95f, door + Vector3.back * 5f, -12f);
			var face = _kit.Card("Face", board.Page, 0, 0, 640, 250, Palette.Amber, 0.1f);
			_kit.Text(face, "Renovation", 20, 20, 600, 110, 88, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_kit.Text(face, Texts.It("We open on {0}", _game.Business.Written(works.Until)), 20, 134, 600, 90, 58, Palette.Ink, TextAnchor.MiddleCenter, false, false);
		}

		void Part(PrimitiveType shape, Vector3 at, Vector3 size, Color colour, Quaternion turn = default)
		{
			var part = GameObject.CreatePrimitive(shape);
			Object.Destroy(part.GetComponent<Collider>());
			part.transform.SetParent(_root.transform, false);
			part.transform.SetPositionAndRotation(at, turn == default ? Quaternion.identity : turn);
			part.transform.localScale = size;
			part.GetComponent<Renderer>().sharedMaterial = Paint(colour);
		}

		void Ladder(Vector3 at)
		{
			for (var leg = -1; leg <= 1; leg += 2)
			{
				var lean = Quaternion.Euler(leg * 16f, 0f, 0f);
				for (var side = -1; side <= 1; side += 2) Part(PrimitiveType.Cube, at + new Vector3(side * 0.22f, 0.86f, -leg * 0.25f), new Vector3(0.05f, 1.8f, 0.05f), Palette.Steel, lean);
				for (var step = 0; step < 5; step++)
				{
					var up = 0.3f + step * 0.32f;
					Part(PrimitiveType.Cube, at + new Vector3(0f, up, -leg * (0.49f - up * 0.287f)), new Vector3(0.42f, 0.04f, 0.09f), Palette.Steel);
				}
			}
		}

		void Boxes(Vector3 at)
		{
			var card = new Color(0.76f, 0.6f, 0.4f);
			Part(PrimitiveType.Cube, at + new Vector3(0f, 0.3f, 0f), new Vector3(0.7f, 0.6f, 0.6f), card, Quaternion.Euler(0f, 8f, 0f));
			Part(PrimitiveType.Cube, at + new Vector3(0.75f, 0.22f, 0.1f), new Vector3(0.55f, 0.44f, 0.5f), card, Quaternion.Euler(0f, -14f, 0f));
			Part(PrimitiveType.Cube, at + new Vector3(0.1f, 0.8f, 0f), new Vector3(0.5f, 0.4f, 0.45f), card, Quaternion.Euler(0f, 24f, 0f));
		}

		void Bucket(Vector3 at, Color colour)
		{
			Part(PrimitiveType.Cylinder, at + Vector3.up * 0.13f, new Vector3(0.26f, 0.13f, 0.26f), Palette.Steel);
			Part(PrimitiveType.Cylinder, at + Vector3.up * 0.262f, new Vector3(0.23f, 0.004f, 0.23f), colour);
		}
	}
}

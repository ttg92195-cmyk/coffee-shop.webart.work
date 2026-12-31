using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>One piece of furniture in the scene.</summary>
	public sealed class VRoomThing
	{
		public VRoomPiece Piece;
		/// <summary>What the catalog says about it; null when it is not in the catalog.</summary>
		public VRoomModel Model;
		public Transform Root;
		public Vector3 Size;
		/// <summary>The real model is there, not a box in its place.</summary>
		public bool Loaded;

		/// <summary>The side a person uses.</summary>
		public Vector2 Front => new Vector2(Mathf.Sin(Piece.Angle * Mathf.Deg2Rad), Mathf.Cos(Piece.Angle * Mathf.Deg2Rad));
		public Vector2 Floor => new Vector2(Piece.X, Piece.Z);
		public float Top => Piece.Y + Size.y;

		/// <summary>The heights above the bottom of the model where something can be put, at a place of the model (x to its side, z to its front), from low to high.</summary>
		public List<float> Levels(float x, float z)
		{
			var found = new List<float>();
			foreach (var part in Root.GetComponentsInChildren<MeshFilter>(true))
			{
				var mesh = part.sharedMesh;
				if (mesh == null || !mesh.isReadable) continue;
				var to = Root.worldToLocalMatrix * part.transform.localToWorldMatrix;
				var points = mesh.vertices;
				for (var i = 0; i < points.Length; i++) points[i] = to.MultiplyPoint3x4(points[i]);
				var corners = mesh.triangles;
				for (var i = 0; i + 2 < corners.Length; i += 3)
				{
					var (a, b, c) = (points[corners[i]], points[corners[i + 1]], points[corners[i + 2]]);
					var normal = Vector3.Cross(b - a, c - a);
					if (normal.y <= normal.magnitude * 0.8f) continue;
					// Seen from above: is the place in this triangle, and how high is it there?
					var area = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
					if (Mathf.Abs(area) < 1e-9f) continue;
					var u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / area;
					var v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / area;
					if (u >= -0.001f && v >= -0.001f && u + v <= 1.001f) found.Add(u * a.y + v * b.y + (1f - u - v) * c.y);
				}
			}
			found.Sort();
			for (var i = found.Count - 1; i > 0; i--)
				if (found[i] - found[i - 1] < 0.03f) found.RemoveAt(i - 1);
			return found;
		}
	}

	/// <summary>
	/// A VRoom project built in the scene. Seen from above the walls towards the camera are only a low edge; <see cref="Inside"/>
	/// puts up everything, with the ceiling.
	/// </summary>
	public sealed class VRoomRoom : MonoBehaviour
	{
		const float LowEdge = 0.36f;
		const float LowInner = 1f;
		const string UsualFloor = "f-lam-oak", UsualWall = "w-p-milk", UsualCeiling = "c-p-white", UsualOutside = "w-p-beige";

		public VRoomProject Project { get; private set; }
		public List<VRoomThing> Things { get; } = new List<VRoomThing>();
		/// <summary>Walls and ceiling only for somebody inside. Switched off in the view from above.</summary>
		public GameObject Whole { get; private set; }

		GameObject _low;
		readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();
		readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
		VRoomModels _models;

		public bool Inside
		{
			get => Whole.activeSelf;
			set
			{
				Whole.SetActive(value);
				_low.SetActive(!value);
			}
		}

		/// <summary>Every finish of the project: draw them first with <see cref="FinishCatalog.Prepare"/>.</summary>
		public static IEnumerable<string> FinishesOf(VRoomProject project)
		{
			foreach (var id in new[] { project.Floor, project.Wall, project.Ceiling, UsualFloor }) yield return id;
			foreach (var room in project.RoomFinishes)
				foreach (var id in new[] { room.Floor, room.Wall, room.Ceiling }) yield return id;
			foreach (var wall in project.WallFinishes) yield return wall.Id;
		}

		/// <param name="view">The way the camera above looks, from above (x and z).</param>
		/// <param name="sizeOf">How big a piece is before its model is there.</param>
		public static VRoomRoom Build(VRoomProject project, VRoomCatalog catalog, Transform parent, Vector2 view, Func<VRoomPiece, VRoomModel, Vector3> sizeOf)
		{
			var room = new GameObject("VRoom " + project.Id).AddComponent<VRoomRoom>();
			room.transform.SetParent(parent, false);
			room.Project = project;
			room.Whole = room.Child("Whole");
			room._low = room.Child("Low");
			room.BuildFloors();
			room.BuildWalls(view.normalized);
			room.Whole.SetActive(false);
			foreach (var piece in project.Pieces)
			{
				var root = new GameObject(string.IsNullOrEmpty(piece.Title) ? "Piece" : piece.Title).transform;
				root.SetParent(room.transform, false);
				root.localPosition = new Vector3(piece.X, piece.Y, piece.Z);
				root.localRotation = Quaternion.Euler(0f, piece.Angle, 0f);
				var model = catalog.Find(piece.Url);
				room.Things.Add(new VRoomThing { Piece = piece, Model = model, Root = root, Size = sizeOf(piece, model) });
			}
			return room;
		}

		/// <summary>Loads the furniture. A piece without a model stays as the box that <paramref name="standIn"/> makes; it may return false to have a plain one.</summary>
		public Task Furnish(VRoomClient client, VRoomCatalog catalog, bool light, Func<VRoomThing, bool> standIn = null) => Furnish(client.Model, catalog, light, standIn);

		/// <summary>The same for models that come from somewhere else: <paramref name="model"/> gives the glTF binary file for an address, or null.</summary>
		public async Task Furnish(Func<string, Task<byte[]>> model, VRoomCatalog catalog, bool light, Func<VRoomThing, bool> standIn = null)
		{
			_models = new VRoomModels(model);
			var jobs = new List<Task>();
			foreach (var thing in Things) jobs.Add(Furnish(thing, catalog.FileFor(thing.Piece.Url, light), standIn));
			await Task.WhenAll(jobs);
		}

		async Task Furnish(VRoomThing thing, string url, Func<VRoomThing, bool> standIn)
		{
			var bounds = await _models.Put(url, thing.Root);
			if (this == null || thing.Root == null) return;
			if (bounds != null)
			{
				thing.Size = bounds.Value.size;
				thing.Loaded = true;
				return;
			}
			if (standIn != null && standIn(thing)) return;
			var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
			box.name = "StandIn";
			DestroyImmediate(box.GetComponent<Collider>());
			box.transform.SetParent(thing.Root, false);
			box.transform.localPosition = new Vector3(0f, thing.Size.y / 2f, 0f);
			box.transform.localScale = thing.Size;
			box.GetComponent<Renderer>().sharedMaterial = Painted("StandIn", new Color(0.78f, 0.72f, 0.63f));
		}

		void OnDestroy()
		{
			_models?.Dispose();
			foreach (var made in _made) Destroy(made);
		}

		GameObject Child(string title)
		{
			var child = new GameObject(title);
			child.transform.SetParent(transform, false);
			return child;
		}

		Material Finished(string id, string otherwise)
		{
			var key = FinishCatalog.Find(id) != null ? id : otherwise;
			if (_materials.TryGetValue(key, out var material)) return material;
			_materials[key] = material = VRoomMaterials.Finish(key, otherwise);
			_made.Add(material);
			return material;
		}

		Material Painted(string key, Color colour, float smoothness = 0.15f)
		{
			if (_materials.TryGetValue(key, out var material)) return material;
			_materials[key] = material = VRoomMaterials.Paint(colour, smoothness);
			_made.Add(material);
			return material;
		}

		// ---- Floors and ceilings ----

		RoomGrid _grid;

		void BuildFloors()
		{
			_grid = new RoomGrid(Project);
			var floor = new Shapes();
			var above = new Shapes();
			var height = 0f;
			foreach (var wall in Project.Walls) if (wall.Outside) height = Mathf.Max(height, wall.Height);
			if (height < 1f) height = 2.7f;
			void Lay(int room, string floorId, string ceilingId, float lift)
			{
				foreach (var part in _grid.Rectangles(room))
				{
					if (floorId != null) floor.Flat(Finished(floorId, UsualFloor), part, lift, true);
					if (ceilingId != null) above.Flat(Finished(ceilingId, UsualCeiling), part, height - lift, false);
				}
			}
			Lay(RoomGrid.Everything, Project.Floor, Project.Ceiling, 0.004f);
			foreach (var finish in Project.RoomFinishes)
			{
				var room = _grid.RoomAt(new Vector2(finish.X, finish.Z));
				if (room >= 0) Lay(room, Known(finish.Floor), Known(finish.Ceiling), 0.008f);
			}
			floor.Make(Child("Floor").transform, _made);
			// The sun still comes in, or the room would be a cave.
			above.Make(Whole.transform, _made, false);
		}

		static string Known(string id) => FinishCatalog.Find(id) != null ? id : null;

		// ---- Walls ----

		void BuildWalls(Vector2 view)
		{
			var always = new Shapes();
			var low = new Shapes();
			var whole = new Shapes();
			var glass = Painted("Glass", new Color(0.75f, 0.88f, 0.95f, 0.28f), 0.85f);
			var trim = Painted("Trim", new Color(0.23f, 0.21f, 0.2f), 0.3f);
			var blocks = Child("Blocks").transform;
			var area = VRoomGeometry.Bounds(Project);
			Block(blocks, new Vector3(area.center.x, -0.5f, area.center.y), new Vector3(area.width + 2f, 1f, area.height + 2f), 0f);
			VRoomGeometry.Entrance(Project, out var front, out var entrance);

			foreach (var wall in Project.Walls)
			{
				var length = VRoomGeometry.Length(wall);
				if (length < 0.02f) continue;
				var outward = wall.Outside ? VRoomGeometry.Outward(Project, wall) : Vector2.zero;
				var near = wall.Outside && Vector2.Dot(outward, view) < -0.1f;
				var reach = wall.Outside ? wall.Thickness / 2f : 0f;
				var target = wall.Outside && !near ? always : whole;
				Side(target, wall, wall.Height, reach);
				if (target == whole) Side(low, wall, Mathf.Min(wall.Height, wall.Outside ? LowEdge : LowInner), reach);
				foreach (var opening in wall.Openings) Frame(target, wall, opening, trim, glass);

				var along = VRoomGeometry.End(wall) - VRoomGeometry.Start(wall);
				var yaw = -Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
				foreach (var part in VRoomGeometry.Solid(wall, wall.Height, reach))
				{
					var at = VRoomGeometry.At(wall, part.center.x);
					Block(blocks, new Vector3(at.x, part.center.y, at.y), new Vector3(part.width, part.height, wall.Thickness), yaw);
				}
				foreach (var opening in wall.Openings)
				{
					// Nobody climbs out of a window or walks away into the street.
					if (!opening.Window && opening != entrance) continue;
					var at = VRoomGeometry.At(wall, opening.At);
					Block(blocks, new Vector3(at.x, 1.25f, at.y), new Vector3(opening.Width, 2.5f, 0.1f), yaw);
				}
			}
			always.Make(Child("Walls").transform, _made);
			low.Make(_low.transform, _made);
			whole.Make(Whole.transform, _made, false);
		}

		static void Block(Transform parent, Vector3 at, Vector3 size, float yaw)
		{
			var block = new GameObject("Block").AddComponent<BoxCollider>();
			block.transform.SetParent(parent, false);
			block.transform.localPosition = at;
			block.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
			block.size = size;
		}

		void Side(Shapes shapes, VRoomWall wall, float height, float reach)
		{
			var along = (VRoomGeometry.End(wall) - VRoomGeometry.Start(wall)).normalized;
			var normal = new Vector2(along.y, -along.x);
			var half = wall.Thickness / 2f;
			var plain = Finished(Project.Wall, UsualWall);
			foreach (var part in VRoomGeometry.Solid(wall, height, reach))
			{
				shapes.Edges(plain, VRoomGeometry.Start(wall), along, normal, part, half);
				foreach (var side in new[] { 1f, -1f })
				{
					// One wall may stand along several rooms, each with its own finish.
					var pieces = Project.RoomFinishes.Count + Project.WallFinishes.Count > 0 ? Mathf.Max(1, Mathf.CeilToInt(part.width)) : 1;
					for (var i = 0; i < pieces; i++)
					{
						var x0 = Mathf.Lerp(part.xMin, part.xMax, i / (float)pieces);
						var x1 = Mathf.Lerp(part.xMin, part.xMax, (i + 1f) / pieces);
						var face = VRoomGeometry.At(wall, (x0 + x1) / 2f) + normal * side * half;
						shapes.Face(FinishOf(wall, face, normal * side), VRoomGeometry.Start(wall) + normal * side * half, along, normal * side, Rect.MinMaxRect(x0, part.yMin, x1, part.yMax));
					}
				}
			}
		}

		Material FinishOf(VRoomWall wall, Vector2 face, Vector2 normal)
		{
			foreach (var finish in Project.WallFinishes)
			{
				if (finish.NormalX * normal.x + finish.NormalZ * normal.y < 0.9f) continue;
				var offset = new Vector2(finish.X, finish.Z) - face;
				var side = Vector2.Dot(offset, normal);
				if (Mathf.Abs(side) < 0.25f && _grid.RoomAt(new Vector2(finish.X, finish.Z) + normal * 0.3f) == _grid.RoomAt(face + normal * 0.3f) && FinishCatalog.Find(finish.Id) != null)
				{
					var along = Vector2.Dot(new Vector2(finish.X, finish.Z) - VRoomGeometry.Start(wall), (VRoomGeometry.End(wall) - VRoomGeometry.Start(wall)).normalized);
					if (along > -0.1f && along < VRoomGeometry.Length(wall) + 0.1f) return Finished(finish.Id, UsualWall);
				}
			}
			var room = _grid.RoomAt(face + normal * 0.3f);
			if (room < 0) return Finished(UsualOutside, UsualOutside);
			foreach (var finish in Project.RoomFinishes)
				if (Known(finish.Wall) != null && _grid.RoomAt(new Vector2(finish.X, finish.Z)) == room) return Finished(finish.Wall, UsualWall);
			return Finished(Project.Wall, UsualWall);
		}

		static void Frame(Shapes shapes, VRoomWall wall, VRoomOpening opening, Material trim, Material glass)
		{
			var along = (VRoomGeometry.End(wall) - VRoomGeometry.Start(wall)).normalized;
			var normal = new Vector2(along.y, -along.x);
			var start = VRoomGeometry.Start(wall);
			var (left, right) = (opening.At - opening.Width / 2f, opening.At + opening.Width / 2f);
			var (bottom, top) = (opening.Sill, Mathf.Min(opening.Sill + opening.Height, wall.Height));
			const float bar = 0.06f;
			var deep = wall.Thickness / 2f + 0.015f;
			void Bar(float x0, float x1, float y0, float y1)
			{
				var part = Rect.MinMaxRect(x0, y0, x1, y1);
				shapes.Edges(trim, start, along, normal, part, deep);
				shapes.Face(trim, start + normal * deep, along, normal, part);
				shapes.Face(trim, start - normal * deep, along, -normal, part);
			}
			Bar(left, left + bar, bottom, top);
			Bar(right - bar, right, bottom, top);
			Bar(left, right, top - bar, top);
			if (!opening.Window) return;
			Bar(left, right, bottom, bottom + bar);
			var pane = Rect.MinMaxRect(left + bar, bottom + bar, right - bar, top - bar);
			shapes.Face(glass, start, along, normal, pane);
			shapes.Face(glass, start, along, -normal, pane);
		}

		/// <summary>Rectangles collected into one mesh for each material.</summary>
		sealed class Shapes
		{
			sealed class Part
			{
				public readonly List<Vector3> Points = new List<Vector3>();
				public readonly List<Vector3> Normals = new List<Vector3>();
				public readonly List<Vector2> Metres = new List<Vector2>();
				public readonly List<int> Triangles = new List<int>();
			}

			readonly Dictionary<Material, Part> _parts = new Dictionary<Material, Part>();

			void Quad(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Rect metres)
			{
				if (!_parts.TryGetValue(material, out var part)) _parts[material] = part = new Part();
				var first = part.Points.Count;
				part.Points.AddRange(new[] { a, b, c, d });
				for (var i = 0; i < 4; i++) part.Normals.Add(normal);
				part.Metres.AddRange(new[] { metres.min, new Vector2(metres.xMin, metres.yMax), metres.max, new Vector2(metres.xMax, metres.yMin) });
				var seen = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
				part.Triangles.AddRange(seen ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 } : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
			}

			public void Flat(Material material, Rect area, float y, bool up) =>
				Quad(material, new Vector3(area.xMin, y, area.yMin), new Vector3(area.xMin, y, area.yMax), new Vector3(area.xMax, y, area.yMax), new Vector3(area.xMax, y, area.yMin), up ? Vector3.up : Vector3.down, area);

			static Vector3 Point(Vector2 origin, Vector2 along, float x, float y)
			{
				var at = origin + along * x;
				return new Vector3(at.x, y, at.y);
			}

			public void Face(Material material, Vector2 origin, Vector2 along, Vector2 normal, Rect part) =>
				Quad(material, Point(origin, along, part.xMin, part.yMin), Point(origin, along, part.xMin, part.yMax), Point(origin, along, part.xMax, part.yMax), Point(origin, along, part.xMax, part.yMin), new Vector3(normal.x, 0f, normal.y), part);

			/// <summary>The four narrow sides of a part of a wall.</summary>
			public void Edges(Material material, Vector2 origin, Vector2 along, Vector2 normal, Rect part, float half)
			{
				var (front, back) = (origin + normal * half, origin - normal * half);
				var deep = new Rect(0f, part.yMin, half * 2f, part.height);
				foreach (var (x, to) in new[] { (part.xMin, -1f), (part.xMax, 1f) })
					Quad(material, Point(front, along, x, part.yMin), Point(front, along, x, part.yMax), Point(back, along, x, part.yMax), Point(back, along, x, part.yMin), new Vector3(along.x, 0f, along.y) * to, deep);
				var wide = new Rect(part.xMin, 0f, part.width, half * 2f);
				foreach (var (y, to) in new[] { (part.yMin, Vector3.down), (part.yMax, Vector3.up) })
				{
					if (y < 0.01f) continue;
					Quad(material, Point(front, along, part.xMin, y), Point(back, along, part.xMin, y), Point(back, along, part.xMax, y), Point(front, along, part.xMax, y), to, wide);
				}
			}

			public void Make(Transform parent, List<UnityEngine.Object> made, bool shadows = true)
			{
				foreach (var pair in _parts)
				{
					var mesh = new Mesh { name = pair.Key.name, indexFormat = pair.Value.Points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
					mesh.SetVertices(pair.Value.Points);
					mesh.SetNormals(pair.Value.Normals);
					mesh.SetUVs(0, pair.Value.Metres);
					mesh.SetTriangles(pair.Value.Triangles, 0);
					mesh.RecalculateBounds();
					made.Add(mesh);
					var thing = new GameObject(pair.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
					thing.transform.SetParent(parent, false);
					thing.GetComponent<MeshFilter>().sharedMesh = mesh;
					var renderer = thing.GetComponent<MeshRenderer>();
					renderer.sharedMaterial = pair.Key;
					if (!shadows || pair.Key.name == "Glass") renderer.shadowCastingMode = ShadowCastingMode.Off;
				}
			}
		}
	}

	/// <summary>Which points of the plan are in the same room: the walls divide them, doors do not join them.</summary>
	public sealed class RoomGrid
	{
		public const int Everything = -1;
		const float Cell = 0.1f;

		readonly Vector2 _low;
		readonly int _width, _height;
		/// <summary>-3 outside, -2 in a wall, from 0 the number of a room.</summary>
		readonly int[] _rooms;

		public int Count { get; }

		public RoomGrid(VRoomProject project)
		{
			var area = VRoomGeometry.Bounds(project);
			var outline = VRoomGeometry.Outline(project);
			_low = area.min;
			_width = Mathf.CeilToInt(area.width / Cell) + 1;
			_height = Mathf.CeilToInt(area.height / Cell) + 1;
			_rooms = new int[_width * _height];
			const int free = int.MaxValue;
			for (var i = 0; i < _rooms.Length; i++)
			{
				var point = Centre(i);
				if (!VRoomGeometry.Inside(outline, point))
				{
					_rooms[i] = -3;
					continue;
				}
				_rooms[i] = free;
				foreach (var wall in project.Walls)
				{
					if (VRoomGeometry.Distance(point, VRoomGeometry.Start(wall), VRoomGeometry.End(wall)) >= wall.Thickness / 2f + Cell * 0.55f) continue;
					_rooms[i] = -2;
					break;
				}
			}
			var next = new Stack<int>();
			for (var i = 0; i < _rooms.Length; i++)
			{
				if (_rooms[i] != free) continue;
				_rooms[i] = Count;
				next.Push(i);
				while (next.Count > 0)
				{
					var cell = next.Pop();
					void Try(int other)
					{
						if (_rooms[other] != free) return;
						_rooms[other] = Count;
						next.Push(other);
					}
					if (cell % _width > 0) Try(cell - 1);
					if (cell % _width < _width - 1) Try(cell + 1);
					if (cell >= _width) Try(cell - _width);
					if (cell < _rooms.Length - _width) Try(cell + _width);
				}
				Count++;
			}
		}

		Vector2 Centre(int cell) => _low + new Vector2(cell % _width + 0.5f, cell / _width + 0.5f) * Cell;

		/// <summary>The number of the room, or below zero in a wall and outside.</summary>
		public int RoomAt(Vector2 point)
		{
			var x = Mathf.FloorToInt((point.x - _low.x) / Cell);
			var y = Mathf.FloorToInt((point.y - _low.y) / Cell);
			return x < 0 || y < 0 || x >= _width || y >= _height ? -3 : _rooms[y * _width + x];
		}

		/// <summary>A room, or <see cref="Everything"/> with what is under the walls, as few rectangles.</summary>
		public List<Rect> Rectangles(int room)
		{
			var done = new List<Rect>();
			var open = new Dictionary<(int, int), int>();
			for (var y = 0; y <= _height; y++)
			{
				var row = new HashSet<(int, int)>();
				for (var x = 0; y < _height && x < _width; x++)
				{
					if (!Is(x, y)) continue;
					var start = x;
					while (x < _width && Is(x, y)) x++;
					row.Add((start, x));
				}
				foreach (var run in new List<(int, int)>(open.Keys))
				{
					if (row.Contains(run)) continue;
					done.Add(Rect.MinMaxRect(_low.x + run.Item1 * Cell, _low.y + open[run] * Cell, _low.x + run.Item2 * Cell, _low.y + y * Cell));
					open.Remove(run);
				}
				foreach (var run in row)
					if (!open.ContainsKey(run)) open[run] = y;
			}
			return done;

			bool Is(int x, int y)
			{
				var value = _rooms[y * _width + x];
				return room == Everything ? value > -3 : value == room;
			}
		}
	}
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>A door or a window in a wall.</summary>
	public sealed class VRoomOpening
	{
		/// <summary>The middle, in metres from the start of the wall.</summary>
		public float At;
		public float Width, Height, Sill;
		public bool Window;
	}

	public sealed class VRoomWall
	{
		public float X1, Z1, X2, Z2, Height, Thickness;
		/// <summary>A wall to the street or the yard, not between two rooms.</summary>
		public bool Outside;
		public List<VRoomOpening> Openings = new List<VRoomOpening>();
	}

	public sealed class VRoomPiece
	{
		public string Title, Url;
		public float X, Y, Z, Angle;
	}

	public sealed class VRoomLabel
	{
		public string Name;
		public float X, Z;
	}

	/// <summary>The finishes of one room, found by a point in it. Empty means the finish of the whole project.</summary>
	public sealed class VRoomRoomFinish
	{
		public float X, Z;
		public string Floor, Wall, Ceiling;
	}

	/// <summary>The finish of one side of one wall, found by a point on it and the direction it looks in.</summary>
	public sealed class VRoomWallFinish
	{
		public float X, Z, NormalX, NormalZ;
		public string Id;
	}

	/// <summary>What a VRoom project says about its ground floor. Metres, the plan of VRoom: x and z on the floor, y up, as in Unity.</summary>
	public sealed class VRoomProject
	{
		public const float OutsideThickness = 0.3f;

		public string Id, Name;
		public long Revision;
		/// <summary>The outside walls end where they begin.</summary>
		public bool Closed;
		public string Floor = "", Wall = "", Ceiling = "";
		/// <summary>The outside walls in their order come first.</summary>
		public List<VRoomWall> Walls = new List<VRoomWall>();
		public List<VRoomPiece> Pieces = new List<VRoomPiece>();
		public List<VRoomLabel> Rooms = new List<VRoomLabel>();
		public List<VRoomRoomFinish> RoomFinishes = new List<VRoomRoomFinish>();
		public List<VRoomWallFinish> WallFinishes = new List<VRoomWallFinish>();

		static readonly Regex IdPattern = new Regex("(?<![0-9a-zA-Z])[0-9a-fA-F]{32}(?![0-9a-zA-Z])");

		/// <summary>The project id in what a person pasted: the id itself, or a link that has it. Null when there is none.</summary>
		public static string FindId(string text)
		{
			var match = IdPattern.Match(text ?? "");
			return match.Success ? match.Value.ToLowerInvariant() : null;
		}

		/// <summary>Reads the answer of Firestore, or a bare scene. Throws <see cref="FormatException"/> when it is not a VRoom project.</summary>
		public static VRoomProject Read(string json)
		{
			JObject document;
			try { document = JObject.Parse(json); }
			catch (Newtonsoft.Json.JsonException error) { throw new FormatException("Not JSON: " + error.Message); }
			var fields = document["fields"] is JObject typed ? (JObject)Plain(new JObject { ["mapValue"] = new JObject { ["fields"] = typed } }) : document;
			var scene = fields["scene"] as JObject ?? fields;
			var project = FromScene(scene);
			project.Name = Text(fields["name"], project.Name);
			project.Revision = (long)Number(fields["revision"]);
			return project;
		}

		/// <summary>A typed value of Firestore as ordinary JSON.</summary>
		static JToken Plain(JToken value)
		{
			if (!(value is JObject typed)) return JValue.CreateNull();
			foreach (var pair in typed)
				switch (pair.Key)
				{
					case "mapValue":
						var map = new JObject();
						if (pair.Value["fields"] is JObject fields)
							foreach (var field in fields) map[field.Key] = Plain(field.Value);
						return map;
					case "arrayValue":
						var list = new JArray();
						if (pair.Value["values"] is JArray values)
							foreach (var item in values) list.Add(Plain(item));
						return list;
					// Whole numbers come as text.
					case "integerValue": return new JValue(long.Parse((string)pair.Value, CultureInfo.InvariantCulture));
					case "nullValue": return JValue.CreateNull();
					default: return pair.Value.DeepClone();
				}
			return JValue.CreateNull();
		}

		sealed class Part
		{
			public string Id, Parent, Name, Kind;
			public JObject Data;
			public int Index;
		}

		static VRoomProject FromScene(JObject scene)
		{
			var parts = new List<Part>();
			JObject root = null;
			var name = "";
			foreach (var item in scene["objects"] as JArray ?? new JArray())
			{
				// An object without this block was added by another tool.
				if (!(item is JObject thing) || !((thing["metadata"] as JObject)?["properties"] is JObject properties) || !(properties["vroom"] is JObject data)) continue;
				var id = Text(thing["id"], "");
				if (id == "vroom-apartment")
				{
					root = data;
					name = Text(thing["name"], "");
				}
				else parts.Add(new Part { Id = id, Parent = Text(thing["parentId"], ""), Name = Text(thing["name"], ""), Kind = Text(data["part"], ""), Data = data, Index = (int)Number(data["index"]) });
			}
			if (root == null) throw new FormatException("Not a VRoom project");
			parts.Sort((a, b) => a.Index.CompareTo(b.Index));

			var project = new VRoomProject
			{
				Id = Text(scene["sceneId"], ""), Name = name, Closed = Flag(root["closed"]),
				Floor = Text(root["finFloor"], ""), Wall = Text(root["finWall"], ""), Ceiling = Text(root["finCeiling"], ""),
			};
			project.ReadOutside(parts, Number(root["ox"]), Number(root["oz"]), Number(root["h0"]));
			foreach (var part in parts)
			{
				var d = part.Data;
				switch (part.Kind)
				{
					case "inner":
						var wall = new VRoomWall { X1 = Number(d["x1"]), Z1 = Number(d["z1"]), X2 = Number(d["x2"]), Z2 = Number(d["z2"]), Height = Number(d["height"], 2.7f), Thickness = Math.Max(0.05f, Number(d["thickness"], 0.12f)) };
						ReadOpenings(parts, part.Id, wall);
						project.Walls.Add(wall);
						break;
					case "room":
						project.Rooms.Add(new VRoomLabel { Name = Text(d["name"], part.Name), X = Number(d["x"]), Z = Number(d["z"]) });
						break;
					case "piece":
						project.Pieces.Add(new VRoomPiece { Title = Text(d["title"], part.Name), Url = Text(d["url"], ""), X = Number(d["x"]), Y = Number(d["y"]), Z = Number(d["z"]), Angle = Number(d["angle"]) });
						break;
					case "finroom":
						project.RoomFinishes.Add(new VRoomRoomFinish { X = Number(d["x"]), Z = Number(d["z"]), Floor = Text(d["floor"], ""), Wall = Text(d["wall"], ""), Ceiling = Text(d["ceiling"], "") });
						break;
					case "finwall":
						project.WallFinishes.Add(new VRoomWallFinish { X = Number(d["x"]), Z = Number(d["z"]), NormalX = Number(d["nx"]), NormalZ = Number(d["nz"]), Id = Text(d["id"], "") });
						break;
				}
			}
			if (project.Closed) project.JoinInnerWalls();
			return project;
		}

		/// <summary>An inner wall that stops short of an outside wall is built up to it, as VRoom does. Its doors stay where they are.</summary>
		void JoinInnerWalls()
		{
			var outside = Walls.FindAll(wall => wall.Outside);
			if (outside.Count < 3) return;
			foreach (var wall in Walls)
			{
				if (wall.Outside) continue;
				var (dx, dz) = (wall.X2 - wall.X1, wall.Z2 - wall.Z1);
				var length = (float)Math.Sqrt(dx * dx + dz * dz);
				if (length < 1e-3f) continue;
				(dx, dz) = (dx / length, dz / length);
				var before = Gap(outside, wall.X1, wall.Z1, -dx, -dz, wall.Height);
				var after = Gap(outside, wall.X2, wall.Z2, dx, dz, wall.Height);
				(wall.X1, wall.Z1, wall.X2, wall.Z2) = (wall.X1 - dx * before, wall.Z1 - dz * before, wall.X2 + dx * after, wall.Z2 + dz * after);
				foreach (var opening in wall.Openings) opening.At += before;
			}
		}

		/// <summary>How far it is to the nearest outside wall in this direction; 0 when there is none near.</summary>
		static float Gap(List<VRoomWall> outside, float x, float z, float dx, float dz, float height)
		{
			const float most = 1.3f;
			var best = most;
			foreach (var wall in outside)
			{
				// A low wall of a balcony is not a wall to run into.
				if (wall.Height < height - 0.01f) continue;
				var (ex, ez) = (wall.X2 - wall.X1, wall.Z2 - wall.Z1);
				var across = dx * ez - dz * ex;
				if (Math.Abs(across) < 1e-5f) continue;
				var (cx, cz) = (wall.X1 - x, wall.Z1 - z);
				var far = (cx * ez - cz * ex) / across;
				var along = (cx * dz - cz * dx) / across;
				if (far >= 0f && far < best && along >= 0f && along <= 1f) best = far;
			}
			return best < most ? best : 0f;
		}

		/// <summary>The outside walls are a chain: each one starts where the last one ended, turned by the angle between them.</summary>
		void ReadOutside(List<Part> parts, float x, float z, float heading)
		{
			var (firstX, firstZ) = (x, z);
			VRoomWall last = null;
			foreach (var part in parts)
			{
				if (part.Kind != "exterior") continue;
				var width = Number(part.Data["width"]);
				var turn = heading * Math.PI / 180;
				last = new VRoomWall { X1 = x, Z1 = z, X2 = x += (float)Math.Cos(turn) * width, Z2 = z += (float)Math.Sin(turn) * width, Height = Number(part.Data["height"], 2.7f), Thickness = OutsideThickness, Outside = true };
				heading += 180f - Number(part.Data["angle"], 90f);
				ReadOpenings(parts, part.Id, last);
				Walls.Add(last);
			}
			if (Closed && last != null) (last.X2, last.Z2) = (firstX, firstZ);
		}

		static void ReadOpenings(List<Part> parts, string wallId, VRoomWall wall)
		{
			foreach (var part in parts)
			{
				if (part.Kind != "opening" || part.Parent != wallId) continue;
				var d = part.Data;
				var window = Flag(d["window"]);
				wall.Openings.Add(new VRoomOpening { At = Number(d["pos"]), Width = Number(d["width"], 0.9f), Height = Number(d["height"], 2.1f), Sill = window ? Number(d["sill"]) : 0f, Window = window });
			}
			wall.Openings.Sort((a, b) => a.At.CompareTo(b.At));
		}

		static float Number(JToken token, float missing = 0f)
		{
			if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)) return missing;
			var value = (float)token;
			return float.IsNaN(value) || float.IsInfinity(value) ? missing : value;
		}

		static bool Flag(JToken token) => token != null && token.Type == JTokenType.Boolean && (bool)token;
		static string Text(JToken token, string missing) => token != null && token.Type == JTokenType.String ? (string)token : missing;

		/// <summary>The same project turned around the origin and then moved. Degrees clockwise from above, as Unity turns things.</summary>
		public VRoomProject Placed(float yaw, float dx, float dz)
		{
			var turn = yaw * Math.PI / 180;
			var (sin, cos) = ((float)Math.Sin(turn), (float)Math.Cos(turn));
			(float X, float Z) Turn(float x, float z) => (x * cos + z * sin, z * cos - x * sin);
			(float X, float Z) Move(float x, float z)
			{
				var (tx, tz) = Turn(x, z);
				return (tx + dx, tz + dz);
			}
			var placed = new VRoomProject { Id = Id, Name = Name, Revision = Revision, Closed = Closed, Floor = Floor, Wall = Wall, Ceiling = Ceiling };
			foreach (var wall in Walls)
			{
				var (x1, z1) = Move(wall.X1, wall.Z1);
				var (x2, z2) = Move(wall.X2, wall.Z2);
				placed.Walls.Add(new VRoomWall { X1 = x1, Z1 = z1, X2 = x2, Z2 = z2, Height = wall.Height, Thickness = wall.Thickness, Outside = wall.Outside, Openings = wall.Openings });
			}
			foreach (var piece in Pieces)
			{
				var (x, z) = Move(piece.X, piece.Z);
				placed.Pieces.Add(new VRoomPiece { Title = piece.Title, Url = piece.Url, X = x, Y = piece.Y, Z = z, Angle = piece.Angle + yaw });
			}
			foreach (var room in Rooms)
			{
				var (x, z) = Move(room.X, room.Z);
				placed.Rooms.Add(new VRoomLabel { Name = room.Name, X = x, Z = z });
			}
			foreach (var finish in RoomFinishes)
			{
				var (x, z) = Move(finish.X, finish.Z);
				placed.RoomFinishes.Add(new VRoomRoomFinish { X = x, Z = z, Floor = finish.Floor, Wall = finish.Wall, Ceiling = finish.Ceiling });
			}
			foreach (var finish in WallFinishes)
			{
				var (x, z) = Move(finish.X, finish.Z);
				var (nx, nz) = Turn(finish.NormalX, finish.NormalZ);
				placed.WallFinishes.Add(new VRoomWallFinish { X = x, Z = z, NormalX = nx, NormalZ = nz, Id = finish.Id });
			}
			return placed;
		}
	}
}

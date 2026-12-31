using System.Collections.Generic;
using UnityEngine;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>Questions about the plan: what is inside, where the door is, which part of a wall is solid.</summary>
	public static class VRoomGeometry
	{
		/// <summary>The corners of the outside walls.</summary>
		public static List<Vector2> Outline(VRoomProject project)
		{
			var corners = new List<Vector2>();
			foreach (var wall in project.Walls)
				if (wall.Outside) corners.Add(new Vector2(wall.X1, wall.Z1));
			return corners;
		}

		/// <summary>The outline as a rectangle; x and y are x and z of the plan.</summary>
		public static Rect Bounds(VRoomProject project)
		{
			var corners = Outline(project);
			if (corners.Count == 0) return new Rect();
			var (low, high) = (corners[0], corners[0]);
			foreach (var corner in corners) (low, high) = (Vector2.Min(low, corner), Vector2.Max(high, corner));
			return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
		}

		public static float Area(VRoomProject project)
		{
			var corners = Outline(project);
			var sum = 0f;
			for (var i = 0; i < corners.Count; i++)
			{
				var next = corners[(i + 1) % corners.Count];
				sum += corners[i].x * next.y - next.x * corners[i].y;
			}
			return Mathf.Abs(sum) / 2f;
		}

		public static bool Inside(List<Vector2> outline, Vector2 point)
		{
			var inside = false;
			for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
			{
				var (a, b) = (outline[i], outline[j]);
				if (a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
			}
			return inside;
		}

		/// <summary>The direction out of the building.</summary>
		public static Vector2 Outward(VRoomProject project, VRoomWall wall)
		{
			var along = (End(wall) - Start(wall)).normalized;
			var normal = new Vector2(along.y, -along.x);
			var middle = (Start(wall) + End(wall)) / 2f;
			return Inside(Outline(project), middle + normal * 0.2f) ? -normal : normal;
		}

		public static Vector2 Start(VRoomWall wall) => new Vector2(wall.X1, wall.Z1);
		public static Vector2 End(VRoomWall wall) => new Vector2(wall.X2, wall.Z2);
		public static float Length(VRoomWall wall) => (End(wall) - Start(wall)).magnitude;

		/// <summary>The door from the street: the first door in an outside wall, the widest when there are more.</summary>
		public static bool Entrance(VRoomProject project, out VRoomWall wall, out VRoomOpening door)
		{
			(wall, door) = (null, null);
			foreach (var candidate in project.Walls)
			{
				if (!candidate.Outside) continue;
				foreach (var opening in candidate.Openings)
					if (!opening.Window && (door == null || opening.Width > door.Width + 0.01f)) (wall, door) = (candidate, opening);
			}
			return door != null;
		}

		public static Vector2 At(VRoomWall wall, float along) => Start(wall) + (End(wall) - Start(wall)).normalized * along;

		/// <summary>The project with its entrance in this place, looking at the street, which is on the side of smaller z.</summary>
		public static VRoomProject FaceStreet(VRoomProject project, Vector2 entrance)
		{
			if (!Entrance(project, out var wall, out var door)) return project;
			var outward = Outward(project, wall);
			// Turns the outward direction to (0, -1).
			var yaw = Mathf.Round((180f - Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg) * 100f) / 100f;
			var turned = project.Placed(yaw, 0f, 0f);
			Entrance(turned, out wall, out door);
			var at = At(wall, door.At);
			return project.Placed(yaw, entrance.x - at.x, entrance.y - at.y);
		}

		/// <summary>The solid parts of a wall as rectangles: x along the wall, y up. <paramref name="reach"/> makes both ends longer.</summary>
		public static List<Rect> Solid(VRoomWall wall, float height, float reach)
		{
			var parts = new List<Rect>();
			void Add(float x0, float x1, float y0, float y1)
			{
				if (x1 - x0 > 0.005f && y1 - y0 > 0.005f) parts.Add(Rect.MinMaxRect(x0, y0, x1, y1));
			}
			var length = Length(wall);
			var at = -reach;
			foreach (var opening in wall.Openings)
			{
				var left = Mathf.Clamp(opening.At - opening.Width / 2f, Mathf.Max(0f, at), length);
				var right = Mathf.Clamp(opening.At + opening.Width / 2f, left, length);
				if (right - left < 0.01f) continue;
				Add(at, left, 0f, height);
				Add(left, right, 0f, Mathf.Min(opening.Sill, height));
				Add(left, right, Mathf.Min(opening.Sill + opening.Height, height), height);
				at = right;
			}
			Add(at, length + reach, 0f, height);
			return parts;
		}

		public static float Distance(Vector2 point, Vector2 a, Vector2 b)
		{
			var way = b - a;
			var part = way.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, way) / way.sqrMagnitude);
			return (a + way * part - point).magnitude;
		}
	}
}

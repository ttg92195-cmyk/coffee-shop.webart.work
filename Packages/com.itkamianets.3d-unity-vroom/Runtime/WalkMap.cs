using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>
	/// Where people can walk: a grid over a floor with walls and furniture marked on it, and the shortest way between two places.
	/// Positions are x and z of the world.
	/// </summary>
	public sealed class WalkMap
	{
		public const float Cell = 0.1f;

		readonly Vector2 _low;
		readonly int _width, _height;
		readonly bool[] _blocked;
		readonly bool[] _reached;
		readonly Dictionary<(int, int), Vector2[]> _known = new Dictionary<(int, int), Vector2[]>();
		readonly float[] _cost;
		readonly int[] _from, _mark;
		int _search;

		public WalkMap(Rect area)
		{
			_low = area.min;
			_width = Mathf.CeilToInt(area.width / Cell) + 1;
			_height = Mathf.CeilToInt(area.height / Cell) + 1;
			var count = _width * _height;
			_blocked = new bool[count];
			_reached = new bool[count];
			_cost = new float[count];
			_from = new int[count];
			_mark = new int[count];
		}

		Vector2 Centre(int cell) => _low + new Vector2(cell % _width, cell / _width) * Cell;

		int CellOf(Vector2 point)
		{
			var x = Mathf.RoundToInt((point.x - _low.x) / Cell);
			var y = Mathf.RoundToInt((point.y - _low.y) / Cell);
			return x < 0 || y < 0 || x >= _width || y >= _height ? -1 : y * _width + x;
		}

		void Each(Vector2 middle, float reach, Func<Vector2, bool> inside)
		{
			var x0 = Mathf.Max(0, Mathf.FloorToInt((middle.x - reach - _low.x) / Cell));
			var x1 = Mathf.Min(_width - 1, Mathf.CeilToInt((middle.x + reach - _low.x) / Cell));
			var y0 = Mathf.Max(0, Mathf.FloorToInt((middle.y - reach - _low.y) / Cell));
			var y1 = Mathf.Min(_height - 1, Mathf.CeilToInt((middle.y + reach - _low.y) / Cell));
			for (var y = y0; y <= y1; y++)
				for (var x = x0; x <= x1; x++)
					if (inside(_low + new Vector2(x, y) * Cell)) _blocked[y * _width + x] = true;
		}

		/// <summary>Nobody comes nearer to this line than <paramref name="reach"/>.</summary>
		public void BlockLine(Vector2 a, Vector2 b, float reach) =>
			Each((a + b) / 2f, (b - a).magnitude / 2f + reach, point => VRoomGeometry.Distance(point, a, b) < reach);

		/// <summary>A box on the floor, turned by <paramref name="yaw"/>, with free space around it.</summary>
		public void BlockBox(Vector2 middle, Vector2 size, float yaw, float space)
		{
			var turn = yaw * Mathf.Deg2Rad;
			var (sin, cos) = (Mathf.Sin(turn), Mathf.Cos(turn));
			var half = size / 2f + Vector2.one * space;
			Each(middle, half.magnitude, point =>
			{
				var d = point - middle;
				return Mathf.Abs(d.x * cos - d.y * sin) < half.x && Mathf.Abs(d.x * sin + d.y * cos) < half.y;
			});
		}

		public void BlockWhere(Func<Vector2, bool> blocked)
		{
			for (var cell = 0; cell < _blocked.Length; cell++)
				if (!_blocked[cell]) _blocked[cell] = blocked(Centre(cell));
		}

		/// <summary>Finds everything that can be reached from here on foot. Call it after all blocks and before asking for ways.</summary>
		public void Reach(Vector2 from)
		{
			_known.Clear();
			Array.Clear(_reached, 0, _reached.Length);
			var start = CellOf(from);
			if (start < 0) return;
			if (_blocked[start]) start = Nearest(from, 1.5f, false);
			if (start < 0) return;
			var next = new Queue<int>();
			_reached[start] = true;
			next.Enqueue(start);
			while (next.Count > 0)
			{
				var cell = next.Dequeue();
				for (var side = 0; side < 4; side++)
				{
					var other = Neighbour(cell, side);
					if (other < 0 || _blocked[other] || _reached[other]) continue;
					_reached[other] = true;
					next.Enqueue(other);
				}
			}
		}

		static readonly int[] Sx = { 1, -1, 0, 0, 1, 1, -1, -1 };
		static readonly int[] Sy = { 0, 0, 1, -1, 1, -1, 1, -1 };

		int Neighbour(int cell, int side)
		{
			var x = cell % _width + Sx[side];
			var y = cell / _width + Sy[side];
			return x < 0 || y < 0 || x >= _width || y >= _height ? -1 : y * _width + x;
		}

		/// <summary>Somebody can walk to this place and stand there.</summary>
		public bool CanStand(Vector2 point)
		{
			var cell = CellOf(point);
			return cell >= 0 && _reached[cell];
		}

		int Nearest(Vector2 point, float within, bool reached)
		{
			var best = -1;
			var least = within * within;
			var reach = Mathf.CeilToInt(within / Cell);
			var cx = Mathf.RoundToInt((point.x - _low.x) / Cell);
			var cy = Mathf.RoundToInt((point.y - _low.y) / Cell);
			for (var y = Mathf.Max(0, cy - reach); y <= Mathf.Min(_height - 1, cy + reach); y++)
				for (var x = Mathf.Max(0, cx - reach); x <= Mathf.Min(_width - 1, cx + reach); x++)
				{
					var cell = y * _width + x;
					if (reached ? !_reached[cell] : _blocked[cell]) continue;
					var distance = (Centre(cell) - point).sqrMagnitude;
					if (distance >= least) continue;
					least = distance;
					best = cell;
				}
			return best;
		}

		/// <summary>The nearest place where somebody can stand; null when there is none within so many metres.</summary>
		public Vector2? StandNear(Vector2 point, float within)
		{
			if (CanStand(point)) return point;
			var cell = Nearest(point, within, true);
			return cell < 0 ? (Vector2?)null : Centre(cell);
		}

		/// <summary>The nearest place within so many metres where somebody can stand and that is also good for the caller.</summary>
		public Vector2? StandWhere(Vector2 point, float within, Func<Vector2, bool> good)
		{
			Vector2? best = null;
			var least = within * within;
			for (var cell = 0; cell < _reached.Length; cell++)
			{
				if (!_reached[cell]) continue;
				var at = Centre(cell);
				var distance = (at - point).sqrMagnitude;
				if (distance >= least || !good(at)) continue;
				least = distance;
				best = at;
			}
			return best;
		}

		/// <summary>Nothing stands on the straight line.</summary>
		public bool Clear(Vector2 a, Vector2 b)
		{
			var steps = Mathf.CeilToInt((b - a).magnitude / (Cell * 0.5f));
			for (var i = 0; i <= steps; i++)
			{
				var cell = CellOf(steps == 0 ? a : Vector2.Lerp(a, b, i / (float)steps));
				if (cell < 0 || !_reached[cell]) return false;
			}
			return true;
		}

		/// <summary>The points to walk through, without the first and with the last. A place nobody can reach is approached as near as possible.</summary>
		public Vector2[] Way(Vector2 from, Vector2 to)
		{
			if (Clear(from, to)) return new[] { to };
			var start = Nearest(from, 3f, true);
			var end = Nearest(to, 3f, true);
			if (start < 0 || end < 0) return new[] { to };
			if (!_known.TryGetValue((start, end), out var middle)) _known[(start, end)] = middle = Search(start, end);
			var way = new List<Vector2>(middle);
			// The first and the last cell are almost the same as the exact places: they stay only where the straight line touches something.
			if (way.Count > 0 && CanStand(to) && Clear(way.Count > 1 ? way[way.Count - 2] : Centre(start), to)) way.RemoveAt(way.Count - 1);
			if (way.Count == 0 || !Clear(from, way[0])) way.Insert(0, Centre(start));
			way.Add(to);
			return way.ToArray();
		}

		Vector2[] Search(int start, int end)
		{
			_search++;
			var open = new Heap();
			_cost[start] = 0f;
			_from[start] = -1;
			_mark[start] = _search;
			open.Push(start, 0f);
			var goal = Centre(end);
			while (open.Count > 0)
			{
				var cell = open.Pop();
				if (cell == end) break;
				for (var side = 0; side < 8; side++)
				{
					var other = Neighbour(cell, side);
					if (other < 0 || !_reached[other]) continue;
					// Never across a corner.
					if (side > 3 && (!_reached[cell + Sx[side]] || !_reached[cell + Sy[side] * _width])) continue;
					var cost = _cost[cell] + (side > 3 ? 1.41421f : 1f);
					if (_mark[other] == _search && cost >= _cost[other]) continue;
					_mark[other] = _search;
					_cost[other] = cost;
					_from[other] = cell;
					open.Push(other, cost + (Centre(other) - goal).magnitude / Cell);
				}
			}
			if (_mark[end] != _search) return new[] { goal };
			var cells = new List<Vector2>();
			for (var cell = end; cell >= 0; cell = _from[cell]) cells.Add(Centre(cell));
			cells.Reverse();

			// People walk straight, not from cell to cell.
			var way = new List<Vector2>();
			var at = 0;
			while (at < cells.Count - 1)
			{
				var next = cells.Count - 1;
				while (next > at + 1 && !Clear(cells[at], cells[next])) next--;
				way.Add(cells[next]);
				at = next;
			}
			return way.ToArray();
		}

		/// <summary>The cheapest cell first.</summary>
		sealed class Heap
		{
			readonly List<(int Cell, float Cost)> _items = new List<(int, float)>();
			public int Count => _items.Count;

			public void Push(int cell, float cost)
			{
				_items.Add((cell, cost));
				var i = _items.Count - 1;
				while (i > 0 && _items[(i - 1) / 2].Cost > _items[i].Cost)
				{
					(_items[i], _items[(i - 1) / 2]) = (_items[(i - 1) / 2], _items[i]);
					i = (i - 1) / 2;
				}
			}

			public int Pop()
			{
				var top = _items[0].Cell;
				_items[0] = _items[_items.Count - 1];
				_items.RemoveAt(_items.Count - 1);
				for (var i = 0; ;)
				{
					var least = i;
					for (var child = i * 2 + 1; child <= i * 2 + 2 && child < _items.Count; child++)
						if (_items[child].Cost < _items[least].Cost) least = child;
					if (least == i) return top;
					(_items[i], _items[least]) = (_items[least], _items[i]);
					i = least;
				}
			}
		}
	}
}

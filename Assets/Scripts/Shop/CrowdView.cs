using ITKamianets.Engine.People;
using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Stock;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Shows the customers the business has: they come from the street, queue, take their order, sit down and leave.
	/// It only follows <see cref="Business"/>; the money is already counted when a sale gets here.
	/// </summary>
	public sealed class CrowdView : MonoBehaviour
	{
		const int MostPeople = 44;

		public PersonView PersonPrefab;
		public Material Basis;

		/// <summary>A customer took the order at this place.</summary>
		public event Action<Sale, Vector3> OrderHanded;
		/// <summary>Somebody saw the queue and turned around at this place.</summary>
		public event Action<Vector3> TurnedAway;
		/// <summary>Somebody waited too long and leaves from this place.</summary>
		public event Action<Vector3> GaveUp;

		/// <summary>A regular guest stands in the queue and says hello.</summary>
		public event Action<Regular, Vector3> Greeted;
		/// <summary>Who has this number in the queue; null for a stranger.</summary>
		public Func<long, Regular> Knows;
		/// <summary>Regulars look the same on every visit: their numbers are far from those of strangers.</summary>
		const int RegularLooks = 5000;

		/// <summary>Somebody took the order and runs without paying.</summary>
		public event Action<Sale, Vector3> RanOff;
		/// <summary>A thief has just taken something here.</summary>
		public event Action<Activity, Vector3> Stolen;

		/// <summary>A supplier put the goods down here.</summary>
		public event Action<Delivery, Vector3> Brought;

		GameObject _box;
		const float RunSpeed = 4.8f;
		float _walkSpeed;

		sealed class Customer
		{
			public PersonView View;
			public bool Served;
			public Sale Sale;
			public int Seat = -1;
			/// <summary>Ordered from the phone or a table: stands at the shelf or sits already, and takes no place in the queue.</summary>
			public bool Away;
			public float LeaveAt;
		}

		readonly List<Customer> _queue = new List<Customer>();
		readonly List<Customer> _inside = new List<Customer>();
		readonly Stack<PersonView> _pool = new Stack<PersonView>();
		readonly List<PersonView> _all = new List<PersonView>();
		ShopLayout _layout;
		ShopPlan Plan => _layout != null ? _layout.Plan : StandardPlan.Shared;
		bool[] _seatTaken = new bool[0];
		int _number;
		float _nextHandOver;
		/// <summary>The guest the player serves.</summary>
		Customer _held;

		/// <summary>The player as a guest: a place in the queue without a body.</summary>
		Customer _player;
		public bool PlayerWaits => _player != null;
		/// <summary>The player's place in the queue, or the free one at its end.</summary>
		public int PlayerPlace => LineTo(_player);

		/// <summary>How many stand in the queue before somebody; with null all of them.</summary>
		int LineTo(Customer until)
		{
			var count = 0;
			foreach (var customer in _queue)
			{
				if (customer == until) break;
				if (!customer.Away) count++;
			}
			return count;
		}

		public void JoinPlayer()
		{
			var place = _queue.Count;
			_player = new Customer { View = Take() };
			_player.View.Unseen = true;
			_player.View.Hide(true);
			_player.View.Place(Plan.Queue(place), Plan.QueueYaw(place));
			_queue.Add(_player);
		}

		/// <summary>The player goes back to managing: somebody else waits in this place now.</summary>
		public void ReleasePlayer()
		{
			if (_player == null) return;
			_player.View.Unseen = false;
			_player = null;
		}

		/// <summary>The player got nothing and steps out of the queue.</summary>
		public void PlayerLeaves()
		{
			if (_player == null) return;
			_queue.Remove(_player);
			Return(_player.View);
			_player = null;
			MoveUp();
		}

		/// <summary>The seats at the table of the player: nobody else sits down there.</summary>
		readonly List<int> _kept = new List<int>();
		const float AtTable = 1.3f;

		static bool Near(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude < AtTable * AtTable;

		/// <summary>A table where nobody sits, kept for the player; the first one when all are taken.</summary>
		public int KeepTable(IReadOnlyList<Vector3> tables)
		{
			FreeKept();
			var free = 0;
			for (var i = 0; i < tables.Count; i++)
			{
				var taken = false;
				for (var s = 0; s < _seatTaken.Length; s++) taken |= _seatTaken[s] && Near(_layout.Seats[s].position, tables[i]);
				if (taken) continue;
				free = i;
				break;
			}
			for (var s = 0; s < _seatTaken.Length && tables.Count > 0; s++)
			{
				if (_seatTaken[s] || !Near(_layout.Seats[s].position, tables[free])) continue;
				_seatTaken[s] = true;
				_kept.Add(s);
			}
			return free;
		}

		public void FreeKept()
		{
			foreach (var seat in _kept)
				if (seat < _seatTaken.Length) _seatTaken[seat] = false;
			_kept.Clear();
		}

		/// <summary>Somebody who sits at this table, and stays while they are served; null when nobody does.</summary>
		public bool SomebodyAt(Vector3 table)
		{
			foreach (var customer in _inside)
				if (!customer.View.Moving && Near(_layout.Seats[customer.Seat].position, table)) return true;
			return _held != null && _held.Seat >= 0 && Near(_layout.Seats[_held.Seat].position, table);
		}

		public Vector3? GuestAt(Vector3 table)
		{
			foreach (var customer in _inside)
			{
				if (customer.View.Moving || !Near(_layout.Seats[customer.Seat].position, table)) continue;
				customer.LeaveAt = Mathf.Max(customer.LeaveAt, Time.time + 3f);
				return customer.View.transform.position;
			}
			return null;
		}

		public int People => _all.Count - _pool.Count;

		public void Use(ShopLayout layout)
		{
			_layout = layout;
			_seatTaken = new bool[layout.Seats.Length];
			_kept.Clear();
		}

		/// <summary>Clears the shop and fills it as the business says it is now: after loading, time away or a new interior.</summary>
		public void Rebuild(BusinessState state)
		{
			Clear();
			if (!state.Open) return;
			for (var i = 0; i < state.Queue; i++)
			{
				var customer = new Customer { View = Take(i < state.Line.Count ? Knows?.Invoke(state.Line[i].Number) : null) };
				customer.View.Place(Plan.Queue(i), Plan.QueueYaw(i));
				_queue.Add(customer);
			}
			for (var i = 0; i < state.SeatsBusy; i++)
			{
				var seat = FreeSeat();
				if (seat < 0) break;
				var customer = new Customer { View = Take(), Seat = seat, LeaveAt = Time.time + 4f + i * 3f };
				customer.View.Cup.SetActive(true);
				customer.View.Sit(_layout.Seats[seat]);
				_inside.Add(customer);
			}
		}

		public void Clear()
		{
			_held = null;
			ReleasePlayer();
			DropBox();
			_queue.Clear();
			_inside.Clear();
			for (var i = 0; i < _seatTaken.Length; i++) _seatTaken[i] = false;
			_kept.Clear();
			_pool.Clear();
			foreach (var view in _all)
			{
				view.gameObject.SetActive(false);
				_pool.Push(view);
			}
		}

		public void Join(Regular regular = null)
		{
			if (People >= MostPeople) return;
			var customer = new Customer { View = Take(regular) };
			customer.View.Place(StreetEnd(), 0f);
			_queue.Add(customer);
			var spot = LineTo(customer);
			var face = FaceTill(customer);
			customer.View.Walk(regular == null ? face : () =>
			{
				face();
				Greeted?.Invoke(regular, customer.View.transform.position);
			}, Plan.ToQueue(spot));
		}

		public void TurnAway()
		{
			if (People >= MostPeople) return;
			var view = Take();
			view.Place(StreetEnd(), 0f);
			var end = StreetEnd();
			view.Walk(() =>
			{
				TurnedAway?.Invoke(view.transform.position);
				view.Walk(() => Return(view), Plan.LookIn()[0], end);
			}, Plan.LookIn());
		}

		public void Serve(Sale sale)
		{
			if (sale.Visitor)
			{
				if (_player != null) (_player.Served, _player.Sale) = (true, sale);
				// From the phone or the table: nobody in the queue moves.
				else OrderHanded?.Invoke(sale, Plan.Till);
				return;
			}
			foreach (var customer in _queue)
			{
				if (customer.Served || customer == _held || customer == _player) continue;
				customer.Served = true;
				customer.Sale = sale;
				return;
			}
			// More sales than people on screen: the money still shows at the till.
			if (sale.Unpaid) RanOff?.Invoke(sale, Plan.Till);
			else OrderHanded?.Invoke(sale, Plan.Till);
		}

		/// <summary>The first guest who still waits is the player's: the team serves the others.</summary>
		public void HoldFirst()
		{
			if (_held != null) return;
			foreach (var customer in _queue)
			{
				if (customer.Served) continue;
				_held = customer;
				return;
			}
		}

		/// <summary>The player's guest stands in the queue. True as well when the crowd on screen has nobody for the order.</summary>
		public bool HeldIsHere => _held == null || !_held.View.Moving;

		/// <summary>The player's guest did not order in the queue: they go to the shelf, or sit down at one of the tables, whose number comes back. -1 when no seat is free.</summary>
		public int PutHeld(bool table, IReadOnlyList<Vector3> tables)
		{
			if (_held == null) return tables.Count == 0 ? -1 : _number % tables.Count;
			var view = _held.View;
			var at = view.transform.position;
			if (!_held.Away)
			{
				var seat = table ? FreeSeat() : -1;
				if (table && seat < 0) return -1;
				(_held.Away, _held.Seat) = (true, seat);
				if (table)
				{
					var place = _layout.Seats[seat];
					var way = Plan.ToSeat(place);
					view.Walk(() => view.Sit(place), Plan.Outside(at) ? Plan.Enter(way[way.Length - 1]) : way);
				}
				else
				{
					var stand = Plan.Pickup.Stand;
					view.Walk(() => FaceTo(view, Plan.Pickup.At), Plan.Outside(at) ? Plan.Enter(stand) : Plan.Way(at, stand).ToArray());
				}
				MoveUp();
			}
			var best = 0;
			if (_held.Seat < 0) return best;
			for (var i = 1; i < tables.Count; i++)
				if ((tables[i] - _layout.Seats[_held.Seat].position).sqrMagnitude < (tables[best] - _layout.Seats[_held.Seat].position).sqrMagnitude) best = i;
			return best;
		}

		static void FaceTo(PersonView view, Vector3 point)
		{
			var to = point - view.transform.position;
			view.Face(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
		}

		/// <summary>Home from the queue, from the shelf or from a table.</summary>
		void GoHome(Customer customer)
		{
			var at = customer.View.transform.position;
			if (customer.Seat < 0 || Plan.Outside(at))
			{
				if (customer.Seat >= 0) _seatTaken[customer.Seat] = false;
				Leave(customer.View, Plan.Leave(at));
				return;
			}
			_seatTaken[customer.Seat] = false;
			Leave(customer.View, Plan.LeaveSeat(_layout.Seats[customer.Seat]));
		}

		/// <summary>Where the player's guest is; null when there is none on screen.</summary>
		public Vector3? HeldPlace => _held?.View.transform.position;

		public void ReleaseHeld() => _held = null;

		public void ServeHeld(Sale sale)
		{
			var customer = _held;
			_held = null;
			if (customer == null)
			{
				Serve(sale);
				return;
			}
			customer.Served = true;
			customer.Sale = sale;
		}

		/// <summary>A guest lost patience: the player's own, or the first of the others who still waits.</summary>
		public void GiveUp(bool held)
		{
			var customer = held ? _held : _queue.Find(c => !c.Served && c != _held && c != _player);
			if (held) _held = null;
			if (customer == null || !_queue.Remove(customer)) return;
			GaveUp?.Invoke(customer.View.transform.position);
			GoHome(customer);
			MoveUp();
		}

		/// <summary>Walks in like a guest, takes something at this place and runs.</summary>
		public void Thief(Vector3 place, Activity what)
		{
			if (People >= MostPeople)
			{
				Stolen?.Invoke(what, place);
				return;
			}
			var view = Take();
			view.Place(StreetEnd(), 0f);
			view.Walk(() =>
			{
				Stolen?.Invoke(what, place);
				view.Speed = RunSpeed;
				Leave(view, Plan.Leave(place));
			}, Plan.Enter(place));
		}

		/// <summary>A supplier comes in with a box, leaves it at the stock shelf and goes.</summary>
		public void Deliver(Delivery delivery)
		{
			var way = Plan.ToStock();
			var end = way[way.Length - 1];
			// One supplier on the screen is enough: the goods of the others are there already.
			if (People >= MostPeople || _box != null)
			{
				Brought?.Invoke(delivery, end);
				return;
			}
			var view = Take();
			view.Place(StreetEnd(), 0f);
			view.Carrying = true;
			_box = GameObject.CreatePrimitive(PrimitiveType.Cube);
			_box.name = "DeliveryBox";
			Destroy(_box.GetComponent<Collider>());
			_box.GetComponent<Renderer>().sharedMaterial = Palette.Paint(Basis, Palette.Line);
			_box.transform.SetParent(view.Body, false);
			_box.transform.localPosition = new Vector3(0f, 1.0f, 0.42f);
			_box.transform.localScale = new Vector3(0.5f, 0.36f, 0.38f);
			view.Walk(() =>
			{
				view.Carrying = false;
				DropBox();
				Brought?.Invoke(delivery, end);
				Leave(view, Plan.LeaveStock());
			}, way);
		}

		void DropBox()
		{
			if (_box != null) Destroy(_box);
			_box = null;
		}

		/// <summary>Closing time: whoever still waits goes home; whoever has an order may still take it.</summary>
		public void SendHome()
		{
			_held = null;
			if (_player != null && !_player.Served) PlayerLeaves();
			for (var i = _queue.Count - 1; i >= 0; i--)
			{
				if (_queue[i].Served) continue;
				var customer = _queue[i];
				_queue.RemoveAt(i);
				GoHome(customer);
			}
			foreach (var customer in _inside) customer.LeaveAt = Mathf.Min(customer.LeaveAt, Time.time + 1f + _inside.Count * 0.15f);
		}

		void Update()
		{
			HandOver();
			for (var i = _inside.Count - 1; i >= 0; i--)
			{
				var customer = _inside[i];
				if (Time.time < customer.LeaveAt || customer.View.Moving) continue;
				_inside.RemoveAt(i);
				var seat = _layout.Seats[customer.Seat];
				_seatTaken[customer.Seat] = false;
				customer.View.Cup.SetActive(false);
				Leave(customer.View, Plan.LeaveSeat(seat));
			}
		}

		void HandOver()
		{
			if (_queue.Count == 0 || Time.time < _nextHandOver) return;
			var at = _queue.FindIndex(c => c.Served && !c.View.Moving);
			// Somebody the team served may pass the guest who waits for the player, but nobody else.
			if (at < 0 || (at > 0 && _queue[0] != _held && _queue[0] != _player)) return;
			var first = _queue[at];

			// Quick enough that the crowd on screen never falls behind the business.
			_nextHandOver = Time.time + 0.45f;
			_queue.RemoveAt(at);
			if (first == _player)
			{
				_player = null;
				OrderHanded?.Invoke(first.Sale, first.View.transform.position);
				Return(first.View);
				MoveUp();
				return;
			}
			first.View.Cup.SetActive(true);
			if (first.Sale.Unpaid)
			{
				RanOff?.Invoke(first.Sale, first.View.transform.position);
				first.View.Speed = RunSpeed;
			}
			else OrderHanded?.Invoke(first.Sale, first.View.transform.position);

			if (first.Seat >= 0)
			{
				// Sits at the table already.
				if (first.Sale.Unpaid)
				{
					GoHome(first);
					return;
				}
				first.LeaveAt = Time.time + 26f + _number % 5 * 3f;
				_inside.Add(first);
				return;
			}
			if (first.Away)
			{
				GoHome(first);
				return;
			}
			var seat = first.Sale.StaysInside ? FreeSeat() : -1;
			if (seat >= 0)
			{
				first.Seat = seat;
				first.LeaveAt = float.MaxValue;
				_inside.Add(first);
				var place = _layout.Seats[seat];
				first.View.Walk(() =>
				{
					first.View.Sit(place);
					first.LeaveAt = Time.time + 26f + _number % 5 * 3f;
				}, Plan.ToSeat(place));
			}
			else
			{
				Leave(first.View, Plan.LeaveTill());
			}

			MoveUp();
		}

		void MoveUp()
		{
			for (var i = 0; i < _queue.Count; i++)
			{
				var customer = _queue[i];
				if (customer.Away) continue;
				var at = LineTo(customer);
				// People still on their way in find their place when they get there.
				if (Plan.Outside(customer.View.transform.position)) customer.View.Walk(FaceTill(customer), Plan.ToQueue(at));
				else customer.View.Walk(FaceTill(customer), Plan.MoveUp(customer.View.transform.position, at));
			}
		}

		Action FaceTill(Customer customer) => () => customer.View.Face(Plan.QueueYaw(LineTo(customer)));

		void Leave(PersonView view, Vector3[] way)
		{
			// Who has not come in yet simply goes on along the street.
			if (Plan.Outside(view.transform.position)) way = Array.Empty<Vector3>();
			Array.Resize(ref way, way.Length + 1);
			way[way.Length - 1] = StreetEnd();
			view.Walk(() => Return(view), way);
		}

		int FreeSeat()
		{
			// Start somewhere else each time, so people do not fill the tables in order.
			for (var i = 0; i < _seatTaken.Length; i++)
			{
				var seat = (i + _number * 5) % _seatTaken.Length;
				if (_seatTaken[seat]) continue;
				_seatTaken[seat] = true;
				return seat;
			}
			return -1;
		}

		Vector3 StreetEnd() => _number % 2 == 0 ? Plan.StreetLeft : Plan.StreetRight;

		PersonView Take(Regular regular = null)
		{
			PersonView view;
			if (_pool.Count > 0)
			{
				view = _pool.Pop();
				view.gameObject.SetActive(true);
			}
			else
			{
				view = Instantiate(PersonPrefab, transform);
				_all.Add(view);
			}
			if (_walkSpeed <= 0f) _walkSpeed = view.Speed;
			view.Speed = _walkSpeed;
			view.Working = false;
			view.Unseen = false;
			view.Carrying = false;
			view.Dress(Basis, regular != null ? RegularLooks + regular.Id * 11 : _number++, false, Palette.Brand);
			return view;
		}

		void Return(PersonView view)
		{
			view.gameObject.SetActive(false);
			_pool.Push(view);
		}
	}
}

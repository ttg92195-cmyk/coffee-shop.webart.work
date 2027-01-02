using ITKamianets.Engine.People;
using System.Collections.Generic;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Puts the owner and everybody hired at their places. The owner covers the till or the machine while nobody is hired for it.</summary>
	public sealed class StaffView : MonoBehaviour
	{
		public PersonView PersonPrefab;
		public Material Basis;

		/// <summary>Who is in the shop and what to write above them.</summary>
		public IReadOnlyList<NameTag> Tags => _tags;

		readonly Dictionary<string, PersonView> _people = new Dictionary<string, PersonView>();
		readonly List<NameTag> _tags = new List<NameTag>();
		readonly HashSet<string> _seen = new HashSet<string>();
		Color _apron = Palette.Brand;
		PersonView _cleaner;
		int _cleanerStop;
		float _cleanerNext;
		bool _open;
		bool _cleanerIdle;

		PersonView _waiter;
		bool _waiterIdle, _waiterBack;
		float _waiterNext;
		int _waiterTable;
		Vector3 _waiterGoes;
		/// <summary>Where the waiter is wanted now: at the table of the player. Null when nobody has called.</summary>
		public Vector3? WaiterCall { get; set; }
		/// <summary>Where the waiter of the team is; null without one.</summary>
		public Vector3? WaiterPlace => _waiter != null && _waiter.gameObject.activeSelf ? _waiter.transform.position : (Vector3?)null;

		ShopPlan _plan = StandardPlan.Shared;

		/// <summary><paramref name="here"/> is false while nobody works in the room that is shown: a look at an interior, or a renovation.
		/// <paramref name="played"/>: the player walks in the shop, as a guest or as the owner.</summary>
		public void Refresh(Business business, ShopLayout layout, bool here = true, bool played = false)
		{
			var apron = business.HasBrand(BrandIds.Uniform) ? BrandView.ColourOf(business) : Palette.Brand;
			if (_apron != apron)
			{
				_apron = apron;
				foreach (var pair in _people) if (pair.Key != "owner") pair.Value.Wear(Basis, apron);
			}
			_tags.Clear();
			_seen.Clear();
			_open = business.State.Open;
			var plan = layout != null ? layout.Plan : StandardPlan.Shared;
			if (plan != _plan)
			{
				// Another room: the cleaner starts there, not in the middle of a wall.
				_plan = plan;
				_cleanerStop = 0;
				if (_cleaner != null) _cleaner.Place(plan.CleanerStops[0], 180f);
				if (_waiter != null) _waiter.Place(plan.Pickup.Stand, 0f);
			}

			var next = new Dictionary<string, int>();
			foreach (var employee in business.State.Team)
			{
				// The others have a free shift or are ill.
				if (!here || !business.IsHere(employee) || employee.Contract == Contract.Outsourced) continue;
				next.TryGetValue(employee.RoleId, out var index);
				next[employee.RoleId] = index + 1;
				var view = Person(employee.Id, Look(employee), _apron);
				var idle = business.IsIdle(employee);
				Put(view, employee.RoleId, index);
				if (idle) view.Working = false;
				view.Texting = idle;
				view.Tired = Business.LooksTired(employee);
				if (_cleaner == view) _cleanerIdle = idle;
				if (_waiter == view) _waiterIdle = idle;
				// The player took this person's place; a new player has them as the Mentor.
				var replaced = employee.RoleId == business.ShiftRole && index == 0;
				view.gameObject.SetActive(!replaced);
				if (replaced) continue;
				_tags.Add(new NameTag(view.transform, idle ? Texts.It("{0}: on the phone", Texts.It(employee.Name)) : Texts.It(Catalog.Role(employee.RoleId).Name), idle));
			}

			var noCashier = business.Here(RoleIds.Cashier) == 0;
			var noBarista = business.Here(RoleIds.Barista) == 0;
			// Who walks here themselves does not also stand there, but somebody has to serve the guests.
			if (here && business.CanOpen && business.ShiftRole == null && (!played || noCashier || noBarista))
			{
				var owner = Person("owner", 2, Palette.Terracotta);
				if (noCashier) Stand(owner, plan.Cashiers[0], true);
				else if (noBarista) Stand(owner, plan.Baristas[0], true);
				else Stand(owner, plan.OwnerFree, false);
				_tags.Add(new NameTag(owner.transform, Texts.It(played ? Catalog.PersonName(RoleIds.Owner) : "You")));
			}

			foreach (var pair in new List<KeyValuePair<string, PersonView>>(_people))
			{
				if (_seen.Contains(pair.Key)) continue;
				if (pair.Value == _cleaner) _cleaner = null;
				if (pair.Value == _waiter) _waiter = null;
				Destroy(pair.Value.gameObject);
				_people.Remove(pair.Key);
			}

			if (layout == null) return;
			var desks = new[] { RoleIds.Accountant, RoleIds.Marketing, RoleIds.Purchasing };
			for (var i = 0; i < layout.Desks.Length; i++) layout.Desks[i].SetActive(business.Count(desks[i]) > 0 || business.ShiftRole == desks[i]);
		}

		/// <summary>The same person looks the same everywhere.</summary>
		public static int Look(Employee employee) => employee.Name.Length * 5 + (int)(employee.Skill * 100);

		PersonView Person(string id, int look, Color apron)
		{
			_seen.Add(id);
			if (_people.TryGetValue(id, out var view)) return view;
			view = Instantiate(PersonPrefab, transform);
			view.Dress(Basis, look, true, apron);
			_people[id] = view;
			return view;
		}

		void Put(PersonView view, string role, int index)
		{
			switch (role)
			{
				case RoleIds.Barista: Stand(view, _plan.Baristas[index % _plan.Baristas.Length], true); break;
				case RoleIds.Cashier: Stand(view, _plan.Cashiers[index % _plan.Cashiers.Length], true); break;
				case RoleIds.PastryCook: Stand(view, _plan.PastryCook, true); break;
				case RoleIds.Chef: Stand(view, _plan.Chef, true); break;
				case RoleIds.Manager: Stand(view, _plan.Manager, false); break;
				case RoleIds.Accountant: Stand(view, _plan.Desks[0], true); break;
				case RoleIds.Marketing: Stand(view, _plan.Desks[1], true); break;
				case RoleIds.Purchasing: Stand(view, _plan.Desks[2], true); break;
				case RoleIds.Cleaner:
					if (_cleaner == view) break;
					_cleaner = view;
					view.Speed = 1.1f;
					view.Place(_plan.CleanerStops[0], 180f);
					break;
				case RoleIds.Waiter:
					if (_waiter == view) break;
					_waiter = view;
					view.Speed = 1.5f;
					view.Place(_plan.Pickup.Stand, 0f);
					break;
			}
		}

		void Stand(PersonView view, Stand stand, bool works)
		{
			view.Place(stand.At, stand.Yaw);
			view.Working = works && _open;
		}

		/// <summary>Between the shelf at the bar and the tables, with a cup on the way there; at once to whoever calls.</summary>
		void Wait()
		{
			if (_waiter == null || !_waiter.gameObject.activeSelf || !_open) return;
			if (WaiterCall is Vector3 call)
			{
				if ((_waiterGoes - call).sqrMagnitude < 0.01f) return;
				_waiterGoes = call;
				Send(call, true);
				return;
			}
			if (_waiterIdle || _waiter.Moving || Time.time < _waiterNext) return;
			_waiterBack = !_waiterBack;
			if (_waiterBack) Send(_plan.Pickup.Stand, false);
			else Send(_plan.CleanerStops[_waiterTable++ % _plan.CleanerStops.Length], true);
		}

		void Send(Vector3 to, bool cup)
		{
			var waiter = _waiter;
			waiter.Working = false;
			waiter.Cup.SetActive(cup);
			_waiterGoes = to;
			waiter.Walk(() =>
			{
				waiter.Cup.SetActive(false);
				_waiterNext = Time.time + 3f;
			}, _plan.Way(waiter.transform.position, to).ToArray());
		}

		void Update()
		{
			Wait();
			if (_cleaner == null || _cleanerIdle || !_cleaner.gameObject.activeSelf || !_open || _cleaner.Moving || Time.time < _cleanerNext) return;
			_cleanerStop = (_cleanerStop + 1) % _plan.CleanerStops.Length;
			_cleaner.Working = false;
			var cleaner = _cleaner;
			cleaner.Walk(() =>
			{
				cleaner.Working = true;
				_cleanerNext = Time.time + 2.5f;
			}, _plan.Clean(cleaner.transform.position, _cleanerStop));
		}
	}
}

using System;
using System.Collections.Generic;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of what guests write about. They go into the save: never rename them.</summary>
	public static class ReasonIds
	{
		public const string Wait = "wait", Quick = "quick", Queue = "queue", Forgotten = "forgotten";
		public const string BadCoffee = "bad-coffee", GoodCoffee = "good-coffee";
		public const string Dirty = "dirty", Clean = "clean", Plain = "plain", Cozy = "cozy";
		public const string NoHelp = "no-help", NoDesserts = "no-desserts", NoMilk = "no-milk", NoInvoice = "no-invoice", NoNews = "no-news", SoldOut = "sold-out";
	}

	/// <summary>
	/// What guests think of the people who work here: they lose patience and leave, and they write reviews that name the person
	/// behind it. Hired people sometimes take a pause without asking, and a player who does nothing in a shift is noticed too.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>The id of the player in reviews.</summary>
		public const string OwnerId = "owner";
		/// <summary>Guests in the queue leave after so many minutes, each at their own time.</summary>
		public const int LeastPatience = 45;
		public const int MostPatience = 80;
		/// <summary>The guest the player serves stays this long while the player works.</summary>
		public const int ServedPatience = 75;
		/// <summary>Nobody notices a pause this short.</summary>
		public const int IdleGrace = 9;
		/// <summary>In a role without a queue something goes wrong after every so many minutes of doing nothing.</summary>
		public const int NeglectMinutes = 45;
		/// <summary>Patience runs out this much faster when the player does nothing.</summary>
		const double IdleAnger = 2.5;
		/// <summary>People who watch a beginner give them more time.</summary>
		const double BeginnerTime = 1.6;
		const int ShortestPause = 15;
		const int LongestPause = 30;
		const int TalkDays = 5;

		readonly Attention _attention = new Attention(IdleGrace);
		readonly List<Impression> _seen = new List<Impression>();
		readonly List<Employee> _idle = new List<Employee>();
		double _myPatience;
		int _myPatienceAtStart = ServedPatience;
		int _nextChange;

		/// <summary>The guest of the player does not lose patience now: they watch a colleague teach, or are still on the way.</summary>
		public bool GuestIsCalm { get; set; }
		/// <summary>1 when the player's guest has just come, 0 when they leave.</summary>
		public double MyGuestPatience => MyOrder == null ? 1 : Clamp(_myPatience / _myPatienceAtStart, 0, 1);
		/// <summary>The player stands in a shift and does nothing.</summary>
		public bool PlayerIsIdle => ShiftRole != null && _attention.Idle;
		/// <summary>Changes whenever somebody starts or ends a pause, so views know when to look again.</summary>
		public int IdleVersion { get; private set; }

		/// <summary>The player did a piece of work.</summary>
		public void PlayerWorks() => _attention.Active();

		// ---- Pauses of the team ----

		long HourNumber => (Day - 1) * OpenHours + Math.Min(TickOfDay / HourTicks, OpenHours - 1);

		/// <summary>How likely this person takes a pause in an hour: people who know their work do it less, and a manager or a talk helps.</summary>
		public double PauseChance(Employee employee) => PauseChance(employee, SomebodyWatches);

		/// <summary>A manager keeps the others at work, a person or the player.</summary>
		bool SomebodyWatches => Here(RoleIds.Manager) > 0 || (ShiftRole == RoleIds.Manager && !_attention.Idle);

		double PauseChance(Employee employee, bool watched)
		{
			var chance = 0.11 * Math.Max(0.05, 1.32 - employee.Skill) * Carelessness(employee);
			if (watched && employee.RoleId != RoleIds.Manager) chance *= 0.4;
			if (Day - employee.TalkedDay < TalkDays) chance *= 0.35;
			return chance;
		}

		bool Pause(Employee employee, bool watched, out int from, out int to)
		{
			from = to = 0;
			var hour = HourNumber;
			return employee.AwakeHour != hour && Pauses.In(employee.Hash - 1, hour, PauseChance(employee, watched), HourTicks, ShortestPause, LongestPause, out from, out to);
		}

		/// <summary>Stands with a phone instead of working.</summary>
		public bool IsIdle(Employee employee) => _idle.Count > 0 && _idle.Contains(employee);
		public IReadOnlyList<Employee> Idle => _idle;

		/// <summary>Who does nothing at this minute, and when that changes next.</summary>
		void LookAtTeam()
		{
			CloseTheKitchen();
			SeeWhoIsHere();
			_askedRole = null;
			_baristasCoffee = -1;
			var count = _idle.Count;
			var first = count > 0 ? _idle[0] : null;
			_idle.Clear();
			_nextChange = int.MaxValue;
			if (State.Open && !IsNight)
			{
				var minute = TickOfDay % HourTicks;
				var hourStart = TickOfDay - minute;
				var replaced = false;
				var watched = SomebodyWatches;
				foreach (var employee in State.Team)
				{
					if (!employee.Here || employee.Contract == Contract.Outsourced) continue;
					// The player took this place: the person is a colleague who helps now.
					if (employee.RoleId == ShiftRole && !replaced)
					{
						replaced = true;
						continue;
					}
					if (!Pause(employee, watched, out var from, out var to)) continue;
					if (minute >= from && minute < to) _idle.Add(employee);
					if (minute < from) _nextChange = Math.Min(_nextChange, hourStart + from);
					else if (minute < to) _nextChange = Math.Min(_nextChange, hourStart + to);
				}
			}
			if (_idle.Count != count || (count > 0 && _idle[0] != first)) IdleVersion++;
		}

		/// <summary>Back to work now, and fewer pauses for some days.</summary>
		public bool Talk(string employeeId)
		{
			var employee = State.Team.Find(e => e.Id == employeeId);
			if (employee == null) return false;
			employee.AwakeHour = HourNumber;
			employee.TalkedDay = Day;
			_ratesReady = false;
			LookAtTeam();
			return true;
		}

		/// <summary>The last talk still helps: another one would change nothing.</summary>
		public bool TalkHelps(Employee employee) => IsIdle(employee) || Day - employee.TalkedDay >= TalkDays;

		// ---- The queue ----

		/// <summary>The last guest of the team: the object is used again for the next one.</summary>
		Waiter _spareWaiter;

		void Join(long number)
		{
			var s = State;
			s.Queue++;
			var waiter = _spareWaiter ?? new Waiter();
			_spareWaiter = null;
			waiter.Number = number;
			waiter.Since = s.Tick;
			waiter.Patience = (int)Math.Round(WaitingLine.Patience(number, LeastPatience, MostPatience) * (KindOf(number) == GuestKind.Hurry ? HurryPatience : SeatedPatience));
			s.Line.Add(waiter);
		}

		/// <summary>The next guest is served. The player's own guest is always the first in the line.</summary>
		Waiter TakeFromLine(bool mine)
		{
			return TakeAt(!mine && MyOrder != null ? 1 : 0);
		}

		Waiter TakeAt(int at)
		{
			var s = State;
			var waiter = s.Line[at];
			s.Line.RemoveAt(at);
			s.Queue--;
			return waiter;
		}

		void LosePatience(IBusinessListener listener)
		{
			var s = State;
			if (MyOrder != null && !GuestIsCalm)
			{
				_myPatience -= _attention.Idle ? IdleAnger : 1;
				if (_myPatience <= 0)
				{
					var idle = _attention.Idle;
					_guest = RegularOf(TakeFromLine(true).Number);
					MyOrder = null;
					WantsOrder = false;
					Lose(1);
					// Written first: behind the question mark it would only happen while somebody watches.
					var angry = Write(1, idle ? ReasonIds.Forgotten : ReasonIds.Wait, OwnerId, null, ShiftRole, listener);
					if (_guest != null) Disappointed(-_guest.Id, 0.25, listener);
					_guest = null;
					listener?.CustomerLeft(true, angry);
				}
			}
			for (int at; (at = WaitingLine.WhoLeaves(s.Line, s.Tick, MyOrder != null ? 1 : 0)) >= 0;)
			{
				var number = s.Line[at].Number;
				var visitor = IsVisitor(s.Line[at]);
				if (visitor) VisitEnds(VisitState.Left);
				s.Line.RemoveAt(at);
				s.Queue--;
				Lose(1);
				_guest = RegularOf(number);
				var review = visitor ? null : Complain(number, false, listener);
				_guest = null;
				Disappointed(number, 0.2, listener);
				listener?.CustomerLeft(false, review);
			}
		}

		/// <summary>In the roles without a queue the shop itself shows that nobody works.</summary>
		void Neglect(IBusinessListener listener)
		{
			if (ShiftRole == null) return;
			_attention.Tick();
			if (ShiftRole == RoleIds.Barista || ShiftRole == RoleIds.Cashier || !_attention.Neglects(NeglectMinutes)) return;
			var reason = ReasonIds.NoHelp;
			switch (ShiftRole)
			{
				case RoleIds.PastryCook: reason = ReasonIds.NoDesserts; break;
				case RoleIds.Purchasing: reason = ReasonIds.NoMilk; break;
				case RoleIds.Accountant: reason = ReasonIds.NoInvoice; break;
				case RoleIds.Marketing: reason = ReasonIds.NoNews; break;
				case RoleIds.Cleaner:
					reason = ReasonIds.Dirty;
					State.Cleanliness = Clamp(State.Cleanliness - 0.06, 0.2, 1);
					break;
			}
			Write(_attention.Still / NeglectMinutes > 1 ? 1 : 2, reason, OwnerId, null, ShiftRole, listener);
		}

		// ---- Reviews ----

		/// <summary>Who makes the queue slow: somebody on a pause first, then the slower place.</summary>
		const double GoodPerson = 0.9;

		void WhoIsSlow(long number, out string id, out string name, out string role)
		{
			foreach (var idle in _idle)
				if (idle.RoleId == RoleIds.Barista || idle.RoleId == RoleIds.Cashier)
				{
					(id, name, role) = (idle.Id, idle.Name, idle.RoleId);
					return;
				}
			var baristas = Skill(RoleIds.Barista, false);
			var cashiers = Skill(RoleIds.Cashier, false);
			role = (baristas > 0 ? baristas * 11 : 7) <= (cashiers > 0 ? cashiers * 22 : 10) ? RoleIds.Barista : RoleIds.Cashier;
			OneOf(role, number, out id, out name);
			// Good people who work without a pause are not to blame: the shop needs more of them.
			var picked = id;
			if (State.Team.Find(e => e.Id == picked)?.Skill >= GoodPerson) id = name = role = null;
		}

		/// <summary>The people of the role that was asked for last. Forgotten when the team changes.</summary>
		readonly List<Employee> _ofRole = new List<Employee>();
		string _askedRole;

		/// <summary>One person of the role; the owner while nobody is hired for it.</summary>
		void OneOf(string role, long number, out string id, out string name)
		{
			id = OwnerId;
			name = null;
			if (!ReferenceEquals(role, _askedRole))
			{
				_askedRole = role;
				_ofRole.Clear();
				foreach (var employee in State.Team)
					if (employee.Here && employee.RoleId == role) _ofRole.Add(employee);
			}
			if (_ofRole.Count == 0) return;
			var picked = _ofRole[(int)(Chance.Of(number, 23) * _ofRole.Count)];
			(id, name) = (picked.Id, picked.Name);
		}

		/// <summary>Somebody got nothing. Not everybody writes about it, but a pause of the team is always noticed by more people.</summary>
		Review Complain(long number, bool queue, IBusinessListener listener)
		{
			WhoIsSlow(number, out var id, out var name, out var role);
			if (Chance.Of(number, 31) >= (_idle.Count > 0 ? 0.4 : 0.2)) return null;
			return Write(Chance.Of(number, 37) < 0.6 ? 1 : 2, queue ? ReasonIds.Queue : ReasonIds.Wait, id, name, role, listener);
		}

		/// <summary>A guest of the team liked it or not, from what the business is like now.</summary>
		void Praise(Waiter waiter, IBusinessListener listener)
		{
			if (Chance.Of(waiter.Number, 41) >= 0.12) return;
			var coffee = BaristasCoffee;
			See(ReasonIds.Quick, ReasonIds.Wait, 1 - waiter.Annoyed(State.Tick), 0.35);
			See(ReasonIds.GoodCoffee, ReasonIds.BadCoffee, _baristasHere ? coffee : 0.45, 0.30);
			See(ReasonIds.Clean, ReasonIds.Dirty, State.Cleanliness, 0.20);
			See(ReasonIds.Cozy, ReasonIds.Plain, CurrentInterior?.Comfort ?? 0, 0.15);
			Tell(waiter.Number, listener);
		}

		void See(string praise, string complaint, double score, double weight) => _seen.Add(new Impression { Praise = praise, Complaint = complaint, Score = score, Weight = weight });

		Review Tell(long number, IBusinessListener listener)
		{
			// People who came in the end liked something: a normal visit is four stars.
			var stars = Opinion.Stars(_seen, 0.35 + 1.3 * (Chance.Of(number, 47) - 0.5));
			var about = _seen[Opinion.About(_seen, stars)];
			_seen.Clear();
			var reason = stars >= 4 ? about.Praise : about.Complaint;
			string id = null, name = null, role = null;
			switch (reason)
			{
				case ReasonIds.Wait: WhoIsSlow(number, out id, out name, out role); break;
				case ReasonIds.Quick: OneOf(role = Chance.Of(number, 59) < 0.5 ? RoleIds.Barista : RoleIds.Cashier, number, out id, out name); break;
				case ReasonIds.GoodCoffee:
				case ReasonIds.BadCoffee: OneOf(role = RoleIds.Barista, number, out id, out name); break;
				case ReasonIds.Clean:
				case ReasonIds.Dirty: OneOf(role = RoleIds.Cleaner, number, out id, out name); break;
			}
			return Write(stars, reason, id, name, role, listener);
		}

		/// <summary>The guest the player served by hand writes more often: it was personal.</summary>
		Review TellAboutPlayer(double quality, double patience)
		{
			var number = State.Total.Served;
			if (Chance.Of(number, 43) >= 0.35) return null;
			var coffee = ShiftRole == RoleIds.Barista;
			_seen.Clear();
			See(coffee ? ReasonIds.GoodCoffee : ReasonIds.Quick, coffee ? ReasonIds.BadCoffee : ReasonIds.Wait, quality, 0.7);
			See(ReasonIds.Quick, ReasonIds.Wait, Clamp(patience * 1.4, 0, 1), 0.3);
			var stars = Opinion.Stars(_seen);
			var about = _seen[Opinion.About(_seen, stars)];
			_seen.Clear();
			return Write(stars, stars >= 4 ? about.Praise : about.Complaint, OwnerId, null, ShiftRole, null);
		}

		Review Write(int stars, string reason, string staffId, string staffName, string roleId, IBusinessListener listener)
		{
			var s = State;
			var review = s.Reviews.Add(new Review
			{
				Tick = s.Tick, Stars = stars, Reason = reason, StaffId = staffId, StaffName = staffName, RoleId = roleId,
				Variant = NextVariant(reason), Guest = _guest?.Name,
			});
			// Every star that people read moves the rating a little towards it, and some start or stop to follow the page.
			s.Rating = Clamp(s.Rating + (stars - s.Rating) * 0.01, 1, 5);
			// The next minute counts with the new rating, also when the game is loaded in between.
			_arrivalsReady = false;
			s.Page.Follow(review.Good ? 0.5 : review.Bad ? -0.003 * s.Page.Followers : 0);
			listener?.ReviewWritten(review);
			return review;
		}

		/// <summary>Two reviews in a row about the same thing do not use the same words: there are two or three texts for each reason, so the step fits both.</summary>
		int NextVariant(string reason)
		{
			var reviews = State.Reviews;
			var random = Chance.Of(reviews.LastId, 53);
			var last = reviews.Latest.FindLast(r => r.Reason == reason);
			return last == null ? (int)(random * 10000) : last.Variant + 1 + 6 * (int)(random * 40);
		}

		/// <summary>The owner answers a review: people see that somebody cares.</summary>
		public bool Answer(long reviewId)
		{
			var review = State.Reviews.Find(reviewId);
			if (review == null || review.Answered) return false;
			review.Answered = true;
			Rate(review.Bad ? 0.012 : 0.003);
			return true;
		}

		/// <summary>The person guests complain about most, once it is more than bad luck; null when there is nobody.</summary>
		public Employee Troublemaker()
		{
			Employee worst = null;
			foreach (var employee in State.Team)
			{
				var score = State.Reviews.ScoreOf(employee.Id);
				if (score.Bad < 4 || score.Bad <= score.Good * 2) continue;
				if (worst == null || score.Bad > State.Reviews.ScoreOf(worst.Id).Bad) worst = employee;
			}
			return worst;
		}
	}
}

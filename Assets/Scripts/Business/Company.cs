using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The save: one or two shops with one account.</summary>
	public sealed class CompanyState
	{
		public List<BusinessState> Shops = new List<BusinessState>();
		/// <summary>The shop the owner is in.</summary>
		public int Active;
		/// <summary>The account when the shops shared their money the last time, and the minutes since then.</summary>
		public double Account;
		public int Minutes;
	}

	/// <summary>
	/// The shops of one owner. Each runs with its own copy of the account, and once in a day of the company the copies become
	/// one again: the money of the other shop comes in the evening. So the shops never wait for each other, and a night away
	/// gives the same as the night watched, however it is cut. On one day both can pay from the same money, and then the account is
	/// below zero in the evening; nothing is made or lost. With one shop nothing here changes anything.
	/// </summary>
	public sealed class Company
	{
		public const int MostShops = 2;
		/// <summary>Repairs, papers and machines of the second shop; the price of the place comes on top.</summary>
		public const double SecondShopPrice = 120000;
		const int SecondShopDays = 3;
		/// <summary>From so many days on the two shops are worked out at the same time.</summary>
		const int ManyDays = 30;

		readonly List<Business> _shops = new List<Business>();

		public CompanyState State { get; }
		public IReadOnlyList<Business> Shops => _shops;
		public Business Current => _shops[State.Active];
		/// <summary>The shop a manager runs now; null when there is only one.</summary>
		public Business Other => _shops.Count < 2 ? null : _shops[1 - State.Active];

		public Company(CompanyState state)
		{
			State = state ?? throw new ArgumentNullException(nameof(state));
			if (State.Shops.Count == 0) State.Shops.Add(new BusinessState());
			foreach (var shop in State.Shops) _shops.Add(new Business(shop));
			State.Active = Math.Max(0, Math.Min(_shops.Count - 1, State.Active));
		}

		public Company(BusinessState shop) : this(new CompanyState { Shops = { shop } }) { }

		/// <summary>The money of both shops, with the sales of this day.</summary>
		public double Cash => Other == null ? Current.State.Cash : _shops[0].State.Cash + _shops[1].State.Cash - State.Account;

		// ---- Time ----

		public bool AnyOpen
		{
			get
			{
				foreach (var shop in _shops)
					if (shop.State.Open) return true;
				return false;
			}
		}

		/// <summary>Real time up to which everything is calculated.</summary>
		public long CalculatedToMs => _shops[0].State.CalculatedToMs;

		/// <summary>See <see cref="Business.AdvanceTo"/>. The second listener hears the shop where the owner is not.</summary>
		public long AdvanceTo(long nowMs, IBusinessListener listener = null, IBusinessListener other = null)
		{
			if (Other == null) return Current.AdvanceTo(nowMs, listener);
			var from = CalculatedToMs;
			if (from <= 0 || nowMs < from || !AnyOpen)
			{
				Calculated(nowMs);
				return 0;
			}
			var ticks = (long)((nowMs - from) / Business.TickMs);
			Calculated(from + (long)(ticks * Business.TickMs));
			Advance(ticks, listener, other);
			return nowMs - from;
		}

		void Calculated(long ms)
		{
			foreach (var shop in _shops) shop.State.CalculatedToMs = ms;
		}

		public void Advance(long ticks, IBusinessListener listener = null, IBusinessListener other = null)
		{
			if (Other == null)
			{
				Current.Advance(ticks, listener);
				return;
			}
			var (first, second) = State.Active == 0 ? (listener, other) : (other, listener);
			var together = listener == null && other == null && ticks > ManyDays * Business.DayTicks;
			while (ticks > 0 && AnyOpen)
			{
				var part = Math.Min(ticks, Business.DayTicks - State.Minutes);
				long counted;
				if (together)
				{
					var work = Task.Run(() => _shops[1].Advance(part));
					counted = Math.Max(_shops[0].Advance(part), work.Result);
				}
				else
				{
					counted = Math.Max(_shops[0].Advance(part, first), _shops[1].Advance(part, second));
				}
				ticks -= part;
				// Both can close before the part is over.
				State.Minutes += (int)counted;
				if (State.Minutes < Business.DayTicks) continue;
				State.Minutes = 0;
				Share();
			}
		}

		/// <summary>One account again.</summary>
		void Share()
		{
			State.Account = Cash;
			for (var i = 0; i < _shops.Count; i++)
			{
				_shops[i].State.Cash = State.Account;
				if (_shops.Count < 2) continue;
				// A closed shop stands still, and its sales are of an earlier year then.
				var other = _shops[1 - i];
				var sameYear = other.DateOn(other.Day).Year == _shops[i].DateOn(_shops[i].Day).Year;
				_shops[i].State.OtherSales = sameYear ? other.State.YearSales : 0;
			}
		}

		// ---- The second shop ----

		public static double PriceOf(string locationId) => SecondShopPrice + Business.LocationOf(locationId).Price;

		public string WhyNotOpenSecond(string locationId)
		{
			if (Other != null) return "You have two shops already";
			var first = Current;
			if (first.State.LocationId == locationId) return "Your first shop is here";
			if (first.GoalDay(GoalIds.FirstProfit) == 0) return "First a month with a profit";
			if (first.Count(RoleIds.Manager) == 0) return "First hire a manager who runs the shop without you";
			return first.OwnMoney < PriceOf(locationId) ? "Too much of the cash is already promised" : null;
		}

		/// <summary>Two shops of one owner never stand in the same street.</summary>
		public string WhyNotMove(string locationId) => Other != null && Other.State.LocationId == locationId ? "Your other shop is here" : Current.WhyNotMove(locationId);

		/// <summary>Rents the second place. It has a till and the same interior, and waits for a team and an open door.</summary>
		public string OpenSecond(string locationId, IBusinessListener listener = null)
		{
			var problem = WhyNotOpenSecond(locationId);
			if (problem != null) return problem;
			var first = Current;
			var s = first.State;
			s.Cash -= PriceOf(locationId);
			State.Shops.Add(new BusinessState
			{
				StartDate = s.StartDate, Branch = true, HasSister = true, OpeningPaid = true, LocationId = locationId, ReadyDay = first.Day + SecondShopDays, Tick = s.Tick, CalculatedToMs = s.CalculatedToMs,
				Seed = s.Seed, PowerCuts = s.PowerCuts, InteriorId = s.InteriorId, OwnedInteriors = { s.InteriorId }, Rooms = s.Rooms.FindAll(room => room.Id == s.InteriorId).ConvertAll(room => room.Copy()), ProgramPlan = (first.Program.PlanWith(SoftwareIds.Pos) ?? first.Program.FreePlan).Id, InteriorSoftware = s.InteriorSoftware, HiringSoftware = s.HiringSoftware, TaxGroup = 3, Cash = s.Cash, Invested = PriceOf(locationId),
				Source = s.Source, Level = s.Level,
				OwnItems = s.OwnItems.FindAll(i => !i.Gone).ConvertAll(i => new OwnItem { Id = i.Id, Name = i.Name, Like = i.Like, Extra = i.Extra }), LastOwnItem = s.LastOwnItem,
				// The name is known already, the street is not.
				Popularity = Math.Max(Business.NewShopPopularity, s.Popularity * 0.5),
				Brand = new Brand { Name = s.Brand.Name, Colour = s.Brand.Colour, Owned = s.Brand.Owned.FindAll(id => id == BrandIds.Logo) },
			});
			s.HasSister = true;
			_shops.Add(new Business(State.Shops[1]));
			// One person cannot have one shop in group 2 and one in group 3.
			first.ChooseTaxGroup(3);
			State.Minutes = 0;
			State.Account = s.Cash;
			first.Reach(GoalIds.SecondShop, listener);
			Attend();
			return null;
		}

		/// <summary>The owner goes to the other shop, and a manager looks after this one.</summary>
		public bool GoToOther()
		{
			if (Other == null) return false;
			Current.EndShift();
			State.Active = 1 - State.Active;
			Share();
			State.Minutes = 0;
			Attend();
			return true;
		}

		void Attend()
		{
			for (var i = 0; i < _shops.Count; i++) _shops[i].SetAlone(i != State.Active);
		}
	}
}

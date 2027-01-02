using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Somebody who comes again and again. The names are invented.</summary>
	public sealed class Regular
	{
		public int Id;
		public string Name;
		/// <summary>The id of the favourite drink, and the most this person pays for it.</summary>
		public string Drink;
		public int Budget;
		/// <summary>The usual hour of the day, 0 for the first one.</summary>
		public int Hour;
		/// <summary>0 to 1. At 0 they go to a competitor.</summary>
		public double Trust;
		public long LastDay;
		public int Visits;
		public double Spent;
		/// <summary>The last price of the favourite, and who made it.</summary>
		public int Paid;
		public string Barista;
		/// <summary>The minute of the next or last planned visit.</summary>
		public long Due = -1;
		public long InvitedDay = -100;
		/// <summary>The player made this drink once and can remember it.</summary>
		public bool Known;

		public bool ShouldSerializeInvitedDay() => InvitedDay >= 0;
		public bool ShouldSerializeKnown() => Known;
	}

	/// <summary>
	/// The people a shop lives from. They have a name, a favourite drink, usual hours and trust. Good visits make strangers
	/// come back, bad ones send even friends to a competitor. In the queue a regular has a negative number. Random numbers
	/// 280 to 289 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		public const int MostRegulars = 40;
		/// <summary>After so many days without a visit the loyalty program tells the owner, and later it invites by itself.</summary>
		public const int MissingDays = 7;
		const int InviteDays = 10, LostDays = 14, BetweenInvites = 30;
		/// <summary>Every so many visits one coffee is free with a loyalty card.</summary>
		public const int FreeCoffee = 10;
		/// <summary>Below this people come seldom, and in the end never.</summary>
		const double LowTrust = 0.3;
		public const double HighTrust = 0.75;
		/// <summary>So much of their visits is instead of strangers: regulars are a part of the demand.</summary>
		const double InsteadOfStrangers = 0.9;
		/// <summary>The part of the rating in the demand; the rest comes from regulars.</summary>
		const double RatingPart = 0.92;
		const long GuestNumber = 1_000_000;

		/// <summary>The regular who is served or complains now; null for everybody else.</summary>
		Regular _guest;
		int _nextRegular;
		double _strangers = 1;

		public IReadOnlyList<Regular> Regulars => State.Regulars;

		// ---- Reading ----

		/// <summary>Null when somebody without a name waits.</summary>
		public Regular RegularOf(long number)
		{
			if (number >= 0) return null;
			var id = (int)(-number % GuestNumber);
			foreach (var regular in State.Regulars)
				if (regular.Id == id) return regular;
			return null;
		}

		public long DaysAway(Regular regular) => Day - regular.LastDay;
		public bool IsMissing(Regular regular) => DaysAway(regular) >= MissingDays;

		public string WhyNotInvite(Regular regular)
		{
			if (!HasSoftware(SoftwareIds.Loyalty)) return "Loyalty cards first";
			return Day - regular.InvitedDay < BetweenInvites ? "Invited already" : null;
		}

		/// <summary>Visits of regulars on an average day.</summary>
		public double RegularsPerDay
		{
			get
			{
				var sum = 0.0;
				foreach (var regular in State.Regulars) sum += Often(regular);
				return sum;
			}
		}

		/// <summary>How likely they come on a day when all is well.</summary>
		static double Rhythm(Regular regular) => 0.35 + 0.55 * Chance.Of(regular.Id, 285);

		static double Often(Regular regular) => regular.Trust < LowTrust ? Rhythm(regular) * 0.25 : Rhythm(regular) * (0.6 + 0.4 * regular.Trust);

		// ---- The player's decisions ----

		/// <summary>A message with a free coffee: they come tomorrow.</summary>
		public string Invite(int id)
		{
			var regular = State.Regulars.Find(r => r.Id == id);
			if (regular == null) return "Unknown guest";
			var problem = WhyNotInvite(regular);
			if (problem != null) return problem;
			regular.InvitedDay = Day;
			regular.Trust = Math.Min(1, regular.Trust + 0.15);
			// The day after the invitation is planned in the morning, see RegularsMorning.
			return null;
		}

		// ---- Their day ----

		void RegularsMorning(IBusinessListener listener)
		{
			var s = State;
			for (var i = s.Regulars.Count - 1; i >= 0; i--)
			{
				var regular = s.Regulars[i];
				if (DaysAway(regular) >= LostDays && regular.Trust < LowTrust)
				{
					Goodbye(regular, listener);
					continue;
				}
				if (DaysAway(regular) >= InviteDays) Invite(regular.Id);
				var number = Day * GuestNumber + regular.Id;
				var comes = regular.InvitedDay == Day - 1 || Chance.Of(number, 280) < Often(regular);
				if (!comes || Moving) continue;
				regular.Due = (Day - 1) * DayTicks + Math.Min(OpenTicks - 40, regular.Hour * HourTicks + (int)(Chance.Of(number, 281) * HourTicks));
			}
			_arrivalsReady = false;
		}

		/// <summary>A regular says goodbye, without a word.</summary>
		void Goodbye(Regular regular, IBusinessListener listener)
		{
			State.Regulars.Remove(regular);
			State.RegularsLost++;
			_arrivalsReady = false;
			if (!HasSoftware(SoftwareIds.Loyalty)) return;
			var activity = new Activity { Tick = State.Tick, App = SoftwareIds.Loyalty, Kind = ActivityIds.GuestLost, Negative = true, Count = regular.Visits, PersonName = regular.Name };
			State.Journal.Add(activity);
			listener?.Happened(activity);
		}

		/// <summary>When the next regular comes in, from this minute on; also right after a load.</summary>
		void PlanRegulars(int tick)
		{
			_nextRegular = int.MaxValue;
			var start = (Day - 1) * DayTicks;
			foreach (var regular in State.Regulars)
				if (regular.Due >= start + tick) _nextRegular = Math.Min(_nextRegular, (int)(regular.Due - start));
		}

		void RegularsCome(int tick, IBusinessListener listener)
		{
			var s = State;
			for (var i = 0; i < s.Regulars.Count; i++)
			{
				var regular = s.Regulars[i];
				if (regular.Due != s.Tick) continue;
				// Closed doors are nobody's visit.
				if (_supply == Supply.Closed || Moving) continue;
				Arrive(-(Day * GuestNumber + regular.Id), listener);
			}
			PlanRegulars(tick + 1);
		}

		/// <summary>How many strangers come beside the regulars of today.</summary>
		void CountStrangers(double demand)
		{
			var today = 0;
			var start = (Day - 1) * DayTicks;
			foreach (var regular in State.Regulars)
				if (regular.Due >= start) today++;
			_strangers = today == 0 ? 1 : Math.Max(0.4, 1 - InsteadOfStrangers * today / Math.Max(1, demand));
		}

		// ---- Visits ----

		/// <summary>The favourite, when it is on the menu, can be made and is not too expensive; otherwise -1.</summary>
		int Favourite(Regular regular, int hour)
		{
			for (var i = 0; i < AllDrinks.Length; i++)
			{
				if (AllDrinks[i].Id != regular.Drink) continue;
				if (!_menu[i].On || !_menu[i].Ready || !CanMake(AllDrinks[i]) || Lacks(AllDrinks[i].Recipe, false) >= 0) return -1;
				return PriceNow(_menu[i], hour) > regular.Budget ? -1 : i;
			}
			return -1;
		}

		/// <summary>How a visit felt, and what follows. <paramref name="annoyed"/> is 0 for no waiting and 1 for too much; <paramref name="coffee"/> is 0 to 1.</summary>
		void Visited(Regular regular, Order order, double annoyed, double coffee, bool refund, string barista, IBusinessListener listener)
		{
			var s = State;
			regular.LastDay = Day;
			regular.Visits++;
			regular.Spent += order.Amount;
			var feeling = 0.5 * (1 - 1.7 * annoyed) + 0.2 * (2 * s.Cleanliness - 1) + 0.3 * (2 * coffee - 0.6);
			// Trust comes slowly and goes quickly.
			var target = Clamp(0.5 + 0.6 * feeling, 0, 1);
			var change = (target > regular.Trust ? 0.05 : 0.12) * (target - regular.Trust);
			if (barista != null && barista == regular.Barista) change += 0.006;
			regular.Barista = barista;
			if (refund) change -= 0.15;
			if (order.Drink.Id == regular.Drink)
			{
				var full = order.FullPrice;
				if (regular.Paid > 0 && full > regular.Paid * 1.08) change -= Math.Min(0.3, 0.8 * (full / (double)regular.Paid - 1));
				regular.Paid = full;
			}
			else change -= 0.08;
			Trust(regular, change, listener);
			var number = Day * GuestNumber + regular.Id;
			if (regular.Trust > HighTrust && Chance.Of(number, 283) < 0.02 * _location.Talk) NewRegular(number, AllDrinks[ChooseDrink(Chance.Of(number, 284), regular.Hour)], regular.Hour, listener);
		}

		void Trust(Regular regular, double change, IBusinessListener listener)
		{
			regular.Trust = Math.Round(Clamp(regular.Trust + change, 0, 1), 4);
			if (regular.Trust <= 0) Goodbye(regular, listener);
		}

		/// <summary>Nobody served them, or the shop was full.</summary>
		void Disappointed(long number, double how, IBusinessListener listener)
		{
			var regular = RegularOf(number);
			if (regular == null) return;
			regular.LastDay = Day;
			Trust(regular, -how, listener);
		}

		/// <summary>A stranger who liked it may come again.</summary>
		void MayComeAgain(Order order, double annoyed, double coffee, IBusinessListener listener)
		{
			if (State.Regulars.Count >= MostRegulars || order.Drink.Seasonal) return;
			var liked = 0.45 * (1 - annoyed) + 0.25 * State.Cleanliness + 0.3 * coffee - 0.5;
			var number = State.CustomerNumber;
			if (Chance.Of(number, 282) < 0.016 * _location.Talk * liked) NewRegular(number, order.Drink, Math.Min(OpenHours - 1, TickOfDay / HourTicks), listener);
		}

		void NewRegular(long number, Drink drink, int hour, IBusinessListener listener)
		{
			var s = State;
			if (s.Regulars.Count >= MostRegulars) return;
			var regular = new Regular
			{
				Id = ++s.LastRegularId, Name = GuestName(number), Drink = drink.Id, Hour = hour, LastDay = Day, Visits = 1, Trust = 0.5,
				Budget = (int)(Math.Max(drink.Price, OnMenu(drink.Id).Price) * (1.15 + 0.5 * Chance.Of(number, 286))),
			};
			s.Regulars.Add(regular);
			s.RegularsEver++;
			if (!HasSoftware(SoftwareIds.Loyalty)) return;
			var activity = new Activity { Tick = s.Tick, App = SoftwareIds.Loyalty, Kind = ActivityIds.GuestJoined, PersonName = regular.Name };
			s.Journal.Add(activity);
			listener?.Happened(activity);
		}

		/// <summary>A name that no other regular has: there are more names than regulars.</summary>
		string GuestName(long number)
		{
			var names = Catalog.GuestNames;
			var start = (int)(Chance.Of(number, 287) * names.Length);
			for (var i = 0; ; i++)
			{
				var name = names[(start + i) % names.Length];
				if (!State.Regulars.Exists(r => r.Name == name)) return name;
			}
		}

		/// <summary>The tenth coffee is free with a card.</summary>
		void UseCard(Regular regular, Order order)
		{
			if (!HasSoftware(SoftwareIds.Loyalty) || (regular.Visits + 1) % FreeCoffee != 0) return;
			State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Loyalty, Kind = ActivityIds.PointsUsed, Money = -order.Price, PersonName = regular.Name });
			order.Price = 0;
			order.Amount = order.SnackPrice;
		}

		/// <summary>In another place most people find another shop. Only friends come along.</summary>
		void LeaveRegularsBehind()
		{
			State.Regulars.RemoveAll(r => r.Trust < HighTrust);
			foreach (var regular in State.Regulars) (regular.Trust, regular.LastDay) = (0.5, Day + _location.Days);
		}

		/// <summary>The part of the people in it; below 0 when it has to be counted again. See <see cref="LookAtTeam"/>.</summary>
		double _baristasCoffee = -1;
		bool _baristasHere;

		double BaristasCoffee
		{
			get
			{
				if (_baristasCoffee >= 0) return _baristasCoffee;
				var baristas = Here(RoleIds.Barista);
				_baristasHere = baristas > 0;
				return _baristasCoffee = _baristasHere ? Clamp((Skill(RoleIds.Barista, false) / baristas - 0.6) / 0.55, 0, 1) : 0.5;
			}
		}

		/// <summary>How good the coffee of the team is, 0 to 1.</summary>
		double CoffeeOfTeam => Clamp(BaristasCoffee + _coffeeQuality, 0, 1);
	}
}

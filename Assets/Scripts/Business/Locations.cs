using System;
using System.Collections.Generic;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of the places. They go into the save: never rename them.</summary>
	public static class LocationIds
	{
		public const string Estate = "housing-estate", Office = "office-district", Mall = "shopping-centre", OldTown = "old-town", Kiosk = "station-kiosk";
	}

	/// <summary>What a guest came for. Numbers of the order are not saved.</summary>
	public enum GuestKind { Hurry, Table, Laptop }

	/// <summary>
	/// A place for a shop. The characters of the places come from an owner's description of each (source 1 in the roadmap);
	/// the numbers are game numbers. An average guest day in the housing estate is 1.
	/// </summary>
	public sealed class Location
	{
		public string Id, Name, About;
		/// <summary>A day.</summary>
		public double Rent;
		/// <summary>Movers and the deposit, and the days until the doors open again.</summary>
		public int Price, Days;
		/// <summary>People on the street against the housing estate, how they spread over the open hours (12 together), the weekend against a working day, and the months from March (12 together).</summary>
		public double People = 1;
		public double[] Hours;
		public double Weekend = 1;
		public double[] Months;
		/// <summary>The parts of the kinds of guests; the rest has a laptop.</summary>
		public double Hurry, Table;
		/// <summary>What people are ready to pay: 1 is the usual price.</summary>
		public double Wallet = 1;
		/// <summary>1: everybody hears how good the shop is. 0: they come once and know nothing.</summary>
		public double Talk = 1;
		/// <summary>The part of the seats of the interior that fits in.</summary>
		public double Room = 1;
		/// <summary>How much the weather matters: 1 for a normal street, below 0 where people hide from the rain.</summary>
		public double Outdoor = 1;
		/// <summary>Seats of a summer terrace; 0 when it is not allowed.</summary>
		public int Terrace;
		public bool Festivals;
		/// <summary>The building has its own generators.</summary>
		public bool OwnPower;
		/// <summary>The electric power of the place in kilowatts.</summary>
		public int Power;
		public Rival[] Rivals;

		public double Laptop => 1 - Hurry - Table;
	}

	/// <summary>Another coffee shop nearby.</summary>
	public sealed class Rival
	{
		public string Name;
		/// <summary>1 is the usual price.</summary>
		public double Price = 1;
		public double Rating = 3.6;
		/// <summary>The day it opened; 0 when it was always there.</summary>
		public long Since;
	}

	/// <summary>
	/// The place decides who walks past, when, and with how much money. Competitors take a part of them and change slowly.
	/// Random numbers 250 to 259 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		static readonly double[] SameMonths = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };

		public static readonly IReadOnlyList<Location> Locations = new[]
		{
			new Location
			{
				Id = LocationIds.Estate, Name = "Housing estate", About = "Neighbours who come back, and everybody hears about mistakes.",
				Rent = Catalog.DayRent, Price = 8000, Days = 2, Weekend = 1.2, Hurry = 0.35, Table = 0.60, Power = 10, Terrace = 6, Festivals = true, Months = SameMonths,
				// The numbers of the game before there were places: an old shop goes on as it was.
				Hours = new[] { 1.2, 1.6, 1.1, 0.8, 1.1, 1.3, 0.9, 0.8, 1.0, 1.2, 0.7, 0.3 },
				Rivals = new[] { new Rival { Name = "Corner Cup" }, new Rival { Name = "Warm Beans" } },
			},
			new Location
			{
				Id = LocationIds.Office, Name = "Office district", About = "A rush in the morning and at noon, and quiet weekends.",
				Rent = 2100, Price = 25000, Days = 3, People = 3.65, Weekend = 0.50, Hurry = 0.60, Table = 0.25, Wallet = 1.10, Talk = 0.9, Room = 0.8, Power = 15, Outdoor = 0.7, Terrace = 6, Months = SameMonths,
				Hours = new[] { 1.7, 2.0, 1.2, 0.9, 1.4, 1.6, 0.9, 0.7, 0.6, 0.5, 0.3, 0.2 },
				Rivals = new[] { new Rival { Name = "Coffee Window", Price = 0.95 }, new Rival { Name = "Two Spoons", Price = 1.05, Rating = 3.8 } },
			},
			new Location
			{
				Id = LocationIds.Mall, Name = "Shopping centre", About = "Many people every day, many cafes, and a high rent.",
				Rent = 3100, Price = 45000, Days = 4, People = 1.53, Weekend = 1.4, Hurry = 0.30, Table = 0.65, Wallet = 1.05, Talk = 0.6, Power = 25, Outdoor = -0.25, OwnPower = true,
				Months = new[] { 1.0, 0.95, 0.9, 0.9, 0.85, 0.95, 1.05, 1.0, 1.15, 1.35, 0.95, 0.95 },
				Hours = new[] { 0.3, 0.4, 0.6, 0.9, 1.1, 1.3, 1.2, 1.3, 1.4, 1.5, 1.2, 0.8 },
				Rivals = new[] { new Rival { Name = "Big Bean", Price = 1.1, Rating = 3.8 }, new Rival { Name = "Quick Sip", Price = 0.9, Rating = 3.3 }, new Rival { Name = "Sweet Floor", Price = 1.05 } },
			},
			new Location
			{
				Id = LocationIds.OldTown, Name = "Old town", About = "Tourists who pay well in summer, and empty streets in winter.",
				Rent = 2900, Price = 35000, Days = 4, People = 1.22, Weekend = 1.4, Hurry = 0.20, Table = 0.70, Wallet = 1.26, Talk = 0.7, Room = 0.7, Power = 8, Outdoor = 1.3, Terrace = 10, Festivals = true,
				Months = new[] { 0.85, 1.0, 1.15, 1.25, 1.35, 1.35, 1.15, 0.95, 0.75, 0.9, 0.65, 0.65 },
				Hours = new[] { 0.4, 0.7, 1.0, 1.2, 1.3, 1.2, 1.1, 1.2, 1.2, 1.1, 0.9, 0.7 },
				Rivals = new[] { new Rival { Name = "Old Clock", Price = 1.15, Rating = 3.9 }, new Rival { Name = "Bridge Coffee", Price = 1.05 } },
			},
			new Location
			{
				Id = LocationIds.Kiosk, Name = "Kiosk at the station", About = "Cheap and small. No seats, everybody is in a hurry.",
				Rent = 700, Price = 6000, Days = 1, People = 0.99, Weekend = 0.8, Hurry = 1, Wallet = 0.94, Talk = 0.8, Room = 0, Power = 5, Outdoor = 0.5, Months = SameMonths,
				Hours = new[] { 1.9, 2.3, 1.2, 0.8, 1.0, 1.1, 0.8, 0.8, 0.9, 0.8, 0.3, 0.1 },
				Rivals = new[] { new Rival { Name = "Platform 2", Price = 0.9, Rating = 3.3 }, new Rival { Name = "Morning Bird", Rating = 3.7 } },
			},
		};

		static readonly string[] NewRivals = { "Blue Door", "Third Cup", "Coffee Lab", "Sunny Side", "Black and Milk", "Small Roast", "Hello Latte", "Good Grounds" };
		/// <summary>A normal competitor takes such a part of the guests.</summary>
		const double RivalTakes = 0.12;
		const int MostRivals = 4;
		const double UsualRivalRating = 3.6;
		const double HurryPatience = 0.8, SeatedPatience = 1.1;
		const double TableTicks = 32, LaptopTicks = 90;
		/// <summary>A student counts people on the street for a day.</summary>
		public const int CountingPrice = 600;

		Location _location;
		double _stayTicks = StayTicks;

		public static Location LocationOf(string id)
		{
			foreach (var location in Locations)
				if (location.Id == id) return location;
			return Locations[0];
		}

		public Location Location => _location;

		void SetUpLocation()
		{
			_location = LocationOf(State.LocationId);
			State.LocationId = _location.Id;
			if (State.Rivals.Count == 0) ComeRivals();
			WorkOutStay();
		}

		void ComeRivals()
		{
			State.Rivals.Clear();
			foreach (var rival in _location.Rivals) State.Rivals.Add(new Rival { Name = rival.Name, Price = rival.Price, Rating = rival.Rating });
			State.RivalsMonth = MonthNumber(Day);
		}

		void WorkOutStay()
		{
			var sitting = _location.Table + _location.Laptop;
			_stayTicks = sitting > 0 ? (_location.Table * TableTicks + _location.Laptop * LaptopTicks) / sitting : TableTicks;
		}

		// ---- Reading ----

		/// <summary>Seats that fit into this place.</summary>
		public int Seats => (int)Math.Round((CurrentInterior?.Seats ?? 0) * _location.Room);

		/// <summary>The shop moves, and the doors open on <see cref="BusinessState.ReadyDay"/>.</summary>
		public bool Moving => Day < State.ReadyDay;

		double StreetOn(Location location, long day) => (WeekdayOf(day) >= 5 ? location.Weekend : 1) * location.Months[MonthIndex(day)];

		/// <summary>Guests a day with this team, menu and interior in another place, on an average working day of the year and with its usual competitors.</summary>
		public double GuestsAt(Location location) => Demand(false, location);

		/// <summary>The street was counted, so the player sees numbers instead of words.</summary>
		public bool Counted(string locationId) => locationId == State.LocationId || State.CountedStreets.Contains(locationId);

		/// <summary>How strong a competitor is: 1 is a normal one.</summary>
		public static double StrengthOf(Rival rival) => Math.Exp(0.35 * (rival.Rating - UsualRivalRating) - PriceDemand * (rival.Price - 1));

		static double Strength(IReadOnlyList<Rival> rivals)
		{
			var sum = 0.0;
			for (var i = 0; i < rivals.Count; i++) sum += StrengthOf(rivals[i]);
			return sum;
		}

		/// <summary>1 when the competitors are as they were at the beginning.</summary>
		double RivalFactor() => (1 + RivalTakes * Strength(_location.Rivals)) / (1 + RivalTakes * Strength(State.Rivals));

		// ---- The player's decisions ----

		public string CountPeople(string locationId)
		{
			if (Counted(locationId)) return "Counted";
			if (Spendable < CountingPrice) return "Not enough money";
			State.Cash -= CountingPrice;
			// Bought once, like a program.
			State.CountedStreets.Add(locationId);
			return null;
		}

		public string WhyNotMove(string locationId)
		{
			if (locationId == State.LocationId) return "In use";
			if (CurrentInterior == null) return "Choose an interior first";
			if (Renovating) return "The workers are still building";
			if (Moving) return "Moving now";
			var location = LocationOf(locationId);
			if (PowerUsed > location.Power) return "Your machines need more electric power";
			// The costs go on while the doors are closed.
			return Spendable < location.Price + location.Days * FixedCostsPerDay ? "Not enough money" : null;
		}

		/// <summary>The shop packs and opens somewhere else. The guests of the old street stay there.</summary>
		public string Move(string locationId)
		{
			var problem = WhyNotMove(locationId);
			if (problem != null) return problem;
			EndShift();
			State.LocationId = locationId;
			_location = LocationOf(locationId);
			State.Cash -= _location.Price;
			if (State.Total.Served > 0)
			{
				State.ReadyDay = Day + _location.Days;
				State.Rating = 3 + (State.Rating - 3) * 0.5;
			}
			EmptyTheRoom();
			LeaveRegularsBehind();
			ComeRivals();
			WorkOutStay();
			OutsideChanged();
			return null;
		}

		// ---- Once a month ----

		void RivalsMorning()
		{
			var month = MonthNumber(Day);
			if (month == State.RivalsMonth) return;
			State.RivalsMonth = month;
			var rivals = State.Rivals;
			for (var i = rivals.Count - 1; i >= 0; i--)
			{
				var rival = rivals[i];
				rival.Price = Math.Round(Clamp(rival.Price + (1 - rival.Price) * 0.1 + (Chance.Of(month * 16 + i, 250) - 0.5) * 0.08, 0.8, 1.25), 3);
				rival.Rating = Math.Round(Clamp(rival.Rating + (UsualRivalRating - rival.Rating) * 0.1 + (Chance.Of(month * 16 + i, 251) - 0.5) * 0.4, 2.5, 4.8), 2);
				if (rivals.Count > 1 && Chance.Of(month * 16 + i, 252) < 0.02) rivals.RemoveAt(i);
			}
			if (rivals.Count >= MostRivals || Chance.Of(month, 253) >= (rivals.Count < _location.Rivals.Length ? 0.5 : 0.04)) return;
			var first = (int)(Chance.Of(month, 254) * NewRivals.Length);
			for (var i = 0; i < NewRivals.Length; i++)
			{
				var name = NewRivals[(first + i) % NewRivals.Length];
				if (rivals.Exists(r => r.Name == name)) continue;
				rivals.Add(new Rival { Name = name, Price = 0.95, Rating = 3.4, Since = Day });
				return;
			}
		}

		// ---- Guests ----

		GuestKind KindOf(long number)
		{
			var luck = Chance.Of(number, 255);
			return luck < _location.Hurry ? GuestKind.Hurry : luck < _location.Hurry + _location.Table ? GuestKind.Table : GuestKind.Laptop;
		}
	}
}

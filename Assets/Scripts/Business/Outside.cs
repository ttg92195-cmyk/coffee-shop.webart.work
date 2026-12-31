using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	public enum Weather { Sun, Clouds, Rain, Snow }

	/// <summary>How the shop works in an hour: as always, with little power, or not at all.</summary>
	public enum Supply { Normal, Battery, Candles, Closed }

	/// <summary>A day that brings more or fewer people, in the order of <see cref="Business.Locations"/>.</summary>
	public sealed class Holiday
	{
		public string Name;
		/// <summary>0 for March, -1 for Easter, which moves; and the days of the month from 1.</summary>
		public int Month, From, To;
		public double[] Guests;
	}

	/// <summary>What the world does on one day. Worked out from the day and the seed, never saved.</summary>
	public struct DayOutside
	{
		public long Day;
		public Weather Weather;
		public int Degrees;
		/// <summary>Open hours without power and without water, from 0; empty when both are the same.</summary>
		public int CutFrom, CutTo, DryFrom, DryTo;
		public Holiday Holiday;
		public bool Festival;
		/// <summary>Guests against a normal day, because of the weather, holidays and the festival.</summary>
		public double Guests;

		public bool HasCut => CutTo > CutFrom;
		public bool IsDry => DryTo > DryFrom;
		public bool NoPower(int hour) => hour >= CutFrom && hour < CutTo;
		public bool NoWater(int hour) => hour >= DryFrom && hour < DryTo;
	}

	/// <summary>
	/// Weather, holidays, power cuts and rarer things. Everything follows from the number of the day and the seed of the shop,
	/// so the same day is always the same. Random numbers 270 to 279
	/// belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>From March. Close to a normal year in the middle of Ukraine; the chances of rain and power cuts are game numbers.</summary>
		static readonly int[] MonthDegrees = { 3, 11, 17, 20, 23, 22, 16, 9, 3, -1, -4, -2 };
		static readonly double[] Wet = { 0.28, 0.28, 0.28, 0.26, 0.24, 0.20, 0.22, 0.28, 0.32, 0.34, 0.32, 0.30 };
		static readonly double[] CutChances = { 0.03, 0, 0, 0.04, 0.08, 0.06, 0.02, 0.10, 0.28, 0.38, 0.42, 0.28 };
		/// <summary>A new shop has some quiet days first.</summary>
		const int QuietDays = 10;

		public static readonly IReadOnlyList<Holiday> Holidays = new[]
		{
			new Holiday { Name = "Women's Day", Month = 0, From = 8, To = 8, Guests = new[] { 1.15, 1.10, 1.25, 1.25, 1.10 } },
			new Holiday { Name = "School break", Month = 0, From = 25, To = 30, Guests = new[] { 1.05, 0.95, 1.15, 1.05, 0.95 } },
			new Holiday { Name = "Easter", Month = -1, Guests = new[] { 0.75, 0.30, 0.60, 1.10, 0.70 } },
			new Holiday { Name = "Constitution Day", Month = 3, From = 28, To = 28, Guests = new[] { 1.05, 0.70, 1.10, 1.20, 0.90 } },
			new Holiday { Name = "Independence Day", Month = 5, From = 24, To = 24, Guests = new[] { 1.10, 0.60, 1.10, 1.35, 0.90 } },
			new Holiday { Name = "Coffee Day", Month = 7, From = 1, To = 1, Guests = new[] { 1.15, 1.20, 1.15, 1.15, 1.15 } },
			new Holiday { Name = "School break", Month = 7, From = 25, To = 30, Guests = new[] { 1.05, 0.95, 1.15, 1.05, 0.95 } },
			new Holiday { Name = "Christmas", Month = 9, From = 25, To = 25, Guests = new[] { 0.80, 0.35, 1.10, 1.30, 0.70 } },
			new Holiday { Name = "New Year", Month = 10, From = 1, To = 1, Guests = new[] { 0.50, 0.25, 0.60, 0.90, 0.50 } },
			new Holiday { Name = "School break", Month = 10, From = 2, To = 9, Guests = new[] { 1.05, 0.85, 1.20, 1.10, 0.90 } },
			new Holiday { Name = "Valentine's Day", Month = 11, From = 14, To = 14, Guests = new[] { 1.10, 1.05, 1.30, 1.30, 1.00 } },
		};

		public const int TerracePrice = 12000;
		const double TerraceGuests = 1.08;
		const double FestivalGuests = 1.45;
		/// <summary>The article of a food blogger is read for so many days.</summary>
		const int FameDays = 7;
		const double InspectionFine = 1700;
		/// <summary>An inspector writes down a shop that is dirtier than this.</summary>
		const double TooDirty = 0.3;
		const double BeanJump = 1.25;
		/// <summary>Diesel for an hour of a small generator: a game number. A big restaurant pays 1,500 an hour (source 7 in the roadmap).</summary>
		public const int FuelPerHour = 130;
		/// <summary>A battery runs a small machine for so many hours, and a small generator machines up to so many kilowatts.</summary>
		const int BatteryHours = 3;
		const double BatteryPower = 3, GeneratorPower = 5;
		/// <summary>Without light and cards some people turn around.</summary>
		const double CandleGuests = 0.75;
		/// <summary>After so many hours a fridge without power is warm.</summary>
		const int FridgeHours = 4;

		DayOutside _outside;
		bool _outsideReady;
		Supply _supply;

		double Luck(long day, ulong kind) => Chance.Of(day + State.Seed * 100003, kind);

		static Holiday HolidayOf(DateTime date)
		{
			var month = MonthIndex(date);
			foreach (var holiday in Holidays)
				if (holiday.Month < 0 ? date.Month >= 4 && date.Month <= 5 && date == EasterOf(date.Year) : holiday.Month == month && date.Day >= holiday.From && date.Day <= holiday.To) return holiday;
			return null;
		}

		/// <summary>Any day, also one that has not come yet. The game shows only the weather of tomorrow and the power plan of today.</summary>
		public DayOutside OutsideOn(long day)
		{
			var date = DateOn(day);
			var month = MonthIndex(date);
			var here = new DayOutside { Day = day, Holiday = HolidayOf(date) };
			// Two days in a row are often alike.
			var warm = (Luck(day / 3, 270) + Luck(day, 271)) / 2;
			here.Degrees = (int)Math.Round(MonthDegrees[month] + (warm - 0.5) * 16);
			var sky = Luck(day, 272);
			here.Weather = sky < Wet[month] ? here.Degrees <= 0 ? Weather.Snow : Weather.Rain : sky < Wet[month] + 0.28 ? Weather.Clouds : Weather.Sun;

			var place = here.Weather == Weather.Sun ? 0.09 : here.Weather == Weather.Clouds ? 0.02 : here.Weather == Weather.Snow ? -0.10 : -0.16;
			if (here.Degrees < -7) place -= 0.07;
			else if (here.Degrees > 29) place -= 0.05;
			here.Guests = 1 + place * _location.Outdoor;
			if (here.Holiday != null) here.Guests *= here.Holiday.Guests[IndexOf(_location)];
			here.Festival = here.Holiday == null && _location.Festivals && WeekdayOf(day) >= 5 && month >= 2 && month <= 6 && Luck(day, 273) < 0.10;
			if (here.Festival) here.Guests *= FestivalGuests;

			if (day <= QuietDays) return here;
			if (State.PowerCuts && !_location.OwnPower && Luck(day, 274) < CutChances[month])
			{
				var hours = 2 + (int)(Luck(day, 275) * 4);
				here.CutFrom = (int)(Luck(day, 276) * (OpenHours - hours + 1));
				here.CutTo = here.CutFrom + hours;
			}
			else if (Luck(day, 277) < 0.006)
			{
				here.DryFrom = 1 + (int)(Luck(day, 276) * 7);
				here.DryTo = here.DryFrom + 3;
			}
			return here;
		}

		static int IndexOf(Location location)
		{
			for (var i = 0; i < Locations.Count; i++)
				if (Locations[i] == location) return i;
			return 0;
		}

		public DayOutside Outside
		{
			get
			{
				if (_outsideReady && _outside.Day == Day) return _outside;
				_outside = OutsideOn(Day);
				_outsideReady = true;
				return _outside;
			}
		}

		/// <summary>Something that decides about the days changed: the place, or the switch for power cuts.</summary>
		void OutsideChanged()
		{
			_outsideReady = false;
			MenuChanged();
		}

		// ---- Reading ----

		public EquipmentModel Backup => _models[_models.Length - 1];

		public Supply SupplyNow => _supply;
		public bool NoPowerNow => !IsNight && Outside.NoPower(TickOfDay / HourTicks);
		/// <summary>The generator is running and can be heard.</summary>
		public bool GeneratorRuns => State.Open && NoPowerNow && Backup.Id == BackupIds.Generator;

		/// <summary>How the shop would work in an hour of this day.</summary>
		Supply SupplyIn(int hour)
		{
			if (hour >= OpenHours) return Supply.Normal;
			var outside = Outside;
			if (outside.NoWater(hour)) return Supply.Closed;
			if (!outside.NoPower(hour)) return Supply.Normal;
			switch (Backup.Id)
			{
				case BackupIds.Generator: return _models[0].Power <= GeneratorPower ? Supply.Normal : Supply.Battery;
				case BackupIds.Battery: return hour - outside.CutFrom < BatteryHours && _models[0].Power <= BatteryPower ? Supply.Normal : Supply.Battery;
				case BackupIds.Burner: return Supply.Candles;
				default: return Supply.Closed;
			}
		}

		public bool HasTerrace => State.Terraces.Contains(State.LocationId);
		public bool TerraceIsOpen => HasTerrace && TerraceOn(Outside);
		bool TerraceOn(DayOutside day) => MonthIndex(day.Day) >= 1 && MonthIndex(day.Day) <= 6 && day.Degrees >= 14 && (day.Weather == Weather.Sun || day.Weather == Weather.Clouds);

		/// <summary>People read about the shop.</summary>
		public bool IsFamous => Day < State.FameUntil;

		/// <summary>Beans are more expensive in this month.</summary>
		public bool BeansAreExpensive => Day > DayOfMonth && Luck(MonthNumber(Day), 278) < 0.10;

		/// <summary>What one unit of the goods costs now at normal prices.</summary>
		public double GoodsPrice(int goods) => Catalog.Ingredients[goods].UnitPrice * (Catalog.Ingredients[goods].Id == GoodsIds.Beans && BeansAreExpensive ? BeanJump : 1);

		// ---- The player's decisions ----

		public string WhyNotTerrace()
		{
			if (_location.Terrace == 0) return "No room for a terrace";
			if (HasTerrace) return "In use";
			return State.Cash < TerracePrice ? "Not enough money" : null;
		}

		public string BuyTerrace()
		{
			var problem = WhyNotTerrace();
			if (problem != null) return problem;
			State.Cash -= TerracePrice;
			State.Terraces.Add(State.LocationId);
			_ratesReady = false;
			return null;
		}

		public void SetPowerCuts(bool on)
		{
			State.PowerCuts = on;
			OutsideChanged();
		}

		// ---- Rules ----

		/// <summary>At the start of an hour and after a load: the same answer for every minute of the hour.</summary>
		void WorkOutSupply(int hour)
		{
			var supply = SupplyIn(hour);
			if (supply == _supply) return;
			_supply = supply;
			_menuReady = false;
		}

		/// <summary>Guests in this hour against a normal one.</summary>
		double OutsideGuests
		{
			get
			{
				if (_supply == Supply.Closed) return 0;
				var guests = Outside.Guests;
				if (_supply == Supply.Candles) guests *= CandleGuests;
				if (TerraceIsOpen) guests *= TerraceGuests;
				if (IsFamous) guests *= State.Fame;
				return guests;
			}
		}

		/// <summary>Cold drinks are for warm days.</summary>
		double WeatherTaste(Drink drink)
		{
			var degrees = Outside.Degrees;
			return drink.Cold ? Clamp(Math.Exp(0.045 * (degrees - 12)), 0.3, 1.9) : Clamp(Math.Exp(-0.012 * (degrees - 12)), 0.8, 1.2);
		}

		/// <summary>In bad weather people stay longer.</summary>
		double WeatherStay => Outside.Weather == Weather.Rain || Outside.Weather == Weather.Snow ? 1.25 : 1;

		void OutsideMorning(IBusinessListener listener)
		{
			if (State.OutsideDay == Day) return;
			State.OutsideDay = Day;
			var outside = Outside;
			if (outside.HasCut) Happen(SoftwareIds.Pos, ActivityIds.PowerCut, 0, outside.CutTo - outside.CutFrom, true, listener);
			if (outside.IsDry) Happen(SoftwareIds.Pos, ActivityIds.NoWater, 0, outside.DryTo - outside.DryFrom, true, listener);
			if (Moving || Day <= QuietDays) return;
			var luck = Luck(Day, 279);
			if (luck < 0.008)
			{
				// The article is as good as the shop.
				State.Fame = State.Rating >= 3.7 ? 1.20 : State.Rating >= 2.8 ? 1.06 : 0.92;
				State.FameUntil = Day + FameDays;
				Happen(SoftwareIds.Pos, ActivityIds.Blogger, 0, FameDays, State.Fame < 1, listener);
			}
			else if (luck < 0.015)
			{
				var fine = State.Cleanliness < TooDirty ? InspectionFine : 0;
				if (fine > 0)
				{
					Book(ref State.Today.Fines, ref State.Total.Fines, fine);
					State.Bills.Add(new Bill { Kind = BillIds.Fine, Amount = fine, Due = Day + 9 });
				}
				Happen(SoftwareIds.Accounting, ActivityIds.Inspection, -fine, 0, fine > 0, listener);
			}
			else if (DayOfMonth == 1 && BeansAreExpensive) Happen(SoftwareIds.Stock, ActivityIds.BeansJump, 0, (int)Math.Round((BeanJump - 1) * 100), true, listener);
		}

		void Happen(string app, string kind, double money, int count, bool negative, IBusinessListener listener)
		{
			var activity = new Activity { Tick = State.Tick, App = app, Kind = kind, Negative = negative, Money = Math.Round(money), Count = count };
			if (HasSoftware(app)) State.Journal.Add(activity);
			listener?.Happened(activity);
		}

		/// <summary>The first minute of an hour, after the rates.</summary>
		void OutsideHour(int hour, IBusinessListener listener)
		{
			var outside = Outside;
			if (_supply == Supply.Closed)
			{
				// The guest of the player is served to the end.
				for (var left = TeamQueue; left > 0; left--)
				{
					Lose(1);
					var waiter = TakeFromLine(false);
					if (IsVisitor(waiter)) VisitEnds(VisitState.Left);
					listener?.CustomerLeft(false, null);
				}
			}
			if (!outside.NoPower(hour)) return;
			if (Backup.Id == BackupIds.Generator)
			{
				Book(ref State.Today.Utilities, ref State.Total.Utilities, FuelPerHour);
				State.PowerOwed += FuelPerHour;
			}
			else if (Backup.Id != BackupIds.Battery && hour - outside.CutFrom == FridgeHours - 1) Warm(_models[2] == FirstModel(EquipmentKinds.Fridge) ? 0.3 : 0.1, listener);
		}
	}

	/// <summary>What helps in a power cut. The ids go into the save.</summary>
	public static class BackupIds
	{
		public const string None = "backup-none", Burner = "backup-burner", Battery = "backup-battery", Generator = "backup-generator";
	}
}

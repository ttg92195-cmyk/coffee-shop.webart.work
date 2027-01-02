using System;
using System.Collections.Generic;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of the kinds of equipment. They go into the save: never rename them.</summary>
	public static class EquipmentKinds
	{
		public const string Machine = "machine", Grinder = "grinder", Fridge = "fridge", Display = "display", Oven = "oven", Dishwasher = "dishwasher", Till = "till", Backup = "backup";
		public static readonly string[] All = { Machine, Grinder, Fridge, Display, Oven, Dishwasher, Till, Backup };

		public static string Name(string kind)
		{
			switch (kind)
			{
				case Machine: return "Coffee machine";
				case Grinder: return "Grinder";
				case Fridge: return "Fridge";
				case Display: return "Dessert display";
				case Oven: return "Oven";
				case Dishwasher: return "Dishwasher";
				case Till: return "Till";
				default: return "Power cuts";
			}
		}
	}

	/// <summary>Something that can be bought for the shop. The first of each kind is there from the beginning.</summary>
	public sealed class EquipmentModel
	{
		public string Id, Kind, Name;
		public int Price;
		/// <summary>A day, when it belongs to the supplier of the beans. They look after it.</summary>
		public int Rent;
		/// <summary>More of the coffee part of the rating.</summary>
		public double Quality;
		/// <summary>1 is the time of the first one.</summary>
		public double Speed = 1;
		/// <summary>Drinks an hour, whoever stands there; 0 when it does not matter.</summary>
		public int Cups;
		/// <summary>Cups until it is worn out without any service.</summary>
		public int Life;
		public int Service, Repair;
		/// <summary>Kilowatts, and hryvnias a day more or less than the first one.</summary>
		public double Power;
		public int DayPower;
		/// <summary>How it looks in the shop: 0 is the first one.</summary>
		public int Look;
	}

	public sealed class OwnedEquipment
	{
		public string Kind, Model;
		/// <summary>0 for new, 1 for worn out.</summary>
		public double Wear;
		/// <summary>The morning it works again; 0 when it works.</summary>
		public long RepairedDay;
	}

	/// <summary>
	/// Machines make the shop quicker and better, wear out with every cup, and break when nobody looks after them. Service and
	/// repairs come as a bill in the next month, so a broken machine never stops a shop that has no money today. Random
	/// numbers 260 to 269 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>
		/// Prices of coffee machines follow Ukrainian shops: 46,000 to 176,000 for professional ones
		/// (https://comfy.ua/ua/coffi-mash/sfera_isp__professionalnye/). The rest are game numbers.
		/// </summary>
		public static readonly IReadOnlyList<EquipmentModel> Models = new[]
		{
			new EquipmentModel { Id = "machine-used", Kind = EquipmentKinds.Machine, Name = "Used machine, one group", Price = 28000, Cups = 30, Life = 12000, Service = 1400, Repair = 3500, Power = 3 },
			new EquipmentModel { Id = "machine-one", Kind = EquipmentKinds.Machine, Name = "New machine, one group", Price = 62000, Cups = 36, Life = 40000, Quality = 0.05, Speed = 1.03, Service = 1500, Repair = 3500, Power = 3, DayPower = 5, Look = 1 },
			new EquipmentModel { Id = "machine-two", Kind = EquipmentKinds.Machine, Name = "New machine, two groups", Price = 135000, Cups = 55, Life = 70000, Quality = 0.09, Speed = 1.07, Service = 2200, Repair = 5000, Power = 4.5, DayPower = 20, Look = 2 },
			new EquipmentModel { Id = "machine-three", Kind = EquipmentKinds.Machine, Name = "New machine, three groups", Price = 176000, Cups = 80, Life = 90000, Quality = 0.12, Speed = 1.10, Service = 3000, Repair = 7000, Power = 7, DayPower = 35, Look = 3 },
			new EquipmentModel { Id = "machine-rented", Kind = EquipmentKinds.Machine, Name = "Rented with the beans, two groups", Price = 5000, Rent = 190, Cups = 55, Life = 70000, Quality = 0.07, Speed = 1.06, Power = 4.5, DayPower = 20, Look = 2 },
			new EquipmentModel { Id = "grinder-used", Kind = EquipmentKinds.Grinder, Name = "Used grinder", Price = 8000, Life = 20000, Service = 500, Repair = 1200, Power = 0.3 },
			new EquipmentModel { Id = "grinder-new", Kind = EquipmentKinds.Grinder, Name = "New grinder", Price = 24000, Life = 60000, Quality = 0.03, Speed = 1.02, Service = 500, Repair = 1500, Power = 0.4 },
			new EquipmentModel { Id = "grinder-on-demand", Kind = EquipmentKinds.Grinder, Name = "Grinder that weighs the dose", Price = 52000, Life = 90000, Quality = 0.06, Speed = 1.04, Service = 700, Repair = 2500, Power = 0.5 },
			new EquipmentModel { Id = "fridge-used", Kind = EquipmentKinds.Fridge, Name = "Used fridge", Price = 9000, Life = 90000, Service = 400, Repair = 1800, Power = 0.4 },
			new EquipmentModel { Id = "fridge-new", Kind = EquipmentKinds.Fridge, Name = "New fridge", Price = 32000, Life = 250000, Service = 400, Repair = 1800, Power = 0.2, DayPower = -35 },
			new EquipmentModel { Id = "display-simple", Kind = EquipmentKinds.Display, Name = "Simple display", Price = 7000, Life = 120000, Service = 300, Repair = 1000, Power = 0.2 },
			new EquipmentModel { Id = "display-lit", Kind = EquipmentKinds.Display, Name = "Cold display with light", Price = 26000, Life = 200000, Service = 400, Repair = 1500, Power = 0.4, DayPower = 12 },
			new EquipmentModel { Id = "oven-small", Kind = EquipmentKinds.Oven, Name = "Small oven", Price = 8000, Life = 120000, Service = 300, Repair = 1200, Power = 1 },
			new EquipmentModel { Id = "oven-air", Kind = EquipmentKinds.Oven, Name = "Oven with hot air", Price = 38000, Life = 200000, Service = 500, Repair = 2200, Power = 3, DayPower = 25 },
			new EquipmentModel { Id = "dishes-by-hand", Kind = EquipmentKinds.Dishwasher, Name = "A sink and two hands", Life = 0 },
			new EquipmentModel { Id = "dishwasher", Kind = EquipmentKinds.Dishwasher, Name = "Dishwasher", Price = 42000, Life = 150000, Service = 600, Repair = 2500, Power = 2, DayPower = 18 },
			new EquipmentModel { Id = "till-tablet", Kind = EquipmentKinds.Till, Name = "Used tablet", Price = 3000, Life = 200000, Service = 200, Repair = 800, Power = 0.1 },
			new EquipmentModel { Id = "till-quick", Kind = EquipmentKinds.Till, Name = "Quick till with a drawer", Price = 19000, Life = 300000, Speed = 1.06, Service = 300, Repair = 1200, Power = 0.1 },
			// For power cuts. They need no power of the place.
			new EquipmentModel { Id = BackupIds.None, Kind = EquipmentKinds.Backup, Name = "The doors close" },
			new EquipmentModel { Id = BackupIds.Burner, Kind = EquipmentKinds.Backup, Name = "Gas burner and candles", Price = 3500 },
			new EquipmentModel { Id = BackupIds.Battery, Kind = EquipmentKinds.Backup, Name = "Battery", Price = 48000 },
			new EquipmentModel { Id = BackupIds.Generator, Kind = EquipmentKinds.Backup, Name = "Small generator", Price = 36000 },
		};

		/// <summary>Service comes by itself at this wear. Who calls it earlier or cleans every evening pays less.</summary>
		public const double ServiceAt = 0.5;
		/// <summary>The price of a service that the owner planned.</summary>
		const double PlannedService = 0.85;
		const double WearAfterService = 0.05;
		/// <summary>From here coffee gets worse and the machine may break.</summary>
		const double Worn = 0.6;
		const double SoldFor = 0.3;
		/// <summary>The player cleaned the machine in the evening: so much of the wear of the day is gone.</summary>
		const double CleanedWear = 0.5;

		/// <summary>In the order of <see cref="EquipmentKinds.All"/>.</summary>
		readonly OwnedEquipment[] _owned = new OwnedEquipment[EquipmentKinds.All.Length];
		readonly EquipmentModel[] _models = new EquipmentModel[EquipmentKinds.All.Length];
		double _baristaSpeed = 1, _tillSpeed = 1, _machineCups, _coffeeQuality, _displayTaste = 1, _ovenTaste = 1, _washing, _equipmentPerHour, _morePower;
		bool _machineWorks = true, _grinderWorks = true;

		void SetUpEquipment()
		{
			for (var i = 0; i < _owned.Length; i++)
			{
				var kind = EquipmentKinds.All[i];
				_owned[i] = State.Equipment.Find(e => e.Kind == kind);
				// An old save, and every new shop, has used equipment for free.
				if (_owned[i] == null) State.Equipment.Add(_owned[i] = new OwnedEquipment { Kind = kind, Model = FirstModel(kind).Id });
				_models[i] = ModelOf(_owned[i].Model) ?? FirstModel(kind);
			}
			WorkOutEquipment();
		}

		public static EquipmentModel ModelOf(string id)
		{
			foreach (var model in Models)
				if (model.Id == id) return model;
			return null;
		}

		static EquipmentModel FirstModel(string kind)
		{
			foreach (var model in Models)
				if (model.Kind == kind) return model;
			return null;
		}

		/// <summary>What the machines do for the shop. Only a change or a new day asks for it.</summary>
		void WorkOutEquipment()
		{
			bool Works(int i) => _owned[i].RepairedDay == 0;
			(_machineWorks, _grinderWorks) = (Works(0), Works(1));
			_baristaSpeed = (_machineWorks ? _models[0].Speed : 1) * _models[1].Speed;
			_machineCups = _machineWorks ? _models[0].Cups : 0;
			_coffeeQuality = _models[0].Quality + _models[1].Quality - 0.6 * Math.Max(0, Math.Max(_owned[0].Wear, _owned[1].Wear) - Worn);
			_displayTaste = !Works(3) ? 0.7 : _models[3].Look == 0 && _models[3] == FirstModel(EquipmentKinds.Display) ? 1 : 1.18;
			_ovenTaste = Works(4) && _models[4] != FirstModel(EquipmentKinds.Oven) ? 1.12 : 1;
			_washing = Works(5) && _models[5] != FirstModel(EquipmentKinds.Dishwasher) ? 0.04 : 0;
			_tillSpeed = Works(6) ? _models[6].Speed : 0.6;
			if (ProgramPlan != null && !ProgramPlan.HasTill) _tillSpeed *= PaperTill;
			var (rent, power) = (0, 0);
			foreach (var model in _models)
			{
				rent += model.Rent;
				power += model.DayPower;
			}
			_equipmentPerHour = rent / (double)OpenHours;
			_morePower = power;
			MenuChanged();
		}

		// ---- Reading ----

		static int KindAt(string kind) => Array.IndexOf(EquipmentKinds.All, kind);
		public OwnedEquipment Owned(string kind) => _owned[KindAt(kind)];
		public EquipmentModel Model(string kind) => _models[KindAt(kind)];
		public bool IsBroken(string kind) => Owned(kind).RepairedDay > 0;

		public double PowerUsed
		{
			get
			{
				var sum = 0.0;
				foreach (var model in _models) sum += model.Power;
				return sum;
			}
		}

		public double EquipmentPerDay => _equipmentPerHour * OpenHours;

		/// <summary>What somebody pays for the old one.</summary>
		public int WorthOf(string kind) => (int)Math.Round((Model(kind).Rent > 0 ? 0 : Model(kind).Price) * SoldFor * (1 - 0.6 * Owned(kind).Wear));

		public int ServicePrice(string kind) => (int)Math.Round(Model(kind).Service * PlannedService);

		/// <summary>The machine or another thing that should be looked at; null when all is well.</summary>
		public string NeedsService
		{
			get
			{
				var most = 0.35;
				string kind = null;
				foreach (var owned in _owned)
					if (owned.RepairedDay == 0 && owned.Wear > most && Model(owned.Kind).Rent == 0) (most, kind) = (owned.Wear, owned.Kind);
				return kind;
			}
		}

		// ---- The player's decisions ----

		public string WhyNotBuyEquipment(string modelId)
		{
			var model = ModelOf(modelId);
			if (model == null) return "Unknown model";
			var now = Model(model.Kind);
			if (now == model) return "In use";
			if (PowerUsed - now.Power + model.Power > _location.Power + 1e-9) return "Not enough electric power";
			return Spendable + WorthOf(model.Kind) < model.Price ? "Not enough money" : null;
		}

		/// <summary>The new one comes at once and the old one is sold.</summary>
		public string BuyEquipment(string modelId)
		{
			var problem = WhyNotBuyEquipment(modelId);
			if (problem != null) return problem;
			var model = ModelOf(modelId);
			var at = KindAt(model.Kind);
			State.Cash += WorthOf(model.Kind) - model.Price;
			_models[at] = model;
			_owned[at].Model = model.Id;
			_owned[at].Wear = 0;
			_owned[at].RepairedDay = 0;
			WorkOutEquipment();
			return null;
		}

		public string CallService(string kind)
		{
			var owned = Owned(kind);
			if (owned.RepairedDay > 0) return "Being repaired";
			if (owned.Wear <= WearAfterService || Model(kind).Service == 0) return "Not needed";
			Serve(owned, ServicePrice(kind));
			WorkOutEquipment();
			return null;
		}

		public void SetAutoService(bool on) => State.AutoService = on;

		// ---- Every day ----

		void Serve(OwnedEquipment owned, double price)
		{
			owned.Wear = WearAfterService;
			PayForEquipment(price);
			RecordEquipment(ActivityIds.ServiceDone, owned.Kind, -price, false);
		}

		void PayForEquipment(double price)
		{
			if (price <= 0) return;
			Book(ref State.Today.Equipment, ref State.Total.Equipment, price);
			State.EquipmentOwed += price;
		}

		void RecordEquipment(string activity, string kind, double money, bool negative)
		{
			if (HasSoftware(SoftwareIds.Stock)) State.Journal.Add(new Activity { Tick = State.Tick, App = SoftwareIds.Stock, Kind = activity, Negative = negative, Money = Math.Round(money), ItemId = kind });
		}

		void EquipmentMorning(IBusinessListener listener)
		{
			if (State.EquipmentDay == Day) return;
			State.EquipmentDay = Day;
			var changed = false;
			for (var i = 0; i < _owned.Length; i++)
			{
				var (owned, model) = (_owned[i], _models[i]);
				if (owned.RepairedDay > 0)
				{
					if (owned.RepairedDay > Day) continue;
					owned.RepairedDay = 0;
					owned.Wear = Math.Min(owned.Wear, 0.3);
					changed = true;
					RecordEquipment(ActivityIds.Repaired, owned.Kind, 0, false);
				}
				if (model.Life == 0) continue;
				if (owned.Wear >= ServiceAt && (State.AutoService || model.Rent > 0))
				{
					Serve(owned, model.Service);
					changed = true;
				}
				var chance = 0.0004 + 0.12 * Math.Max(0, owned.Wear - Worn);
				if (Chance.Of(Day * 8 + i, 260) >= chance) continue;
				Break(owned.Kind, listener);
			}
			if (changed) WorkOutEquipment();
		}

		/// <summary>It breaks now, and somebody comes tomorrow or the day after.</summary>
		public void Break(string kind, IBusinessListener listener = null)
		{
			var i = KindAt(kind);
			_owned[i].RepairedDay = Day + 1 + (Chance.Of(Day * 8 + i, 261) < 0.5 ? 0 : 1);
			var price = _models[i].Rent > 0 ? 0 : _models[i].Repair;
			PayForEquipment(price);
			RecordEquipment(ActivityIds.BrokeDown, kind, -price, true);
			if (kind == EquipmentKinds.Fridge) Warm(0.4, listener);
			WorkOutEquipment();
		}

		/// <summary>A part of the milk gets warm and is thrown away.</summary>
		void Warm(double part, IBusinessListener listener)
		{
			var litres = (int)(Free(Milk) * part / 1000);
			if (litres > 0) Fail(ActivityIds.Spoiled, _shelves[Milk].Take(litres * 1000), litres, null, listener);
		}

		/// <summary>Every cup is a little wear.</summary>
		void EquipmentEvening(Ledger day)
		{
			var worn = _coffeeQuality;
			for (var i = 0; i < _owned.Length; i++)
				if (_models[i].Life > 0 && _owned[i].RepairedDay == 0) _owned[i].Wear = Math.Min(1, _owned[i].Wear + day.Served * (i == 0 && State.CleanedDay == Day ? CleanedWear : 1) / _models[i].Life);
			if (_owned[0].Wear > Worn || _owned[1].Wear > Worn || worn != _models[0].Quality + _models[1].Quality) WorkOutEquipment();
		}

		// ---- Work by hand ----

		/// <summary>The last hour: the barista cleans the machine once a day.</summary>
		public bool StartCleaning()
		{
			if (ShiftRole != RoleIds.Barista || MyOrder != null || !State.Open || TickOfDay < OpenTicks - 60 || TickOfDay >= OpenTicks || State.CleanedDay == Day || !_machineWorks) return false;
			WantsOrder = false;
			return Counting = true;
		}

		// ---- The menu without a machine ----

		static bool NeedsMachine(Drink drink) => drink.Machine;

		bool CanMake(Drink drink) => (_machineWorks && _supply == Supply.Normal || !NeedsMachine(drink)) && (_grinderWorks || !drink.Beans);
	}
}

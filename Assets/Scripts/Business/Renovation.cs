using System;
using ITKamianets.Engine.Journal;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Workers are building. The old interior stays in the save until they are ready.</summary>
	public sealed class Works
	{
		public string InteriorId;
		/// <summary>The new version of a VRoom room that the shop is in; null for another interior.</summary>
		public RoomInterior Room;
		public long From;
		/// <summary>The first day with open doors.</summary>
		public long Until;
		public double Price;
		/// <summary>The owner tells about it on the page.</summary>
		public bool Tell;
	}

	/// <summary>What a change of the interior costs, before it is ordered.</summary>
	public struct WorksOffer
	{
		public double Materials, Workers;
		/// <summary>Days with closed doors. Before the opening nobody waits: 0.</summary>
		public int Days;
		/// <summary>Rent, wages and the rest go on while the doors are closed.</summary>
		public double WhileClosed;
		public double Price => Materials + Workers;
	}

	/// <summary>
	/// A new interior is first only looked at. Then it is ordered: furniture and workers are paid, the doors are closed for some
	/// days, and the costs of the shop go on. Before the shop has served anybody the room is simply made ready.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>Two people who build.</summary>
		public const double WorkersPerDay = 1800;
		/// <summary>Furniture that is in the storage has to be brought and mended.</summary>
		const double FromStorage = 0.10;
		const double SmallChange = 1500;
		const int MostWorkDays = 6;
		/// <summary>People come to see what is new, when they heard about it.</summary>
		const double NewLookGuests = 1.15;
		const int NewLookDays = 7;

		public bool Renovating => State.Works != null;
		/// <summary>0 to 1.</summary>
		public double WorksDone => State.Works == null ? 0 : Clamp((Day - State.Works.From + Math.Min(1, TickOfDay / (double)OpenTicks)) / Math.Max(1, State.Works.Until - State.Works.From), 0, 1);

		/// <summary>The interior somebody means: for the one in use, its new version from VRoom.</summary>
		public Interior InteriorToBuild(string id) => id != null && id == State.InteriorId ? State.ChangedRoom : InteriorOf(id);

		public WorksOffer OfferOf(string id)
		{
			var offer = new WorksOffer();
			var interior = InteriorToBuild(id);
			if (interior == null) return offer;
			var change = id == State.InteriorId;
			var owned = change || State.OwnedInteriors.Contains(id);
			var began = State.Total.Served > 0;
			if (!owned) offer.Materials = interior.Price;
			else if (began)
			{
				offer.Materials = Math.Round(interior.Price * FromStorage / 100) * 100;
				// A room that grew in VRoom needs more furniture.
				if (interior is RoomInterior room && room.Paid > 0) offer.Materials += Math.Max(0, room.Price - room.Paid);
				offer.Materials = Math.Max(SmallChange, offer.Materials);
			}
			if (!began) return offer;
			var seats = change ? Math.Abs(interior.Seats - CurrentInterior.Seats) : interior.Seats;
			offer.Days = change ? Math.Min(MostWorkDays, 1 + (seats + 5) / 6) : Math.Min(MostWorkDays, (owned ? 1 : 2) + (seats + 7) / 8);
			offer.Workers = offer.Days * WorkersPerDay;
			offer.WhileClosed = Math.Round(offer.Days * FixedCostsPerDay);
			return offer;
		}

		public string WhyNotRenovate(string id)
		{
			if (Renovating) return "The workers are still building";
			if (InteriorToBuild(id) == null) return id == State.InteriorId && id != null ? "In use" : "Unknown interior";
			if (Moving) return "Moving now";
			var offer = OfferOf(id);
			if (offer.Price <= 0 || Spendable >= offer.Price + offer.WhileClosed) return null;
			return OpeningCosts > 0 ? KeepForOpening : "Not enough money";
		}

		public string UseInterior(string id) => Renovate(id, true);

		/// <summary>Pays for the change and lets the workers in. <paramref name="tell"/>: the page writes about it.</summary>
		public string Renovate(string id, bool tell)
		{
			var problem = WhyNotRenovate(id);
			if (problem != null) return problem;
			var s = State;
			var offer = OfferOf(id);
			s.Cash -= offer.Price;
			var works = new Works { InteriorId = id, Room = id == s.InteriorId ? s.ChangedRoom : null, From = Day, Until = Day + offer.Days, Price = offer.Price, Tell = tell };
			s.ChangedRoom = null;
			if (offer.Days == 0)
			{
				Finish(works);
				return null;
			}
			EndShift();
			s.Works = works;
			s.ReadyDay = works.Until;
			EmptyTheRoom();
			if (tell) News(SocialTexts.Closing, "Sign");
			return null;
		}

		/// <summary>For tests and the photo tour: the workers are ready at once.</summary>
		public void FinishWorks()
		{
			if (State.Works == null) return;
			State.Works.Until = State.ReadyDay = Day;
			WorksMorning(null);
		}

		/// <summary>Everybody goes home, and the doors close.</summary>
		void EmptyTheRoom()
		{
			var s = State;
			if (s.Open) Lose(s.Queue);
			s.HourLost = 0;
			s.Queue = 0;
			s.Line.Clear();
			s.SeatsBusy = 0;
			s.ArrivalPart = 0;
			_ratesReady = false;
		}

		void Finish(Works works)
		{
			var s = State;
			if (works.Room != null)
			{
				var at = s.Rooms.FindIndex(room => room.Id == works.Room.Id);
				if (at >= 0) s.Rooms[at] = works.Room;
				else s.Rooms.Add(works.Room);
			}
			if (!s.OwnedInteriors.Contains(works.InteriorId)) s.OwnedInteriors.Add(works.InteriorId);
			s.InteriorId = works.InteriorId;
			if (CurrentInterior is RoomInterior mine) mine.Paid = Math.Max(mine.Paid, mine.Price);
			s.SeatsBusy = Math.Min(s.SeatsBusy, Seats);
			_ratesReady = false;
		}

		/// <summary>The first morning with a new room.</summary>
		void WorksMorning(IBusinessListener listener)
		{
			var s = State;
			if (s.Works == null || Day < s.Works.Until) return;
			var works = s.Works;
			s.Works = null;
			Finish(works);
			s.Cleanliness = 1;
			if (works.Tell)
			{
				Publish(new PostDraft { Subject = "Table", Text = SocialTexts.NewLook }, 0.75, OwnerId, null, listener);
				s.Popularity = Math.Min(1, s.Popularity + 0.03);
				if (!IsFamous || s.Fame < NewLookGuests) (s.Fame, s.FameUntil) = (NewLookGuests, Day + NewLookDays);
			}
			var activity = new Activity { Tick = s.Tick, App = SoftwareIds.OnlineOrders, Kind = ActivityIds.WorksDone };
			s.Journal.Add(activity);
			listener?.Happened(activity);
		}
	}
}

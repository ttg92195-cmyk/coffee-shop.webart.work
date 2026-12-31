using System;

namespace WebArtWork.CoffeeShop
{
	/// <summary>An interior made in a program for rooms, as the rules see it. The room itself is loaded by its project id.</summary>
	public sealed class RoomInterior : Interior
	{
		/// <summary>What the project had when it was read.</summary>
		public long Revision;
		/// <summary>The furniture that was paid for: a bigger version costs the difference.</summary>
		public double Paid;
		public int Decor;
		public bool HasTill, HasMachine, HasStock, HasWorktop;
		/// <summary>Desks that somebody can work at.</summary>
		public int Desks;

		/// <summary>For the other shop: what one of them pays for it is not paid by both.</summary>
		public RoomInterior Copy() => (RoomInterior)MemberwiseClone();

		/// <summary>The id of the software, a colon and the id of the project. The first software of the game when it is not given.</summary>
		public static string IdOf(string project, InteriorSoftware software = null) => (software ?? SoftwareLibrary.Interiors[0]).Id + ":" + project;
		/// <summary>Null for the interiors of the game.</summary>
		public static InteriorSoftware SoftwareOf(string interiorId) => ProjectOf(interiorId) == null ? null : SoftwareLibrary.Find(SoftwareLibrary.Interiors, interiorId.Substring(0, interiorId.IndexOf(':')));
		/// <summary>The software that drew this interior is not in the game any more: nobody can be asked for it.</summary>
		public static bool IsLost(string interiorId) => ProjectOf(interiorId) is string project && interiorId.Replace(NewMark, "") != IdOf(project, SoftwareOf(interiorId));
		/// <summary>In the scene, not in the save: a newer version of the room the shop is in.</summary>
		public const string NewMark = "#new";
		public static string ProjectOf(string interiorId) => interiorId != null && interiorId.IndexOf(':') is var at && at > 0 ? interiorId.Substring(at + 1).Replace(NewMark, "") : null;

		/// <summary>Works out price, appeal and comfort from what is in the room, on the scale of the interiors of the game.</summary>
		public void Rate(double area)
		{
			Price = 9000 + 1800 * Seats;
			Appeal = Math.Round(Math.Max(0.85, Math.Min(1.35, 0.9 + 0.02 * Seats + 0.01 * Decor)), 2);
			// Nobody likes to sit back to back, and an empty hall is not cosy either.
			var space = Seats == 0 ? 0 : Math.Min(1, area / Seats / 6);
			Comfort = Math.Round(Math.Min(1, 0.55 * space + 0.05 * Decor), 2);
		}
	}

	public sealed partial class Business
	{
		public const string NothingToSellAt = "This interior has no place to sell coffee, so there was no income. On {0} the money ran out and the shop closed.";

		/// <summary>Asked for in every step: it allocates nothing.</summary>
		public Interior InteriorOf(string id)
		{
			foreach (var room in State.Rooms)
				if (room.Id == id) return room;
			return Catalog.Interior(id);
		}

		/// <summary>Where the player draws rooms.</summary>
		public InteriorSoftware RoomsFrom => SoftwareLibrary.Find(SoftwareLibrary.Interiors, State.InteriorSoftware);

		/// <summary>The drawn interior the shop is in; null for the interiors of the game.</summary>
		public RoomInterior CurrentRoom => CurrentInterior as RoomInterior;

		/// <summary>There is a till to pay at and a machine to make coffee with. The shop may open without them, but it earns nothing.</summary>
		public bool CanSell => !(CurrentInterior is RoomInterior room) || (room.HasTill && room.HasMachine);

		/// <summary>
		/// Remembers a room that was read. What is neither bought nor new is forgotten. A <paramref name="changed"/> room the shop
		/// is in stays as it is: the new version waits in <see cref="BusinessState.ChangedRoom"/> until workers build it.
		/// </summary>
		public void PutRoom(RoomInterior room, bool changed = false)
		{
			var at = State.Rooms.FindIndex(known => known.Id == room.Id);
			if (at >= 0) room.Paid = State.Rooms[at].Paid;
			if (changed && at >= 0 && State.Rooms[at].Revision != room.Revision)
			{
				// Nobody changes the plans while the workers build.
				if (State.Works?.InteriorId == room.Id) return;
				if (State.InteriorId == room.Id && State.Total.Served > 0)
				{
					State.ChangedRoom = room;
					return;
				}
			}
			if (State.ChangedRoom?.Id == room.Id && changed) State.ChangedRoom = null;
			if (at >= 0) State.Rooms[at] = room;
			else State.Rooms.Add(room);
			State.Rooms.RemoveAll(known => known != room && known.Id != State.InteriorId && known.Id != State.Works?.InteriorId && !State.OwnedInteriors.Contains(known.Id));
			if (State.InteriorId != room.Id) return;
			State.SeatsBusy = Math.Min(State.SeatsBusy, Seats);
			_ratesReady = false;
		}

		string WhatIsMissingFor(string roleId)
		{
			var room = CurrentRoom;
			if (room == null) return null;
			switch (roleId)
			{
				case RoleIds.Barista: return room.HasMachine ? null : "This interior has no coffee machine";
				case RoleIds.Cashier: return room.HasTill ? null : "This interior has no till";
				case RoleIds.PastryCook:
				case RoleIds.Chef: return room.HasWorktop ? null : "This interior has no worktop";
				case RoleIds.Purchasing: return room.HasStock ? null : "This interior has no stock shelf";
				case RoleIds.Accountant:
				case RoleIds.Marketing: return room.Desks > 0 ? null : "This interior has no desk";
				default: return null;
			}
		}
	}
}

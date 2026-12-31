using System;
using System.Collections.Generic;

namespace ITKamianets.Engine.Journal
{
	/// <summary>One thing a program recorded. Plain data: it is saved with the business and can be sent to real software as it is.</summary>
	public sealed class Activity
	{
		/// <summary>Grows by one with each activity of a business and is never used twice.</summary>
		public long Id;
		/// <summary>The time of the business, in its own units.</summary>
		public long Tick;
		/// <summary>The id of the program that recorded it.</summary>
		public string App;
		/// <summary>The id of what happened. The game keeps the words.</summary>
		public string Kind;
		/// <summary>A failure: something that should not have happened. Paid wages cost money too, but are not negative.</summary>
		public bool Negative;
		/// <summary>What came in (above zero) or was lost or paid (below zero).</summary>
		public double Money;
		/// <summary>How many: sales, desserts, cups; 0 when it does not matter.</summary>
		public int Count;
		/// <summary>The id of the goods it is about; null when it is not about goods.</summary>
		public string ItemId;
		/// <summary>Who it is about. The name stays readable after the person left.</summary>
		public string PersonId;
		public string PersonName;
		public string RoleId;
		/// <summary>The id of an earlier activity this one answers; 0 for none.</summary>
		public long About;
		/// <summary>Somebody dealt with it.</summary>
		public bool Handled;

		// What does not matter is not written, so a save stays small.
		public bool ShouldSerializeCount() => Count != 0;
		public bool ShouldSerializeItemId() => ItemId != null;
		public bool ShouldSerializePersonId() => PersonId != null;
		public bool ShouldSerializePersonName() => PersonName != null;
		public bool ShouldSerializeRoleId() => RoleId != null;
		public bool ShouldSerializeAbout() => About != 0;
		public bool ShouldSerializeHandled() => Handled;
	}

	/// <summary>All failures of one kind since the start.</summary>
	public sealed class KindTotal
	{
		public int Count;
		public double Money;
	}

	/// <summary>The latest activities, and the numbers of all of them.</summary>
	public sealed class ActivityBook
	{
		public const int Kept = 100;

		public long LastId;
		/// <summary>The newest activity the player has seen.</summary>
		public long SeenId;
		/// <summary>The newest activity that real software has confirmed.</summary>
		public long SentId;
		/// <summary>Oldest first.</summary>
		public List<Activity> Latest = new List<Activity>();
		public Dictionary<string, KindTotal> Failures = new Dictionary<string, KindTotal>();

		public Activity Add(Activity activity)
		{
			activity.Id = ++LastId;
			Latest.Add(activity);
			if (Latest.Count > Kept) Latest.RemoveAt(0);
			if (!activity.Negative) return activity;
			if (!Failures.TryGetValue(activity.Kind, out var total)) Failures[activity.Kind] = total = new KindTotal();
			total.Count++;
			total.Money += activity.Money;
			return activity;
		}

		public Activity Find(long id) => Latest.Find(a => a.Id == id);

		/// <summary>Failures the player has not looked at yet.</summary>
		public int UnseenFailures
		{
			get
			{
				var count = 0;
				for (var i = Latest.Count - 1; i >= 0 && Latest[i].Id > SeenId; i--)
					if (Latest[i].Negative) count++;
				return count;
			}
		}

		public void MarkSeen() => SeenId = LastId;
	}

	/// <summary>
	/// The place where real software connects. An adapter turns activities into the calls of one program and answers with the
	/// id of the last one that arrived: everything after it is offered again, so a lost connection loses nothing. The same
	/// activity can come twice; an adapter tells them apart by <see cref="Activity.Id"/>.
	/// </summary>
	public interface IActivitySink
	{
		/// <summary>Oldest first, never empty. <paramref name="arrived"/> gets the id of the newest activity that is safe, or 0.</summary>
		void Send(IReadOnlyList<Activity> activities, Action<long> arrived);
	}

	/// <summary>Hands new activities to a sink, one parcel at a time.</summary>
	public sealed class Outbox
	{
		readonly ActivityBook _book;
		readonly IActivitySink _sink;

		public Outbox(ActivityBook book, IActivitySink sink)
		{
			_book = book ?? throw new ArgumentNullException(nameof(book));
			_sink = sink ?? throw new ArgumentNullException(nameof(sink));
		}

		/// <summary>A parcel is on its way.</summary>
		public bool Busy { get; private set; }

		/// <summary>Activities that were pushed out of the book before anybody could send them.</summary>
		public long Missed => _book.Latest.Count == 0 ? 0 : Math.Max(0, _book.Latest[0].Id - _book.SentId - 1);

		/// <summary>Sends what is new. False when there is nothing, or the last parcel has no answer yet.</summary>
		public bool Send()
		{
			if (Busy) return false;
			var parcel = _book.Latest.FindAll(a => a.Id > _book.SentId);
			if (parcel.Count == 0) return false;
			Busy = true;
			var newest = parcel[parcel.Count - 1].Id;
			try
			{
				_sink.Send(parcel, id =>
				{
					Busy = false;
					if (id > _book.SentId) _book.SentId = Math.Min(id, newest);
				});
			}
			catch
			{
				Busy = false;
				throw;
			}
			return true;
		}
	}
}

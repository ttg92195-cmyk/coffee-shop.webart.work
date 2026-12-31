using System;
using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>All software of the game. A new one gets one line here. The first of each kind is the one a new shop begins with.</summary>
	public static class SoftwareLibrary
	{
		static readonly List<CrmSoftware> Programs = new List<CrmSoftware>
		{
			new WaiterCloud(),
		};

		static readonly List<InteriorSoftware> Designers = new List<InteriorSoftware>
		{
			new VRoomSoftware(),
		};

		static readonly List<HiringSoftware> Services = new List<HiringSoftware>
		{
			new EduDbSoftware(),
		};

		public static IReadOnlyList<CrmSoftware> Crm => Programs;
		public static IReadOnlyList<InteriorSoftware> Interiors => Designers;
		public static IReadOnlyList<HiringSoftware> Hiring => Services;

		public static IEnumerable<GameSoftware> All
		{
			get
			{
				foreach (var software in Programs) yield return software;
				foreach (var software in Designers) yield return software;
				foreach (var software in Services) yield return software;
			}
		}

		/// <summary>The first one when the id is unknown: a program may leave the game, and saves stay.</summary>
		public static T Find<T>(IReadOnlyList<T> list, string id) where T : GameSoftware
		{
			for (var i = 0; i < list.Count; i++)
				if (list[i].Id == id) return list[i];
			return list[0];
		}

		/// <summary>Null for an unknown id and when no plan is chosen. Asked for in every step: it allocates nothing.</summary>
		public static Plan Plan(string id)
		{
			if (id == null) return null;
			for (var i = 0; i < Programs.Count; i++)
			{
				var plans = Programs[i].Plans;
				for (var k = 0; k < plans.Count; k++)
					if (plans[k].Id == id) return plans[k];
			}
			return null;
		}

		/// <summary>The program that has this plan; null for an unknown one.</summary>
		public static CrmSoftware CrmOf(string planId)
		{
			if (planId == null) return null;
			for (var i = 0; i < Programs.Count; i++)
			{
				var plans = Programs[i].Plans;
				for (var k = 0; k < plans.Count; k++)
					if (plans[k].Id == planId) return Programs[i];
			}
			return null;
		}

		/// <summary>For tests: one more program until the result is disposed.</summary>
		public static IDisposable With(GameSoftware software)
		{
			switch (software)
			{
				case CrmSoftware crm: return new Guest<CrmSoftware>(Programs, crm);
				case InteriorSoftware interior: return new Guest<InteriorSoftware>(Designers, interior);
				default: return new Guest<HiringSoftware>(Services, (HiringSoftware)software);
			}
		}

		sealed class Guest<T> : IDisposable
		{
			readonly List<T> _list;
			readonly T _software;

			public Guest(List<T> list, T software)
			{
				(_list, _software) = (list, software);
				list.Add(software);
			}

			public void Dispose() => _list.Remove(_software);
		}
	}
}

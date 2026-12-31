using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What there is to learn. The player learns each drink and each dessert by itself, as people do.</summary>
	public static class Learning
	{
		/// <summary>Work at least this good teaches something.</summary>
		public const double GoodWork = 0.6;

		public static readonly IReadOnlyList<Skill> Skills = Catalog.Drinks.Select(d => Make(RoleIds.Barista, d.Name, 10))
			.Concat(new[] { Make(RoleIds.Cashier, "Card payment", 10), Make(RoleIds.Cashier, "Cash and change", 10) })
			.Append(Make(RoleIds.Manager, "Solving problems", 5))
			// One task is six desserts.
			.Concat(PastryCookJob.Desserts.Select(name => Make(RoleIds.PastryCook, name, 3)))
			.Append(Make(RoleIds.Purchasing, "Counting and ordering", 5))
			.Append(Make(RoleIds.Accountant, "Keeping the books", 5))
			.Append(Make(RoleIds.Marketing, "Photos and posts", 5))
			.Append(Make(RoleIds.Cleaner, "Safe cleaning", 5))
			.Append(Make(RoleIds.Waiter, "Table service", 5))
			.Concat(ChefJob.Dishes.Select(name => Make(RoleIds.Chef, name, 3)))
			.ToArray();

		static Skill Make(string role, string name, int needed) => new Skill { Id = role + "/" + name, RoleId = role, Name = name, Needed = needed };

		public static Skill Find(string role, string name) => Skills.First(s => s.RoleId == role && s.Name == name);
		public static IEnumerable<Skill> Of(string role) => Skills.Where(s => s.RoleId == role);
	}

	/// <summary>What the player has learned so far. It is saved, and hired people never lose their place because of it.</summary>
	public sealed partial class Business
	{
		public int Learned(Skill skill) => State.Learned.TryGetValue(skill.Id, out var count) ? Math.Min(count, skill.Needed) : 0;
		public bool Knows(Skill skill) => Learned(skill) >= skill.Needed;
		public bool KnowsAll(string roleId) => ToLearn(roleId).All(Knows);

		/// <summary>A barista learns only what is on the menu.</summary>
		public IEnumerable<Skill> ToLearn(string roleId) => roleId != RoleIds.Barista ? Learning.Of(roleId) : Learning.Of(roleId).Where((_, i) => IsMade(i));

		/// <summary>The drink is on the menu, or one of the player that is made like it.</summary>
		bool IsMade(int at)
		{
			for (var i = 0; i < AllDrinks.Length; i++)
				if (_menu[i].On && (i == at || AllDrinks[i].Like == AllDrinks[at])) return true;
			return false;
		}

		/// <summary>0 to 1 for the whole role.</summary>
		public double LearnedPart(string roleId) => ToLearn(roleId).Average(s => Learned(s) / (double)s.Needed);

		public Help HelpWith(Skill skill) => skill.HelpAfter(Learned(skill));

		/// <summary>A colleague has shown the work of this role once.</summary>
		public bool WasShown(string roleId) => State.Shown.Contains(roleId);

		public void MarkShown(string roleId)
		{
			if (!WasShown(roleId)) State.Shown.Add(roleId);
		}

		void Learn(Skill skill, WorkResult result)
		{
			result.Skill = skill;
			var before = Learned(skill);
			if (result.Quality >= Learning.GoodWork && before < skill.Needed) State.Learned[skill.Id] = before + 1;
			result.Mastered = before < skill.Needed && Knows(skill);
		}
	}
}

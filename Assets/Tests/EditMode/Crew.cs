using ITKamianets.Engine.Business;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>People for a place that has to be filled the whole week.</summary>
	static class Crew
	{
		/// <summary>Two people share the week of a barista or a cashier, one is enough for the other roles. They start at once.</summary>
		public static void Hire(Business business, string role)
		{
			// Everybody together is one more than tax group 2 allows; an owner changes the group then.
			if (business.State.TaxGroup == 2 && business.Employed >= Taxes2026.Group2People) Assert.IsNull(business.ChooseTaxGroup(3));
			for (var i = 0; i < (Business.WorksInHalves(role) ? 2 : 1); i++) One(business, role, i);
		}

		public static Employee One(Business business, string role, int number = 0)
		{
			var candidates = business.Candidates(role);
			var person = candidates[number < candidates.Count ? number : 0];
			person.StartDay = business.Day;
			Assert.IsNull(business.Hire(person));
			// Nobody is new here: these tests are about other things.
			person.HiredDay = -1;
			return person;
		}
	}
}

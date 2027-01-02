using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class LocationTests
	{
		static Business NewShop(string location, string interior = InteriorIds.Cozy, params string[] roles)
		{
			var business = new Business(new BusinessState { Cash = 500000, LocationId = location });
			business.UseInterior(interior);
			business.ChoosePlan(PlanIds.Pro);
			foreach (var role in roles) Crew.Hire(business, role);
			Assert.IsTrue(business.OpenShop());
			return business;
		}

		static double Profit(string location, string interior, Action<Business> change, params string[] roles)
		{
			var business = NewShop(location, interior, roles);
			change?.Invoke(business);
			business.Advance((long)Business.DayTicks * Business.YearDays);
			return business.State.Open ? business.State.Total.Profit / Business.YearDays : -1e6;
		}

		[Test]
		public void EveryPlace_IsBestForSomePlan()
		{
			var full = new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier, RoleIds.Marketing, RoleIds.PastryCook, RoleIds.Manager };
			var plans = new (string Name, string Interior, Action<Business> Change, string[] Roles)[]
			{
				("alone", InteriorIds.Cozy, null, new string[0]),
				("small team", InteriorIds.Cozy, null, new[] { RoleIds.Barista, RoleIds.Cashier }),
				("small team, loyal guests", InteriorIds.Garden, b => b.ChoosePlan(PlanIds.Start), new[] { RoleIds.Barista, RoleIds.Cashier }),
				("coffee to go", InteriorIds.Cozy, b => b.ChoosePlan(PlanIds.Start), new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier, RoleIds.Cashier }),
				("fine and expensive", InteriorIds.Garden, b => { foreach (var line in b.Menu) b.SetPrice(line.Id, (int)(line.Price * 1.35)); }, new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.PastryCook }),
				("full team", InteriorIds.Garden, null, full),
			};
			var best = new HashSet<string>();
			foreach (var plan in plans)
			{
				var profits = Business.Locations.ToDictionary(l => l.Id, l => Profit(l.Id, plan.Interior, plan.Change, plan.Roles));
				TestContext.WriteLine(plan.Name + ": " + string.Join(", ", profits.Select(p => p.Key + " " + Math.Round(p.Value))));
				best.Add(profits.OrderByDescending(p => p.Value).First().Key);
			}
			CollectionAssert.AreEquivalent(Business.Locations.Select(l => l.Id), best);
		}

		[Test]
		public void Alone_NoPlaceIsATrap()
		{
			foreach (var location in Business.Locations)
			{
				var business = NewShop(location.Id);
				business.State.Cash = 0;
				business.Advance((long)Business.DayTicks * 180);
				Assert.IsTrue(business.State.Open, location.Id);
				var home = location.Id == LocationIds.Estate ? LocationIds.Kiosk : LocationIds.Estate;
				TestContext.WriteLine($"{location.Id}: {business.State.Cash:0}, owes {business.Owed:0}");
				Assert.IsNull(business.WhyNotMove(home), location.Id);
			}
		}

		[Test]
		public void Hours_AndMonthsAddUp()
		{
			foreach (var location in Business.Locations)
			{
				Assert.AreEqual(12, location.Hours.Sum(), 1e-9, location.Id);
				Assert.AreEqual(12, location.Months.Sum(), 1e-9, location.Id);
				Assert.That(location.Laptop, Is.InRange(-1e-9, 1));
			}
		}

		[Test]
		public void Moving_ClosesTheDoorsForSomeDays()
		{
			var business = NewShop(LocationIds.Estate, InteriorIds.Cozy, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 10 + 100);
			var (cash, arrived, rating) = (business.State.Cash, business.State.Total.Arrived, business.State.Rating);
			var office = Business.LocationOf(LocationIds.Office);
			Assert.IsNull(business.Move(office.Id));
			Assert.AreEqual(cash - office.Price, business.State.Cash, 0.001);
			Assert.AreEqual("Moving now", business.WhyNotMove(LocationIds.Estate));
			Assert.AreNotEqual(rating, business.State.Rating);
			business.Advance(Business.DayTicks * office.Days - 101);
			Assert.AreEqual(arrived, business.State.Total.Arrived, "Nobody comes to closed doors");
			business.Advance(Business.DayTicks * 3);
			Assert.Greater(business.State.Total.Arrived, arrived);
			Assert.AreEqual(office.Rent, business.State.Days.Last().Rent, 0.01);
		}

		[Test]
		public void AKiosk_HasNoSeats()
		{
			var kiosk = NewShop(LocationIds.Kiosk);
			for (var i = 0; i < Business.OpenTicks; i++)
			{
				kiosk.Advance(1);
				Assert.AreEqual(0, kiosk.State.SeatsBusy);
			}
		}

		[Test]
		public void Competitors_ChangeSlowly()
		{
			var seen = new HashSet<string>();
			var (usual, sum) = (0.0, 0.0);
			// Four towns: in one of them the luck of ten years can go one way.
			const int towns = 4, months = 60;
			for (var town = 0; town < towns; town++)
			{
				var business = NewShop(LocationIds.Mall, InteriorIds.Cozy, RoleIds.Barista, RoleIds.Cashier);
				business.State.Seed = town * 7919;
				business = new Business(business.State);
				usual += business.State.Rivals.Sum(Business.StrengthOf) / towns;
				for (var month = 0; month < months; month++)
				{
					var before = business.State.Rivals.ToDictionary(r => r.Name, r => r.Rating);
					business.State.Cash = 1000000;
					business.Advance(Business.DayTicks * Business.MonthDays);
					Assert.IsTrue(business.State.Open, "Month " + month);
					sum += business.State.Rivals.Sum(Business.StrengthOf);
					Assert.That(business.State.Rivals.Count, Is.InRange(1, 4));
					foreach (var rival in business.State.Rivals)
					{
						seen.Add(rival.Name);
						if (before.TryGetValue(rival.Name, out var rating)) Assert.AreEqual(rating, rival.Rating, 0.45);
					}
				}
			}
			Assert.Greater(seen.Count, 3, "Somebody new came");
			Assert.AreEqual(usual, sum / (towns * months), 0.45, "Over the years it stays as hard as it was");
		}

		[Test]
		public void AStrongerCompetitor_TakesGuests()
		{
			var business = NewShop(LocationIds.Estate);
			var before = business.CustomersPerDay;
			business.State.Rivals.Add(new Rival { Name = "New", Rating = 4.8, Price = 0.8 });
			Assert.Less(business.CustomersPerDay, before * 0.95);
			business.State.Rivals.Clear();
			Assert.Greater(business.CustomersPerDay, before * 1.15);
		}

		[Test]
		public void OldSave_LivesInTheHousingEstate()
		{
			var business = NewShop(LocationIds.Estate, InteriorIds.Cozy, RoleIds.Barista, RoleIds.Cashier);
			business.Advance(Business.DayTicks * 9 + 200);
			var json = JObject.Parse(JsonConvert.SerializeObject(business.State));
			foreach (var name in new[] { "LocationId", "ReadyDay", "CountedStreets", "Rivals", "RivalsMonth" }) Assert.IsTrue(json.Remove(name), name);
			var old = new Business(json.ToObject<BusinessState>());
			Assert.AreEqual(LocationIds.Estate, old.Location.Id);
			Assert.IsFalse(old.Moving);
			Assert.AreEqual(business.CustomersPerDay, old.CustomersPerDay, 1e-9);
		}

		[Test]
		public void TimeAway_IsTheSameInANewPlace()
		{
			var watched = NewShop(LocationIds.Estate, InteriorIds.Cozy, RoleIds.Barista, RoleIds.Cashier);
			watched.Advance(Business.DayTicks * 20 + 333);
			Assert.IsNull(watched.CountPeople(LocationIds.OldTown));
			Assert.IsNull(watched.Move(LocationIds.OldTown));
			var away = new Business(JsonConvert.DeserializeObject<BusinessState>(JsonConvert.SerializeObject(watched.State)));
			away.Advance(Business.DayTicks * 70);
			for (var left = Business.DayTicks * 70L; left > 0; left -= 13) watched.Advance(Math.Min(13, left));
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
		}
	}
}

using System;
using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of what belongs to the brand. They go into the save: never rename them.</summary>
	public static class BrandIds
	{
		public const string Logo = "logo", Sign = "sign", Uniform = "uniform", Cups = "cups";
		public const string Flyers = "flyers", Online = "online-ads", Tasting = "tasting";
	}

	/// <summary>Something that makes the shop known.</summary>
	public sealed class BrandItem
	{
		public string Id, Name, About;
		/// <summary>Paid once.</summary>
		public int Price;
		/// <summary>How much of the popularity it holds for ever, or brings over its days.</summary>
		public double Gain;
		/// <summary>Only for a campaign.</summary>
		public int Days;
	}

	/// <summary>The brand as it is saved.</summary>
	public sealed class Brand
	{
		/// <summary>Written by the player; null for the usual words.</summary>
		public string Name;
		/// <summary>The number of the colour in the palette.</summary>
		public int Colour;
		public List<string> Owned = new List<string>();
		/// <summary>The logo is printed on every cup.</summary>
		public bool Cups;
		public string Campaign;
		public long CampaignUntil;
		public int Campaigns;
	}

	/// <summary>
	/// A new shop is unknown, and only few people come. Popularity goes slowly to where rating, followers and the brand hold it;
	/// a campaign lifts it above that for a while. All numbers are game numbers.
	/// </summary>
	public sealed partial class Business
	{
		public const double NewShopPopularity = 0.10;
		/// <summary>Guests when nobody knows the shop, and when everybody does.</summary>
		const double UnknownGuests = 0.80, KnownGuests = 1.22;
		/// <summary>So much of the way to its place goes the popularity in a day.</summary>
		const double PopularityStep = 0.04;
		public const double PrintedCup = 0.8;
		public const int LongestName = 22;

		public static readonly IReadOnlyList<BrandItem> BrandItems = new[]
		{
			new BrandItem { Id = BrandIds.Logo, Name = "Logo and style", About = "A name, a colour and a sign people remember.", Price = 4500, Gain = 0.10 },
			new BrandItem { Id = BrandIds.Sign, Name = "Sign at the street", About = "Lit, with your name: who walks past sees you.", Price = 9000, Gain = 0.12 },
			new BrandItem { Id = BrandIds.Uniform, Name = "Uniform", About = "Aprons and caps in your colour for the team.", Price = 3500, Gain = 0.06 },
			new BrandItem { Id = BrandIds.Cups, Name = "Cups with the logo", About = "Every coffee to go carries your name.", Gain = 0.08 },
		};

		public static readonly IReadOnlyList<BrandItem> Campaigns = new[]
		{
			new BrandItem { Id = BrandIds.Flyers, Name = "Flyers", About = "In the houses around.", Price = 1200, Gain = 0.06, Days = 5 },
			new BrandItem { Id = BrandIds.Online, Name = "Ads online", About = "For everybody near.", Price = 3500, Gain = 0.13, Days = 10 },
			new BrandItem { Id = BrandIds.Tasting, Name = "Tasting days", About = "A small free coffee.", Price = 6000, Gain = 0.18, Days = 3 },
		};

		static BrandItem ItemOf(IReadOnlyList<BrandItem> items, string id)
		{
			foreach (var item in items)
				if (item.Id == id) return item;
			return null;
		}

		void SetUpBrand()
		{
			if (State.Popularity >= 0) return;
			// A save from before there was popularity: who worked for a while is known as a normal shop is.
			State.Popularity = State.Total.Served == 0 ? NewShopPopularity : Math.Max(0.47, PopularityGoal);
		}

		public bool HasBrand(string id) => id == BrandIds.Cups ? State.Brand.Cups : State.Brand.Owned.Contains(id);
		public BrandItem Campaign => ItemOf(Campaigns, State.Brand.Campaign);

		/// <summary>Guests against a shop that is known as usual.</summary>
		public double PopularityFactor => UnknownGuests + (KnownGuests - UnknownGuests) * State.Popularity;

		// What holds the popularity, each from 0.
		public double KnownByRating => 0.40 * (State.Rating - 1) / 4;
		public double KnownByPage => 0.18 * State.Page.Followers / (State.Page.Followers + 800);
		public double KnownByBrand
		{
			get
			{
				var sum = 0.0;
				foreach (var item in BrandItems)
					if (HasBrand(item.Id)) sum += item.Gain;
				return sum;
			}
		}

		/// <summary>Where the popularity goes when nothing changes.</summary>
		public double PopularityGoal => Clamp(0.06 + KnownByRating + KnownByPage + KnownByBrand, 0, 1);

		public string WhyNotBrand(string id)
		{
			var item = ItemOf(BrandItems, id);
			if (item == null) return "Unknown";
			if (id != BrandIds.Logo && !HasBrand(BrandIds.Logo)) return "First a logo";
			if (id == BrandIds.Cups) return null;
			if (HasBrand(id)) return "Yours";
			return Spendable < item.Price ? "Not enough money" : null;
		}

		public string BuyBrand(string id)
		{
			var problem = WhyNotBrand(id);
			if (problem != null) return problem;
			if (id == BrandIds.Cups)
			{
				State.Brand.Cups = !State.Brand.Cups;
				return null;
			}
			PayForBrand(ItemOf(BrandItems, id).Price);
			State.Brand.Owned.Add(id);
			return null;
		}

		public string WhyNotCampaign(string id)
		{
			var item = ItemOf(Campaigns, id);
			if (item == null) return "Unknown";
			if (State.Brand.Campaign == id) return "Runs now";
			if (State.Brand.Campaign != null) return "One at a time";
			if (!State.Open) return "Open the shop first";
			if (Moving) return "The doors are closed";
			return Spendable < item.Price ? "Not enough money" : null;
		}

		public string StartCampaign(string id)
		{
			var problem = WhyNotCampaign(id);
			if (problem != null) return problem;
			var item = ItemOf(Campaigns, id);
			PayForBrand(item.Price);
			State.Brand.Campaign = id;
			State.Brand.CampaignUntil = Day + item.Days;
			State.Brand.Campaigns++;
			return null;
		}

		public void NameBrand(string name)
		{
			name = (name ?? "").Replace("\n", " ").Trim();
			State.Brand.Name = name.Length == 0 ? null : name.Length > LongestName ? name.Substring(0, LongestName) : name;
		}

		public void ColourBrand(int colour) => State.Brand.Colour = Math.Max(0, colour);

		void PayForBrand(double price)
		{
			if (price <= 0) return;
			State.Cash -= price;
			Book(ref State.Today.Brand, ref State.Total.Brand, price);
		}

		/// <summary>Before the day is closed.</summary>
		void BrandEvening()
		{
			var s = State;
			if (s.Brand.Cups) PayForBrand(s.Today.Served * PrintedCup);
			s.Buzz *= BuzzKept;
			s.Page.EndDay(s.Tick, DayTicks);
			s.Popularity += (PopularityGoal - s.Popularity) * PopularityStep;
			var campaign = Campaign;
			if (campaign != null)
			{
				// Advertising for a bad shop brings people once.
				if (!Moving) s.Popularity += campaign.Gain / campaign.Days * (0.4 + 0.6 * (s.Rating - 1) / 4);
				if (Day + 1 >= s.Brand.CampaignUntil) s.Brand.Campaign = null;
			}
			s.Popularity = Clamp(s.Popularity, 0, 1);
		}
	}
}

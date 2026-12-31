using System;
using System.Collections.Generic;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Somebody gives money and gets a part of the profit of every month.</summary>
	public struct InvestorOffer
	{
		public string Who;
		public double Amount;
		/// <summary>0.12 for 12%.</summary>
		public double Part;
	}

	/// <summary>
	/// Money when the shop runs out of it. An investor takes a part of the shop; own money of the owner takes none. The worse it goes,
	/// the dearer the money of others is. Random numbers 300 to 309 belong to this file.
	/// </summary>
	public sealed partial class Business
	{
		/// <summary>The owner keeps at least the rest.</summary>
		public const double MostForOthers = 0.60;
		/// <summary>Offers stay for so many days.</summary>
		const int OfferDays = 10;
		const double LeastValue = 120000;

		static readonly (string Who, double Size, double Mood)[] Investors =
		{
			("A friend of the family", 1, 0.9), ("A businessperson from the city", 2, 1.0), ("The owner of a bakery chain", 3.5, 1.1),
		};

		/// <summary>The part of the profit that belongs to others.</summary>
		public double PartOfOthers => State.PartnerMoney <= 0 ? 0 : State.PartnerPart > 0 ? State.PartnerPart : PartnerShare;
		public double PartOfOwner => 1 - PartOfOthers;

		/// <summary>The account is below zero, or the shop closed because of money.</summary>
		public bool NeedsMoney => State.OpeningPaid && (State.Cash < 0 || !State.Open && State.ClosedReason != null && Worth < 0);

		/// <summary>What the shop is worth to somebody who wants a part of it: a year of its profit, and half of what stands in it.</summary>
		public double ValueOfShop
		{
			get
			{
				var (profit, count) = (0.0, Math.Min(MonthDays, State.Days.Count));
				for (var i = State.Days.Count - count; i < State.Days.Count; i++) profit += State.Days[i].Profit + State.Days[i].Brand;
				// Money for the brand is not lost: people know the shop.
				var things = State.Total.Brand * 0.5;
				foreach (var id in State.OwnedInteriors) things += (InteriorOf(id)?.Price ?? 0) * 0.5;
				return Math.Max(LeastValue, (count == 0 ? 0 : profit / count * YearDays) + things);
			}
		}

		public string WhyNoInvestors
		{
			get
			{
				if (State.Branch) return "Investors talk to you in your first shop";
				if (!State.OpeningPaid) return "Open the shop first";
				return PartOfOthers >= MostForOthers - 0.03 ? "Others already have a big part of the shop" : null;
			}
		}

		/// <summary>Who would give money in these days.</summary>
		public List<InvestorOffer> InvestorOffers()
		{
			var list = new List<InvestorOffer>();
			if (WhyNoInvestors != null) return list;
			var need = Math.Max(20000, Math.Ceiling(-State.Cash / 10000) * 10000 + 10000);
			var value = ValueOfShop;
			for (var i = 0; i < Investors.Length; i++)
			{
				var amount = Math.Round(need * Investors[i].Size / 5000) * 5000;
				var mood = Investors[i].Mood * (0.9 + 0.3 * Chance.Of((Day / OfferDays) * 8 + i, 300)) * (State.Cash < 0 ? 1.25 : 1);
				var part = Math.Max(0.03, Math.Round(amount / (value + amount) * mood, 2));
				if (PartOfOthers + part <= MostForOthers) list.Add(new InvestorOffer { Who = Investors[i].Who, Amount = amount, Part = part });
			}
			return list;
		}

		/// <summary>The owner agrees to the offer they saw: when the shop is worth something else by now, there is a new one to read first.</summary>
		public string TakeInvestor(InvestorOffer seen)
		{
			var problem = WhyNoInvestors;
			if (problem != null) return problem;
			var offer = InvestorOffers().Find(o => o.Who == seen.Who);
			if (offer.Who == null || offer.Amount != seen.Amount || offer.Part != seen.Part) return "This offer is over";
			State.PartnerPart = Math.Round(PartOfOthers + offer.Part, 2);
			State.PartnerMoney += offer.Amount;
			State.Cash += offer.Amount;
			State.Invested += offer.Amount;
			return null;
		}

		/// <summary>The owner pays from the own pocket: the shop stays theirs.</summary>
		public string PutIn(double amount)
		{
			if (State.Branch) return "Do this in your first shop";
			if (amount <= 0 || amount > State.Pocket) return "You do not have so much";
			State.Pocket -= amount;
			State.Cash += amount;
			State.Invested += amount;
			return null;
		}

		/// <summary>The owner takes money home. What the shop owes stays in it.</summary>
		public string TakeOut(double amount)
		{
			if (State.Branch) return "Do this in your first shop";
			if (amount <= 0 || !State.OpeningPaid || Math.Min(State.Cash, OwnMoney) < amount) return "The shop needs this money";
			State.Cash -= amount;
			State.Pocket += amount;
			return null;
		}
	}
}

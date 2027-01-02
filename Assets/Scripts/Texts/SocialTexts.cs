using System.Collections.Generic;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.Service;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What people write on the social page, in English; <see cref="Say"/> translates it.</summary>
	public static class SocialTexts
	{
		public const string Opened = "We are open! Come and say hello.";
		public const string Closing = "We close for a few days: our room gets a new look. See you soon!";
		public const string NewLook = "We look different now. Come and see!";

		public static readonly IReadOnlyList<(string Who, string Right, string Wrong1, string Wrong2, string Why)> Posts = new[]
		{
			("students", "Study here: fast Wi-Fi and 10% off before noon.", "Our espresso machine has two boilers.", "We are open. Come.", "Say what these people get from it."),
			("people on the way to work", "Your coffee is ready in two minutes, from 08:00.", "Stay with us for the whole evening.", "Our chairs are made of oak.", "In the morning people care about time."),
			("families", "Cocoa and cake on Sunday, and room for a pram.", "Strong espresso for strong nights.", "Quiet zone: no children.", "Show families that they are welcome."),
			("office teams nearby", "Ten coffees for your meeting: order online by 10:00.", "One coffee, one friend, one evening.", "We like offices.", "Offer something a team needs."),
		};

		/// <summary>What the specialist writes between the offers: a page needs more than advertising.</summary>
		public static readonly IReadOnlyList<string> Everyday = new[]
		{
			"Good morning! The first cup of the day is waiting for you.",
			"Fresh desserts are in the display. Which one is yours?",
			"Latte or cappuccino? Tell us in the comments.",
			"How we steam milk: slowly, and never twice.",
			"Our favourite table is free this afternoon.",
			"Meet the team: ask us how we drink our own coffee.",
			"A small tip: drink water before an espresso.",
			"Bring a friend. Coffee tastes better for two.",
			"No sugar? Try milk that is steamed well: it is sweet by itself.",
			"Thank you for your kind words this week!",
			"Coffee to go, and a minute to say hello.",
			"Which music should we play tomorrow?",
		};

		static readonly string[] Unknown = { "It was all right." };

		static readonly Dictionary<string, string[]> Reviews = new Dictionary<string, string[]>
		{
			[ReasonIds.Wait] = new[] { "I waited too long for one coffee.", "The queue did not move at all.", "I was late for work because of this queue." },
			[ReasonIds.Quick] = new[] { "Quick and friendly. Thank you!", "My coffee was ready at once.", "No waiting, even at noon." },
			[ReasonIds.Queue] = new[] { "I saw the queue and went away.", "Never a free place in the queue." },
			[ReasonIds.Forgotten] = new[] { "I stood there and nobody did anything.", "They took my order and forgot about me.", "I was looked at, but not served." },
			[ReasonIds.BadCoffee] = new[] { "The coffee was bitter and cold.", "I make better coffee at home.", "The milk was burnt." },
			[ReasonIds.GoodCoffee] = new[] { "The best coffee in the city!", "Perfect foam. I will come again.", "You can taste that somebody cares." },
			[ReasonIds.Dirty] = new[] { "The tables were sticky.", "The floor was dirty.", "Nobody cleans here." },
			[ReasonIds.Clean] = new[] { "Everything shines here.", "So clean and tidy!" },
			[ReasonIds.Plain] = new[] { "The room is a bit plain.", "The coffee is fine, the chairs are not." },
			[ReasonIds.Cozy] = new[] { "Such a nice place to sit!", "I could stay here all day." },
			[ReasonIds.NoHelp] = new[] { "I had a problem and nobody came.", "Nobody wanted to listen to me." },
			[ReasonIds.NoDesserts] = new[] { "The display was empty again.", "I came for a cake and there was none." },
			[ReasonIds.NoMilk] = new[] { "They ran out of milk!", "No beans, no cups, no coffee." },
			[ReasonIds.SoldOut] = new[] { "What I wanted was sold out.", "Half of the menu was not there today." },
			[ReasonIds.NoInvoice] = new[] { "I asked for an invoice and still wait.", "They could not find my payment." },
			[ReasonIds.NoNews] = new[] { "No news here. Are you still open?", "I asked a question here and got no answer." },
		};

		static readonly string[] Loved = { "So cozy!", "I am coming today.", "This looks delicious.", "See you on Sunday!", "My favourite place." };
		static readonly string[] Ignored = { "And?", "What is this about?", "Is this an advert?" };

		/// <summary>Under one more post when there were too many already.</summary>
		static readonly string[] Tired = { "Again? You were here this morning.", "So many posts lately.", "I will turn the sound off." };

		public static string Of(Review review)
		{
			if (!Reviews.TryGetValue(review.Reason, out var texts)) texts = Unknown;
			return texts[review.Variant % texts.Length];
		}

		public static string Guest(int number) => Catalog.FirstNames[number % Catalog.FirstNames.Length];

		/// <summary>What people write under a post of this quality.</summary>
		public static string Comment(double quality, int number, bool tired = false)
		{
			var texts = tired ? Tired : quality >= 0.5 ? Loved : Ignored;
			return texts[number % texts.Length];
		}

		/// <summary>Every text, for the test of the translations.</summary>
		public static IEnumerable<string> All()
		{
			yield return Opened;
			yield return NewLook;
			yield return Closing;
			yield return Unknown[0];
			foreach (var post in Posts)
				foreach (var text in new[] { post.Who, post.Right, post.Wrong1, post.Wrong2, post.Why }) yield return text;
			foreach (var texts in Reviews.Values)
				foreach (var text in texts) yield return text;
			foreach (var text in Everyday) yield return text;
			foreach (var text in Loved) yield return text;
			foreach (var text in Ignored) yield return text;
			foreach (var text in Tired) yield return text;
		}
	}
}

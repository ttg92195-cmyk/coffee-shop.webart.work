using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The work of the roles. Each has its own way through the shop.</summary>
	public static class Jobs
	{
		public static RoleJob Create(string roleId, Business business, int seed)
		{
			switch (roleId)
			{
				case RoleIds.Barista: return new BaristaJob(business, seed);
				case RoleIds.Cashier: return new CashierJob(business, seed);
				case RoleIds.Manager: return new ManagerJob(business, seed);
				case RoleIds.PastryCook: return new PastryCookJob(business, seed);
				case RoleIds.Purchasing: return new PurchasingJob(business, seed);
				case RoleIds.Accountant: return new AccountantJob(business, seed);
				case RoleIds.Marketing: return new MarketingJob(business, seed);
				case RoleIds.Cleaner: return new CleanerJob(business, seed);
				case RoleIds.Waiter: return new WaiterJob(business, seed);
				case RoleIds.Chef: return new ChefJob(business, seed);
				case RoleIds.Owner: return new OwnerJob(business, seed);
				case RoleIds.Client: return new ClientJob(business, seed);
				default: throw new ArgumentException("Unknown role: " + roleId);
			}
		}

		/// <summary>What the player does in this role, for the list of roles.</summary>
		public static string About(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Barista: return "Grind, pull, steam and hand over each drink. Good coffee brings tips.";
				case RoleIds.Cashier: return "Take the order on the till, suggest something and give the right change.";
				case RoleIds.Manager: return "Listen to guests and the team, and solve their problems.";
				case RoleIds.PastryCook: return "Fill croissants, cut cakes, fill ice cream and keep the display full.";
				case RoleIds.Purchasing: return "Count the real stock and order what is missing. The manager or the owner can do it too.";
				case RoleIds.Accountant: return "Collect the papers, sort them and work out the profit.";
				case RoleIds.Marketing: return "Take a photo of the shop and post it for the right people.";
				case RoleIds.Owner: return "Walk through your shop, see everything and take over any work.";
				case RoleIds.Client: return "Be a guest: order your way, drink and judge your own shop.";
				case RoleIds.Chef: return "Cook omelettes, pancakes and waffles for the guests at the tables.";
				case RoleIds.Waiter: return "Take orders at the tables, suggest something and bring it.";
				default: return "Choose the right product, mop the floor and wipe the tables.";
			}
		}
	}

	/// <summary>Work with a guest of the queue: waits for one, and stops when the shop closes for the night.</summary>
	public abstract class GuestJob : RoleJob
	{
		protected GuestJob(Business business, int seed) : base(business, seed) { }

		/// <summary>Whether the guest of the order stands at the counter already; without a scene they always do.</summary>
		public Func<bool> GuestIsHere;

		protected override bool Lost => Business.MyOrder == null;

		protected override void Plan()
		{
			var order = Business.MyOrder;
			if (order != null && (GuestIsHere == null || GuestIsHere()))
			{
				Plan(order);
				return;
			}
			if (order != null)
			{
				Waiting = Texts.It("A guest is on the way");
				return;
			}
			Business.WantsOrder = true;
			Waiting = Texts.It(Business.IsNight ? "Night. The first guests come at 08:00." : "Waiting for the next guest");
		}

		/// <summary>Shows the guest of an order that did not come from the queue: at the shelf, or at a table, whose number it returns; -1 when no seat is free.</summary>
		public Func<bool, int> PutGuest;

		protected abstract void Plan(Order order);
	}

	/// <summary>Moves between the machines behind the counter: every drink has its own way.</summary>
	public sealed class BaristaJob : GuestJob
	{
		public BaristaJob(Business business, int seed) : base(business, seed) { }

		/// <summary>Where the order goes: to the guest at the counter, onto the shelf, or to a table.</summary>
		public Spot To { get; private set; } = Spot.HandOver;
		public int Table { get; private set; }

		protected override bool Lost => !Business.Counting && base.Lost;

		protected override void Plan()
		{
			To = Spot.HandOver;
			if (Business.StartCleaning()) CleanTheMachine();
			else base.Plan();
		}

		/// <summary>The evening: a machine that is cleaned every day lives twice as long.</summary>
		void CleanTheMachine()
		{
			Note = Texts.It("Last hour. Clean the machine.");
			Skill = Learning.Find(RoleIds.Barista, "Espresso");
			Add(StepKind.Do, Spot.Machine, Texts.It("Empty the old coffee")).Tip = Texts.It("Knock out the old coffee and take the handles off.");
			Add(StepKind.Timing, Spot.Machine, Texts.It("Rinse the machine"), Timings.Rinse, Item.None, ShopSound.Pour).Tip = Texts.It("Cleaning powder, then short rinses for 40 to 60 seconds. Old coffee oil makes tomorrow's coffee bitter.");
			Add(StepKind.Timing, Spot.Steamer, Texts.It("Clean the steam pipe"), Timings.SteamPipe, Item.None, ShopSound.Pour).Tip = Texts.It("Dry milk blocks the pipe. Open the steam for 5 to 9 seconds and wipe it.");
		}

		protected override void Plan(Order order)
		{
			// A drink of the player is made like the common one, with something added.
			var name = (order.Drink.Like ?? order.Drink).Name;
			var called = Business.NameOf(order.Drink);
			var guest = order.Regular;
			var usual = guest != null && guest.Drink == order.Drink.Id;
			Note = usual && guest.Known ? Texts.It("{0} is here: the usual!", Texts.It(guest.Name)) : guest != null ? Texts.It("{0} orders: {1}", Texts.It(guest.Name), called) : Texts.It("Order: {0}", called);
			Skill = Learning.Find(RoleIds.Barista, name);
			if (usual && guest.Known)
			{
				var options = new List<string> { called };
				var first = Random.Next(Catalog.Drinks.Count);
				for (var i = 0; options.Count < 3; i++)
				{
					var other = Catalog.Drinks[(first + i) % Catalog.Drinks.Count];
					if (other.Id != order.Drink.Id && Business.OnMenu(other.Id).On || i > Catalog.Drinks.Count) options.Add(Texts.It(other.Name));
				}
				Ask(Spot.HandOver, Texts.It("The usual?"), Texts.It(guest.Name), Texts.It("Hello! The usual, please. What does this guest drink?"), Texts.It("It is always: {0}.", Texts.It(called)), Item.None, options.ToArray());
			}
			Add(StepKind.Do, Spot.Cups, Texts.It("Take a cup")).Tip = Texts.It("Every drink starts with a clean cup. They are by the grinder.");
			// These two need no coffee.
			if (name == "Lemonade")
			{
				Add(StepKind.Do, Spot.Milk, Texts.It("Take lemons and ice"), Item.Cup).Tip = Texts.It("Cold drinks start at the fridge. Fill half of the cup with ice.");
				Add(StepKind.Timing, Spot.Cups, Texts.It("Press the lemons and stir"), Timings.Stir, Item.Cup, ShopSound.Pour).Tip = Texts.It("Two lemons and sugar. Stir until the sugar is gone, 15 to 25 seconds.");
			}
			else if (name == "Cocoa")
				Add(StepKind.Do, Spot.Sugar, Texts.It("Put cocoa and sugar into the cup"), Item.Cup).Tip = Texts.It("Two big spoons of cocoa and a little sugar. The milk comes hot on top.");
			else if (name == "Matcha latte")
				Add(StepKind.Timing, Spot.Kettle, Texts.It("Whisk the matcha"), Timings.Stir, Item.Cup, ShopSound.Pour).Tip = Texts.It("A little water that does not boil, and whisk 15 to 25 seconds until there is foam.");
			else if (name == "Filter coffee")
			{
				Add(StepKind.Timing, Spot.Grinder, Texts.It("Grind the beans"), Timings.Grind, Item.Cup, ShopSound.Grind).Tip = Texts.It("For a filter the coffee is ground coarser, like sea salt.");
				Add(StepKind.Timing, Spot.Kettle, Texts.It("Pour the water slowly"), Timings.Filter, Item.Cup, ShopSound.Pour).Tip = Texts.It("In circles, a little at a time. The water runs through in about three minutes.");
			}
			else if (name == "Tea")
			{
				Add(StepKind.Timing, Spot.Kettle, Texts.It("Let the tea draw"), Timings.Tea, Item.Cup, ShopSound.Pour).Tip = Texts.It("The kettle is behind us. Black tea draws 3 to 5 minutes: longer makes it bitter.");
			}
			else
			{
				Add(StepKind.Timing, Spot.Grinder, Texts.It("Grind the beans"), Timings.Grind, Item.Cup, ShopSound.Grind).Tip = Texts.It("Grind fresh for every cup. About 10 seconds give the 18 grams for one espresso.");
				Add(StepKind.Timing, Spot.Machine, Texts.It("Pull the espresso"), Timings.Espresso, Item.Cup, ShopSound.Pour).Tip = Texts.It("Now the machine. A good espresso runs 25 to 30 seconds. Faster is sour, slower is bitter.");
			}
			if (name == "Americano") Add(StepKind.Timing, Spot.Kettle, Texts.It("Add hot water"), Timings.HotWater, Item.Coffee, ShopSound.Pour).Tip = Texts.It("An americano is an espresso with hot water. About 10 seconds from the kettle behind us.");
			// The more foam a drink has, the longer the milk is steamed.
			if (name == "Flat white") Add(StepKind.Timing, Spot.Steamer, Texts.It("Steam the milk: almost no foam"), Timings.FlatWhiteMilk, Item.Coffee, ShopSound.Pour).Tip = Texts.It("A flat white has almost no foam. Stop at 15 to 19 seconds.");
			if (name == "Iced latte") Add(StepKind.Do, Spot.Milk, Texts.It("Add ice and cold milk"), Item.Coffee, ShopSound.Pour).Tip = Texts.It("Ice first, then cold milk from the fridge. Nothing is steamed.");
			if (Array.Exists(order.Drink.Recipe, p => Catalog.Ingredients[p.Goods].Id == GoodsIds.Syrup)) Add(StepKind.Do, Spot.Cups, Texts.It("Add the syrup of the season"), Item.Coffee, ShopSound.Pour).Tip = Texts.It("One pump of syrup, before the milk. Then it mixes by itself.");
			if (name == "Latte" || name == "Cocoa" || name == "Matcha latte" || name == "Seasonal latte") Add(StepKind.Timing, Spot.Steamer, Texts.It("Steam the milk: a little foam"), Timings.LatteMilk, Item.Coffee, ShopSound.Pour).Tip = Texts.It("A latte has a little foam. Stop at 20 to 24 seconds.");
			if (name == "Cappuccino") Add(StepKind.Timing, Spot.Steamer, Texts.It("Steam the milk: a lot of foam"), Timings.CappuccinoMilk, Item.Coffee, ShopSound.Pour).Tip = Texts.It("A cappuccino needs a lot of foam: 25 to 30 seconds. Longer burns the milk.");
			// Whoever cuts the cakes is not here: the barista does it.
			if (order.Dessert && Business.Here(RoleIds.PastryCook) == 0) Add(StepKind.Do, Spot.Display, Texts.It("Cut a piece of cake"), Item.Coffee).Tip = Texts.It("There is no pastry cook now, so we cut it. A warm knife, and wipe it after the cut.");
			Bring(order);
		}

		void Bring(Order order)
		{
			if (order.Way != VisitWay.Queue)
			{
				Table = PutGuest?.Invoke(order.Way == VisitWay.Table) ?? Random.Next(CleanerJob.Tables);
				// A waiter brings it from the shelf.
				To = order.Way == VisitWay.Table && Table >= 0 && !Business.WaiterIsHere ? Spot.Table : Spot.Shelf;
			}
			switch (To)
			{
				case Spot.Table:
					var bring = Add(StepKind.Do, Spot.Table, Texts.It("Bring it to table {0}", Table + 1), Item.Coffee, ShopSound.Coin);
					bring.Index = Table;
					bring.Tip = Texts.It("Nobody works as a waiter now, so we bring it ourselves. The number is on the order screen.");
					break;
				case Spot.Shelf:
					Add(StepKind.Do, Spot.Shelf, Texts.It("Put it on the shelf for orders"), Item.Coffee, ShopSound.Coin).Tip = Texts.It(order.Way == VisitWay.Table ? "The waiter takes it from the shelf to the table." : "Orders from the phone wait on the shelf, not in the queue.");
					break;
				default:
					Add(StepKind.Do, Spot.HandOver, Texts.It("Hand over the drink"), Item.Coffee, ShopSound.Coin).Tip = Texts.It("Put it on the green tray, look at the guest and smile.");
					break;
			}
		}
	}

	/// <summary>Stands at the till: listens, enters the order, suggests, takes the money and gives change.</summary>
	public sealed class CashierJob : OrderJob
	{
		public static readonly int[] Money = { 200, 100, 50, 20, 10, 5, 2, 1 };

		public CashierJob(Business business, int seed) : base(business, seed) { }

		protected override bool Lost => !Business.Counting && base.Lost;

		protected override void Plan()
		{
			if (Business.StartCounting()) CloseTheTill();
			else base.Plan();
		}

		/// <summary>The evening: what the receipts say, what is really in the drawer, and the difference.</summary>
		void CloseTheTill()
		{
			var drawer = Business.State.Drawer;
			var start = (int)drawer.Float;
			var expected = (int)Math.Round(drawer.Expected);
			var there = (int)Math.Round(drawer.Money);
			var missing = expected - there;
			Note = Texts.It("Last hour. Close the till.");
			Skill = Learning.Find(RoleIds.Cashier, "Cash and change");
			Ask(Spot.Till, Texts.It("Read the till report"), Texts.It("Till report"), Texts.It("{0} was in the drawer in the morning. Guests paid {1} in cash. How much must be there now?", UiKit.Money(start), UiKit.Money(expected - start)), null, Item.Papers,
				UiKit.Money(expected), UiKit.Money(expected + 200), UiKit.Money(expected - start - 100)).Tip = Texts.It("Add the money of the morning and the cash of the guests. Cards are not in the drawer.");
			Add(StepKind.Wait, Spot.Till, Texts.It("Count the drawer"), Timings.CountDrawer, Item.None, ShopSound.Coin).Tip = Texts.It("Count the big notes first, then the small ones and the coins.");
			Ask(Spot.Till, Texts.It("Write down the difference"), Texts.It("Difference"), Texts.It("The report says {0}. You counted {1}. What do you write?", UiKit.Money(expected), UiKit.Money(there)), null, Item.Papers,
				missing == 0 ? Texts.It("Everything is there") : missing > 0 ? Texts.It("Missing: {0}", UiKit.Money(missing)) : Texts.It("Too much: {0}", UiKit.Money(-missing)),
				missing == 0 ? Texts.It("Missing: {0}", UiKit.Money(100)) : Texts.It("Everything is there"),
				Texts.It("Missing: {0}", UiKit.Money(Math.Abs(missing) + 50))).Tip = Texts.It("Write the truth, also when money is missing. Only then somebody can find out why.");
		}

		protected override void Plan(Order order)
		{
			Note = Texts.It("Listen to the guest");
			// What this guest pays with is known, so the colleague teaches the right thing.
			Skill = Learning.Find(RoleIds.Cashier, order.Card ? "Card payment" : "Cash and change");
			TakeDown(order, Spot.Till, 0);
		}

		protected override void AfterOrder(Order order, string answer)
		{
			var total = (int)Math.Round(order.Amount);
			var snack = order.Dessert || order.Sandwich;
			JobStep pay;
			if (order.Card)
			{
				pay = Add(StepKind.Wait, Spot.Till, Texts.It("Hold out the card reader"), Timings.Card, Item.None, ShopSound.Good);
				pay.Tip = Texts.It("This guest pays by card. Hold out the reader and wait for the sound.");
			}
			else
			{
				var given = total <= 100 ? (Random.Next(2) == 0 ? 100 : 200) : total <= 200 ? 200 : 500;
				if (given == total) given += 100;
				pay = Add(StepKind.Change, Spot.Till, Texts.It("Give change from {0}", UiKit.Money(given)), Item.None, ShopSound.Coin);
				pay.Change = given - total;
				pay.Tip = Texts.It("Count up from {0} to {1}. Take the big notes first.", UiKit.Money(total), UiKit.Money(given));
				pay.Question = new WorkQuestion { Title = Texts.It("Change"), Text = Texts.It("The order is {0}. The guest gives you {1}.", UiKit.Money(total), UiKit.Money(given)) };
			}
			pay.Says = answer;
			if (snack) Add(StepKind.Do, Spot.Display, Texts.It(order.Dessert ? "Take a dessert from the display" : "Take a sandwich from the display")).Tip = Texts.It("The display is at the other end of the counter.");
			Add(StepKind.Do, Spot.HandOver, Texts.It("Give the order and say thank you"), snack ? Item.Dessert : Item.Coffee, ShopSound.Coin).Tip = Texts.It("Give the order and say thank you. People come back for that.");
		}
	}

	/// <summary>Walks to people with a problem, decides, and makes it right.</summary>
	public sealed class ManagerJob : RoleJob
	{
		public const int GuestPlaces = 3;

		sealed class Case
		{
			public string Problem, Right, Wrong1, Wrong2, Why, Then;
			public Spot Where;
			public Item Brings;
		}

		static readonly Case[] Cases =
		{
			new Case { Problem = "My coffee is cold. I waited a long time for it.", Right = "I am sorry. I will bring you a hot one.", Wrong1 = "It was hot when we made it.", Wrong2 = "Drink faster next time.", Why = "Say sorry first, then make it right.", Then = "Take a fresh coffee", Where = Spot.HandOver, Brings = Item.Coffee },
			new Case { Problem = "I ordered a latte and got an espresso.", Right = "Our mistake. You get a latte, the espresso is a gift.", Wrong1 = "Are you sure you said latte?", Wrong2 = "The barista is new, it happens.", Why = "Own the mistake. Do not blame the guest or the team.", Then = "Take the right drink", Where = Spot.HandOver, Brings = Item.Coffee },
			new Case { Problem = "I have a nut allergy. Which dessert can I eat?", Right = "One moment, I will check the ingredients with you.", Wrong1 = "All of them, I think.", Wrong2 = "Just pick out the nuts.", Why = "An allergy can be dangerous. Never guess.", Then = "Check the labels at the display", Where = Spot.Display, Brings = Item.Dessert },
			new Case { Problem = "I paid twice for one coffee!", Right = "Let me check the till and return the money.", Wrong1 = "Ask your bank about it.", Wrong2 = "The till never makes mistakes.", Why = "Check the facts and give the money back at once.", Then = "Check the payment at the till", Where = Spot.Till, Brings = Item.Papers },
			new Case { Problem = "I want to swap my shift tomorrow, but nobody knows about it.", Right = "Let us find a person and write it on the board.", Wrong1 = "Just do not come, it is fine.", Wrong2 = "No swaps, never.", Why = "A plan works when everybody can see it.", Then = "Plan the shift on the board", Where = Spot.ShiftBoard },
			new Case { Problem = "It is my first day. I am afraid of the coffee machine.", Right = "Watch me make one, then we make one together.", Wrong1 = "Read the manual tonight.", Wrong2 = "You will learn it in the rush hour.", Why = "People learn best by seeing it and then trying it with help.", Then = "Show how the machine works", Where = Spot.Machine, Brings = Item.Cup },
		};

		int _last = -1;

		public ManagerJob(Business business, int seed) : base(business, seed) { }

		protected override void Plan()
		{
			// A machine that nobody looks after will break.
			var service = Business.NeedsService;
			Business.ServiceAsked = null;
			if (service != null && Random.Next(2) == 0)
			{
				CallTheService(service);
				return;
			}
			int number;
			do number = Random.Next(Cases.Length); while (number == _last);
			_last = number;
			var chosen = Cases[number];
			var place = Random.Next(GuestPlaces);

			Note = Texts.It("Somebody needs you");
			Skill = Learning.Find(RoleIds.Manager, "Solving problems");
			var listen = Add(StepKind.Wait, Spot.Guest, Texts.It("Go and listen"), Timings.Listen);
			listen.Index = place;
			listen.Tip = Texts.It("Go to them yourself. Do not make people look for you.");
			var answer = Ask(Spot.Guest, Texts.It("Answer"), Texts.It("What do you say?"), Texts.It(chosen.Problem), Texts.It(chosen.Why), Item.None, Texts.It(chosen.Right), Texts.It(chosen.Wrong1), Texts.It(chosen.Wrong2));
			answer.Index = place;
			answer.Tip = Texts.It(chosen.Why);
			if (chosen.Where == Spot.ShiftBoard)
			{
				// The real plan: what the shop expects tomorrow.
				var baristas = Business.BaristasNeeded(out var guests);
				Ask(Spot.ShiftBoard, Texts.It(chosen.Then), Texts.It("Shift plan"), Texts.It("Tomorrow {0} guests an hour are expected at noon. One barista makes 11 drinks an hour. How many baristas do you need?", guests), null, Item.None, baristas.ToString(), (baristas > 1 ? baristas - 1 : 3).ToString(), (baristas > 1 ? baristas + 2 : 2).ToString()).Tip = Texts.It("Divide the guests by 11 and round up.");
			}
			else
			{
				Add(StepKind.Do, chosen.Where, Texts.It(chosen.Then)).Tip = Texts.It("Words are not enough. Now do what you promised.");
			}
			var back = Add(StepKind.Do, Spot.Guest, Texts.It("Go back and finish it"), chosen.Brings, ShopSound.Good);
			back.Index = place;
			back.Tip = Texts.It("Always go back and make sure that they are happy.");
		}

		void CallTheService(string kind)
		{
			Business.ServiceAsked = kind;
			var name = Texts.It(EquipmentKinds.Name(kind));
			Note = Texts.It("Something sounds wrong");
			Skill = Learning.Find(RoleIds.Manager, "Solving problems");
			var at = kind == EquipmentKinds.Grinder ? Spot.Grinder : kind == EquipmentKinds.Display ? Spot.Display : kind == EquipmentKinds.Oven ? Spot.Oven : kind == EquipmentKinds.Till ? Spot.Till : kind == EquipmentKinds.Fridge ? Spot.Milk : Spot.Machine;
			Add(StepKind.Wait, at, Texts.It("Look at it closely"), Timings.Listen).Tip = Texts.It("Listen and look: noise, drops and a slow start are the first signs.");
			Ask(at, Texts.It("Decide"), Texts.It("What do you do?"), Texts.It("{0}: {1}% worn. What do you do?", name, (int)(Business.Owned(kind).Wear * 100)), Texts.It("A planned service costs less than a repair and two days without coffee."), Item.None,
				Texts.It("Call the service now, for {0}", UiKit.Money(Business.ServicePrice(kind))), Texts.It("Wait until it breaks"), Texts.It("Hit it a little")).Tip = Texts.It("A planned service costs less than a repair and two days without coffee.");
			Add(StepKind.Do, Spot.ShiftBoard, Texts.It("Write the visit on the board"), Item.Papers, ShopSound.Good).Tip = Texts.It("Everybody has to know when somebody comes.");
		}
	}

	/// <summary>Finishes what comes frozen: warms and fills croissants, cuts cakes, fills ice cream, and keeps the display full.</summary>
	public sealed class PastryCookJob : RoleJob
	{
		public static readonly string[] Desserts = { "Croissants", "Cheesecake", "Ice cream" };

		public PastryCookJob(Business business, int seed) : base(business, seed) { }

		protected override void Plan()
		{
			if (Business.State.FreshDesserts >= Business.MostDesserts)
			{
				Waiting = Texts.It("The display is full. Wait until some desserts are sold.");
				return;
			}
			if (Business.CanBake == 0)
			{
				Waiting = Texts.It("No croissants, cakes or cream. New goods come in the morning.");
				return;
			}
			var dessert = Pick(Desserts);
			Note = Texts.It(dessert);
			Skill = Learning.Find(RoleIds.PastryCook, dessert);
			switch (dessert)
			{
				case "Croissants":
					Add(StepKind.Do, Spot.Pastries, Texts.It("Take six croissants")).Tip = Texts.It("Nobody bakes them here from nothing: they come baked and frozen. The box is on the shelf.");
					Add(StepKind.Timing, Spot.Oven, Texts.It("Warm the croissants"), Timings.Warm, Item.Dessert, ShopSound.Good).Tip = Texts.It("5 to 7 minutes, until they are crisp again. Longer makes them dry.");
					Add(StepKind.Do, Spot.Cream, Texts.It("Take the cream"), Item.Dessert).Tip = Texts.It("The cream stands next to the boxes. Look at the date first.");
					Add(StepKind.Hold, Spot.Bowl, Texts.It("Fill the croissants"), Timings.Fill, Item.Dessert, ShopSound.Pour).Tip = Texts.It("Cut the side open and fill it from end to end, about 40 grams in each.");
					break;
				case "Cheesecake":
					Add(StepKind.Do, Spot.Cake, Texts.It("Take a cheesecake")).Tip = Texts.It("It thawed in the fridge at night. The box is on the shelf.");
					Add(StepKind.Timing, Spot.Bowl, Texts.It("Cut it into six pieces"), Timings.Cut, Item.Dessert, ShopSound.Scrub).Tip = Texts.It("A warm knife, wiped after each cut. Do not hurry: all pieces cost the same.");
					Add(StepKind.Do, Spot.Cream, Texts.It("Put berries on each piece"), Item.Dessert).Tip = Texts.It("A spoon of berries on each piece. It looks fresh and hides the cut.");
					break;
				default:
					Add(StepKind.Do, Spot.IceCream, Texts.It("Take the ice cream")).Tip = Texts.It("Let it stand for a minute, then it is easier to scoop.");
					Add(StepKind.Hold, Spot.Bowl, Texts.It("Fill six glasses"), Timings.Scoop, Item.Dessert, ShopSound.Scrub).Tip = Texts.It("Two scoops in each glass. Dip the scoop into warm water.");
					Add(StepKind.Timing, Spot.Cream, Texts.It("Pour the topping"), Timings.Topping, Item.Dessert, ShopSound.Pour).Tip = Texts.It("A thin line over each glass. Too much and nobody tastes the ice cream.");
					break;
			}
			Add(StepKind.Do, Spot.Display, Texts.It("Put the desserts into the display"), Item.Dessert, ShopSound.Good).Tip = Texts.It("People buy what they see. Take them to the display now.");
		}
	}

	/// <summary>Cooks what the guests at the tables order: by the recipe, on the stove, and out to them.</summary>
	public sealed class ChefJob : RoleJob
	{
		static readonly (string Name, int Flour, int Eggs, int Butter, int Sugar, WorkTime Cook, int From, int To)[] Recipes =
		{
			("Omelette", 0, 3, 1, 0, Timings.Omelette, 4, 6),
			("Pancakes", 3, 2, 1, 1, Timings.Pancakes, 8, 11),
			("Waffles", 2, 2, 2, 2, Timings.Waffles, 5, 7),
		};

		public static IEnumerable<string> Dishes
		{
			get
			{
				foreach (var recipe in Recipes) yield return recipe.Name;
			}
		}

		/// <summary>The recipes as they are cooked here, to look up.</summary>
		public static IEnumerable<(string Name, string Parts)> Cards()
		{
			foreach (var recipe in Recipes) yield return (Texts.It(recipe.Name), Written(PartsOf(recipe)));
		}

		static List<(Spot Spot, int Count)> PartsOf((string Name, int Flour, int Eggs, int Butter, int Sugar, WorkTime Cook, int From, int To) recipe)
		{
			var parts = new List<(Spot, int)>();
			foreach (var part in new[] { (Spot.Flour, recipe.Flour), (Spot.Eggs, recipe.Eggs), (Spot.Butter, recipe.Butter), (Spot.Sugar, recipe.Sugar) })
				if (part.Item2 > 0) parts.Add(part);
			return parts;
		}

		static string Written(List<(Spot Spot, int Count)> parts) => string.Join(", ", parts.ConvertAll(p => Texts.It(GoodsName(p.Spot)) + " " + p.Count));

		public ChefJob(Business business, int seed) : base(business, seed) { }

		/// <summary>A table where somebody sits; without a scene any.</summary>
		public Func<int> BusyTable;
		public int Table { get; private set; }
		/// <summary>The waiter takes it from the shelf.</summary>
		public bool ToShelf { get; private set; }

		protected override bool Lost => Business.TableOrder == null;

		protected override void Plan()
		{
			if (Business.TableOrder == null)
			{
				Business.WantsOrder = true;
				Waiting = Texts.It(Business.IsNight ? "Night. The first guests come at 08:00." : !Business.CanCook ? "Something to cook from is missing. New goods come in the morning." : "Nobody has ordered food yet");
				return;
			}
			var busy = BusyTable?.Invoke() ?? -1;
			Table = busy >= 0 ? busy : Random.Next(CleanerJob.Tables);
			ToShelf = Business.WaiterIsHere;
			var recipe = Pick(Recipes);
			Note = Texts.It(recipe.Name);
			Skill = Learning.Find(RoleIds.Chef, recipe.Name);
			var parts = PartsOf(recipe);
			var bowl = Add(StepKind.Recipe, parts[0].Spot, Texts.It("Put everything into the bowl"), Item.Bowl);
			bowl.Recipe = parts.ToArray();
			bowl.Tip = Written(parts) + ". " + Texts.It("What is in the bowl stays in the bowl.");
			Add(StepKind.Hold, Spot.Bowl, Texts.It("Mix it"), Timings.Mix, Item.Bowl, ShopSound.Scrub).Tip = Texts.It("Mix without a pause until it is smooth.");
			Add(StepKind.Timing, Spot.Oven, Texts.It("Cook it until it is golden"), recipe.Cook, Item.Bowl, ShopSound.Good).Tip = Texts.It("Stay at the stove. This one needs {0} to {1} minutes.", recipe.From, recipe.To);
			if (ToShelf) Add(StepKind.Do, Spot.Shelf, Texts.It("Put the plate on the shelf for orders"), Item.Dessert, ShopSound.Coin).Tip = Texts.It("The waiter takes it from the shelf to the table.");
			else
			{
				var bring = Add(StepKind.Do, Spot.Table, Texts.It("Bring it to table {0}", Table + 1), Item.Dessert, ShopSound.Coin);
				bring.Index = Table;
				bring.Tip = Texts.It("Hot food does not wait. Nobody works as a waiter now, so bring it yourself.");
			}
		}

		public static string GoodsName(Spot spot) => spot == Spot.Flour ? "flour" : spot == Spot.Eggs ? "eggs" : spot == Spot.Butter ? "butter" : spot == Spot.Sugar ? "sugar" : "";
	}

	/// <summary>Counts what is left on the shelf and compares offers at the desk.</summary>
	public sealed class PurchasingJob : RoleJob
	{
		public const int MostOnShelf = 6;

		/// <summary>One thing on the shelf stands for so many packs, so that six are enough for every shop.</summary>
		static readonly int[] Scales = { 1, 2, 5, 10, 20, 50, 100, 200, 500 };

		/// <summary>The real stock as things on the shelf, and how much each of them is.</summary>
		public static int OnShelf(Business business, string id, out long each)
		{
			var left = business.Left(id);
			var pack = Catalog.Ingredients[Catalog.GoodsAt(id)].Pack;
			each = pack;
			foreach (var scale in Scales)
			{
				each = pack * (long)scale;
				if (left <= each * MostOnShelf) break;
			}
			return (int)Math.Min(MostOnShelf, (left + each - 1) / each);
		}

		/// <summary>What the shelf showed when the player began to count.</summary>
		public int Beans { get; private set; } = MostOnShelf;
		public int Milk { get; private set; } = MostOnShelf;
		public int Cups { get; private set; } = MostOnShelf;

		public PurchasingJob(Business business, int seed) : base(business, seed) { }

		protected override void Plan()
		{
			Beans = OnShelf(Business, GoodsIds.Beans, out var beans);
			Milk = OnShelf(Business, GoodsIds.Milk, out var milk);
			Cups = OnShelf(Business, GoodsIds.Cups, out var cups);
			Note = Texts.It("Count first, then order");
			Skill = Learning.Find(RoleIds.Purchasing, "Counting and ordering");
			Count(Spot.Beans, Texts.It("Count the bags of beans"), Beans, GoodsIds.Beans, beans);
			Count(Spot.Milk, Texts.It("Count the milk"), Milk, GoodsIds.Milk, milk);
			Count(Spot.CupStock, Texts.It("Count the stacks of cups"), Cups, GoodsIds.Cups, cups);

			// The cheapest kilogram is right, unless it goes bad before it is used.
			// What the guests of five days really need.
			int Need(string id, int least) => (int)Math.Max(least, Math.Ceiling(Business.UsedPerDay(id) * 5 / 1000));
			var need = Need(GoodsIds.Beans, 4);
			var litres = Need(GoodsIds.Milk, 5);
			var price = 440 + Random.Next(8) * 10;
			var shop = Texts.It("Order beans");
			if (Random.Next(2) == 0)
				Ask(Spot.PurchasingDesk, Texts.It("Choose the best offer"), shop, Texts.It("You need {0} kg of beans. Which offer is the cheapest for one kilogram?", need), null, Item.Papers,
					Texts.It("{0} kg for {1}", need, UiKit.Money(need * price)), Texts.It("{0} kg for {1}", need / 2, UiKit.Money(need / 2 * (price + 45))), Texts.It("{0} kg for {1}", need + 2, UiKit.Money((need + 2) * (price + 25)))).Tip = Texts.It("Divide each price by the kilograms, then compare.");
			else
				Ask(Spot.PurchasingDesk, Texts.It("Choose the best offer"), Texts.It("Order milk"), Texts.It("You use {0} l of milk in 5 days. Which offer do you take?", litres), Texts.It("Cheap milk that goes bad is the most expensive milk."), Item.Papers,
					Texts.It("{0} l, good for 7 days, {1} a litre", litres, UiKit.Money(37)), Texts.It("{0} l, good for 2 days, {1} a litre", litres, UiKit.Money(30)), Texts.It("{0} l, good for 7 days, {1} a litre", litres, UiKit.Money(44))).Tip = Texts.It("Look at the date first and at the price second.");
			Add(StepKind.Wait, Spot.PurchasingDesk, Texts.It("Send the order"), Timings.SendOrder, Item.Papers, ShopSound.Good).Tip = Texts.It("Send it now, and wait until the supplier confirms it.");
		}

		void Count(Spot spot, string text, int count, string id, long each)
		{
			var other = count > 1 ? count - 1 : count + 2;
			Ask(spot, text, text, Texts.It("How many are left on the shelf? Each one is {0}.", GoodsTexts.Amount(id, each).TrimEnd('.')), null, Item.Papers, count.ToString(), (count + 1).ToString(), other.ToString()).Tip = Texts.It("Look at both boards of the shelf before you say a number.");
		}
	}

	/// <summary>Brings the papers from the till to the desk, puts each into its folder and works out the profit.</summary>
	public sealed class AccountantJob : RoleJob
	{
		static readonly string[] Folders = { "Sales", "Ingredients", "Wages", "Taxes" };
		static readonly string[] FolderTips =
		{
			"Money that guests paid us belongs to sales.", "What we buy for drinks and desserts belongs to ingredients.",
			"What we pay to the team belongs to wages.", "What we pay to the state belongs to taxes.",
		};
		static readonly (string Text, int Folder)[] Papers =
		{
			("Till report for yesterday", 0), ("Card payments of the week", 0),
			("Invoice: 10 kg of coffee beans", 1), ("Invoice: 40 l of milk", 1), ("Receipt: paper cups and lids", 1),
			("Pay slip of the barista", 2), ("Holiday pay of the cashier", 2),
			("Single tax for the quarter", 3), ("Social contribution (ESV)", 3),
		};

		public AccountantJob(Business business, int seed) : base(business, seed) { }

		protected override void Plan()
		{
			Note = Texts.It("The books must be in order");
			Skill = Learning.Find(RoleIds.Accountant, "Keeping the books");
			Add(StepKind.Wait, Spot.Till, Texts.It("Print the till report and take the papers"), Timings.TillReport).Tip = Texts.It("The till prints the report of the day. Take the papers every day, or they get lost.");
			var used = new HashSet<int>();
			for (var i = 1; i <= 3; i++)
			{
				int number;
				do number = Random.Next(Papers.Length); while (!used.Add(number));
				var paper = Papers[number];
				var options = new string[Folders.Length];
				options[0] = Texts.It(Folders[paper.Folder]);
				var next = 1;
				for (var folder = 0; folder < Folders.Length; folder++)
					if (folder != paper.Folder) options[next++] = Texts.It(Folders[folder]);
				Ask(Spot.AccountantDesk, Texts.It("Sort paper {0} of 3", i), Texts.It("Which folder?"), Texts.It(paper.Text), null, Item.Papers, options).Tip = Texts.It(FolderTips[paper.Folder]);
			}
			// The real numbers of yesterday, once there are some.
			var days = Business.State.Days;
			var day = days.Count > 0 && days[days.Count - 1].Sales >= 500 ? days[days.Count - 1] : null;
			var sales = day != null ? (int)Math.Round(day.Sales / 100) : 40 + Random.Next(40);
			var cards = day != null ? (int)Math.Round(day.CardSales / 100) : sales * 4 / 5;
			var costs = day != null ? (int)Math.Round(day.Costs / 100) : 20 + Random.Next(18);
			var profit = (sales - costs) * 100;
			Ask(Spot.AccountantDesk, Texts.It("Check the till report"), Texts.It("Till report"), Texts.It("Guests paid {0} by card and {1} in cash. What are the sales of the day?", UiKit.Money(cards * 100), UiKit.Money((sales - cards) * 100)), null, Item.Papers, UiKit.Money(sales * 100), UiKit.Money(sales * 100 + 1000), UiKit.Money(cards * 100 - 100)).Tip = Texts.It("Cards and cash together are the sales. Card money comes from the bank the next day.");
			Ask(Spot.AccountantDesk, Texts.It("Work out the profit"), Texts.It("Profit"), Texts.It("Sales were {0} and all costs {1}. What is the profit?", UiKit.Money(sales * 100), UiKit.Money(costs * 100)), null, Item.Papers, UiKit.Money(profit), UiKit.Money(profit + 1000), UiKit.Money(profit - 200)).Tip = Texts.It("Take the costs away from the sales. What is left is the profit.");
		}
	}

	/// <summary>Walks around with the phone for a good picture, then writes the post at the desk.</summary>
	public sealed class MarketingJob : RoleJob
	{
		static readonly (Spot Spot, string Text)[] Subjects =
		{
			(Spot.Machine, "Photograph the coffee machine"), (Spot.Display, "Photograph the desserts"),
			(Spot.Sign, "Photograph the sign"), (Spot.Table, "Photograph a table"),
		};

		(string Who, string Right, string Wrong1, string Wrong2, string Why) _post;

		/// <summary>The post the player works on; the photo is added when it is taken.</summary>
		public PostDraft Draft { get; private set; }

		public MarketingJob(Business business, int seed) : base(business, seed) { }

		/// <summary>What the player chose is what goes online, also when it is not good.</summary>
		protected override void OnAnswer(int option, bool right)
		{
			if (!right) Draft.Text = Step.Question.Options[option] == Texts.It(_post.Wrong1) ? _post.Wrong1 : _post.Wrong2;
		}

		protected override bool Finish(double quality, Skill skill, bool shown)
		{
			Business.Draft = shown ? null : Draft;
			return base.Finish(quality, skill, shown);
		}

		protected override void Plan()
		{
			var subject = Pick(Subjects);
			var post = _post = Pick(SocialTexts.Posts);
			Draft = new PostDraft { Subject = subject.Spot.ToString(), Text = post.Right };
			Note = Texts.It("A post for {0}", Texts.It(post.Who));
			Skill = Learning.Find(RoleIds.Marketing, "Photos and posts");
			Add(StepKind.Photo, subject.Spot, Texts.It(subject.Text), Item.Phone, ShopSound.Shutter).Tip = Texts.It("Stand two or three steps away and keep it in the middle.");
			Ask(Spot.MarketingDesk, Texts.It("Write the text"), Note, Texts.It("Which text do you choose?"), Texts.It(post.Why), Item.Phone, Texts.It(post.Right), Texts.It(post.Wrong1), Texts.It(post.Wrong2)).Tip = Texts.It(post.Why);
			Add(StepKind.Wait, Spot.MarketingDesk, Texts.It("Publish the post"), Timings.Upload, Item.None, ShopSound.Good).Tip = Texts.It("Read it once more, then publish.");
		}
	}

	/// <summary>Takes the right product, then goes where the dirt is.</summary>
	public sealed class CleanerJob : RoleJob
	{
		public const int Stains = 8;
		public const int Tables = 5;

		static readonly (string Question, string Right, string Wrong1, string Wrong2, string Why)[] Products =
		{
			("Milk is spilled on the floor. What do you take?", "Warm water and floor cleaner", "Bleach and vinegar together", "A dry napkin", "Bleach and acid make a poisonous gas. Never mix them."),
			("What do you do before you use a strong product?", "Put on gloves and open a window", "Smell it to be sure", "Mix it with another one", "Protect your skin and breathe fresh air."),
			("What goes on a table where people eat?", "A clean cloth and a food safe product", "The cloth from the floor", "Glass cleaner, a lot of it", "Cloths for floors and tables are never the same."),
			("The floor is wet. What do you put there?", "The sign for a wet floor", "A chair", "Nothing, it dries", "Somebody could slip and fall."),
		};

		public CleanerJob(Business business, int seed) : base(business, seed) { }

		protected override void Plan()
		{
			Note = Texts.It("Clean is {0}% of the shop now", Math.Round(Business.State.Cleanliness * 100));
			Skill = Learning.Find(RoleIds.Cleaner, "Safe cleaning");
			var product = Pick(Products);
			Ask(Spot.Cleaning, Texts.It("Get ready at the cleaning corner"), Texts.It("Safe cleaning"), Texts.It(product.Question), Texts.It(product.Why), Item.None, Texts.It(product.Right), Texts.It(product.Wrong1), Texts.It(product.Wrong2)).Tip = Texts.It(product.Why);
			var first = Random.Next(Stains);
			for (var i = 0; i < 3; i++)
			{
				var mop = Add(StepKind.Hold, Spot.Stain, Texts.It("Mop the floor, {0} of 3", i + 1), Timings.Mop, Item.Mop, ShopSound.Scrub);
				mop.Index = (first + i * 3) % Stains;
				mop.Tip = Texts.It("Look at the floor and keep mopping until the spot is gone.");
			}
			var table = Add(StepKind.Hold, Spot.Table, Texts.It("Wipe a table"), Timings.Table, Item.None, ShopSound.Scrub);
			table.Index = Random.Next(Tables);
			table.Tip = Texts.It("Now a clean cloth for the table, never the one from the floor.");
		}
	}
}

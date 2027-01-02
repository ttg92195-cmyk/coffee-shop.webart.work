using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Places in the shop where work is done. The scene has a <see cref="WorkSpot"/> for each.</summary>
	public enum Spot
	{
		Cups, Grinder, Machine, Steamer, Kettle, HandOver, Till, Display,
		Flour, Eggs, Butter, Sugar, Bowl, Oven,
		Beans, Milk, CupStock,
		AccountantDesk, MarketingDesk, PurchasingDesk,
		Cleaning, ShiftBoard, Guest, Stain, Table, Sign,
		/// <summary>The two places of a guest move with the queue: <see cref="RolePlay"/> makes them, no room has them.</summary>
		Queue, Pickup,
		/// <summary>Also made by <see cref="RolePlay"/>: the shelf for orders from the phone, the door, and the phone itself, which is everywhere.</summary>
		Shelf, Exit, Phone,
		/// <summary>What the pastry cook finishes: on the top board of the stock shelf.</summary>
		IceCream, Pastries, Cake, Cream,
	}

	/// <summary>What the player holds.</summary>
	public enum Item { None, Cup, Coffee, Dessert, Mop, Phone, Papers, Bowl }

	/// <summary>One thing to do in the shop. Texts are already in the player's language.</summary>
	public sealed class JobStep : WorkStep<Spot>
	{
		/// <summary>In the hand while this step waits to be done.</summary>
		public Item Hand;
		public ShopSound Sound = ShopSound.Click;
		/// <summary>What the other person says now; it stands above their head.</summary>
		public string Says;
		/// <summary>A question that comes by itself, because somebody asks it or the phone is in the hand already.</summary>
		public bool Opens;
		/// <summary>The question is a page of the program, on the phone or at a desk; the texts on the right of its rows, and what is in the order so far.</summary>
		public bool InApp;
		public string[] Prices;
		public string Cart;
		public bool Anywhere => Spot == Spot.Phone;
	}

	/// <summary>The work of one role in this shop. How steps run is in 3d-unity-work; what a finished task brings is decided by <see cref="Business"/>.</summary>
	public abstract class RoleJob : WorkRun<JobStep, Spot>
	{
		protected readonly Business Business;

		protected RoleJob(Business business, int seed) : base(seed)
		{
			Business = business;
		}

		public event Action<WorkResult> Finished;

		protected override Help HelpWith(Skill skill) => Business.HelpWith(skill);
		protected override bool WasShown => Business.WasShown(Business.ShiftRole);
		protected override void MarkShown() => Business.MarkShown(Business.ShiftRole);
		protected override void Active() => Business.PlayerWorks();
		protected override string Translate(string english) => Texts.It(english);
		protected override string Money(int amount) => UiKit.Money(amount);

		public override void Update(double seconds)
		{
			base.Update(seconds);
			if (Step != null && Step.Opens && !Asking && !Showing) Press(Step.Spot);
			// Nobody is angry at the player while a colleague shows the work or the guest is still on the way.
			Business.GuestIsCalm = Showing || Step == null;
		}

		protected override bool Finish(double quality, Skill skill, bool shown)
		{
			var result = shown ? Business.FinishShowing() : Business.FinishWork(quality, skill);
			if (result == null) return false;
			Finished?.Invoke(result);
			return true;
		}

		protected void Report(WorkResult result) => Finished?.Invoke(result);

		protected JobStep Add(StepKind kind, Spot spot, string text, Item hand, ShopSound sound = ShopSound.Click)
		{
			var step = Add(kind, spot, text);
			step.Hand = hand;
			step.Sound = sound;
			return step;
		}

		protected JobStep Add(StepKind kind, Spot spot, string text, WorkTime time, Item hand, ShopSound sound)
		{
			var step = Add(kind, spot, text, time);
			step.Hand = hand;
			step.Sound = sound;
			return step;
		}

		protected JobStep Ask(Spot spot, string text, string title, string question, string why, Item hand, params string[] rightFirst)
		{
			var step = Ask(spot, text, title, question, why, rightFirst);
			step.Hand = hand;
			return step;
		}
	}
}

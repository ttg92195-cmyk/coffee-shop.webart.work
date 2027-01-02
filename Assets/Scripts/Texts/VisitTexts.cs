using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What the phone of a guest says about the order.</summary>
	public static class VisitTexts
	{
		public static string What(Visit visit)
		{
			if (visit.Drink == null) return Say.It("Nothing yet");
			var drink = Business.NameOf(visit.Drink);
			return visit.Snack == Snack.Dessert ? Say.It("{0} and a dessert", drink) : visit.Snack == Snack.Sandwich ? Say.It("{0} and a sandwich", drink) : visit.Snack == Snack.Dish ? Say.It("{0} and something hot to eat", drink) : drink;
		}

		public static string How(Visit visit)
		{
			switch (visit.Way)
			{
				case VisitWay.Phone: return Say.It(visit.TakeAway ? "From the phone, to go" : "From the phone, for a table");
				case VisitWay.Table: return Say.It("It comes to your table");
				default: return Say.It(visit.Drink == null ? "In the queue" : visit.TakeAway ? "At the till, to go" : "At the till, for a table");
			}
		}

		/// <summary>One line about this minute.</summary>
		public static string Now(Business business)
		{
			var visit = business.Visit;
			if (visit == null) return "";
			if (business.WaiterComes) return Say.It("The waiter is coming");
			switch (visit.State)
			{
				case VisitState.Seated: return Say.It("You sit at your table");
				case VisitState.Waiting: return visit.Asked ? Say.It("It is your turn") : Say.It("Before you: {0}", business.BeforeVisitor);
				case VisitState.Making: return business.State.Tick < visit.ReadyAt ? Say.It("Ready in {0} min", visit.ReadyAt - business.State.Tick) : Say.It("Late by {0} min", business.State.Tick - visit.ReadyAt);
				case VisitState.Carried: return Say.It("On the way to your table");
				case VisitState.Served: return Say.It(visit.Way == VisitWay.Phone ? "It is ready on the shelf" : "Enjoy it!");
				default: return "";
			}
		}
	}
}

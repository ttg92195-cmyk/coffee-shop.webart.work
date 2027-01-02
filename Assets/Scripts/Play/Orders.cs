using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The buttons of the till besides the drinks, which have their own ids.</summary>
	public static class TillKeys
	{
		public const string PlantMilk = "key-plant-milk", Dessert = "key-dessert", Sandwich = "key-sandwich", Dish = "key-dish", Here = "key-here", ToGo = "key-to-go";

		/// <summary>The common dessert and sandwich have buttons of their own; what the player added has its id.</summary>
		public static string Of(string snackId) => snackId == Business.DessertLine ? Dessert : snackId == Business.SandwichLine ? Sandwich : snackId == Business.DishLine ? Dish : snackId;
		public static bool IsCommon(string snackId) => snackId == Business.DessertLine || snackId == Business.SandwichLine || snackId == Business.DishLine;
	}

	/// <summary>Whoever takes an order, at the till or at a table: hears the guest, enters it and suggests what suits them.</summary>
	public abstract class OrderJob : GuestJob
	{
		JobStep _last;
		Order _order;
		bool _right;

		protected OrderJob(Business business, int seed) : base(business, seed)
		{
			StepDone += step =>
			{
				if (step == null || step != _last) return;
				_last = null;
				string answer = null;
				if (step.Kind == StepKind.Ask && _order.Suits != Snack.None && (_right || Showing)) answer = Texts.It(Business.Suggest(_order.Suits) ? "Yes, please!" : "No, thank you.");
				AfterOrder(_order, answer);
			};
		}

		/// <summary>The order stands: payment, and how it gets to the guest. <paramref name="answer"/> is what they said to the suggestion.</summary>
		protected abstract void AfterOrder(Order order, string answer);

		protected override void OnAnswer(int option, bool right) => _right = right;

		/// <summary>The words of the guest: everything the player has to enter is in them.</summary>
		public static string Words(Order order, bool where, string snack = null)
		{
			var what = Business.NameOf(order.Drink);
			if (order.PlantMilk) what = Texts.It("{0} with plant milk", what);
			if (order.SnackId != null && !TillKeys.IsCommon(order.SnackId)) what = Texts.It("{0} and {1}", what, snack);
			else if (order.Dessert) what = Texts.It("{0} and a dessert", what);
			else if (order.Sandwich) what = Texts.It("{0} and a sandwich", what);
			else if (order.Dish) what = Texts.It("{0} and something hot to eat", what);
			var words = order.Regular != null ? Texts.It("It is me, {0}! {1}, please.", Texts.It(order.Regular.Name), what) : Texts.It("Hello! {0}, please.", what);
			return where ? words + " " + Texts.It(order.WantsToStay ? "I will drink it here." : "To go, please.") : words;
		}

		static string Hint(Order order)
		{
			if (order.Kind == GuestKind.Hurry) return Texts.It("Quickly, please, I am late!");
			return Texts.It(order.Suits == Snack.Dessert ? "Mmm, I would like something sweet..." : order.Suits == Snack.Sandwich ? "I have not eaten anything since the morning." : "That is all, thank you.");
		}

		protected void TakeDown(Order order, Spot spot, int index)
		{
			_order = order;
			_right = false;
			var where = spot == Spot.Till && Business.SellsToGo && Business.Seats > 0;
			var words = Words(order, where, order.SnackId == null ? null : Business.ItemName(order.SnackId));
			var wanted = new List<string> { order.Drink.Id };
			if (order.PlantMilk) wanted.Add(TillKeys.PlantMilk);
			if (order.SnackId != null) wanted.Add(TillKeys.Of(order.SnackId));
			if (where) wanted.Add(order.WantsToStay ? TillKeys.Here : TillKeys.ToGo);
			var enter = Add(StepKind.Enter, spot, Texts.It("Enter the order"));
			enter.Index = index;
			enter.Says = words;
			enter.Wanted = wanted.ToArray();
			enter.Question = new WorkQuestion { Title = Texts.It("New order"), Text = words, Why = Texts.It("The guest said: {0}", words) };
			enter.Tip = Texts.It("Listen first, then press exactly what the guest said.");
			_last = enter;
			if (order.Food != Snack.None || !Business.IsOn(ServiceOption.Suggest)) return;

			var sweet = Texts.It("Would you like a dessert with it?");
			var sandwich = Texts.It("We have fresh sandwiches. Would you like one?");
			var nothing = Texts.It("Thank you! It will be ready in a moment.");
			var why = Texts.It(order.Suits == Snack.Dessert ? "They would like something sweet: offer a dessert." : order.Suits == Snack.Sandwich ? "They are hungry: offer a sandwich." :
				order.Kind == GuestKind.Hurry ? "They are in a hurry: do not hold them up." : "They do not want anything else: just say thank you.");
			var hint = Hint(order);
			var options = order.Suits == Snack.Dessert ? new[] { sweet, sandwich, nothing } : order.Suits == Snack.Sandwich ? new[] { sandwich, sweet, nothing } : new[] { nothing, sweet, sandwich };
			_last = Ask(spot, Texts.It("Suggest what suits the guest"), Texts.It("What do you say?"), hint, why, Item.None, options);
			_last.Index = index;
			_last.Says = hint;
			_last.Opens = true;
			_last.Tip = why;
		}
	}

	/// <summary>Works between the tables and the bar.</summary>
	public sealed class WaiterJob : OrderJob
	{
		int _table;
		public int Table => _table;
		/// <summary>A table where somebody sits; without a scene any.</summary>
		public Func<int> BusyTable;

		public WaiterJob(Business business, int seed) : base(business, seed) { }

		protected override bool Lost => Business.TableOrder == null;

		protected override void Plan()
		{
			var order = Business.TableOrder;
			if (order != null)
			{
				Plan(order);
				return;
			}
			Business.WantsOrder = true;
			Waiting = Texts.It(Business.IsNight ? "Night. The first guests come at 08:00." : "Nobody at the tables needs you now");
		}

		protected override void Plan(Order order)
		{
			var busy = BusyTable?.Invoke() ?? -1;
			_table = busy >= 0 ? busy : (_table + 1 + Random.Next(CleanerJob.Tables - 1)) % CleanerJob.Tables;
			Note = Texts.It("Table {0} calls you", _table + 1);
			Skill = Learning.Find(RoleIds.Waiter, "Table service");
			var listen = Add(StepKind.Wait, Spot.Table, Texts.It("Go to table {0}", _table + 1), Timings.Listen);
			listen.Index = _table;
			listen.Says = Texts.It("Excuse me! Can I order?");
			listen.Tip = Texts.It("Go at once, look at the guest and say hello.");
			TakeDown(order, Spot.Table, _table);
		}

		protected override void AfterOrder(Order order, string answer)
		{
			var bar = Add(StepKind.Do, Spot.Shelf, Texts.It("Take the order from the bar"));
			bar.Says = answer;
			bar.Tip = Texts.It("The bar sees your order at once and puts it on the shelf for orders.");
			if (order.Dessert || order.Sandwich) Add(StepKind.Do, Spot.Display, Texts.It(order.Dessert ? "Take a dessert from the display" : "Take a sandwich from the display"), Item.Coffee).Tip = Texts.It("The display is at the other end of the counter.");
			var bring = Add(StepKind.Do, Spot.Table, Texts.It("Bring it to table {0}", _table + 1), Item.Coffee, ShopSound.Good);
			bring.Index = _table;
			bring.Tip = Texts.It("Put the cup down from the right and say what it is.");
			var pay = order.Card ? Add(StepKind.Wait, Spot.Table, Texts.It("Hold out the card reader"), Timings.Card, Item.None, ShopSound.Good) : Add(StepKind.Do, Spot.Table, Texts.It("Take the money"), Item.None, ShopSound.Coin);
			pay.Index = _table;
			pay.Says = Texts.It("Thank you! Can I pay at once?");
			pay.Tip = Texts.It("The guest pays {0} at the table. Wish them a nice day.", UiKit.Money(order.Amount));
		}
	}
}

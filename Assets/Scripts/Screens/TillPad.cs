using System.Collections.Generic;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The till page of the CRM: a button for everything on the menu, and the receipt that grows with it. The same page is on
	/// the tablet at the till, where it only shows, and large on the screen, where the player presses it. A waiter has it on the phone.
	/// </summary>
	public sealed class TillPad
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;
		RoleJob Job => _game.Play.Job;

		public TillPad(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		/// <summary>What the page depends on: draw it again when this changes.</summary>
		public int Version
		{
			get
			{
				if (Job == null) return 0;
				var version = Job.At * 2 + (Business.MyOrder != null ? 1 : 0);
				// What is entered, not how much: "To go" can take the place of "Here".
				unchecked
				{
					for (var i = 0; i < Job.Entered.Count; i++) version = version * 31 + Job.Entered[i].GetHashCode();
				}
				return version;
			}
		}

		string NameOf(string id)
		{
			switch (id)
			{
				case TillKeys.PlantMilk: return Texts.It("Plant milk");
				case TillKeys.Dessert: return Texts.It("Dessert");
				case TillKeys.Sandwich: return Texts.It("Sandwich");
				case TillKeys.Dish: return Texts.It("Hot dish");
				case TillKeys.Here: return Texts.It("Here");
				case TillKeys.ToGo: return Texts.It("To go");
				default: return Business.ItemName(id);
			}
		}

		double PriceOf(string id)
		{
			switch (id)
			{
				case TillKeys.PlantMilk:
				case TillKeys.Here:
				case TillKeys.ToGo: return 0;
				case TillKeys.Dessert: return Business.PriceNow(CoffeeShop.Business.DessertLine);
				case TillKeys.Sandwich: return Business.PriceNow(CoffeeShop.Business.SandwichLine);
				case TillKeys.Dish: return Business.PriceNow(CoffeeShop.Business.DishLine);
				default: return Business.PriceNow(id);
			}
		}

		/// <summary>What the guest was told, also when the happy hour has ended since.</summary>
		static double PriceIn(Order order, string id) => id == order.Drink.Id ? order.Price : order.SnackId != null && id == TillKeys.Of(order.SnackId) ? order.SnackPrice : 0;

		void Press(string id)
		{
			// One of the two, never both.
			var other = id == TillKeys.Here ? TillKeys.ToGo : id == TillKeys.ToGo ? TillKeys.Here : null;
			if (other != null)
				foreach (var had in new List<string>(Job.Entered))
					if (had == other || had == id) Job.TakeBack(had);
			Job.Enter(id);
		}

		/// <summary>Fills a page of any size. <paramref name="waiter"/> is the narrow one of a phone.</summary>
		public void Draw(RectTransform page, float width, float height, bool waiter, bool pressed)
		{
			var bar = waiter ? 58f : height * 0.105f;
			var letters = Mathf.RoundToInt(bar * 0.46f);
			var header = _kit.Card("Header", page, 0, 0, width, bar, Color.white);
			_kit.Picture(header, "Logo", _kit.Program().Logo, 12, 7, bar - 14);
			_kit.Text(header, waiter ? "Order at the table" : "Till", bar + 8, 0, width * 0.6f, bar, letters, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(header, UiKit.Clock(Business.ClockHours), width * 0.6f, 0, width * 0.4f - 18, bar, letters, CrmLook.Primary, TextAnchor.MiddleRight, true, false);

			var entering = Job?.Step?.Kind == StepKind.Enter;
			var side = waiter ? 0f : width * 0.33f;
			var list = waiter ? 224f : 0f;
			var gap = width * 0.008f + 2f;
			var left = gap * 1.5f;
			var top = bar + gap;
			var room = new Vector2(width - side - left * 2f, height - bar - list - gap * 2f);

			// ---- The menu ----
			var drinks = new List<string>();
			// Drinks first, then the snacks the player added; the common ones stand below.
			foreach (var line in Business.Menu)
				if (line.On && !TillKeys.IsCommon(line.Id)) drinks.Add(line.Id);
			var extras = new List<string> { TillKeys.PlantMilk };
			if (Business.OnMenu(CoffeeShop.Business.DessertLine).On) extras.Add(TillKeys.Dessert);
			if (Business.OnMenu(CoffeeShop.Business.SandwichLine).On) extras.Add(TillKeys.Sandwich);
			if (Business.HasSnack(Snack.Dish)) extras.Add(TillKeys.Dish);
			if (!waiter && Business.SellsToGo && Business.Seats > 0)
			{
				extras.Add(TillKeys.Here);
				extras.Add(TillKeys.ToGo);
			}
			var columns = waiter ? 2 : drinks.Count > 9 ? 4 : 3;
			var rows = Mathf.CeilToInt(drinks.Count / (float)columns);
			var high = (room.y - gap) / (rows + 0.9f) - gap;
			var wide = (room.x + gap) / columns - gap;
			for (var i = 0; i < drinks.Count; i++) Key(page, drinks[i], left + i % columns * (wide + gap), top + i / columns * (high + gap), wide, high, false, entering, pressed);
			wide = (room.x + gap) / extras.Count - gap;
			for (var i = 0; i < extras.Count; i++) Key(page, extras[i], left + i * (wide + gap), top + rows * (high + gap), wide, high * 0.9f, true, entering, pressed);

			// ---- The receipt ----
			var paper = waiter ? _kit.Card("Receipt", page, left, height - list, width - left * 2f, list - gap, Color.white, 0.4f) : _kit.Card("Receipt", page, width - side, top, side - left, height - top - gap, Color.white, 0.4f);
			var size = paper.sizeDelta;
			var lines = Lines(entering, out var total, out var taken);
			var row = waiter ? 30f : Mathf.Min(size.y * 0.105f, 52f);
			var small = Mathf.RoundToInt(row * 0.56f);
			_kit.Text(paper, "Order", 14, 6, size.x - 28, row, small + 2, Palette.Muted, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < lines.Count && i < 5; i++)
			{
				var id = lines[i];
				var y = 6 + row * (i + 1);
				if (pressed) _kit.Button(paper, "X", 8, y + 3, row - 6, row - 6, UiKit.Look.Quiet, () => Job.TakeBack(id), small).name = "Remove " + id;
				_kit.Raw(paper, NameOf(id), pressed ? row + 10 : 14, y, size.x * 0.6f, row, small, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				var price = taken == null ? PriceOf(id) : PriceIn(taken, id);
				if (price > 0) _kit.Text(paper, UiKit.Money(price), size.x * 0.6f, y, size.x * 0.4f - 14, row, small, Palette.Ink, TextAnchor.MiddleRight, false, false);
			}
			var foot = pressed ? waiter ? 60f : 82f : 0f;
			if (waiter)
			{
				_kit.Text(paper, UiKit.Money(total), size.x - 160, size.y - foot - 2, 146, foot - 4, 32, CrmLook.Primary, TextAnchor.MiddleRight, true, false);
				if (pressed) _kit.Button(paper, "To the bar", 8, size.y - foot - 2, size.x - 180, foot - 6, UiKit.Look.Primary, () => Job.ConfirmEntered(), 26).name = "Confirm order";
			}
			else
			{
				_kit.Text(paper, "Total", 14, size.y - foot - row * 1.5f, size.x * 0.5f, row * 1.3f, small + 4, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(paper, UiKit.Money(total), size.x * 0.4f, size.y - foot - row * 1.5f, size.x * 0.6f - 14, row * 1.3f, small + 10, CrmLook.Primary, TextAnchor.MiddleRight, true, false);
				if (pressed) _kit.Button(paper, "Take the order", 10, size.y - foot, size.x - 20, foot - 10, UiKit.Look.Primary, () => Job.ConfirmEntered(), 28).name = "Confirm order";
			}
		}

		void Key(RectTransform page, string id, float x, float y, float width, float height, bool extra, bool entering, bool pressed)
		{
			var on = entering && Contains(id);
			var price = PriceOf(id);
			var name = price > 0 ? NameOf(id) + "\n" + UiKit.Money(price) : NameOf(id);
			var look = on ? UiKit.Look.Primary : extra ? UiKit.Look.Accent : UiKit.Look.Quiet;
			var button = _kit.Button(page, "", x, y, width, height, look, () => Press(id), Mathf.RoundToInt(Mathf.Min(height * 0.31f, 27f)));
			Texts.Raw(button, name);
			button.name = "Key " + id;
			if (!pressed) button.GetComponent<Image>().raycastTarget = false;
		}

		bool Contains(string id)
		{
			foreach (var had in Job.Entered)
				if (had == id) return true;
			return false;
		}

		/// <summary>What is entered now; afterwards what the guest really gets, with whatever they took on advice.</summary>
		List<string> Lines(bool entering, out double total, out Order taken)
		{
			taken = null;
			var lines = new List<string>();
			total = 0;
			var order = Job is CashierJob ? Business.MyOrder : Business.TableOrder;
			if (Job == null || Job.Steps.Count == 0) return lines;
			if (entering || order == null) lines.AddRange(Job.Entered);
			else if (Job.At > 0 && Job.Steps[0].Kind == StepKind.Enter || Job is WaiterJob && Job.At > 1)
			{
				lines.Add(order.Drink.Id);
				if (order.PlantMilk) lines.Add(TillKeys.PlantMilk);
				if (order.SnackId != null) lines.Add(TillKeys.Of(order.SnackId));
				total = order.Amount;
				taken = order;
				return lines;
			}
			foreach (var id in lines) total += PriceOf(id);
			return lines;
		}
	}
}

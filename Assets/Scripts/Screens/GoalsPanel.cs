using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Where the owner wants to go: the goals, the plan against the fact, the money of others, and the second shop.</summary>
	public sealed class GoalsPanel
	{
		static readonly double[] LoanParts = { 0.25, 0.5, 1 };

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		int _part = 1;

		Business Business => _game.Business;

		public GoalsPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public static string Name(string goal)
		{
			switch (goal)
			{
				case GoalIds.FirstProfit: return "A month with a profit";
				case GoalIds.NoDebts: return "No debts";
				case GoalIds.MoneyBack: return "The start money is earned back";
				case GoalIds.Rating: return "Rating 4.5";
				default: return "A second shop";
			}
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			// The goals are of the owner, and the first shop keeps them.
			var first = _game.Company.Shops[0];
			var line = y;
			foreach (var id in GoalIds.All)
			{
				if (!first.HasGoal(id)) continue;
				var day = first.GoalDay(id);
				var dot = UiBuilder.Box("Dot", panel, Vector2.up, Vector2.up, day > 0 ? Palette.Good : Palette.Disabled);
				dot.GetComponent<Image>().sprite = UiShapes.Circle(day > 0);
				UiKit.Place(dot, x + 2, line + 7, 20, 20);
				_kit.Text(panel, Name(id), x + 36, line, 380, 34, 22, day > 0 ? Palette.Good : Palette.Ink, TextAnchor.MiddleLeft, day > 0, false);
				_kit.Text(panel, day > 0 ? first.Written(day) : Progress(first, id), x + 380, line, width - 380, 34, 20, Palette.Muted, TextAnchor.MiddleRight, false, false);
				line += 35;
			}

			Plan(_kit.Card("Plan", panel, x, y + 182, width, 178, Palette.Oat), width);
			Money(_kit.Card("Bank", panel, x, y + 368, width, 126, Palette.Oat), width, rebuild);
			Second(_kit.Card("Second", panel, x, y + 502, width, 112, Palette.Oat), width);
			var shown = (Business.Day, Business.State.Bills.Count, first.State.Goals.Count);
			return () =>
			{
				if (shown != (Business.Day, Business.State.Bills.Count, first.State.Goals.Count)) rebuild();
			};
		}

		static string Progress(Business first, string id)
		{
			var state = first.State;
			switch (id)
			{
				case GoalIds.FirstProfit: return Texts.It("after the first 30 days");
				case GoalIds.NoDebts: return Texts.It("{0} left", UiKit.Money(first.DebtToBank + state.PartnerMoney));
				case GoalIds.MoneyBack: return Texts.It("{0} of {1}", UiKit.Money(Math.Max(0, state.Total.Profit)), UiKit.Money(state.Invested));
				case GoalIds.Rating: return Texts.It("now {0}", state.Rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
				default: return Texts.It("from {0}", UiKit.Money(Company.SecondShopPrice));
			}
		}

		// ---- Plan and fact ----

		void Plan(RectTransform card, float width)
		{
			var business = Business;
			var fact = business.Fact();
			var plan = business.State.Plan ?? business.Estimate();
			var guess = business.State.Total.Served == 0;
			_kit.Text(card, guess ? "Your plan: what do you expect of a day?" : "Plan and fact, a day", 18, 6, 440, 32, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			if (guess) _kit.Text(card, "Plan", 460, 6, 150, 32, 19, Palette.Muted, TextAnchor.MiddleRight, true, false);
			else
			{
				_kit.Text(card, "Plan", 290, 6, 130, 32, 19, Palette.Muted, TextAnchor.MiddleRight, true, false);
				_kit.Text(card, "Fact", 430, 6, 130, 32, 19, Palette.Muted, TextAnchor.MiddleRight, true, false);
				_kit.Button(card, "New plan", width - 154, 8, 138, 32, UiKit.Look.Quiet, () => _game.PlanAgain(), 18);
			}

			void Row(int number, string name, double planned, double real, Func<double, string> show, bool moreIsGood, Action<double> change)
			{
				var top = 42 + number * 32;
				_kit.Text(card, name, 18, top, 280, 32, 20, Palette.Ink, TextAnchor.MiddleLeft, number == 3, false);
				_kit.Text(card, show(planned), guess ? 460 : 290, top, guess ? 150 : 130, 32, 20, Palette.Ink, TextAnchor.MiddleRight, true, false);
				if (!guess && fact != null) _kit.Text(card, show(real), 430, top, 130, 32, 20, real >= planned == moreIsGood || real == planned ? Palette.Good : Palette.Danger, TextAnchor.MiddleRight, true, false);
				if (!guess || change == null) return;
				_kit.Button(card, "-", width - 102, top + 1, 42, 30, UiKit.Look.Quiet, () => change(-1), 20).name = name + " less";
				_kit.Button(card, "+", width - 56, top + 1, 42, 30, UiKit.Look.Quiet, () => change(1), 20).name = name + " more";
			}
			var known = fact ?? plan;
			Row(0, "Guests", plan.Guests, known.Guests, UiKit.Whole, true, step => _game.SetPlan(new OwnerPlan { Guests = plan.Guests + step * 5, Receipt = plan.Receipt, Costs = plan.Costs }));
			Row(1, "Average receipt", plan.Receipt, known.Receipt, UiKit.Money, true, step => _game.SetPlan(new OwnerPlan { Guests = plan.Guests, Receipt = plan.Receipt + step * 5, Costs = plan.Costs }));
			Row(2, "Costs without goods", plan.Costs, known.Costs, UiKit.Money, false, step => _game.SetPlan(new OwnerPlan { Guests = plan.Guests, Receipt = plan.Receipt, Costs = plan.Costs + step * 100 }));
			Row(3, "Guests that pay all costs", Business.BreakEven(plan), Business.BreakEven(known), UiKit.Whole, false, null);
		}

		// ---- The bank and the partner ----

		void Money(RectTransform card, float width, Action rebuild)
		{
			// The bank knows the first shop.
			var first = _game.Company.Shops[0];
			var state = first.State;
			var half = (width - 48f) / 2f;
			var here = !Business.State.Branch;
			if (state.PartnerMoney > 0)
			{
				var price = state.PartnerMoney * Business.PartnerPrice;
				_kit.Text(card, "Your partners", 18, 6, width - 36, 32, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, Texts.It("They gave {0} and get {1}% of the profit of each month.", UiKit.Money(state.PartnerMoney), Math.Round(first.PartOfOthers * 100)), 18, 38, width - 36, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				var pay = _kit.Button(card, "", 18, 74, width - 36, 42, UiKit.Look.Primary, () => _game.BuyOut(), 20);
				pay.name = "Pay the partner out";
				var can = here && state.OpeningPaid && state.Cash >= price;
				Texts.SetState(pay, can, can ? UiKit.Look.Primary : UiKit.Look.Quiet, Texts.It("Pay the partner out  {0}", UiKit.Money(price)));
				return;
			}
			var trust = Texts.It("Trust of the bank {0}%", Math.Round(state.BankTrust * 100));
			_kit.Text(card, trust, 18, 6, width - 36, 32, 19, state.BankTrust < 0.4 ? Palette.Danger : Palette.Muted, TextAnchor.MiddleRight, false, false);
			if (state.Loan != null)
			{
				_kit.Text(card, Texts.It("Loan, {0}% a year", Math.Round(state.Loan.Rate * 100)), 18, 6, 400, 32, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, Texts.It("{0} a month, {1} to pay back.", UiKit.Money(state.Loan.Payment), UiKit.Money(first.DebtToBank)), 18, 38, width - 36, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				var pay = _kit.Button(card, "Pay everything back", 18, 74, width - 36, 42, UiKit.Look.Primary, () => _game.RepayLoan(), 20);
				var can = here && state.OpeningPaid && state.Cash >= first.DebtToBank;
				Texts.SetState(pay, can, can ? UiKit.Look.Primary : UiKit.Look.Quiet, "Pay everything back");
				return;
			}
			_kit.Text(card, "Loan of the bank", 18, 6, 400, 32, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var limit = first.LoanLimit;
			var amount = Math.Floor(limit * LoanParts[_part] / 1000) * 1000;
			var problem = here ? first.WhyNotLoan(amount) : "Ask the bank in your first shop";
			_kit.Text(card, limit > 0 ? Texts.It("Up to {0} for {1} months, {2}% a year.", UiKit.Money(limit), Business.LoanMonths, Math.Round(first.LoanRate * 100)) : Texts.It("The bank looks at a month of sales, and at how you paid before."), 18, 38, width - 36, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			for (var i = 0; i < LoanParts.Length; i++)
			{
				var part = i;
				var button = _kit.Button(card, Math.Round(LoanParts[i] * 100) + "%", 18 + i * (half / 3f), 74, half / 3f - 8f, 42, i == _part ? UiKit.Look.Accent : UiKit.Look.Quiet, () =>
				{
					_part = part;
					rebuild();
				}, 20);
				button.name = "Part " + i;
			}
			var take = _kit.Button(card, "", 30 + half, 74, half, 42, UiKit.Look.Primary, () => _game.TakeLoan(amount), 20);
			take.name = "Take a loan";
			Texts.SetState(take, problem == null, problem == null ? UiKit.Look.Primary : UiKit.Look.Quiet, problem ?? Texts.It("Take {0}", UiKit.Money(amount)));
		}

		// ---- The second shop ----

		void Second(RectTransform card, float width)
		{
			var company = _game.Company;
			if (company.Other == null)
			{
				_kit.Text(card, "A second shop", 18, 6, 400, 32, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, "One account, two teams. You are in one shop, a manager runs the other. Choose the street in Interior, Place.", 18, 38, width - 36, 62, 20, Palette.Ink, TextAnchor.UpperLeft);
				return;
			}
			var other = company.Other;
			_kit.Text(card, Texts.It("The other shop: {0}", Texts.It(other.Location.Name)), 18, 6, width - 36, 32, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var day = other.State.Days.Count > 0 ? other.State.Days[other.State.Days.Count - 1] : new Ledger();
			_kit.Text(card, Texts.It("{0} Yesterday {1}, all time {2}. The money comes once a day.", Texts.It(other.State.Open ? "Open." : "Closed."), UiKit.Signed(day.Profit), UiKit.Signed(other.State.Total.Profit)), 18, 36, width - 36, 28, 19, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Button(card, "Go to the other shop", 18, 66, width - 36, 40, UiKit.Look.Primary, () => _game.GoToOther(), 20);
		}
	}
}

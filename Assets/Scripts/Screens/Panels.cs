using System;
using System.Collections.Generic;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Update;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Fills the open panel. Each place returns what to refresh while it is open; everything else is drawn once per change.</summary>
	public sealed class Panels
	{
		public const float Width = 800f;
		public const float Height = 796f;
		const float Left = 32f;
		const float Inner = Width - Left * 2f;

		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		string _role = RoleIds.Barista;
		bool _sureToStartOver;
		readonly PagePanel _page;
		readonly JournalPanel _journal;
		bool _activities;

		Business Business => _game.Business;

		public Panels(UiKit kit, CoffeeShopGame game, PagePanel page)
		{
			_page = page;
			_kit = kit;
			_game = game;
			_journal = new JournalPanel(kit, game);
		}

		/// <summary>What the software place shows the next time it is drawn.</summary>
		public void ShowActivities(bool on) => _activities = on;

		public Action Fill(GameScreens.Place place, RectTransform panel, Action rebuild)
		{
			if (place != GameScreens.Place.Menu) _sureToStartOver = false;
			switch (place)
			{
				case GameScreens.Place.Work: return Work(panel);
				case GameScreens.Place.Shop: return Shop(panel);
				case GameScreens.Place.Page: return _page.Fill(panel, rebuild);
				case GameScreens.Place.Team: return Team(panel, rebuild);
				case GameScreens.Place.Software: return Software(panel, rebuild);
				case GameScreens.Place.Interior: return Interior(panel);
				case GameScreens.Place.Reports: return Reports(panel);
				default: return Menu(panel, rebuild);
			}
		}

		void Title(RectTransform panel, string title, string text)
		{
			_kit.Text(panel, title, Left, 18, 640, 48, 38, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, text, Left, 66, 660, 34, 23, Palette.Muted, TextAnchor.MiddleLeft, false, false);
		}

		// ---- Work ----

		Action Work(RectTransform panel)
		{
			Title(panel, "Work in the shop yourself", "Choose a role and step behind the counter.");
			var live = new List<Action>();
			for (var i = 0; i < Catalog.Roles.Count; i++)
			{
				var role = Catalog.Roles[i];
				var card = _kit.Card("Work", panel, Left, 112 + i * 83, Inner, 76, Palette.Oat);
				_kit.Text(card, role.Name, 20, 6, 310, 32, 26, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				var learned = Business.LearnedPart(role.Id);
				_kit.Text(card, learned >= 1 ? Say.It("You work alone") : learned > 0 || Business.WasShown(role.Id) ? Say.It("Learned {0}%", Math.Floor(learned * 100)) : Say.It("New for you"), 340, 6, 210, 32, 22, learned >= 1 ? Palette.Good : Palette.Muted, TextAnchor.MiddleRight, true, false);
				_kit.Text(card, Jobs.About(role.Id), 20, 38, 530, 32, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				var button = _kit.Button(card, "Play", Inner - 166, 11, 154, 54, UiKit.Look.Primary, () => _game.StartShift(role.Id), 26);
				button.name = "Play " + role.Id;
				live.Add(() => UiKit.SetState(button, Business.WhyNotWork(role.Id) == null, UiKit.Look.Primary, Business.WhyNotWork(role.Id) == null ? "Play" : "Closed"));
			}
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		// ---- Shop ----

		Action Shop(RectTransform panel)
		{
			var state = Business.State;
			Title(panel, "Shop", "Closing the shop stops the clock: no sales and no costs.");

			var open = _kit.Button(panel, "", Left, 118, Inner, 76, UiKit.Look.Primary, () =>
			{
				if (state.Open) _game.CloseShop();
				else _game.OpenShop();
			}, 30);

			_kit.Text(panel, "Prices", Left, 216, 200, 40, 28, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var third = (Inner - 24f) / 3f;
			for (var i = 0; i < Catalog.PriceNames.Length; i++)
			{
				var level = i;
				_kit.Button(panel, Catalog.PriceNames[i], Left + i * (third + 12f), 262, third, 62, state.PriceLevel == i ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetPriceLevel(level));
			}
			var priceText = new[]
			{
				"12% cheaper: about 18% more people come in.",
				"What people expect to pay here.",
				"15% more expensive: about 20% fewer people come in.",
			};
			_kit.Text(panel, priceText[state.PriceLevel], Left, 330, Inner, 36, 23, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			_kit.Text(panel, "Right now", Left, 388, 300, 40, 28, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var want = Row(panel, "Customers who want to come, a day", 432);
			var can = Row(panel, "Customers the team can serve, an hour", 474);
			var wages = Row(panel, "Wages, a day", 516);
			var fixedCosts = Row(panel, "Rent, wages and software, a day", 558);

			var tip = _kit.Card("Tip", panel, Left, 624, Inner, 140, Palette.Oat);
			_kit.Text(tip, "What to do next", 24, 10, 600, 38, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var advice = _kit.Text(tip, "", 24, 46, Inner - 48, 86, 25, Palette.Ink, TextAnchor.UpperLeft);

			return () =>
			{
				if (state.Open) UiKit.SetState(open, true, UiKit.Look.Danger, "Close the shop");
				else UiKit.SetState(open, Business.CanOpen, UiKit.Look.Primary, Business.CanOpen ? "Open the shop" : Business.CurrentInterior == null ? "Choose an interior first" : "Buy the till system first");
				UiBuilder.SetText(want, Say.It("about {0}", UiKit.Whole(Business.CustomersPerDay)));
				UiBuilder.SetText(can, Say.It("about {0}", UiKit.Whole(Business.ServedPerHour)));
				UiBuilder.SetText(wages, UiKit.Money(Business.WagesPerDay));
				UiBuilder.SetText(fixedCosts, UiKit.Money(Business.FixedCostsPerDay));
				UiBuilder.SetText(advice, Say.It(Advice(Business)));
			};
		}

		Text Row(RectTransform panel, string name, float y, bool bold = false)
		{
			_kit.Text(panel, name, Left, y, 520, 40, 25, Palette.Ink, TextAnchor.MiddleLeft, bold, false);
			return _kit.Text(panel, "", Left + 480, y, Inner - 480, 40, 25, Palette.Ink, TextAnchor.MiddleRight, true, false);
		}

		/// <summary>The most useful next step, worked out from the numbers the player can see too.</summary>
		public static string Advice(Business business)
		{
			var state = business.State;
			if (business.CurrentInterior == null) return "Choose an interior. Guests need somewhere to sit.";
			if (!business.HasSoftware(SoftwareIds.Pos)) return "Buy the till system. Without it you cannot take payments.";
			if (!state.Open) return state.Cash < 0 ? "Let some people go before you open again. Working alone always pays the rent." : "Everything is ready. Open the door!";
			var last = state.Days.Count > 0 ? state.Days[state.Days.Count - 1] : null;
			// The busiest hour brings about 1.6 times the average.
			var rush = business.CustomersPerDay / Business.OpenHours * 1.6;
			if (state.Team.Count >= Business.BigTeam && business.Count(RoleIds.Manager) == 0) return "The team is big now and gets in its own way. A manager would plan the shifts.";
			if (rush > business.ServedPerHour * 1.1 || (last != null && last.Lost > last.Arrived * 0.08))
			{
				if (business.Count(RoleIds.Barista) == 0) return "People leave because the queue is slow. Hire a barista.";
				if (business.Count(RoleIds.Cashier) == 0) return "You cannot take orders fast enough yourself. Hire a cashier.";
				if (business.Count(RoleIds.Barista) < Catalog.Role(RoleIds.Barista).Limit) return "The rush hour is too much for the team. Hire one more barista.";
				if (business.Count(RoleIds.Cashier) < Catalog.Role(RoleIds.Cashier).Limit) return "The till is the slow part. Hire a second cashier.";
				return "The team works at its limit. Higher prices would bring fewer people, but more money.";
			}
			var trouble = business.Troublemaker();
			if (trouble != null) return Say.It("Guests complain about one person: {0}. Talk to them, or find somebody else.", Say.It(trouble.Name));
			var blind = business.BlindSpot(out var missing);
			if (missing > 300 && business.WhyNotBuySoftware(blind.Id) == null) return Say.It("{0} disappeared and no program knows why. This one would record it: {1}.", UiKit.Money(missing), Say.It(blind.Name));
			if (state.Cleanliness < 0.5) return "The shop is dirty and the rating suffers. Hire a cleaner.";
			if (last != null && last.Profit < 0) return "You lost money yesterday. Do you need everybody on the team already?";
			if (business.Count(RoleIds.PastryCook) == 0 && state.Cash > 15000 && business.CustomersPerDay > 110) return "Many guests, no cakes of your own. A pastry cook would pay off.";
			if (business.Count(RoleIds.Marketing) == 0 && state.Cash > 15000) return "The team has time for more guests. A marketing specialist would bring them.";
			foreach (var software in Catalog.SoftwareList)
				if (business.WhyNotBuySoftware(software.Id) == null && state.Cash > software.Price * 2.5) return Say.It("You can afford more software. Have a look at: {0}.", Say.It(software.Name));
			foreach (var interior in Catalog.Interiors)
				if (!state.OwnedInteriors.Contains(interior.Id) && state.Cash > interior.Price * 1.3 && interior.Appeal > business.CurrentInterior.Appeal) return Say.It("Time for a nicer place? {0} has {1} seats.", Say.It(interior.Name), interior.Seats);
			return "Everything runs well. Save up for the next step.";
		}

		// ---- Team ----

		Action Team(RectTransform panel, Action rebuild)
		{
			Title(panel, "Team", "While a place is empty, you do that work yourself.");
			for (var i = 0; i < Catalog.Roles.Count; i++)
			{
				var role = Catalog.Roles[i];
				var button = _kit.Button(panel, Say.It(role.Name) + "\n" + Say.It("{0} of {1}", Business.Count(role.Id), role.Limit), Left, 116 + i * 82, 236, 74, role.Id == _role ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_role = role.Id;
					rebuild();
				}, 21);
				button.name = "Role " + role.Id;
			}

			var chosen = Catalog.Role(_role);
			const float x = Left + 260f;
			const float width = Inner - 260f;
			var play = _kit.Button(panel, "Play", x + width - 128, 110, 128, 46, UiKit.Look.Accent, () => _game.StartShift(chosen.Id), 24);
			play.name = "Play as " + chosen.Id;
			_kit.Text(panel, chosen.Name, x, 112, width - 140, 42, 32, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, chosen.Duty, x, 156, width, 62, 23, Palette.Ink, TextAnchor.UpperLeft);
			_kit.Text(panel, chosen.Effect, x, 222, width, 60, 23, Palette.Good, TextAnchor.UpperLeft, true);
			_kit.Text(panel, Say.It("Learns: {0}", Say.It(chosen.Subjects)), x, 282, width, 32, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var y = 324f;
			var live = new List<Action>();
			var hired = Business.State.Team.FindAll(e => e.RoleId == _role);
			if (hired.Count > 0)
			{
				_kit.Text(panel, "Works here", x, y, width, 34, 23, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				y += 38f;
				foreach (var employee in hired)
				{
					var card = Person(panel, employee, x, y, width, 74f, true);
					var talk = _kit.Button(card, "Talk", width - 218, 15, 100, 44, UiKit.Look.Quiet, () => _game.Talk(employee.Id), 20);
					talk.name = "Talk " + employee.Id;
					live.Add(() => UiKit.SetState(talk, Business.TalkHelps(employee), Business.IsIdle(employee) ? UiKit.Look.Accent : UiKit.Look.Quiet, Business.TalkHelps(employee) ? "Talk" : "Talked"));
					_kit.Button(card, "Let go", width - 110, 15, 100, 44, UiKit.Look.Quiet, () => _game.LetGo(employee.Id), 20);
					y += 80f;
				}
				y += 6f;
			}

			live.Add(() => UiKit.SetState(play, Business.WhyNotWork(chosen.Id) == null, UiKit.Look.Accent, "Play"));
			if (hired.Count < chosen.Limit)
			{
				_kit.Text(panel, "Looking for a job today", x, y, width, 34, 23, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				y += 38f;
				foreach (var candidate in Business.Candidates(_role))
				{
					var card = Person(panel, candidate, x, y, width, 66f, false);
					var button = _kit.Button(card, "Hire", width - 138, 8, 128, 50, UiKit.Look.Primary, () => _game.Hire(candidate), 25);
					button.name = "Hire " + candidate.Id;
					live.Add(() => UiKit.SetState(button, Business.WhyNotHire(candidate.RoleId) == null, UiKit.Look.Primary, "Hire"));
					y += 72f;
				}
			}
			var day = Business.Day;
			return () =>
			{
				// Tomorrow other people look for a job.
				if (Business.Day != day) rebuild();
				else foreach (var action in live) action();
			};
		}

		RectTransform Person(RectTransform panel, Employee person, float x, float y, float width, float height, bool hired)
		{
			var card = _kit.Card("Person", panel, x, y, width, height, Palette.Oat);
			_kit.Text(card, person.Name, 18, height / 2 - 28, 126, 30, 24, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, Say.It("{0} a day", UiKit.Money(person.DayWage)), 18, height / 2 - 1, 126, 28, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Text(card, Say.It("Skill {0}%", Math.Round(person.Skill * 100)), 150, hired ? height / 2 - 28 : height / 2 - 17, hired ? 106 : 170, hired ? 30 : 34, hired ? 20 : 23, person.Skill >= 1.05 ? Palette.Good : person.Skill < 0.9 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, true, false);
			if (!hired) return card;
			var score = Business.State.Reviews.ScoreOf(person.Id);
			_kit.Text(card, Business.IsIdle(person) ? Say.It("On the phone") : score.Count == 0 ? Say.It("No reviews") : Say.It("Reviews: +{0} -{1}", score.Good, score.Bad), 150, height / 2 - 1, 106, 28, 19, Business.IsIdle(person) || score.Bad > score.Good ? Palette.Danger : Palette.Muted, TextAnchor.MiddleLeft, true, false);
			return card;
		}

		// ---- Software ----

		Action Software(RectTransform panel, Action rebuild)
		{
			Title(panel, "Software", _activities ? "What your programs recorded. Failures are red." : "Paid once, then a small fee every day.");
			const float half = (Inner - 8f) / 2f;
			var unseen = Business.State.Journal.UnseenFailures;
			void Tab(bool activities)
			{
				_activities = activities;
				rebuild();
			}
			_kit.Button(panel, "Programs", Left, 108, half, 50, _activities ? UiKit.Look.Quiet : UiKit.Look.Primary, () => Tab(false), 24).name = "Programs";
			_kit.Button(panel, unseen > 0 && !_activities ? Say.It("Activities ({0} new)", unseen) : Say.It("Activities"), Left + half + 8, 108, half, 50, _activities ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Tab(true), 24).name = "Activities";
			if (_activities) return _journal.Fill(panel, Left, 168, Inner, Height - 168 - 20, rebuild);
			var live = new List<Action>();
			for (var i = 0; i < Catalog.SoftwareList.Count; i++)
			{
				var software = Catalog.SoftwareList[i];
				var card = _kit.Card("Software " + software.Id, panel, Left, 168 + i * 103, Inner, 97, Palette.Oat);
				_kit.Text(card, software.Name, 22, 3, 300, 34, 26, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, Say.It("{0} a day", UiKit.Money(software.DayFee)), 330, 3, 180, 34, 21, Palette.Muted, TextAnchor.MiddleRight, false, false);
				_kit.Text(card, software.Does, 22, 35, 520, 30, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, software.Effect, 22, 63, 520, 30, 21, Palette.Good, TextAnchor.MiddleLeft, true, false);
				var owned = Business.HasSoftware(software.Id);
				var button = _kit.Button(card, "", Inner - 188, 19, 170, 58, UiKit.Look.Primary, () =>
				{
					if (owned) _game.CancelSoftware(software.Id);
					else _game.BuySoftware(software.Id);
				}, 23);
				button.name = "Buy " + software.Id;
				live.Add(() =>
				{
					if (owned) UiKit.SetState(button, !software.Required, UiKit.Look.Quiet, software.Required ? "Installed" : "Cancel");
					else Offer(button, Business.WhyNotBuySoftware(software.Id), software.Price);
				});
			}
			return () => { foreach (var action in live) action(); };
		}

		static void Offer(Button button, string problem, int price)
		{
			// The price stays readable when there is not enough money; other reasons say what to do.
			var text = problem == null || problem == "Not enough money" ? UiKit.Money(price) : problem == "Buy the till system first" ? "Till first" : problem == "Choose an interior first" ? "Interior first" : problem;
			UiKit.SetState(button, problem == null, UiKit.Look.Primary, text);
		}

		// ---- Interior ----

		Action Interior(RectTransform panel)
		{
			Title(panel, "Interior", "What you bought stays yours: change it whenever you like.");
			var live = new List<Action>();
			for (var i = 0; i < Catalog.Interiors.Count; i++)
			{
				var interior = Catalog.Interiors[i];
				var card = _kit.Card("Interior " + interior.Id, panel, Left, 116 + i * 220, Inner, 206, Palette.Oat);
				var colours = Swatches(interior.Id);
				for (var c = 0; c < colours.Length; c++) _kit.Card("Colour", card, 24, 24 + c * 41, 96, 35, colours[c], 0.45f);
				_kit.Text(card, interior.Name, 146, 16, 380, 44, 32, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, interior.Look, 146, 62, 380, 66, 23, Palette.Ink, TextAnchor.UpperLeft);
				var appeal = Math.Round((interior.Appeal - 1) * 100);
				_kit.Text(card, appeal > 0 ? Say.It("{0} seats, {1}% more guests", interior.Seats, appeal) : Say.It("{0} seats, a good start", interior.Seats), 146, 140, 380, 40, 24, Palette.Good, TextAnchor.MiddleLeft, true, false);
				var button = _kit.Button(card, "", Inner - 198, 66, 176, 74, UiKit.Look.Primary, () => _game.UseInterior(interior.Id), 26);
				button.name = "Use " + interior.Id;
				live.Add(() =>
				{
					if (Business.State.InteriorId == interior.Id) UiKit.SetState(button, false, UiKit.Look.Quiet, "In use");
					else if (Business.State.OwnedInteriors.Contains(interior.Id)) UiKit.SetState(button, true, UiKit.Look.Accent, "Use this");
					else Offer(button, Business.WhyNotBuyInterior(interior.Id), interior.Price);
				});
			}
			return () => { foreach (var action in live) action(); };
		}

		static Color[] Swatches(string id)
		{
			switch (id)
			{
				case InteriorIds.Loft: return InteriorLook.Loft.Swatches;
				case InteriorIds.Garden: return InteriorLook.Garden.Swatches;
				default: return InteriorLook.Cozy.Swatches;
			}
		}

		// ---- Reports ----

		Action Reports(RectTransform panel)
		{
			Title(panel, "Reports", "Where the money comes from and where it goes.");
			var names = new[] { "Served", "Left without coffee", "Sales", "Ingredients", "Wages", "Rent", "Software", "Taxes and fines", "Failures and theft", "Profit" };
			var heads = new[] { "Today", "Yesterday", "All time" };
			var cells = new Text[names.Length, heads.Length];
			for (var c = 0; c < heads.Length; c++) _kit.Text(panel, heads[c], 292 + c * 158, 112, 148, 36, 23, Palette.Muted, TextAnchor.MiddleRight, true, false);
			for (var r = 0; r < names.Length; r++)
			{
				var y = 150 + r * 37;
				var last = r == names.Length - 1;
				if (r % 2 == 0) _kit.Card("Stripe", panel, Left - 10, y, Inner + 20, 37, Palette.Oat, 0.4f);
				_kit.Text(panel, names[r], Left, y, 260, 37, 24, Palette.Ink, TextAnchor.MiddleLeft, last, false);
				for (var c = 0; c < heads.Length; c++) cells[r, c] = _kit.Text(panel, "", 292 + c * 158, y, 148, 37, 24, Palette.Ink, TextAnchor.MiddleRight, last, false);
			}

			_kit.Text(panel, "Profit of the last days", Left, 528, 400, 38, 25, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var note = _kit.Text(panel, "", Left, 528, Inner, 38, 21, Palette.Muted, TextAnchor.MiddleRight, false, false);
			var chart = _kit.Card("Chart", panel, Left, 570, Inner, 194, Palette.Oat);
			var bars = new List<RectTransform>();
			var drawn = -1L;

			return () =>
			{
				var state = Business.State;
				var days = state.Days;
				Column(cells, 0, state.Today);
				Column(cells, 1, days.Count > 0 ? days[days.Count - 1] : new Ledger());
				Column(cells, 2, state.Total);
				if (drawn == Business.Day) return;
				drawn = Business.Day;
				foreach (var bar in bars) UnityEngine.Object.Destroy(bar.gameObject);
				bars.Clear();
				Chart(chart, bars, days, note);
			};
		}

		static void Column(Text[,] cells, int c, Ledger ledger)
		{
			var values = new[] { ledger.Sales, -ledger.Ingredients, -ledger.Wages, -ledger.Rent, -ledger.Software, -ledger.Taxes, -ledger.Losses, ledger.Profit };
			UiBuilder.SetText(cells[0, c], UiKit.Whole(ledger.Served));
			UiBuilder.SetText(cells[1, c], UiKit.Whole(ledger.Lost));
			for (var i = 0; i < values.Length; i++) UiBuilder.SetText(cells[i + 2, c], UiKit.Money(values[i]));
			cells[8, c].color = ledger.Losses > 0.5 ? Palette.Danger : Palette.Ink;
			cells[9, c].color = ledger.Profit < -0.5 ? Palette.Danger : Palette.Good;
		}

		void Chart(RectTransform chart, List<RectTransform> bars, List<Ledger> days, Text note)
		{
			const int most = 20;
			const float height = 194f;
			const float edge = 18f;
			var first = Math.Max(0, days.Count - most);
			if (days.Count == 0)
			{
				note.text = Say.It("The first bar appears when the first day ends.");
				return;
			}
			double top = 1, bottom = 0;
			for (var i = first; i < days.Count; i++)
			{
				top = Math.Max(top, days[i].Profit);
				bottom = Math.Min(bottom, days[i].Profit);
			}
			note.text = Say.It("Best day {0}", UiKit.Money(top));
			var scale = (height - edge * 2) / (top - bottom);
			var zero = edge + (float)(top * scale);
			var step = (Inner - edge * 2) / most;
			for (var i = first; i < days.Count; i++)
			{
				var profit = days[i].Profit;
				var size = Mathf.Max(3f, (float)(Math.Abs(profit) * scale));
				bars.Add(_kit.Card("Bar", chart, edge + (i - first) * step, profit >= 0 ? zero - size : zero, step - 8f, size, profit >= 0 ? Palette.Good : Palette.Danger, 0.2f));
			}
			bars.Add(_kit.Card("Zero", chart, edge, zero - 1f, Inner - edge * 2, 2f, Palette.Muted, 0.05f));
		}

		// ---- Menu ----

		Action Menu(RectTransform panel, Action rebuild)
		{
			Title(panel, "Menu", Say.It("Coffee Shop Business Simulator {0}", Application.version));
			_kit.Button(panel, Say.It("Language: {0}", LanguageName(Say.Language)), Left, 124, Inner, 72, UiKit.Look.Quiet, () => _game.ChooseLanguage(Say.Language == Language.English ? Language.Myanmar : Say.Language == Language.Myanmar ? Language.Ukrainian : Language.English));
			_kit.Button(panel, _game.Sounds.Muted ? "Sound: off" : "Sound: on", Left, 210, Inner, 72, UiKit.Look.Quiet, () =>
			{
				_game.Sounds.Mute(!_game.Sounds.Muted);
				rebuild();
			});
			_kit.Button(panel, "Website", Left, 296, Inner, 72, UiKit.Look.Quiet, () => Application.OpenURL(CoffeeShopGame.Website));
			var update = _kit.Button(panel, "", Left, 382, Inner, 72, UiKit.Look.Quiet, () =>
			{
				if (_game.Updater.Available)
				{
					_game.Save();
					_game.Updater.Install();
				}
				else _game.Updater.Check();
			});
			_kit.Button(panel, _sureToStartOver ? "Yes, delete my business and start over" : "Start over", Left, 468, Inner, 72, _sureToStartOver ? UiKit.Look.Danger : UiKit.Look.Quiet, () =>
			{
				if (_sureToStartOver)
				{
					_sureToStartOver = false;
					_game.StartOver();
					return;
				}
				_sureToStartOver = true;
				rebuild();
			});
			if (!Application.isMobilePlatform) _kit.Button(panel, "Save and quit", Left, 554, Inner, 72, UiKit.Look.Primary, () =>
			{
				_game.Save();
				UiShapes.Quit();
			});
			_kit.Text(panel, "Move: W A S D, or drag. Zoom: mouse wheel, or pinch.\nThe business keeps running while the game is closed.\nRoles come from EduDB: edudb.webart.work", Left, 650, Inner, 120, 23, Palette.Muted, TextAnchor.UpperLeft);
			return () => UiKit.SetState(update, _game.Updater.State != UpdateState.Checking && _game.Updater.State != UpdateState.Downloading, _game.Updater.Available ? UiKit.Look.Accent : UiKit.Look.Quiet, UpdateText(_game.Updater));
		}

		static string UpdateText(AutoUpdater updater)
		{
			switch (updater.State)
			{
				case UpdateState.Checking: return "Looking for updates";
				case UpdateState.Available: return Say.It("Update to {0}", updater.Latest.tag_name);
				case UpdateState.Downloading: return Say.It("Downloading {0}%", Mathf.RoundToInt(updater.Progress * 100f));
				case UpdateState.Installing: return "Installing";
				case UpdateState.UpToDate: return "You have the newest version";
				case UpdateState.Failed: return "Could not check for updates: try again";
				default: return "Check for updates";
			}
		}

		/// <summary>The name of the language, written in the language itself: English, Myanmar in Myanmar, Ukrainian in Ukrainian.</summary>
		static string LanguageName(Language language) =>
				language == Language.Myanmar ? "မြန်မာ" : language == Language.Ukrainian ? "Українська" : "English";
	}
}

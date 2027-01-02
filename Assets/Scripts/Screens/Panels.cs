using ITKamianets.Engine.Business;
using System.Collections.Generic;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Update;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Fills the open panel. Each place returns what to refresh while it is open; everything else is drawn once per change.</summary>
	public sealed class Panels
	{
		public const float Width = 800f;
		public const float Height = 796f;
		const float Left = 32f;
		const float Inner = Width - Left * 2f;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		bool _sureToStartOver;
		readonly PagePanel _page;
		readonly JournalPanel _journal;
		readonly StockPanel _stock;
		readonly RecipesPanel _recipes;
		readonly TeamPanel _team;
		readonly MenuPanel _menu;
		/// <summary>The open tab of the shop: doors, menu.</summary>
		int _shop;
		readonly ReceiptsPanel _receipts;
		readonly BillsPanel _bills;
		/// <summary>The open tab of the reports: money, receipts, bills, goals.</summary>
		int _report;
		readonly GoalsPanel _goals;
		readonly PlacePanel _place;
		readonly EquipmentPanel _equipment;
		readonly RoomPanel _rooms;
		readonly ServicePanel _service;
		readonly BrandPanel _brand;
		readonly InvestorsPanel _investors;
		readonly PostsPanel _posts;
		readonly DashboardPanel _dashboard;
		/// <summary>The open tab of the interior: the program for rooms, interior, place, equipment.</summary>
		int _interior;
		/// <summary>The open tab of the CRM: the program, and who works with it.</summary>
		int _software;
		readonly SoftwareShelf _shelf;
		/// <summary>The CRM whose plans are shown; null for the one of the shop.</summary>
		CrmSoftware _shown;

		public const int InvestorsTab = 4;
		public void ShowReport(int tab) => _report = tab;
		public void ShowHiring(string roleId) => _team.ShowHiring(roleId);
		/// <summary>Whose device it is; null for a panel on none.</summary>
		public string Holder;
		/// <summary>Goes to another panel.</summary>
		public Action<GameScreens.Place> Go;

		Business Business => _game.Business;

		public Panels(MmKit kit, CoffeeShopGame game, PagePanel page)
		{
			_page = page;
			_kit = kit;
			_shelf = new SoftwareShelf(kit);
			_game = game;
			_journal = new JournalPanel(kit, game);
			_stock = new StockPanel(kit, game);
			_recipes = new RecipesPanel(kit, game);
			_team = new TeamPanel(kit, game);
			_menu = new MenuPanel(kit, game);
			_receipts = new ReceiptsPanel(kit, game);
			_bills = new BillsPanel(kit, game);
			_goals = new GoalsPanel(kit, game);
			_place = new PlacePanel(kit, game);
			_equipment = new EquipmentPanel(kit, game);
			_rooms = new RoomPanel(kit, game);
			_service = new ServicePanel(kit, game);
			_brand = new BrandPanel(kit, game);
			_investors = new InvestorsPanel(kit, game);
			_posts = new PostsPanel(kit, game);
			_dashboard = new DashboardPanel(kit, game);
		}

		public Action Fill(GameScreens.Place place, RectTransform panel, Action rebuild)
		{
			if (place != GameScreens.Place.Menu) _sureToStartOver = false;
			if (place != GameScreens.Place.Software) _shown = null;
			if (_kit.IsCrm)
			{
				// The program may have a page of its own.
				var own = new CrmPage { Kit = _kit, Game = _game, Panel = panel, Area = new Rect(Vector2.zero, panel.sizeDelta), RoleId = Holder, Rebuild = rebuild };
				if (Business.Program.Page(place, own)) return own.Live;
			}
			switch (place)
			{
				case GameScreens.Place.Work: return Work(panel);
				case GameScreens.Place.Dashboard:
					Title(panel, "Dashboard", BrandView.NameOf(Business) + ", " + Business.Written(Business.Day));
					var owner = Holder == RoleIds.Owner;
					return _dashboard.Fill(panel, Left, 112, Inner, owner, rebuild, () => Go?.Invoke(GameScreens.Place.Stock));
				case GameScreens.Place.Shop: return Shop(panel, rebuild);
				case GameScreens.Place.Shifts: return Shifts(panel);
				case GameScreens.Place.Stock:
					Title(panel, "Stock", _stock.About());
					var margin = panel.sizeDelta.x < Width ? 20f : Left;
					return _stock.Fill(panel, margin, 112, panel.sizeDelta.x - margin * 2f, rebuild);
				case GameScreens.Place.Recipes:
					Title(panel, "Recipes", "What goes into each of them.");
					return _recipes.Fill(panel, 20, 112, panel.sizeDelta.x - 40, Holder);
				case GameScreens.Place.Page: return _page.Fill(panel, rebuild);
				case GameScreens.Place.Team: return _team.Fill(panel, rebuild);
				case GameScreens.Place.Software: return Software(panel, rebuild);
				case GameScreens.Place.Interior: return Interior(panel, rebuild);
				case GameScreens.Place.Reports: return Reports(panel, rebuild);
				case GameScreens.Place.Alerts: return Alerts(panel, rebuild);
				case GameScreens.Place.Visit: return Business.Visit != null ? Order(panel) : Visited(panel);
				case GameScreens.Place.Brand:
					Title(panel, "Brand", "Nobody comes to a shop they have never heard of.");
					// The phone of the marketing specialist is narrow.
					var edge = panel.sizeDelta.x < Width ? 20f : Left;
					return _brand.Fill(panel, edge, 108, panel.sizeDelta.x - edge * 2f, rebuild);
				case GameScreens.Place.Posts:
					Title(panel, "Posts", "What goes online in the next days, at 10:00.");
					var side = panel.sizeDelta.x < Width ? 20f : Left;
					return _posts.Fill(panel, side, 112, panel.sizeDelta.x - side * 2f, rebuild);
				case GameScreens.Place.Service: return _service.Fill(panel, rebuild);
				default: return Menu(panel, rebuild);
			}
		}

		void Title(RectTransform panel, string title, string text)
		{
			if (_kit.IsCrm)
			{
				// Only a panel without a device has a cross to close on the right.
				var phone = panel.sizeDelta.x < Width;
				CrmLook.Header(_kit, panel, panel.sizeDelta.x, phone ? 20f : Left, title, Texts.It(text), Holder == null ? null : Catalog.PersonName(Holder), phone ? 20f : Holder != null ? Left : 84f);
				return;
			}
			_kit.Text(panel, title, Left, 18, 640, 48, 38, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, text, Left, 66, Mathf.Min(660f, panel.sizeDelta.x - Left * 2f), 34, 23, Palette.Muted, TextAnchor.MiddleLeft, false, false);
		}

		// ---- Work ----

		/// <summary>Opens the tablet of a role from above, without walking.</summary>
		public Action<string> DeviceAsked;

		Action Work(RectTransform panel)
		{
			Title(panel, "Be anybody in your shop", "Work in a role, walk around as the owner, or come as a guest.");
			var live = new List<Action>();
			var y = 108f;
			foreach (var role in Catalog.Visitors) Person(panel, role, ref y, live);
			y += 5f;
			foreach (var role in Catalog.Roles) Person(panel, role, ref y, live);
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		static readonly float RoleStep = Mathf.Min(61f, (Height - 113f - 8f) / (Catalog.Visitors.Count + Catalog.Roles.Count));

		void Person(RectTransform panel, Role role, ref float y, List<Action> live)
		{
			var visitor = Catalog.IsVisitor(role.Id);
			var card = _kit.Card("Work", panel, Left, y, Inner, RoleStep - 4f, Palette.Oat);
			y += RoleStep;
			var tablet = RoleDevices.HasAlerts(role.Id);
			var room = Inner - 20f - 290f;
			_kit.Text(card, role.Name, 20, 2, visitor ? room : 300, 28, 24, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			if (!visitor)
			{
				var learned = Business.LearnedPart(role.Id);
				_kit.Text(card, learned >= 1 ? Texts.It("You work alone") : learned > 0 || Business.WasShown(role.Id) ? Texts.It("Learned {0}%", Math.Floor(learned * 100)) : Texts.It("New for you"), room - 190, 2, 200, 28, 20, learned >= 1 ? Palette.Good : Palette.Muted, TextAnchor.MiddleRight, true, false);
			}
			_kit.Text(card, Jobs.About(role.Id), 20, 29, room, 25, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			var button = _kit.Button(card, "Play", Inner - 132, 6, 122, 45, UiKit.Look.Primary, () => _game.StartShift(role.Id), 24);
			button.name = "Play " + role.Id;
			live.Add(() => Texts.SetState(button, Business.WhyNotWork(role.Id) == null, UiKit.Look.Primary, Business.WhyNotWork(role.Id) == null ? visitor ? "Go in" : "Play" : "Closed"));
			var open = _kit.Button(card, tablet ? "Tablet" : "Phone", Inner - 276, 6, 136, 45, UiKit.Look.Accent, () => DeviceAsked?.Invoke(role.Id), 22);
			open.name = (tablet ? "Tablet " : "Phone ") + role.Id;
			if (!tablet)
			{
				Texts.SetState(open, true, UiKit.Look.Quiet, "Phone");
				return;
			}
			live.Add(() => Texts.SetState(open, true, NeedsLook(Business, role.Id) ? UiKit.Look.Danger : UiKit.Look.Accent, NeedsLook(Business, role.Id) ? "Tablet (!)" : "Tablet"));
		}

		/// <summary>Something on the tablet of the manager or the owner waits for an answer.</summary>
		public static bool NeedsLook(Business business, string roleId) =>
			business.State.Journal.UnseenFailures > 0 || business.SomethingRunsOut || roleId == RoleIds.Owner && business.HasLateBill;

		// ---- Shifts ----

		/// <summary>Who is at work, on the tablet of the owner, and the owner can stand in for everybody.</summary>
		Action Shifts(RectTransform panel)
		{
			Title(panel, "Shifts", "Who works now. The owner can take over any work.");
			var live = new List<Action>();
			var step = Mathf.Min(61f, (Height - 112f - 12f) / Catalog.Roles.Count);
			for (var i = 0; i < Catalog.Roles.Count; i++)
			{
				var role = Catalog.Roles[i];
				var card = _kit.Card("Shift", panel, Left, 112f + i * step, Inner, step - 4f, Palette.Oat);
				var room = Inner - 20f - 220f;
				_kit.Text(card, role.Name, 20, 2, room, 28, 24, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				var now = _kit.Text(card, "", 20, 29, room, 25, 19, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				bool Mine() => _game.Play.Playing && _game.Play.AsOwner && _game.Play.RoleId == role.Id;
				var button = _kit.Button(card, "Take over", Inner - 204, 6, 194, 45, UiKit.Look.Primary, () =>
				{
					if (Mine()) _game.FinishWork();
					else _game.TakeOver(role.Id);
				}, 22);
				button.name = "TakeOver-" + role.Id;
				live.Add(() =>
				{
					var (mine, problem, here) = (Mine(), Business.WhyNotWork(role.Id), Business.Here(role.Id));
					UiBuilder.SetText(now, mine ? Texts.It("You do this work now") : problem != null ? Texts.It(problem) : here > 0 ? Texts.It("At work now: {0}", here) : Texts.It("Nobody is at work"));
					Texts.SetState(button, mine || problem == null, mine ? UiKit.Look.Danger : UiKit.Look.Primary, mine ? "Finish" : "Take over");
				});
			}
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		// ---- Alerts ----

		Action Alerts(RectTransform panel, Action rebuild)
		{
			Title(panel, "Alerts", Texts.It("What {0} recorded. Failures are red.", Business.Program.Name));
			return _journal.Fill(panel, Left, 112, Inner, Height - 112 - 20, rebuild);
		}

		// ---- The visit of a guest ----

		public static string Remembers(string reason)
		{
			switch (reason)
			{
				case ReasonIds.Quick: return "Quick service";
				case ReasonIds.Wait: return "The waiting";
				case ReasonIds.GoodCoffee: return "The good coffee";
				case ReasonIds.BadCoffee: return "The bad coffee";
				case ReasonIds.Clean: return "How clean it is";
				case ReasonIds.Dirty: return "The dirt";
				case ReasonIds.Cozy: return "The nice room";
				case ReasonIds.SoldOut: return "The drink was sold out";
				default: return "The plain room";
			}
		}

		/// <summary>The last visit of the player; the phone of a guest shows it.</summary>
		public Visit LastVisit;

		/// <summary>While the guest still waits: what is ordered, when it is ready, and the button for the waiter.</summary>
		Action Order(RectTransform panel)
		{
			var visit = Business.Visit;
			var wide = panel.sizeDelta.x - Left * 2f;
			Title(panel, "Your order", "It is made at the bar. You see here when it is ready.");
			var rows = new List<(string Name, Func<string> Value)>
			{
				("You ordered", () => VisitTexts.What(visit)),
				("How", () => VisitTexts.How(visit)),
				("Now", () => VisitTexts.Now(Business)),
			};
			if (visit.Way != VisitWay.Queue && visit.Drink != null) rows.Add(("Ready at", () => UiKit.Clock(Business.OpeningHour + visit.ReadyAt % Business.DayTicks / (double)Business.HourTicks)));
			if (visit.Reserved && _game.Play.Job is ClientJob client) rows.Add(("Your table", () => Texts.It("Table {0}", client.Table + 1)));
			var live = new List<Action>();
			for (var i = 0; i < rows.Count; i++)
			{
				var row = rows[i];
				var y = 130 + i * 74;
				_kit.Text(panel, row.Name, Left, y, wide, 28, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				var value = _kit.Text(panel, "", Left, y + 26, wide, 40, 27, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				live.Add(() => UiBuilder.SetText(value, row.Value()));
			}
			// Who ordered on the way sits down when the order is there: this page can be open all the time.
			bool Sits() => visit.Reserved && (visit.Way == VisitWay.Table || visit.State == VisitState.Served);
			if (visit.Way != VisitWay.Queue && Business.Offers(ServiceOption.CallWaiter))
			{
				var call = _kit.Button(panel, "Call the waiter", Left, 150 + rows.Count * 74, wide, 84, UiKit.Look.Primary, () => Business.CallWaiter(), 30);
				var hint = _kit.Text(panel, "At a table you can call the waiter here.", Left, 150 + rows.Count * 74, wide, 60, 22, Palette.Muted, TextAnchor.UpperLeft);
				live.Add(() =>
				{
					call.gameObject.SetActive(Sits());
					hint.gameObject.SetActive(!Sits());
					if (Sits()) Texts.SetState(call, !Business.WaiterComes, UiKit.Look.Primary, Business.WaiterComes ? "The waiter is coming" : "Call the waiter");
				});
			}
			return () =>
			{
				foreach (var action in live) action();
			};
		}

		Action Visited(RectTransform panel)
		{
			var visit = LastVisit;
			var wide = panel.sizeDelta.x - Left * 2f;
			Title(panel, "Your visit", "An honest review, only for you: it does not change the rating.");
			if (visit == null)
			{
				_kit.Text(panel, "Order something first. The review appears after your drink.", Left, 130, wide, 80, 26, Palette.Ink, TextAnchor.UpperLeft);
				return null;
			}
			for (var i = 0; i < 5; i++) UiKit.Star(panel, Left + i * 84f, 124f, 72f, i < visit.Stars ? Palette.Amber : Palette.Disabled);
			var served = visit.State == VisitState.Served;
			_kit.Text(panel, served ? "You remember most" : visit.State == VisitState.Left ? "You left without a drink" : "You left with nothing", Left, 216, wide * 0.56f, 44, 26, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Text(panel, Remembers(visit.Reason), Left + wide * 0.56f, 216, wide * 0.44f, 44, 26, visit.Stars >= 4 ? Palette.Good : Palette.Danger, TextAnchor.MiddleRight, true, false);
			var rows = new List<(string Name, string Value, double Good)>
			{
				("You ordered", VisitTexts.What(visit), 1),
				(visit.Way == VisitWay.Queue ? "Time in the queue" : "Too late by", Texts.It("{0} min", visit.Waited), 1 - visit.Waited / (double)Math.Max(1, visit.Patience)),
			};
			if (served)
			{
				rows.Add(("You paid", UiKit.Money(visit.Price), 1));
				rows.Add(("The drink", Math.Round(visit.Coffee * 100) + "%", visit.Coffee));
				rows.Add(("Clean", Math.Round(visit.Clean * 100) + "%", visit.Clean));
				rows.Add(("The room", Math.Round(visit.Comfort * 100) + "%", visit.Comfort));
			}
			for (var i = 0; i < rows.Count; i++)
			{
				var y = 280 + i * 58;
				if (i % 2 == 0) _kit.Stripe(panel, Left - 10, y, wide + 20, 54);
				_kit.Text(panel, rows[i].Name, Left + 8, y, wide * 0.55f, 54, 26, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				_kit.Text(panel, rows[i].Value, Left + wide * 0.55f, y, wide * 0.45f - 8, 54, 26, rows[i].Good < 0.4 ? Palette.Danger : Palette.Ink, TextAnchor.MiddleRight, true, false);
			}
			return null;
		}

		// ---- Shop ----

		Action Shop(RectTransform panel, Action rebuild)
		{
			var state = Business.State;
			Title(panel, "Shop", _shop == 1 ? _menu.About() : "Closing the shop stops the clock: no sales and no costs.");
			const float part = (Inner - 8f) / 2f;
			var names = new[] { "Doors", "Menu" };
			var tabs = new Button[names.Length];
			for (var i = 0; i < names.Length; i++)
			{
				var tab = i;
				tabs[i] = _kit.Button(panel, names[i], Left + i * (part + 8f), 108, part, 50, _shop == i ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_shop = tab;
					rebuild();
				}, 24);
				tabs[i].name = "Shop " + names[i].ToLowerInvariant();
			}
			if (_shop > 0)
			{
				return _menu.Fill(panel, Left, 164, Inner, rebuild);
			}

			var open = _kit.Button(panel, "", Left, 168, Inner, 66, UiKit.Look.Primary, () =>
			{
				if (state.Open) _game.CloseShop();
				else _game.OpenShop();
			}, 30);

			_kit.Text(panel, "Right now", Left, 250, 300, 40, 28, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var want = Row(panel, "Customers who want to come, a day", 294);
			var can = Row(panel, "Customers the team can serve, an hour", 336);
			var wages = Row(panel, "Wages, a day", 378);
			var fixedCosts = Row(panel, "Rent, wages and CRM, a day", 420);
			var menu = Row(panel, "On the menu", 462);
			var prices = Row(panel, "Prices against the usual ones", 504);

			var tip = _kit.Card("Tip", panel, Left, 570, Inner, 190, Palette.Oat);
			_kit.Text(tip, "What to do next", 24, 10, 600, 38, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var advice = _kit.Text(tip, "", 24, 46, Inner - 48, 136, 25, Palette.Ink, TextAnchor.UpperLeft);

			return () =>
			{
				if (state.Open) Texts.SetState(open, true, UiKit.Look.Danger, "Close the shop");
				else Texts.SetState(open, Business.CanOpen, UiKit.Look.Primary, Business.CanOpen ? "Open the shop" : Business.CurrentInterior == null ? "Choose an interior first" : "Choose a CRM plan first");
				UiBuilder.SetText(want, Texts.It("about {0}", UiKit.Whole(Business.CustomersPerDay)));
				UiBuilder.SetText(can, Texts.It("about {0}", UiKit.Whole(Business.ServedPerHour)));
				UiBuilder.SetText(wages, UiKit.Money(Business.WagesPerDay));
				UiBuilder.SetText(fixedCosts, UiKit.Money(Business.FixedCostsPerDay));
				UiBuilder.SetText(menu, UiKit.Whole(Business.MenuLength));
				UiBuilder.SetText(prices, Math.Round(Business.PriceOfMenu * 100) + "%");
				UiBuilder.SetText(advice, Texts.It(Advice(Business)));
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
			if (business.ProgramPlan == null) return "Choose a plan of a CRM. On a free one there is no till, and receipts are written by hand.";
			if (!state.Open) return state.Cash < 0 ? "Put in your own money or find an investor, and let some people go. Tablet of the owner: Reports, Investors." : "Everything is ready. Open the door!";
			if (business.Renovating) return "The workers are building. Your team has time off, but rent and wages go on.";
			if (business.NeedsMoney) return "The account is below zero. Own money or an investor helps: tablet of the owner, Reports, Investors.";
			if (business.PlanIsLate) return Texts.It("{0} is not paid. Without money in seven days only the free plan stays.", business.Program.Name);
			if (business.HasLateBill) return "A bill is late and gets more expensive. Pay it on the tablet of the owner: Reports, Bills.";
			if (business.Outside.HasCut && !business.IsNight && business.Backup.Id == BackupIds.None && state.Cash > 10000) return "There is no power today, and the doors will close for some hours. A gas burner helps: Interior, Equipment.";
			var last = state.Days.Count > 0 ? state.Days[state.Days.Count - 1] : null;
			// The busiest hour brings about 1.6 times the average.
			var rush = business.CustomersPerDay / Business.OpenHours * 1.6;
			if (business.PeopleHere >= Business.BigTeam && business.Count(RoleIds.Manager) == 0) return "The team is big now and gets in its own way. A manager would plan the shifts.";
			if (rush > business.ServedPerHour * 1.1 || (last != null && last.Lost > last.Arrived * 0.08))
			{
				if (business.Count(RoleIds.Barista) == 0) return "People leave because the queue is slow. Hire a barista.";
				if (business.Count(RoleIds.Cashier) == 0) return "You cannot take orders fast enough yourself. Hire a cashier.";
				if (business.Count(RoleIds.Barista) < Business.TeamLimit(Catalog.Role(RoleIds.Barista))) return "The rush hour is too much for the team. Hire one more barista.";
				if (business.Count(RoleIds.Cashier) < Business.TeamLimit(Catalog.Role(RoleIds.Cashier))) return "The till is the slow part. Hire a second cashier.";
				return "The team works at its limit. Higher prices would bring fewer people, but more money.";
			}
			foreach (var goods in Catalog.Ingredients)
				if (business.RunsOutToday(goods.Id)) return Texts.It("{0}: not enough for today. A courier brings it in an hour: tablet of the manager, Stock.", Texts.It(goods.Name));
			var trouble = business.Troublemaker();
			if (trouble != null) return Texts.It("Guests complain about one person: {0}. Talk to them, or find somebody else.", Texts.It(trouble.Name));
			if (state.TaxGroup == 2 && state.YearSales > Taxes2026.Group2Limit * 0.8) return "Sales come close to the limit of tax group 2. Then group 3 begins: 6% of all sales.";
			var leaving = state.Team.Find(e => e.LeavingDay > 0);
			if (leaving != null) return Texts.It("{0} leaves on {1}. People stay when they are paid well and have days off.", Texts.It(leaving.Name), business.Written(leaving.LeavingDay));
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier })
				if (business.Count(role) == 1 && business.EmptyShifts(role) > 0) return Texts.It("{0}: {1} shifts of the week are empty and you stand there yourself. A second person would take them.", Texts.It(Catalog.Role(role).Name), business.EmptyShifts(role));
			var blind = business.BlindSpot(out var missing);
			if (blind != null && missing > 300 && state.Cash > 3000) return Texts.It("{0} disappeared and nobody knows why. This plan would record it: {1}.", UiKit.Money(missing), blind.FullName);
			if (last != null && last.Waste > 150 && last.Waste > last.Ingredients * 0.1 && !business.HasSoftware(SoftwareIds.Stock) && business.Program.PlanWith(SoftwareIds.Stock) is Plan careful) return Texts.It("Goods for {0} were thrown away yesterday. With {1} you order only what you need.", UiKit.Money(last.Waste), careful.FullName);
			if (!business.ProgramPlan.HasTill && state.Cash > 3000 && business.Program.PlanWith(SoftwareIds.Pos) is Plan till) return Texts.It("Receipts are written by hand, and the queue is slow. {0} has a till: look into CRM.", till.FullName);
			if (state.Popularity < 0.3 && state.Cash > 12000 && !business.HasBrand(BrandIds.Logo)) return "Few people know your shop. Give it a name and a logo: Brand, on the tablet of the owner.";
			if (state.Cleanliness < 0.5) return "The shop is dirty and the rating suffers. Hire a cleaner.";
			if (last != null && last.Profit < 0) return "You lost money yesterday. Do you need everybody on the team already?";
			if (business.Count(RoleIds.PastryCook) == 0 && state.Cash > 15000 && business.CustomersPerDay > 110) return "Many guests, no cakes of your own. A pastry cook would pay off.";
			if (business.Count(RoleIds.Marketing) == 0 && state.Cash > 15000) return "The team has time for more guests. A marketing specialist for half a day would tell people about you.";
			if (business.IsBroken(EquipmentKinds.Machine)) return "The coffee machine is broken: there is only tea and filter coffee until it is repaired.";
			if (business.PriceOfMenu > 1.2) return "Prices are far above the usual ones, and people tell each other. Look into the tablet of the manager: Shop, Menu.";
			if (business.MenuLength < 10 && state.Total.Served > 1000 && business.Count(RoleIds.Barista) > 0) return "The menu is short. Two or three new drinks bring more guests: tablet of the manager, Shop, Menu.";
			if (state.Cash > 20000 && business.Program.PlanWith(SoftwareIds.Pos, SoftwareIds.Stock, SoftwareIds.Accounting) is Plan whole && business.ProgramPlan != whole && !(business.HasSoftware(SoftwareIds.Stock) && business.HasSoftware(SoftwareIds.Accounting))) return Texts.It("The shop has grown. {0} adds stock and tax records: look into CRM.", whole.FullName);
			if (state.Cash > 20000 && !business.HasBrand(BrandIds.Sign)) return "People walk past and do not see you. A sign at the street helps: Brand, on the tablet of the owner.";
			foreach (var interior in Catalog.Interiors)
				if (!state.OwnedInteriors.Contains(interior.Id) && state.Cash > interior.Price * 1.3 && interior.Appeal > business.CurrentInterior.Appeal) return Texts.It("Time for a nicer place? {0} has {1} seats.", Texts.It(interior.Name), interior.Seats);
			return "Everything runs well. Save up for the next step.";
		}

		// ---- Software ----

		Action Software(RectTransform panel, Action rebuild)
		{
			Title(panel, "CRM", _software == 0 ? "Paid a month ahead, like a real subscription." : "Where people of the shop see it, and what comes next.");
			var shown = _shown ?? Business.Program;
			var tabs = new[] { shown.Name, "In your shop" };
			var part = (Inner - 8f) / 2f;
			for (var i = 0; i < tabs.Length; i++)
			{
				var tab = i;
				_kit.Button(panel, tabs[i], Left + i * (part + 8f), 108, part, 50, _software == i ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_software = tab;
					rebuild();
				}, 23).name = i == 0 ? "Programs" : tabs[i];
			}
			if (_software == 1) return MoreSoftware(panel);
			if (!_shelf.IsOpen) return Program(panel, shown, rebuild);
			_shelf.Fill(panel, "Choose a CRM", SoftwareLibrary.Crm, Business.ProgramPlan == null ? null : Business.Program, Left, 168, Inner, crm => Texts.It("Free, then {0} a month", UiKit.Money(crm.Plans[Math.Min(1, crm.Plans.Count - 1)].MonthFee)), crm => _shown = crm, rebuild);
			return null;
		}

		/// <summary>What is missing on a free plan. Some programs have a till on it.</summary>
		static string FreeText(Plan plan) =>
			plan.Has(SoftwareIds.Pos) ? "The free plan costs nothing."
			: plan.Parts.Length > 0 ? "The free plan costs nothing. Without a till the queue is slower."
			: "The free plan costs nothing. Without a till the queue is slower, and nobody records what goes wrong.";

		/// <summary>A CRM with its plans. Taking one of its plans is what makes it the program of the shop.</summary>
		Action Program(RectTransform panel, CrmSoftware crm, Action rebuild)
		{
			var card = _kit.Card("Program", panel, Left, 168, Inner, 616, Palette.Oat);
			_kit.Picture(card, "Logo", crm.Logo, 18, 8, 92);
			_shelf.Button(card, SoftwareLibrary.Crm, Inner - 206, 56, 192, 42, rebuild);
			_kit.Text(card, crm.Name, 124, 14, 340, 44, 34, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(card, crm.Address, 470, 14, Inner - 492, 44, 21, Palette.Muted, TextAnchor.MiddleRight, false, false);
			_kit.Text(card, crm.Kind, 124, 58, Inner - 146 - (SoftwareLibrary.Crm.Count > 1 ? 200 : 0), 32, 21, Palette.Good, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, crm.About, 22, 104, Inner - 44, 54, 21, Palette.Ink, TextAnchor.UpperLeft);
			var live = new List<Action>();
			for (var i = 0; i < crm.Plans.Count; i++)
			{
				var plan = crm.Plans[i];
				var row = _kit.Card("Plan " + plan.Id, card, 14, 164 + i * 125, Inner - 28, 117, Palette.Cream);
				_kit.Text(row, plan.Name, 20, 6, 180, 40, 28, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(row, plan.MonthFee == 0 ? UiKit.Money(0) : Texts.It("{0} a month", UiKit.Money(plan.MonthFee)), 200, 6, 246, 40, 24, Palette.Brand, TextAnchor.MiddleRight, true, false);
				_kit.Text(row, plan.Adds, 20, 48, 426, 62, 21, Palette.Ink, TextAnchor.UpperLeft);
				var button = _kit.Button(row, "", Inner - 28 - 206, 28, 192, 62, UiKit.Look.Primary, () =>
				{
					var before = Business.Program;
					_game.ChoosePlan(plan.Id);
					// Another program has another look.
					if (Business.Program != before) rebuild();
				}, 23);
				button.name = "Choose " + plan.Id;
				live.Add(() =>
				{
					var state = Business.State;
					var problem = Business.WhyNotChoosePlan(plan.Id);
					if (problem == "Your plan") Texts.SetState(button, false, UiKit.Look.Quiet, "Your plan");
					else if (problem == "Chosen" || problem == null && Business.PlanWaits(plan.Id)) Texts.SetState(button, problem == null, UiKit.Look.Quiet, Texts.It("From {0}", Business.Written(state.ProgramUntil)));
					else if (problem == null && state.ProgramPlan == plan.Id && !Business.PlanIsLate) Texts.SetState(button, true, UiKit.Look.Accent, "Keep this plan");
					else
					{
						var price = Business.PriceOfPlan(plan.Id);
						Texts.SetState(button, problem == null, UiKit.Look.Primary, problem == null && price <= 0 ? "Choose" : problem == null || problem == "Not enough money" ? Texts.It("Pay {0}", UiKit.Money(price)) : problem);
					}
				});
			}
			var now = _kit.Text(card, "", 22, 540, Inner - 44, 68, 22, Palette.Ink, TextAnchor.MiddleLeft, true);
			live.Add(() =>
			{
				var state = Business.State;
				var plan = Business.ProgramPlan;
				var name = plan == null ? "" : crm == Business.Program ? Texts.It(plan.Name) : plan.FullName;
				now.color = Business.PlanIsLate ? Palette.Danger : Palette.Ink;
				UiBuilder.SetText(now, plan == null ? Texts.It("The month begins on the day you pay.")
					: plan.MonthFee == 0 ? Texts.It(FreeText(plan))
					: Business.PlanIsLate ? Texts.It("Not paid. On {0} only the free plan stays.", Business.Written(Business.PlanStopsOn))
					: Business.PlanAfter != null ? Texts.It("{0} is paid until {1}. From {2}: {3}.", name, Business.Written(state.ProgramUntil - 1), Business.Written(state.ProgramUntil), SoftwareLibrary.CrmOf(state.NextPlan) == crm ? Texts.It(Business.PlanAfter.Name) : Business.PlanAfter.FullName)
					: Texts.It("{0} is paid until {1}. Then the next month is paid by itself.", name, Business.Written(state.ProgramUntil - 1)));
			});
			return () => { foreach (var action in live) action(); };
		}

		/// <summary>Why the program matters to everybody here, and that it does not stay the only one.</summary>
		Action MoreSoftware(RectTransform panel)
		{
			var soon = _kit.Card("Soon", panel, Left, 168, Inner, 150, Palette.Brand);
			_kit.Text(soon, "More programs are coming", 24, 14, Inner - 48, 44, 32, Palette.Cream, TextAnchor.MiddleLeft, true, false);
			_kit.Text(soon, Texts.It("{0} runs the shop, {1} finds the people, {2} draws the interior. Others will follow, and you choose the ones you like.", Texts.It(Business.Program.Name), Texts.It(Business.PeopleFrom.Name), Texts.It(Business.RoomsFrom.Name)), 24, 62, Inner - 48, 76, 23, Palette.Cream, TextAnchor.UpperLeft);
			_kit.Text(panel, Texts.It("{0} in your shop today", Texts.It(Business.Program.Name)), Left, 332, Inner, 40, 27, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var rows = new[]
			{
				("Barista", "The order screen over the coffee machine: what to make and where to put it."),
				("Cashier", "The till beside the guest: the order and the queue."),
				("Pastry cook", "The tablet on the wall: what the display needs next."),
				("Chef", "The kitchen screen: what to cook and for which table."),
				("Waiter", "The phone: the tables, who calls and who has ordered."),
				("Cleaner", "The watch: where to clean, and how far it is."),
				("Manager", "The tablet: menu, stock and alerts."),
				("Owner", "The tablet: reports, bills and alerts."),
				("Client", "The menu behind the QR code."),
			};
			for (var i = 0; i < rows.Length; i++)
			{
				var y = 374 + i * 45;
				if (i % 2 == 0) _kit.Stripe(panel, Left - 10, y, Inner + 20, 43);
				_kit.Text(panel, rows[i].Item1, Left + 4, y, 170, 43, 23, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(panel, rows[i].Item2, Left + 184, y, Inner - 190, 43, 20, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			}
			return null;
		}

		public static void Offer(Button button, string problem, int price)
		{
			// The price stays readable when there is not enough money; other reasons say what to do.
			var text = problem == null || problem == "Not enough money" ? UiKit.Money(price) : problem == "Choose an interior first" ? "Interior first" : problem;
			Texts.SetState(button, problem == null, UiKit.Look.Primary, text);
		}

		// ---- Interior ----

		Action Interior(RectTransform panel, Action rebuild)
		{
			Title(panel, "Interior", _interior == 0 ? Texts.It("Your own room: make it in {0}, look at it here, then build it.", Texts.It(Business.RoomsFrom.Name)) : _interior == 2 ? "The place decides who walks past, and how many." : _interior == 3 ? _equipment.About() : "Look first. A change costs money and days with closed doors.");
			var names = new[] { Business.RoomsFrom.Name, "Interior", "Place", "Equipment" };
			var part = (Inner - 8f * (names.Length - 1)) / names.Length;
			for (var i = 0; i < names.Length; i++)
			{
				var tab = i;
				_kit.Button(panel, names[i], Left + i * (part + 8f), 106, part, 46, _interior == i ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_interior = tab;
					rebuild();
				}, 24).name = i == 0 ? "Tab rooms" : "Tab " + names[i].ToLowerInvariant();
			}
			if (_interior == 0) return _rooms.Fill(panel, Left, 162, Inner, rebuild);
			if (_interior == 2) return _place.Fill(panel, Left, 162, Inner, rebuild);
			if (_interior == 3) return _equipment.Fill(panel, Left, 162, Inner, rebuild);
			var live = new List<Action>();
			for (var i = 0; i < Catalog.Interiors.Count; i++)
			{
				var interior = Catalog.Interiors[i];
				var card = _kit.Card("Interior " + interior.Id, panel, Left, 160 + i * 204, Inner, 194, Palette.Oat);
				var colours = Swatches(interior.Id);
				for (var c = 0; c < colours.Length; c++) _kit.Card("Colour", card, 24, 24 + c * 41, 96, 35, colours[c], 0.45f);
				_kit.Text(card, interior.Name, 146, 16, 380, 44, 32, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, interior.Look, 146, 62, 380, 66, 23, Palette.Ink, TextAnchor.UpperLeft);
				var appeal = Math.Round((interior.Appeal - 1) * 100);
				_kit.Text(card, appeal > 0 ? Texts.It("{0} seats, {1}% more guests", interior.Seats, appeal) : Texts.It("{0} seats, a good start", interior.Seats), 146, 140, 380, 40, 24, Palette.Good, TextAnchor.MiddleLeft, true, false);
				live.Add(LookAt(_kit, _game, card, interior, Inner - 198, 44, 176));
			}
			return () => { foreach (var action in live) action(); };
		}

		/// <summary>The button that shows an interior before it is ordered, and the price below it.</summary>
		public static Action LookAt(MmKit kit, CoffeeShopGame game, RectTransform card, Interior interior, float x, float y, float width)
		{
			var button = kit.Button(card, "", x, y, width, 58, UiKit.Look.Primary, () => game.StartPreview(interior.Id), 24);
			button.name = "Look " + interior.Id;
			var price = kit.Text(card, "", x, y + 60, width, 32, 22, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			return () =>
			{
				var business = game.Business;
				var works = business.State.Works;
				var here = business.State.InteriorId == interior.Id;
				if (works != null) Texts.SetState(button, false, UiKit.Look.Quiet, works.InteriorId == interior.Id ? "Is being built" : here ? "In use" : "Look at it");
				else if (here && business.State.ChangedRoom == null) Texts.SetState(button, false, UiKit.Look.Quiet, "In use");
				else Texts.SetState(button, true, UiKit.Look.Primary, here ? "New version" : "Look at it");
				var offer = business.OfferOf(interior.Id);
				UiBuilder.SetText(price, works != null || here && business.State.ChangedRoom == null ? "" : offer.Price > 0 ? UiKit.Money(offer.Price) : Texts.It("Yours"));
			};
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

		Action Reports(RectTransform panel, Action rebuild)
		{
			var texts = new[] { "Where the money comes from and where it goes.", "Every sale is a receipt. The bank sends card money the next morning.", "A cost of today is often paid next month. Keep some cash.", "A plan, the money of others, and the way to a second shop.", "Money for the shop, and who gets the profit." };
			Title(panel, "Reports", texts[_report]);
			const float part = (Inner - 32f) / 5f;
			var tabs = new[] { "Money", "Receipts", "Bills", "Goals", "Investors" };
			var late = Business.HasLateBill;
			for (var i = 0; i < tabs.Length; i++)
			{
				var tab = i;
				_kit.Button(panel, i == 2 && late ? "Bills (!)" : tabs[i], Left + i * (part + 8f), 106, part, 46, _report == i ? UiKit.Look.Primary : i == 2 && late ? UiKit.Look.Danger : UiKit.Look.Quiet, () =>
				{
					_report = tab;
					rebuild();
				}, 22).name = "Report " + tabs[i].ToLowerInvariant();
			}
			if (_report == 1) return _receipts.Fill(panel, Left, 160, Inner, rebuild);
			if (_report == 3) return _goals.Fill(panel, Left, 162, Inner, rebuild);
			if (_report == InvestorsTab) return _investors.Fill(panel, Left, 162, Inner, rebuild);
			if (_report == 2) return _bills.Fill(panel, Left, 160, Inner, rebuild);
			var names = new[] { "Served", "Left without coffee", "Sales", "Ingredients", "Thrown away", "Wages", "Social tax for the team", "Rent", "Electricity", "CRM", "Taxes", "Fines", "Machines and service", "Card fees", "Failures and theft", "Interest and partner", "Brand and ads", "Profit" };
			const float line = 22.6f;
			var heads = new[] { "Today", "Yesterday", "All time" };
			var cells = new Text[names.Length, heads.Length];
			for (var c = 0; c < heads.Length; c++) _kit.Text(panel, heads[c], 292 + c * 158, 154, 148, 32, 21, Palette.Muted, TextAnchor.MiddleRight, true, false);
			for (var r = 0; r < names.Length; r++)
			{
				var y = 186 + r * line;
				var last = r == names.Length - 1;
				if (r % 2 == 0) _kit.Stripe(panel, Left - 10, y, Inner + 20, line);
				_kit.Text(panel, names[r], Left, y, 260, line, 20, Palette.Ink, TextAnchor.MiddleLeft, last, false);
				for (var c = 0; c < heads.Length; c++) cells[r, c] = _kit.Text(panel, "", 292 + c * 158, y, 148, line, 20, Palette.Ink, TextAnchor.MiddleRight, last, false);
			}

			_kit.Text(panel, "Profit of the last days", Left, 596, 400, 36, 25, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var note = _kit.Text(panel, "", Left + 300, 596, Inner - 300, 36, 21, Palette.Muted, TextAnchor.MiddleRight, false, false);
			var chart = _kit.Card("Chart", panel, Left, 634, Inner, ChartHeight, Palette.Oat);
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
			var values = new[] { ledger.Sales, -ledger.Ingredients, -ledger.Waste, -ledger.Wages, -ledger.SocialTax, -ledger.Rent, -ledger.Utilities, -ledger.Software, -ledger.Taxes, -ledger.Fines, -ledger.Equipment, -ledger.CardFees, -ledger.Losses, -ledger.Finance, -ledger.Brand, ledger.Profit };
			UiBuilder.SetText(cells[0, c], UiKit.Whole(ledger.Served));
			UiBuilder.SetText(cells[1, c], UiKit.Whole(ledger.Lost));
			for (var i = 0; i < values.Length; i++) UiBuilder.SetText(cells[i + 2, c], UiKit.Money(values[i]));
			cells[11, c].color = ledger.Fines > 0.5 ? Palette.Danger : Palette.Ink;
			cells[14, c].color = ledger.Losses > 0.5 ? Palette.Danger : Palette.Ink;
			cells[17, c].color = ledger.Profit < -0.5 ? Palette.Danger : Palette.Good;
		}

		const float ChartHeight = 146f;

		void Chart(RectTransform chart, List<RectTransform> bars, List<Ledger> days, Text note)
		{
			const int most = 20;
			const float height = ChartHeight;
			const float edge = 18f;
			var first = Math.Max(0, days.Count - most);
			if (days.Count == 0)
			{
				note.text = Texts.It("The first bar appears when the first day ends.");
				return;
			}
			double top = 1, bottom = 0;
			for (var i = first; i < days.Count; i++)
			{
				top = Math.Max(top, days[i].Profit);
				bottom = Math.Min(bottom, days[i].Profit);
			}
			note.text = Texts.It("Best day {0}", UiKit.Money(top));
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
			Title(panel, "Menu", Texts.It("Coffee Shop Business Simulator {0}", Application.version));
			_kit.Button(panel, Texts.It("Language: {0}", LanguageName(Say.Language)), Left, 124, Inner, 72, UiKit.Look.Quiet, () => _game.ChooseLanguage(Say.Language == Language.English ? Texts.Myanmar : Say.Language == Texts.Myanmar ? Language.Ukrainian : Language.English));
			_kit.Button(panel, _game.Sounds.Muted ? "Sound: off" : "Sound: on", Left, 210, Inner, 72, UiKit.Look.Quiet, () =>
			{
				_game.Sounds.Mute(!_game.Sounds.Muted);
				rebuild();
			});
			var cuts = Business.State.PowerCuts;
			_kit.Button(panel, cuts ? "Power cuts: on" : "Power cuts: off", Left, 296, Inner, 72, UiKit.Look.Quiet, () => _game.SetPowerCuts(!cuts)).name = "Power cuts";
			_kit.Button(panel, "Website", Left, 382, Inner, 72, UiKit.Look.Quiet, () => Application.OpenURL(CoffeeShopGame.Website));
			var update = _kit.Button(panel, "", Left, 468, Inner, 72, UiKit.Look.Quiet, () =>
			{
				if (_game.Updater.Available)
				{
					_game.Save();
					_game.Updater.Install();
				}
				else _game.Updater.Check();
			});
			_kit.Button(panel, _sureToStartOver ? "Yes, delete my business and start over" : "Start over", Left, 554, Inner, 72, _sureToStartOver ? UiKit.Look.Danger : UiKit.Look.Quiet, () =>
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
			if (!Application.isMobilePlatform) _kit.Button(panel, "Save and quit", Left, 640, Inner, 72, UiKit.Look.Primary, () =>
			{
				_game.Save();
				UiShapes.Quit();
			});
			_kit.Text(panel, "Move: W A S D, or drag. Zoom: mouse wheel, or pinch.\nThe business keeps running while the game is closed.\nRoles come from EduDB: edudb.webart.work", Left, Application.isMobilePlatform ? 650f : 730f, Inner, 120, 23, Palette.Muted, TextAnchor.UpperLeft);
			return () => Texts.SetState(update, _game.Updater.State != UpdateState.Checking && _game.Updater.State != UpdateState.Downloading, _game.Updater.Available ? UiKit.Look.Accent : UiKit.Look.Quiet, UpdateText(_game.Updater));
		}

		static string UpdateText(AutoUpdater updater)
		{
			switch (updater.State)
			{
				case UpdateState.Checking: return "Looking for updates";
				case UpdateState.Available: return Texts.It("Update to {0}", updater.Latest.tag_name);
				case UpdateState.Downloading: return Texts.It("Downloading {0}%", Mathf.RoundToInt(updater.Progress * 100f));
				case UpdateState.Installing: return "Installing";
				case UpdateState.UpToDate: return "You have the newest version";
				case UpdateState.Failed: return "Could not check for updates: try again";
				default: return "Check for updates";
			}
		}

		/// <summary>The name of the language, written in the language itself: English, Myanmar in Myanmar, Ukrainian in Ukrainian.</summary>
		static string LanguageName(Language language) =>
				language == Texts.Myanmar ? "မြန်မာ" : language == Language.Ukrainian ? "Українська" : "English";
	}
}

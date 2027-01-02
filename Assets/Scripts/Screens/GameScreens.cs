using System.Collections.Generic;
using System;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.UI;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Everything on the screen: the numbers on top, the places at the bottom, one open panel, messages and what floats over the shop.</summary>
	public sealed class GameScreens : MonoBehaviour
	{
		public CoffeeShopGame Game;
		public OverheadCamera Overhead;
		public Camera Lens;

		public enum Place { None, Work, Shop, Team, Software, Interior, Reports, Menu, Page, Alerts, Visit, Service, Brand, Posts, Dashboard, Stock, Recipes, Shifts }

		/// <summary>What the bar at the bottom opens. The shop, the reports and the alerts are on the tablets of the manager and the owner, the page on the device of everybody.
		/// The brand is on those of the owner, the manager and the marketing specialist.</summary>
		static readonly Place[] Places = { Place.Work, Place.Team, Place.Software, Place.Interior, Place.Menu };

		public Place Current { get; private set; }
		/// <summary>Whose phone or tablet the player looks at; null when a panel is on none.</summary>
		public string Holder { get; private set; }
		public MountedScreen DeviceScreen => _play.Screen;

		/// <summary>What is on the phone or the tablet of a role. The page of the shop is for everybody.</summary>
		public static Place[] AppsOf(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Manager: return new[] { Place.Dashboard, Place.Shop, Place.Stock, Place.Brand, Place.Posts, Place.Alerts, Place.Page };
				// Everything the devices of the team have, and more.
				case RoleIds.Owner: return new[] { Place.Dashboard, Place.Shop, Place.Shifts, Place.Reports, Place.Stock, Place.Recipes, Place.Service, Place.Brand, Place.Posts, Place.Alerts, Place.Page };
				case RoleIds.Marketing: return new[] { Place.Page, Place.Posts, Place.Brand };
				case RoleIds.Client: return new[] { Place.Visit, Place.Page };
				case RoleIds.Purchasing: return new[] { Place.Stock, Place.Page };
				case RoleIds.Barista:
				case RoleIds.PastryCook:
				case RoleIds.Chef: return new[] { Place.Recipes, Place.Page };
				default: return new[] { Place.Page };
			}
		}

		/// <summary>Takes the phone or the tablet of a role into the hand: from above, or in a shift.</summary>
		public void OpenDevice(string roleId, Place app = Place.None)
		{
			var apps = AppsOf(roleId);
			if (Playing)
			{
				if (!Game.Play.CanTakeDevice) return;
				Game.Play.OnDevice = true;
			}
			Holder = roleId;
			Current = Array.IndexOf(apps, app) >= 0 ? app : apps[0];
			Rebuild();
		}

		MmKit _kit;
		ServiceSigns _signs;
		WorksCard _works;
		WorksView _worksView;
		BrandView _brandView;
		RectTransform _money;
		RectTransform _doors;
		readonly Dictionary<Place, Button> _nav = new Dictionary<Place, Button>();
		RectTransform _safe;
		RectTransform _panel;
		RectTransform _goals;
		/// <summary>The first steps show the button that opens the shop.</summary>
		bool _goalsOpen;
		RectTransform _message;
		RectTransform _alert;
		string _alertId;
		PagePanel _page;
		Panels _panels;
		Floaters _floaters;
		PlayScreen _play;
		RectTransform _bar, _zoom;
		bool Playing => Game.Play.Playing;
		Action _panelLive;

		RectTransform _other;
		Text _otherText;
		Text _cash, _today, _clock, _status, _date, _next, _rating, _condition;
		double _shownCash;
		Rect _lastSafe;
		float _nextLive, _nextNews, _showVisitAt;

		void Start()
		{
			_kit = new MmKit { Program = () => Game.Business.Program };
			UiBuilder.EnsureEventSystem(transform);
			var canvas = UiBuilder.CreateCanvas(transform, "Screens");
			// One unit is always 1/1080 of the height: a wide phone gets more room, not smaller text.
			canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;

			var pad = UiBuilder.Box("CameraPad", canvas.transform, Vector2.zero, Vector2.one, Color.clear).AddComponent<CameraPad>();
			pad.Camera = Overhead;
			pad.Lens = Lens;

			_floaters = new Floaters(_kit.Engine, (RectTransform)canvas.transform, Lens);

			var safe = new GameObject("SafeArea", typeof(RectTransform));
			safe.transform.SetParent(canvas.transform, false);
			_safe = (RectTransform)safe.transform;
			FitSafeArea();

			_kit.Clicked = () => Game.Sounds.Play(ShopSound.Click);
			_page = new PagePanel(_kit, Game, PhotoBooth.Create(Game, Lens));
			_panels = new Panels(_kit, Game, _page) { DeviceAsked = role => OpenDevice(role), Go = OpenApp };
			BuildTop();
			BuildPlaces(pad);
			_signs = new ServiceSigns(_kit, Game);
			_works = new WorksCard(_kit, Game, _safe);
			_worksView = new WorksView(_kit, Game);
			_brandView = new BrandView(_kit, Game);
			Game.PreviewLeft += () => Open(Place.Interior);
			_play = new PlayScreen(_kit, Game, Lens, canvas.transform, _safe);
			_play.DeviceAsked += () => OpenDevice(Game.Play.DeviceOf);
			Game.Play.Started += () =>
			{
				_panels.LastVisit = null;
				ShowManaging(false);
				if (Game.Play.Job is ClientJob client) client.Over += visit =>
				{
					_panels.LastVisit = visit;
					_showVisitAt = Time.unscaledTime + 1.2f;
				};
			};
			Game.Play.Ended += ShowShift;

			_shownCash = Game.Business.State.Cash;
			Game.Changed += Rebuild;
			Game.CameBack += ShowAway;
			Game.DayFinished += ShowDay;
			Game.ClosedByGame += ShowClosed;
			Game.Crowd.OrderHanded += (sale, place) => _floaters.Rise(UiKit.Signed(sale.Amount), place + Vector3.up * 1.9f, Palette.Brand);
			Game.Crowd.TurnedAway += place => _floaters.Rise(Texts.It("Queue too long"), place + Vector3.up * 1.9f, Palette.Danger);

			Game.Crowd.Greeted += (guest, place) => _floaters.Rise(Texts.It(guest.Name) + ": " + Texts.It("Hello!"), place + Vector3.up * 1.9f, Palette.Brand);
			Game.Crowd.GaveUp += place => _floaters.Rise(Texts.It("Waited too long"), place + Vector3.up * 1.9f, Palette.Danger);
			Game.Reviewed += review =>
			{
				if (Playing || Current != Place.None || !review.Bad || Time.unscaledTime < _nextNews) return;
				_nextNews = Time.unscaledTime + 20f;
				_floaters.Banner(Texts.It("New review: {0}. {1}", Texts.It("{0} of 5", review.Stars), PagePanel.About(review)), Palette.Danger);
			};
			Game.Crowd.RanOff += (sale, place) => _floaters.Rise(Texts.It("Did not pay {0}", UiKit.Money(sale.Amount)), place + Vector3.up * 1.9f, Palette.Danger);
			Game.Crowd.Stolen += (activity, place) =>
			{
				_floaters.Rise(Texts.It("Thief! {0}", UiKit.Money(activity.Money)), place + Vector3.up * 1.9f, Palette.Danger);
				Game.Sounds.Play(ShopSound.No);
			};
			Game.Crowd.Brought += (delivery, place) => _floaters.Rise(Texts.It("Goods for {0}", UiKit.Money(delivery.Total())), place + Vector3.up * 1.9f, Palette.Brand);
			Game.FailureHappened += ShowFailure;
			Game.OutsideHappened += activity =>
			{
				if (activity.Kind == ActivityIds.GoalReached && Game.Company.Shops[0].Won)
				{
					ShowWon();
					return;
				}
				if (Playing) return;
				_nextNews = Time.unscaledTime + 8f;
				_floaters.Banner(JournalTexts.Title(activity) + (activity.PersonName != null ? ": " + Texts.It(activity.PersonName) : "") + (activity.Money < 0 ? "  " + UiKit.Money(activity.Money) : ""), activity.Negative ? Palette.Danger : Palette.Good);
			};
			Game.OtherClosed += reason => ShowMessage("The other shop is closed", ShopTexts.Reason(reason, Game.Business), "Go to the other shop", () => Game.GoToOther());
			Game.Restarted += ShowWelcome;
			Game.Claimed += money => _floaters.Banner(money > 0 ? Texts.It("Came back: {0}", UiKit.Money(money)) : Texts.It("Nothing came back"), money > 0 ? Palette.Good : Palette.Danger);
			Rebuild();
			if (Game.IsNew) ShowWelcome();
			else if (!Game.CanSave) ShowMessage("Please update the game", "Your business was saved by a newer version. It is safe, but this version cannot open it and nothing you do now will be saved.", "I understand", null);
			else if (Game.Business.State.ClosedReason != null) ShowMessage("The shop is closed", ShopTexts.Reason(Game.Business.State.ClosedReason, Game.Business), "Go to the shop", () => Open(Place.Shop));
		}

		void FitSafeArea()
		{
			_lastSafe = Screen.safeArea;
			_safe.anchorMin = new Vector2(_lastSafe.xMin / Screen.width, _lastSafe.yMin / Screen.height);
			_safe.anchorMax = new Vector2(_lastSafe.xMax / Screen.width, _lastSafe.yMax / Screen.height);
			_safe.offsetMin = _safe.offsetMax = Vector2.zero;
		}

		// ---- Always visible ----

		void BuildTop()
		{
			var money = _kit.Card("Money", _safe, 24, 24, 380, 108, Palette.Cream);
			_cash = _kit.Text(money, "", 26, 10, 330, 54, 44, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_today = _kit.Text(money, "", 26, 62, 330, 34, 24, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var clock = _kit.Card("Clock", _safe, 0, 24, 400, 164, Palette.Cream);
			clock.anchorMin = clock.anchorMax = clock.pivot = new Vector2(0.5f, 1f);
			clock.anchoredPosition = new Vector2(0f, -24f);
			_clock = _kit.Text(clock, "", 0, 10, 400, 54, 36, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_status = _kit.Text(clock, "", 20, 62, 360, 34, 24, Palette.Muted, TextAnchor.MiddleCenter, false, false);

			_date = _kit.Text(clock, "", 16, 94, 368, 30, 21, Palette.Ink, TextAnchor.MiddleCenter, false, false);
			_next = _kit.Text(clock, "", 16, 123, 368, 30, 21, Palette.Brand, TextAnchor.MiddleCenter, true, false);

			var rating = _kit.Card("Rating", _safe, 0, 24, 400, 108, Palette.Cream);
			rating.anchorMin = rating.anchorMax = rating.pivot = Vector2.one;
			rating.anchoredPosition = new Vector2(-24f, -24f);
			_rating = _kit.Text(rating, "", 26, 10, 350, 54, 36, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_condition = _kit.Text(rating, "", 26, 62, 350, 34, 24, Palette.Muted, TextAnchor.MiddleLeft, false, false);
		}

		void BuildPlaces(CameraPad pad)
		{
			const float width = 178f;
			const float gap = 10f;
			var bar = _bar = _kit.Card("Places", _safe, 0, 0, Places.Length * (width + gap) + gap, 96, Palette.Cream);
			bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
			bar.anchoredPosition = new Vector2(0f, 20f);
			for (var i = 0; i < Places.Length; i++)
			{
				var place = Places[i];
				_nav[place] = _kit.Button(bar, place.ToString(), gap + i * (width + gap), 12, width, 72, UiKit.Look.Quiet, () => Open(Current == place ? Place.None : place), 28);
			}

			if (!CameraPad.IsTouch) return;
			// Pinching works too, but one thumb is often all there is.
			var zoom = _zoom = _kit.Card("Zoom", _safe, 0, 0, 88, 176, Palette.Cream);
			zoom.anchorMin = zoom.anchorMax = zoom.pivot = Vector2.zero;
			zoom.anchoredPosition = new Vector2(24f, 140f);
			_kit.Button(zoom, "+", 8, 8, 72, 76, UiKit.Look.Quiet, () => pad.Zoom(-3f), 40);
			_kit.Button(zoom, "-", 8, 92, 72, 76, UiKit.Look.Quiet, () => pad.Zoom(3f), 40);
		}

		/// <summary>In first person the panels of the owner make room for the shop.</summary>
		void ShowManaging(bool on)
		{
			_bar.gameObject.SetActive(on);
			if (_zoom != null) _zoom.gameObject.SetActive(on);
			Open(Place.None);
		}

		void ShowShift(ShiftSummary shift)
		{
			_showVisitAt = 0f;
			if (shift.GoesOn)
			{
				if (shift.Tasks > 0) _floaters.Banner(Texts.It("Tasks done: {0}", shift.Tasks) + ".  " + Texts.It("Quality: {0}%", Math.Round(shift.Quality * 100)), Palette.Good);
				return;
			}
			ShowManaging(true);
			if (shift.Visit != null)
			{
				ShowMessage("Your visit is over", Texts.It("You ordered: {0}", VisitTexts.What(shift.Visit)) + "\n" + Texts.It("Time in the queue: {0} min", shift.Visit.Waited) + "\n" + Texts.It("Your honest review: {0} of 5", shift.Visit.Stars) + "\n" + Texts.It("You remember most: {0}", Texts.It(Panels.Remembers(shift.Visit.Reason))), "Back to the business", null);
				return;
			}
			if (shift.Tasks == 0)
			{
				if (shift.WalkedOut) _floaters.Banner(Texts.It(shift.RoleId == RoleIds.Client ? "You left the coffee shop" : "You left work"), Palette.Brand);
				return;
			}
			var known = string.Join(", ", shift.Mastered.ConvertAll(s => Texts.It(s.Name)));
			var lines = Texts.It("Role: {0}", Texts.It(Catalog.PersonName(shift.RoleId))) + "\n" + Texts.It("Tasks done: {0}", shift.Tasks) + "\n" + Texts.It("Quality: {0}%", Math.Round(shift.Quality * 100));
			if (shift.Money > 0) lines += "\n" + Texts.It("Sales and tips by your hands: {0}", UiKit.Money(shift.Money));
			if (shift.Desserts > 0) lines += "\n" + Texts.It("Fresh desserts: {0}", shift.Desserts);
			if (shift.Minutes > 0) lines += "\n" + Texts.It("Your work lasts for {0} min in the shop", shift.Minutes);
			if (shift.Clean > 0) lines += "\n" + Texts.It("The shop is {0}% cleaner", Math.Round(shift.Clean * 100));
			if (known.Length > 0) lines += "\n" + Texts.It("Now you do it without help: {0}", known);
			ShowMessage("Your shift is over", lines, "Back to the business", null);
		}

		void ShowClosed(string reason)
		{
			if (Game.Business.NeedsMoney) ShowMessage("The shop is closed", ShopTexts.Reason(reason, Game.Business), "Find money", OpenMoney);
			else ShowMessage("The shop is closed", ShopTexts.Reason(reason, Game.Business), "Go to the shop", () => Open(Place.Shop));
		}

		/// <summary>Own money and investors, on the tablet of the owner.</summary>
		void OpenMoney()
		{
			_panels.ShowReport(Panels.InvestorsTab);
			Open(Place.Reports);
		}

		// ---- Panels ----

		public void Open(Place place)
		{
			Current = place;
			Game.Play.OnDevice = false;
			// These have no other place than a device.
			Holder = place == Place.Shop || place == Place.Shifts || place == Place.Stock || place == Place.Dashboard || place == Place.Reports || place == Place.Alerts || place == Place.Service || place == Place.Brand ? RoleIds.Owner : place == Place.Visit ? RoleIds.Client : place == Place.Page || place == Place.Posts ? RoleIds.Marketing : null;
			Game.EndPreview();
			Rebuild();
		}

		/// <summary>The phone or the tablet around the panel, with the apps of that person.</summary>
		RectTransform BuildDevice()
		{
			_device = RoleDevices.HasTablet(Holder) ? new Tablet(_kit.Engine, _safe, Catalog.PersonName(Holder), BrandView.NameOf(Game.Business), AppsOf(Holder).Length, new Vector2(Panels.Width, Panels.Height)) : (HandDevice)new Phone(_kit.Engine, _safe, AppsOf(Holder).Length);
			var body = _device.Body;
			body.anchorMin = body.anchorMax = body.pivot = Playing ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 0.5f);
			body.anchoredPosition = Playing ? Vector2.zero : new Vector2(-24f, 0f);
			foreach (var app in AppsOf(Holder)) _device.AddApp(app.ToString(), app == Current, BadgeOf(app), () => OpenApp(app));
			_device.AddPutAway(() => Open(Place.None));
			return body;
		}

		string BadgeOf(Place app)
		{
			var business = Game.Business;
			var fresh = app == Place.Alerts ? business.State.Journal.UnseenFailures : app == Place.Page ? business.State.Reviews.Unseen : 0;
			if (fresh > 0) return fresh > 99 ? "99" : fresh.ToString();
			return app == Place.Stock && business.SomethingRunsOut || app == Place.Reports && business.HasLateBill ? "!" : "";
		}

		HandDevice _device;

		void OpenApp(Place app)
		{
			Current = app;
			Rebuild();
		}

		void Rebuild()
		{
			if (_panel != null) Destroy(_panel.gameObject);
			if (_device != null) Destroy(_device.Body.gameObject);
			_panel = null;
			_device = null;
			if (Game.Preview != null)
			{
				Current = Place.None;
				Holder = null;
			}
			_bar.gameObject.SetActive(!Playing && Holder == null && Game.Preview == null);
			_panelLive = null;
			foreach (var pair in _nav) Texts.SetState(pair.Value, true, pair.Key == Current ? UiKit.Look.Primary : UiKit.Look.Quiet, NameOf(pair.Key));

			if (Current != Place.None)
			{
				RectTransform parent = _safe;
				if (Holder != null) _kit.Crm(true, () => parent = BuildDevice());
				var corner = _device?.Page ?? Vector2.zero;
				var size = _device?.PageSize ?? new Vector2(Panels.Width, Panels.Height);
				_panel = _kit.Card("Panel", parent, corner.x, corner.y, size.x, size.y, Palette.Cream, _device is Phone ? 0.1f : 1f);
				_panel.localScale = Vector3.one * (_device?.PageScale ?? 1f);
				if (_device == null)
				{
					_panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.one;
					_panel.anchoredPosition = new Vector2(-24f, -148f);
				}
				// Everything on a device is the CRM, but not the page on the social network.
				var crm = _device != null && Current != Place.Page || Current == Place.Software;
				_panels.Holder = Holder;
				Action live = null;
				_kit.Crm(crm, () =>
				{
					// Only now the colours are those of the CRM of the shop.
					if (crm) _panel.GetComponent<Image>().color = CrmLook.Back;
					live = _panels.Fill(Current, _panel, Rebuild);
				});
				var device = _device;
				_panelLive = () =>
				{
					if (live != null) _kit.Crm(crm, live);
					// A page that was opened is read: its number goes away, and new ones come while it is open.
					if (device != null && device == _device)
						foreach (var app in AppsOf(Holder)) device.ShowBadge(app.ToString(), BadgeOf(app));
				};
				// A device is put away as a whole: nothing on its screen closes it.
				if (_device == null) _kit.Crm(crm, () => _kit.Button(_panel, "X", Panels.Width - 72, 20, 52, 52, UiKit.Look.Quiet, () => Open(Place.None), 24).transform.SetAsLastSibling());
			}
			BuildGoals();
			BuildOther();
			_works.Rebuild(LeftTop + (_goals == null ? 0 : 332), Playing);
			BuildMoney();
			if (_alert != null) Destroy(_alert.gameObject);
			_alert = null;
			_alertId = null;
			ShowAlert();
			_panelLive?.Invoke();
			// The message, when there is one, stays above everything.
			if (_message != null) _message.SetAsLastSibling();
		}

		/// <summary>The first steps, until the business stands on its own.</summary>
		void BuildGoals()
		{
			if (_goals != null) Destroy(_goals.gameObject);
			_goals = null;
			_goalsOpen = false;
			if (Playing || Game.Preview != null) return;
			var business = Game.Business;
			var steps = new (string text, bool done, Place place)[]
			{
				("Choose an interior", business.CurrentInterior != null, Place.Interior),
				("Choose a CRM plan", business.ProgramPlan != null, Place.Software),
				("Open the shop", business.State.Open || business.State.Total.Served > 0, Place.Shop),
				("Hire your first barista", business.Count(RoleIds.Barista) > 0, Place.Team),
			};
			var next = Array.FindIndex(steps, s => !s.done);
			if (next < 0) return;
			_goalsOpen = steps[next].place == Place.Shop;

			_goals = _kit.Card("FirstSteps", _safe, 24, LeftTop, 380, 78 + steps.Length * 60, Palette.Cream);
			_kit.Text(_goals, "First steps", 26, 14, 330, 44, 28, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < steps.Length; i++)
			{
				var step = steps[i];
				var y = 64 + i * 60;
				if (i == next)
				{
					_kit.Button(_goals, step.text, 18, y, 344, 52, UiKit.Look.Accent, () =>
					{
						if (step.place == Place.Team) _panels.ShowHiring(RoleIds.Barista);
						Open(step.place);
					}, 25);
					continue;
				}
				var dot = UiBuilder.Box("Dot", _goals, Vector2.up, Vector2.up, step.done ? Palette.Good : Palette.Disabled);
				dot.GetComponent<Image>().sprite = UiShapes.Circle(step.done);
				UiKit.Place(dot, 28, y + 15, 22, 22);
				_kit.Text(_goals, step.text, 64, y, 300, 52, 25, step.done ? Palette.Muted : Palette.Ink, TextAnchor.MiddleLeft, false, false);
			}
		}

		// ---- Messages ----

		void ShowWelcome()
		{
			_startSource = Game.Business.State.Source;
			_startLevel = Game.Business.State.Level;
			ShowStart();
		}

		string _startSource, _startLevel;

		/// <summary>Whose money, and how close to a real start.</summary>
		void ShowStart()
		{
			const float width = 1000f, inner = width - 96f, third = (inner - 32f) / 3f;
			var card = Message("Your first coffee shop", width, 720);
			var money = Business.MoneyOf(_startSource, _startLevel);
			_kit.Text(card, Texts.It("You have {0} and an empty room.\n\nChoose how it looks, buy a till, open the door and hire your team. One second is one minute in the shop, and the business keeps running when the game is closed.", UiKit.Money(money.All)), 48, 92, inner, 170, 25, Palette.Ink, TextAnchor.UpperLeft);

			void Choice(string title, float y, string[] ids, string chosen, Func<string, string> name, Func<string, string> about, Action<string> choose)
			{
				_kit.Text(card, title, 48, y, inner, 32, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
				for (var i = 0; i < ids.Length; i++)
				{
					var id = ids[i];
					_kit.Button(card, name(id), 48 + i * (third + 16f), y + 36, third, 54, id == chosen ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
					{
						choose(id);
						Game.ChooseStart(_startSource, _startLevel);
						ShowStart();
					}, 25).name = "Start " + id;
				}
				_kit.Text(card, about(chosen), 48, y + 94, inner, 34, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			}
			Choice("Whose money?", 270, SourceIds.All, _startSource, SourceName, id => id == SourceIds.Loan ? Texts.It("The bank gives {0} at {1}% a year, and you pay back for {2} months.", UiKit.Money(money.Other), Math.Round(Business.GoodRate * 100), Business.LoanMonths) : id == SourceIds.Partner ? Texts.It("A partner gives {0} and gets {1}% of the profit of each month.", UiKit.Money(money.Other), Math.Round(Business.PartnerShare * 100)) : Texts.It("Nobody waits for your money."), id => _startSource = id);
			Choice("How real?", 412, LevelIds.All, _startLevel, LevelName, id => money.Opening > 0 ? Texts.It("Repairs, papers and the deposit cost {0} on the day of the opening.", UiKit.Money(money.Opening)) : Texts.It("The room is ready, and nothing costs extra."), id => _startLevel = id);
			_kit.Button(card, "Choose an interior", 48, 612, inner, 76, UiKit.Look.Primary, () =>
			{
				CloseMessage();
				Open(Place.Interior);
			}, 30);
		}

		static string SourceName(string id) => id == SourceIds.Loan ? "A loan" : id == SourceIds.Partner ? "A partner" : "Own savings";
		static string LevelName(string id) => id == LevelIds.Hard ? "Hard" : id == LevelIds.Normal ? "Medium" : "Easy";

		/// <summary>The cards on the left begin under the money, and under the other shop when there is one.</summary>
		float LeftTop => Game.Company.Other == null ? 148 : 268;

		/// <summary>With two shops: how the other one is, and the way there.</summary>
		void BuildOther()
		{
			if (_other != null) Destroy(_other.gameObject);
			_other = null;
			_otherText = null;
			if (Playing || Game.Company.Other == null) return;
			_other = _kit.Card("Other", _safe, 24, 148, 380, 108, Palette.Cream);
			_otherText = _kit.Text(_other, "", 24, 6, 332, 36, 21, Palette.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Button(_other, Texts.It("Go to: {0}", Texts.It(Game.Company.Other.Location.Name)), 18, 44, 344, 52, UiKit.Look.Quiet, () => Game.GoToOther(), 23).name = "Go to the other";
			ShowOther();
		}

		void ShowOther()
		{
			var other = Game.Company.Other;
			if (_otherText == null || other == null) return;
			UiBuilder.SetText(_otherText, other.State.Open ? Texts.It("Other shop: today {0}", UiKit.Signed(other.State.Today.Profit)) : Texts.It("The other shop is closed"));
			_otherText.color = other.State.Open ? Palette.Ink : Palette.Danger;
		}

		void ShowWon() => ShowMessage("You did it!", "Every goal is reached: a shop that earns, no debts, a rating of 4.5 and a second door. The business goes on as long as you like.", "Back to the business", null);

		void ShowAway(AwayReport report)
		{
			var card = Message("While you were away", 760, 740);
			_kit.Text(card, Texts.It("{0} passed. Business days: {1}.", Texts.Duration(report.Away), UiKit.Whole(report.Days)), 48, 92, 664, 40, 28, Palette.Muted, TextAnchor.MiddleLeft, false, false);

			var rows = new (string name, string value, Color colour)[]
			{
				("Customers served", UiKit.Whole(report.Result.Served), Palette.Ink),
				("Left without coffee", UiKit.Whole(report.Result.Lost), report.Result.Lost > 0 ? Palette.Danger : Palette.Ink),
				("Sales", UiKit.Money(report.Result.Sales), Palette.Ink),
				("Thrown away", UiKit.Money(-report.Result.Waste), Palette.Ink),
				("Costs", UiKit.Money(-report.Result.Costs), Palette.Ink),
				("Failures and theft", Texts.It("{0} cases, {1}", UiKit.Whole(report.Result.Failures), UiKit.Money(-report.Result.Losses)), report.Result.Failures > 0 ? Palette.Danger : Palette.Ink),
				report.Other != null ? ("Profit of the other shop", UiKit.Signed(report.Other.Profit), report.Other.Profit < 0 ? Palette.Danger : Palette.Ink) : ("Rating", Texts.It("{0} to {1}", report.RatingBefore.ToString("0.0"), report.RatingAfter.ToString("0.0")), Palette.Ink),
				("Reviews", Texts.It("{0} good, {1} bad", report.GoodReviews, report.BadReviews), report.BadReviews > report.GoodReviews ? Palette.Danger : Palette.Ink),
			};
			for (var i = 0; i < rows.Length; i++)
			{
				_kit.Text(card, rows[i].name, 48, 146 + i * 45, 380, 43, 28, Palette.Ink, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, rows[i].value, 412, 146 + i * 45, 300, 43, 28, rows[i].colour, TextAnchor.MiddleRight, true, false);
			}
			_kit.Card("Line", card, 48, 508, 664, 3, Palette.Line, 0.1f);
			var profit = report.Result.Profit;
			_kit.Text(card, profit >= 0 ? "You earned" : "You lost", 48, 524, 300, 70, 34, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, UiKit.Signed(profit), 312, 524, 400, 70, 48, profit >= 0 ? Palette.Good : Palette.Danger, TextAnchor.MiddleRight, true, false);
			_kit.Button(card, report.OtherClosed ? "The other shop is closed: go there" : report.ClosedReason == null ? "Back to work" : "The shop is closed: see why", 48, 626, 664, 76, UiKit.Look.Primary, () =>
			{
				CloseMessage();
				if (report.Won) ShowWon();
				if (report.OtherClosed) Game.GoToOther();
				if (report.ClosedReason != null) ShowClosed(report.ClosedReason);
			}, 30);
			Game.Sounds.Play(ShopSound.DayEnd);
		}

		/// <summary>A program reports a failure. What no program sees only makes the money less.</summary>
		void ShowFailure(Activity activity, bool recorded)
		{
			if (Playing || !recorded || Current != Place.None || Time.unscaledTime < _nextNews) return;
			_nextNews = Time.unscaledTime + 12f;
			_floaters.Banner(JournalTexts.Title(activity) + "  " + UiKit.Money(activity.Money), Palette.Danger);
		}

		void ShowDay(Ledger day)
		{
			_floaters.Banner(Texts.It("{0} closed: {1}", Game.Business.Written(day.Day), UiKit.Signed(day.Profit)), day.Profit >= 0 ? Palette.Brand : Palette.Danger);
		}

		void ShowMessage(string title, string text, string button, Action then)
		{
			var card = Message(title, 760, 520);
			_kit.Text(card, text, 48, 104, 664, 290, 29, Palette.Ink, TextAnchor.UpperLeft);
			_kit.Button(card, button, 48, 412, 664, 76, UiKit.Look.Primary, () =>
			{
				CloseMessage();
				then?.Invoke();
			}, 30);
		}

		RectTransform Message(string title, float width, float height)
		{
			CloseMessage();
			// The dark back also stops clicks on the shop and the other screens.
			_message = (RectTransform)UiBuilder.Box("Message", _safe.parent, Vector2.zero, Vector2.one, new Color(Palette.BrandDark.r, Palette.BrandDark.g, Palette.BrandDark.b, 0.62f)).transform;
			var card = _kit.Card("Card", _message, 0, 0, width, height, Palette.Cream);
			card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
			card.anchoredPosition = Vector2.zero;
			_kit.Text(card, title, 48, 30, width - 96, 60, 42, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			return card;
		}

		void CloseMessage()
		{
			if (_message != null) Destroy(_message.gameObject);
			_message = null;
		}

		// ---- Every frame ----

		void Update()
		{
			if (_safe == null) return;
			if (Screen.safeArea != _lastSafe) FitSafeArea();
			var input = EngineInput.Default;
			if (_message == null && input.UI.Pause.WasPressedThisFrame())
			{
				if (Playing && Holder == null) _play.TogglePause();
				else if (Game.Preview != null) Game.EndPreview(true);
				else if (Holder != null) Open(Place.None);
				else Open(Current == Place.None ? Place.Menu : Place.None);
			}
			Overhead.enabled = _message == null && !Playing;
			_play.Update();
			_signs.Update();
			_worksView.Update();
			_brandView.Update();
			if (Playing && Holder == null && _message == null && input.Player.ToggleView.WasPressedThisFrame()) OpenDevice(Game.Play.DeviceOf);
			// The review comes when the cup is empty.
			if (_showVisitAt > 0f && Time.unscaledTime >= _showVisitAt && Game.Play.CanTakeDevice)
			{
				_showVisitAt = 0f;
				if (Playing && Game.Play.RoleId == RoleIds.Client) OpenDevice(RoleIds.Client, Place.Visit);
			}

			var state = Game.Business.State;
			// Money rolls to its new value instead of jumping.
			_shownCash = Math.Abs(state.Cash - _shownCash) < 1 ? state.Cash : _shownCash + (state.Cash - _shownCash) * (1 - Math.Exp(-9 * Time.unscaledDeltaTime));
			UiBuilder.SetText(_cash, UiKit.Money(_shownCash));
			_cash.color = state.Cash < 0 ? Palette.Danger : Palette.Ink;

			if (Time.unscaledTime >= _nextLive)
			{
				_nextLive = Time.unscaledTime + 0.25f;
				ShowNumbers(state);
				ShowOther();
				ShowAlert();
				_works.Update();
				if (_money != null != WantsMoney || _doors != null != WantsDoors) BuildMoney();
				_device?.ShowTime(Game.Business.ClockHours);
				// Menu, stock and alerts are the work of a manager, the page that of marketing.
				var works = Playing && Game.Play.AsOwner ? Game.Play.RoleId : Holder;
				if (Playing && Holder != null && (works == RoleIds.Manager && Current != Place.Page || works == RoleIds.Marketing)) Game.Business.PlayerWorks();
				_panelLive?.Invoke();
			}
			_floaters.Update(Game.Staff.Tags);
		}

		/// <summary>Somebody of the team does nothing: the owner can call them back at once.</summary>
		void ShowAlert()
		{
			var idle = Playing || Game.Preview != null || Game.Business.Renovating || Game.Business.Idle.Count == 0 ? null : Game.Business.Idle[0];
			if (_alertId == idle?.Id) return;
			_alertId = idle?.Id;
			if (_alert != null) Destroy(_alert.gameObject);
			_alert = null;
			if (idle == null) return;
			_alert = _kit.Card("Alert", _safe, 24, LeftTop + (_goals == null ? 0 : 332) + _works.Height + (_money == null ? 0 : 144) + (_doors == null ? 0 : 144), 380, 164, Palette.Cream);
			_kit.Text(_alert, Texts.It("{0}: on the phone", Texts.It(idle.Name)), 24, 10, 332, 38, 26, Palette.Danger, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_alert, idle.RoleId == RoleIds.Barista || idle.RoleId == RoleIds.Cashier ? "The queue stands still and guests leave." : "The work is not done now.", 24, 48, 332, 34, 21, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Button(_alert, "Back to work, please!", 18, 92, 344, 56, UiKit.Look.Accent, () => Game.Talk(idle.Id), 25).name = "Call back";
			if (_message != null) _message.SetAsLastSibling();
		}

		bool WantsMoney => !Playing && Game.Preview == null && Game.Business.NeedsMoney;

		/// <summary>Not while the first steps have a button of their own for it.</summary>
		bool WantsDoors => !Playing && !_goalsOpen && Game.Preview == null && !Game.Business.State.Open && Game.Business.CanOpen;

		/// <summary>A closed shop: one button opens it. And no money: where it can come from.</summary>
		void BuildMoney()
		{
			if (_doors != null) DestroyImmediate(_doors.gameObject);
			if (_money != null) DestroyImmediate(_money.gameObject);
			_doors = _money = null;
			var top = LeftTop + (_goals == null ? 0 : 332) + _works.Height;
			if (WantsDoors)
			{
				_doors = _kit.Card("ClosedShop", _safe, 24, top, 380, 132, Palette.Cream);
				_kit.Text(_doors, "The shop is closed", 24, 10, 332, 40, 25, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Button(_doors, "Open the shop", 18, 58, 344, 58, UiKit.Look.Primary, Game.OpenShop, 25).name = "OpenDoors";
				top += 144;
				if (_message != null) _message.SetAsLastSibling();
			}
			if (!WantsMoney) return;
			_money = _kit.Card("NoMoney", _safe, 24, top, 380, 132, Palette.Cream);
			// The shop may have cash and still owe more than that.
			_kit.Text(_money, Game.Business.State.Cash < 0 ? "The account is below zero" : "Debts are bigger than money", 24, 10, 332, 40, 25, Palette.Danger, TextAnchor.MiddleLeft, true, false);
			_kit.Button(_money, "Find money", 18, 58, 344, 58, UiKit.Look.Danger, OpenMoney, 25).name = "Find money";
			if (_message != null) _message.SetAsLastSibling();
		}

		/// <summary>The tablet of the manager or the owner asks for attention.</summary>
		bool Waits => Panels.NeedsLook(Game.Business, RoleIds.Manager) || Panels.NeedsLook(Game.Business, RoleIds.Owner);

		/// <summary>The buttons tell how many reviews and failures are new.</summary>
		string NameOf(Place place)
		{
			if (place == Place.Work && Waits) return "Work (!)";
			if (place == Place.Shop && Game.Business.SomethingRunsOut) return "Shop (!)";
			if (place == Place.Software) return "CRM";
			var failures = Game.Business.State.Journal.UnseenFailures;
			return place == Place.Alerts && failures > 0 ? Texts.It("Alerts ({0})", failures) : place.ToString();
		}

		void ShowNumbers(BusinessState state)
		{
			var business = Game.Business;
			Texts.SetState(_nav[Place.Work], true, Current == Place.Work ? UiKit.Look.Primary : Waits ? UiKit.Look.Danger : UiKit.Look.Quiet, NameOf(Place.Work));
			UiBuilder.SetText(_today, Texts.It("Today {0}", UiKit.Signed(state.Today.Profit)));
			UiBuilder.SetText(_clock, business.Written(business.Day) + "   " + UiKit.Clock(business.ClockHours));
			UiBuilder.SetText(_status, !state.Open ? Texts.It("Closed") : business.Renovating ? Texts.It("Renovation: opens on {0}", business.Written(state.ReadyDay)) : business.Moving ? Texts.It("Moving: opens on {0}", business.Written(state.ReadyDay)) : business.IsNight ? Texts.It("Night: opens at 08:00") : business.SupplyNow == Supply.Closed ? Texts.It(business.NoPowerNow ? "No power: the doors are closed" : "No water: the doors are closed") : business.SupplyNow == Supply.Candles ? Texts.It("Open by candlelight, {0} waiting", state.Queue) : state.Queue == 0 ? Texts.It("Open, no queue") : Texts.It("Open, {0} waiting", state.Queue));
			UiBuilder.SetText(_date, OutsideTexts.Today(business));
			UiBuilder.SetText(_next, OutsideTexts.Next(business, out var bad));
			_next.color = bad ? Palette.Danger : Palette.Brand;
			UiBuilder.SetText(_rating, Texts.It("Rating {0} / 5", state.Rating.ToString("0.0")));
			UiBuilder.SetText(_condition, Texts.It("Clean {0}%   Served {1}", Math.Round(state.Cleanliness * 100), UiKit.Whole(state.Today.Served)));
		}
	}
}

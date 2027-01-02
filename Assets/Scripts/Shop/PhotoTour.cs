using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Street;

#if COFFEE_TOUR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using ITKamianets.Engine.Work;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Takes pictures of the whole game by itself, for checking the look and for the website. Exists only in the player made
	/// by Coffee Shop > Build Photo Tour: <c>CoffeeShopTour.exe -shots folder [-ukrainian] [-roles] [-social] [-stock] [-team] [-bills] [-menu] [-place] [-equipment] [-outside] [-streets] [-guests] [-goals] [-devices] [-service] [-from number]</c>. It has its own save and clock.
	/// </summary>
	public sealed class PhotoTour : MonoBehaviour
	{
		static string _folder;
		static long _start;
		static float _speed = 1f;
		static double _time;
		CoffeeShopGame _game;
		GameScreens _screens;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		static void Begin()
		{
			var args = Environment.GetCommandLineArgs();
			var at = Array.IndexOf(args, "-shots");
			_folder = at >= 0 ? args[at + 1] : Path.Combine(Application.temporaryCachePath, "shots");
			Directory.CreateDirectory(_folder);
			var save = Path.Combine(Application.temporaryCachePath, "tour-" + Guid.NewGuid().ToString("N"));
			Say.Fixed = Array.IndexOf(args, "-ukrainian") >= 0 ? Language.Ukrainian : Array.IndexOf(args, "-myanmar") >= 0 ? Texts.Myanmar : Language.English;
			_start = CoffeeShopGame.RealNow();
			CoffeeShopGame.SaveDirectory = save;
			CoffeeShopGame.NewSeed = () => 0;
			CoffeeShopGame.Today = () => new System.DateTime(2027, 3, 1);
			CoffeeShopGame.Now = () => _start + (long)(_time * 1000);
			var tour = new GameObject("PhotoTour").AddComponent<PhotoTour>();
			DontDestroyOnLoad(tour.gameObject);
		}

		void Update() => _time += Time.unscaledDeltaTime * _speed;

		IEnumerator Shot(string name, float wait = 0.6f)
		{
			yield return new WaitForSecondsRealtime(wait);
			ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
			yield return null;
			yield return null;
		}

		void CloseMessage()
		{
			foreach (var button in FindObjectsByType<UnityEngine.UI.Button>())
				if (button.transform.parent != null && button.transform.parent.name == "Card" && !button.name.StartsWith("Start ")) { button.onClick.Invoke(); return; }
		}

		/// <summary>Watches the shop at a higher speed until the clock shows this hour.</summary>
		IEnumerator Until(double hour)
		{
			_speed = 40f;
			var limit = Time.unscaledTime + 90f;
			while (Time.unscaledTime < limit && (_game.Business.IsNight || Math.Abs(_game.Business.ClockHours - hour) > 0.2)) yield return null;
			_speed = 1f;
		}

		/// <summary>Only the shifts: a picture of every step of every role, in the first person view.</summary>
		IEnumerator Roles()
		{
			CloseMessage();
			_game.Business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			_screens.Open(GameScreens.Place.Work);
			yield return Shot("00-roles");
			var number = 0;
			// "-from 6" begins with the sixth role.
			var arguments = Environment.GetCommandLineArgs();
			var from = Array.IndexOf(arguments, "-from");
			var first = from >= 0 && from + 1 < arguments.Length ? int.Parse(arguments[from + 1]) : 1;
			foreach (var role in Catalog.Roles)
			{
				if (++number < first) continue;
				_game.Business.State.Cash = 400000;
				_game.UseInterior(Catalog.Interiors[(number - 1) % 3].Id);
				_game.StartShift(role.Id);
				var play = _game.Play;
				yield return Shot(number + "-" + role.Id + "-start", 0.3f);
				var step = 0;
				var watched = 0;
				JobStep last = null;
				while (play.Playing && play.Job.Done == 0)
				{
					if (play.Job.Step == null)
					{
						yield return null;
						continue;
					}
					if (play.Job.Showing)
					{
						// Watch the colleague from where the shift begins.
						play.LookAt(play.Mentor.Place + Vector3.up * 1.2f);
						if (last != play.Job.Step && watched < 3)
						{
							last = play.Job.Step;
							yield return Shot(number + "-" + role.Id + "-0-shown-" + ++watched, 1.6f);
						}
						yield return null;
						continue;
					}
					var target = play.NextSpot();
					if (target != null) play.GoTo(target, play.Job.Step.Kind == StepKind.Photo);
					var at = play.Job.Step;
					var name = number + "-" + role.Id + "-" + ++step + "-" + at.Kind;
					yield return Shot(name, step == 1 ? 2.5f : 0.6f);
					if (step == 1)
					{
						play.LookAt(play.Mentor.Place + Vector3.up * 1.2f);
						yield return Shot(name + "-colleague", 0.2f);
						if (target != null) play.GoTo(target, at.Kind == StepKind.Photo);
					}
					while (play.Playing && play.Job.Step == at)
					{
						if (at.Kind == StepKind.Ask && play.Job.Asking) yield return Shot(name + "-open", 0.1f);
						AutoWorker.Work(play);
						if (play.Playing && play.Job.Running && play.Job.Progress > 0.3 && play.Job.Progress < 0.32) yield return Shot(name + "-needle", 0f);
						yield return null;
					}
				}
				yield return Shot(number + "-" + role.Id + "-end", 0.2f);
				if (number <= 2)
				{
					// The same work later: checked, then alone.
					foreach (var skill in Learning.Of(role.Id)) _game.Business.State.Learned[skill.Id] = skill.Needed / 2;
					yield return Next(play);
					yield return Shot(number + "-" + role.Id + "-later-checked", 2f);
					foreach (var skill in Learning.Of(role.Id)) _game.Business.State.Learned[skill.Id] = skill.Needed;
					while (play.Job.Step != null)
					{
						AutoWorker.Work(play);
						yield return null;
					}
					yield return Next(play);
					yield return Shot(number + "-" + role.Id + "-later-alone", 0.5f);
				}
				_game.EndShift();
				yield return null;
				if (number == 1) yield return Shot("9-summary", 0.2f);
				CloseMessage();
			}
			yield return Shot("9-above", 0.5f);
			Debug.Log("[CoffeeShop] Tour finished, " + Mathf.RoundToInt(1f / Time.smoothDeltaTime) + " fps");
			Application.Quit();
		}

		/// <summary>Waiter Cloud on every device: screens in the shop, the watch, the tablets, and a visit as a guest.</summary>
		/// <summary>The ways to order: the settings of the owner, the till, a guest in each way and a waiter.</summary>
		IEnumerator Service()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Pro);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			for (var i = 0; i < 200; i++) business.Advance(1);
			_screens.OpenDevice(RoleIds.Owner, GameScreens.Place.Service);
			yield return Shot("s0-owner-service");
			_screens.Open(GameScreens.Place.Work);
			yield return Shot("s0-work");
			_screens.Open(GameScreens.Place.Team);
			Press("Team people");
			yield return Shot("s0-team");
			_screens.Open(GameScreens.Place.None);
			var play = _game.Play;
			foreach (var role in new[] { RoleIds.Cashier, RoleIds.Waiter })
			{
				business.MarkShown(role);
				_game.StartShift(role);
				yield return Walk("s1-" + role, 2);
				CloseMessage();
			}
			foreach (VisitWay way in Enum.GetValues(typeof(VisitWay)))
				for (var toGo = 0; toGo < (way == VisitWay.Phone ? 2 : 1); toGo++)
				{
					AutoWorker.Taste = (int)way;
					_game.StartShift(RoleIds.Client);
					// First the way, then "here" or "to go".
					if (way == VisitWay.Phone) StartCoroutine(Then(toGo));
					yield return Walk("s2-" + way + toGo, 1);
					AutoWorker.Taste = 0;
					_screens.Open(GameScreens.Place.None);
					CloseMessage();
				}

			IEnumerator Then(int taste)
			{
				while (play.Job is ClientJob client && client.Way != VisitWay.Phone) yield return null;
				AutoWorker.Taste = taste;
			}

			// A picture when a step begins, one when a question is open and one of the phone while waiting.
			IEnumerator Walk(string name, int tasks)
			{
				var number = 0;
				object last = null;
				var asked = false;
				var end = Time.realtimeSinceStartup + 120f;
				while (play.Playing && play.Job.Done < tasks && Time.realtimeSinceStartup < end)
				{
					var step = play.Job.Step;
					if (step == null)
					{
						yield return null;
						continue;
					}
					if (step != last)
					{
						last = step;
						asked = false;
						if (play.NextSpot() != null) play.GoTo(play.NextSpot());
						yield return Shot(name + "-" + number++.ToString("00"), 0.7f);
						if (step.Kind == StepKind.Watch)
						{
							_screens.OpenDevice(play.RoleId);
							yield return Shot(name + "-" + number++.ToString("00") + "-phone", 0.4f);
							_screens.Open(GameScreens.Place.None);
						}
					}
					if (play.Job.Asking && !asked)
					{
						asked = true;
						yield return Shot(name + "-" + number++.ToString("00") + "-ask", 0.5f);
						if (step.Kind == StepKind.Enter)
						{
							while (play.Job.Entered.Count < step.Wanted.Length)
							{
								AutoWorker.Work(play);
								yield return null;
							}
							yield return Shot(name + "-" + number++.ToString("00") + "-entered", 0.4f);
						}
					}
					AutoWorker.Work(play);
					yield return null;
				}
				yield return Shot(name + "-end", 1.6f);
				if (play.Playing) _game.EndShift();
				yield return null;
			}
		}

		/// <summary>What the owner decides: programs, a new interior from the look to the opening, the brand and investors.</summary>
		/// <summary>Every screen of Waiter Cloud after some weeks of work.</summary>
		IEnumerator Crm()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			business.NameBrand("Bean There");
			_game.ChoosePlan(PlanIds.Pro);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			Take(RoleIds.Marketing);
			_game.AddItem("Lavender raf", "cappuccino", Extra.Syrup, 110);
			for (var i = 0; i < Business.DayTicks * 33 + 500; i++) business.Advance(1);
			CloseMessage();
			foreach (var app in GameScreens.AppsOf(RoleIds.Manager))
			{
				_screens.OpenDevice(RoleIds.Manager, app);
				yield return Shot("c1-manager-" + app);
				if (app != GameScreens.Place.Shop) continue;
				Press("Shop menu");
				yield return Shot("c1-manager-menu");
				Press("Add item");
				yield return Shot("c1-manager-new-item");
			}
			foreach (var app in GameScreens.AppsOf(RoleIds.Owner))
			{
				_screens.OpenDevice(RoleIds.Owner, app);
				yield return Shot("c2-owner-" + app);
				if (app != GameScreens.Place.Reports) continue;
				foreach (var tab in new[] { "receipts", "bills", "goals", "investors" })
				{
					Press("Report " + tab);
					yield return Shot("c2-owner-" + tab);
				}
			}
			foreach (var app in GameScreens.AppsOf(RoleIds.Marketing))
			{
				_screens.OpenDevice(RoleIds.Marketing, app);
				yield return Shot("c3-marketing-" + app);
			}
			_screens.Open(GameScreens.Place.Software);
			yield return Shot("c4-crm");
			Press("In your shop");
			yield return Shot("c4-crm-shop");
			_screens.Open(GameScreens.Place.None);
			foreach (var id in new[] { RoleIds.Barista, RoleIds.PastryCook, RoleIds.Chef, RoleIds.Purchasing })
				foreach (var app in GameScreens.AppsOf(id))
				{
					if (app == GameScreens.Place.Page) continue;
					_screens.OpenDevice(id, app);
					yield return Shot("c4-" + id + "-" + app);
				}
			_screens.Open(GameScreens.Place.Work);
			yield return Shot("c4-work");
			_screens.Open(GameScreens.Place.Team);
			yield return Shot("c4-team");
			_screens.Open(GameScreens.Place.None);
			_screens.Open(GameScreens.Place.Team);
			Press("Team people");
			yield return Shot("c4-team-people");
			_screens.Open(GameScreens.Place.None);
			foreach (var id in new[] { RoleIds.Cashier, RoleIds.Barista, RoleIds.PastryCook, RoleIds.Chef, RoleIds.Waiter, RoleIds.Cleaner, RoleIds.Manager, RoleIds.Purchasing, RoleIds.Accountant, RoleIds.Marketing, RoleIds.Owner })
			{
				business.MarkShown(id);
				while (business.IsNight) business.Advance(30);
				_game.StartShift(id);
				var play = _game.Play;
				var end = Time.realtimeSinceStartup + 12f;
				while (play.Job.Step == null && Time.realtimeSinceStartup < end) yield return null;
				// Banknotes: the change is counted on the screen.
				if (business.MyOrder != null) business.MyOrder.Card = false;
				for (var step = 0; step < 3 && play.Job.Step != null; step++)
				{
					if (play.NextSpot() != null && id != RoleIds.Cleaner) play.GoTo(play.NextSpot());
					yield return Shot("c5-" + id + "-" + step, 1.2f);
					var at = play.Job.Step;
					end = Time.realtimeSinceStartup + 8f;
					var asked = false;
					while (play.Playing && play.Job.Step == at && at != null && Time.realtimeSinceStartup < end)
					{
						if (play.Job.Asking && !asked)
						{
							asked = true;
							yield return Shot("c5-" + id + "-" + step + "-ask", 0.6f);
						}
						AutoWorker.Work(play);
						yield return null;
					}
				}
				if (id == RoleIds.Owner) yield return Shot("c5-owner-0", 1.2f);
				if (RoleDevices.Of(id) == RoleDevices.Kind.Screen)
				{
					while (play.Job.Running && Time.realtimeSinceStartup < end + 10f)
					{
						AutoWorker.Work(play);
						yield return null;
					}
					play.LookAt(_screens.DeviceScreen.transform.position);
					yield return Shot("c5-" + id + "-screen", 0.4f);
				}
				_game.EndShift();
				yield return null;
				CloseMessage();
			}
			Application.Quit();
		}

		IEnumerator Owner()
		{
			CloseMessage();
			var business = _game.Business;
			_screens.Open(GameScreens.Place.Interior);
			yield return Shot("o0-vroom-new");
			Press("Tab interior");
			yield return Shot("o0-interiors-new");
			_game.StartPreview(InteriorIds.Cozy);
			yield return Shot("o0-first-look");
			_game.UseInterior(InteriorIds.Cozy);
			business.State.Cash = 150000;
			_screens.Open(GameScreens.Place.Software);
			yield return Shot("o1-plans-new");
			_game.ChoosePlan(PlanIds.Pro);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 4 + 200);
			_game.ChoosePlan(PlanIds.Free);
			yield return Shot("o1-plans-change");
			_screens.Open(GameScreens.Place.Team);
			Press("Team find");
			yield return Shot("o2-edudb");
			_screens.Open(GameScreens.Place.Software);
			Press("In your shop");
			yield return Shot("o2-more");
			Press("Programs");
			_screens.Open(GameScreens.Place.Brand);
			yield return Shot("o3-brand-new");
			business.NameBrand("Кав’ярня Ранок");
			business.ColourBrand(1);
			foreach (var id in new[] { BrandIds.Logo, BrandIds.Sign, BrandIds.Uniform, BrandIds.Cups }) _game.BuyBrand(id);
			_game.StartCampaign(BrandIds.Online);
			yield return Shot("o3-brand");
			_screens.OpenDevice(RoleIds.Marketing, GameScreens.Place.Brand);
			yield return Shot("o3-brand-phone");
			_screens.OpenDevice(RoleIds.Manager, GameScreens.Place.Brand);
			yield return Shot("o3-brand-manager");
			_screens.Open(GameScreens.Place.Team);
			yield return Shot("o3-team");
			Press("Team people");
			yield return Shot("o3-team-people");
			_screens.Open(GameScreens.Place.None);
			yield return Shot("o4-sign", 2f);
			_screens.Open(GameScreens.Place.Page);
			yield return Shot("o4-page");
			_screens.Open(GameScreens.Place.Interior);
			Press("Tab interior");
			yield return Shot("o5-interiors");
			_game.StartPreview(InteriorIds.Loft);
			yield return Shot("o5-look", 1.2f);
			_game.Renovate(true);
			yield return Shot("o6-works", 3f);
			_game.StartShift(RoleIds.Owner);
			yield return Shot("o6-works-inside", 2f);
			_game.EndShift();
			yield return null;
			CloseMessage();
			while (business.WorksDone < 0.6) business.Advance(20);
			yield return Shot("o7-works-half", 3f);
			while (business.Renovating) business.Advance(20);
			business.Advance(250);
			yield return Shot("o8-new-room", 3f);
			business.State.Cash = -7000;
			yield return Shot("o9-no-money");
			Press("Find money");
			yield return Shot("o9-investors");
			_game.TakeInvestor(business.InvestorOffers()[1]);
			yield return Shot("o9-investors-one");
			Press("Report money");
			yield return Shot("o9-money");
			_screens.Open(GameScreens.Place.None);
		}

		/// <summary>Devices in the hand, the door to the street, and with "-room (project id)" the same in a room from VRoom.</summary>
		IEnumerator Door()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 1000000;
			_game.ChoosePlan(PlanIds.Pro);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			for (var i = 0; i < 90; i++) business.Advance(1);
			_screens.OpenDevice(RoleIds.Owner);
			yield return Shot("w1-tablet-above");
			_screens.OpenDevice(RoleIds.Marketing);
			yield return Shot("w1-phone-above");
			_screens.Open(GameScreens.Place.None);
			_game.CloseShop();
			_screens.Open(GameScreens.Place.None);
			yield return Shot("w1-closed", 1f);
			_game.StartShift(RoleIds.Owner);
			yield return Shot("w1-owner-closed", 1f);
			_game.OpenShop();
			foreach (var app in new[] { GameScreens.Place.Shop, GameScreens.Place.Shifts, GameScreens.Place.Recipes })
			{
				_screens.OpenDevice(RoleIds.Owner, app);
				yield return Shot("w1-owner-" + app);
			}
			foreach (var role in new[] { RoleIds.Marketing, RoleIds.Waiter, RoleIds.Barista })
			{
				business.MarkShown(role);
				_game.TakeOver(role);
				yield return Shot("w1-owner-as-" + role, 1.5f);
			}
			_screens.OpenDevice(RoleIds.Owner, GameScreens.Place.Shifts);
			yield return Shot("w1-owner-shifts-busy");
			_game.EndShift();
			yield return null;
			CloseMessage();
			yield return AtTheDoor("w2-built");
			var args = Environment.GetCommandLineArgs();
			var room = Array.IndexOf(args, "-room");
			if (room < 0) yield break;
			_game.Rooms.Load(args[room + 1], true);
			while (_game.Rooms.Loading != null) yield return null;
			if (_game.Rooms.Problem != null)
			{
				Debug.LogError("[PhotoTour] The room did not load: " + _game.Rooms.Problem);
				yield break;
			}
			_game.UseInterior(RoomInterior.IdOf(args[room + 1]));
			yield return Shot("w3-room", 2f);
			yield return AtTheDoor("w4-room");
			foreach (var role in new[] { RoleIds.Cashier, RoleIds.Barista })
			{
				business.MarkShown(role);
				_game.StartShift(role);
				var play = _game.Play;
				yield return Shot("w5-" + role + "-0", 1.5f);
				play.LookAt(_screens.DeviceScreen.transform.position);
				yield return Shot("w5-" + role + "-1", 0.6f);
				play.Motor.Teleport(role == RoleIds.Cashier ? _game.Layout.Plan.Till : _game.Layout.Plan.Till + Vector3.right * 0.8f, 0f);
				play.LookAt(_screens.DeviceScreen.transform.position);
				yield return Shot("w5-" + role + "-guest-side", 0.6f);
				_game.EndShift();
				yield return null;
				CloseMessage();
			}
		}

		IEnumerator AtTheDoor(string name)
		{
			var (business, play) = (_game.Business, _game.Play);
			while (!business.DoorsAreOpen) business.Advance(10);
			_game.StartShift(RoleIds.Client);
			yield return Shot(name + "-guest-start", 1.5f);
			_screens.OpenDevice(RoleIds.Client);
			yield return Shot(name + "-guest-phone");
			_screens.Open(GameScreens.Place.None);
			while (business.DoorsAreOpen) business.Advance(10);
			yield return Shot(name + "-guest-closed", 1f);
			_game.EndShift();
			yield return null;
			CloseMessage();
			while (!business.DoorsAreOpen) business.Advance(10);
			while (business.ClockHours < 12) business.Advance(10);
			business.MarkShown(RoleIds.Manager);
			_game.StartShift(RoleIds.Manager);
			_screens.OpenDevice(RoleIds.Manager);
			yield return Shot(name + "-manager-tablet");
			_screens.Open(GameScreens.Place.None);
			play.Motor.Teleport(_game.Layout.Plan.LookIn()[1], 180f);
			play.View.SetLook(180f, 2f);
			yield return Shot(name + "-out-of-the-door");
			play.Motor.Teleport(_game.Layout.Plan.LookIn()[0] + Vector3.back * 1.2f, 180f);
			play.View.SetLook(180f, 2f);
			yield return Shot(name + "-a-few-more-steps");
			play.View.SetLook(20f, 0f);
			yield return Shot(name + "-from-the-street");
			play.Motor.Teleport(_game.Layout.Plan.LookIn()[0] + Vector3.back * 2.4f, 180f);
			yield return Shot(name + "-left", 0.8f);
			CloseMessage();
		}

		IEnumerator Devices()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Pro);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			for (var i = 0; i < 90; i++) business.Advance(1);
			_screens.Open(GameScreens.Place.Work);
			yield return Shot("d0-work");
			_screens.Open(GameScreens.Place.Software);
			Press("In your shop");
			yield return Shot("d1-more-software");
			Press("Programs");
			foreach (var app in GameScreens.AppsOf(RoleIds.Manager))
			{
				_screens.OpenDevice(RoleIds.Manager, app);
				yield return Shot("d2-manager-" + app);
			}
			_screens.OpenDevice(RoleIds.Owner);
			yield return Shot("d2-owner-Reports");
			_screens.Open(GameScreens.Place.None);
			var number = 0;
			foreach (var role in Catalog.Roles)
			{
				number++;
				business.MarkShown(role.Id);
				_game.UseInterior(Catalog.Interiors[number % 3].Id);
				_game.StartShift(role.Id);
				var play = _game.Play;
				while (play.Job.Step == null) yield return null;
				for (var step = 0; step < 2; step++)
				{
					if (play.NextSpot() != null && role.Id != RoleIds.Cleaner) play.GoTo(play.NextSpot(), play.Job.Step.Kind == StepKind.Photo);
					yield return Shot("d3-" + number + "-" + role.Id + "-" + step, 1.2f);
					var at = play.Job.Step;
					while (play.Playing && play.Job.Step == at && at != null)
					{
						AutoWorker.Work(play);
						yield return null;
					}
				}
				if (RoleDevices.Of(role.Id) == RoleDevices.Kind.Screen)
				{
					play.LookAt(_screens.DeviceScreen.transform.position);
					yield return Shot("d3-" + number + "-" + role.Id + "-screen", 0.4f);
				}
				if (role.Id == RoleIds.Marketing)
				{
					while (play.Job.Done == 0)
					{
						AutoWorker.Work(play);
						yield return null;
					}
					while (!play.CanTakeDevice) yield return null;
					// Three guests who know the shop; one of them stopped coming.
					for (var i = 0; i < 3; i++)
						business.State.Regulars.Add(new Regular { Id = ++business.State.LastRegularId, Name = Catalog.GuestNames[i], Drink = "latte", Budget = 300, Hour = i, Trust = 0.3 + 0.3 * i, LastDay = business.Day - (i == 1 ? 8 : 1), Visits = i + 1, Known = true });
					foreach (var tab in new[] { "Page posts", "Page feedback", "Page people" })
					{
						_screens.OpenDevice(role.Id);
						Press(tab);
						yield return Shot("d6-phone-" + tab.Replace(' ', '-'));
					}
					Press("Page posts");
					yield return null;
					Press("Post " + business.State.Page.LastId);
					yield return Shot("d6-phone-post");
					_screens.Open(GameScreens.Place.None);
				}
				_game.EndShift();
				yield return null;
				CloseMessage();
			}
			_game.UseInterior(InteriorIds.Cozy);
			_game.StartShift(RoleIds.Owner);
			yield return Shot("d4-owner", 1.2f);
			_screens.OpenDevice(RoleIds.Owner);
			yield return Shot("d4-owner-tablet");
			_game.EndShift();
			yield return null;
			CloseMessage();
			_game.StartShift(RoleIds.Client);
			yield return Shot("d5-client-0", 1.2f);
			var seen = 0;
			JobStep last = null;
			while (_game.Play.Job.Done == 0)
			{
				if (_game.Play.Job.Step != null && _game.Play.Job.Step != last)
				{
					last = _game.Play.Job.Step;
					if (_game.Play.NextSpot() != null) _game.Play.GoTo(_game.Play.NextSpot());
					yield return Shot("d5-client-" + ++seen, 1f);
				}
				AutoWorker.Work(_game.Play);
				if (_game.Play.Job.Asking) yield return Shot("d5-client-menu", 0.2f);
				yield return null;
			}
			yield return Shot("d5-client-review", 2.5f);
			_screens.Open(GameScreens.Place.None);
			_game.EndShift();
			yield return Shot("d5-client-end");
			Application.Quit();
		}

		/// <summary>Only the page, the reviews and people who do nothing.</summary>
		IEnumerator Social()
		{
			CloseMessage();
			_game.Business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			foreach (var role in Catalog.Roles)
				if (role.Id != RoleIds.Manager) Take(role.Id);
			_game.StartShift(RoleIds.Marketing);
			_game.Business.MarkShown(RoleIds.Marketing);
			_game.Play.TakeOver();
			while (_game.Play.Job.Done < 2)
			{
				AutoWorker.Work(_game.Play);
				yield return null;
			}
			_game.EndShift();
			CloseMessage();
			_game.Business.Advance(Business.DayTicks * 3);
			_game.UseInterior(InteriorIds.Garden);
			_game.Business.Advance(Business.DayTicks * 3);
			_game.UseInterior(InteriorIds.Loft);
			for (var i = 0; i < 20000 && _game.Business.Idle.Count == 0; i++) _game.Business.Advance(1);
			yield return Shot("s1-idle", 3f);
			_screens.Open(GameScreens.Place.Team);
			Press("Team people");
			yield return Shot("s2-team");
			_screens.Open(GameScreens.Place.Page);
			yield return Shot("s3-page");
			Press("Post " + _game.Business.State.Page.Posts[1].Id);
			yield return Shot("s4-post");
			Press("Page feedback");
			yield return Shot("s5-feedback");
			Press("Page posts");
			_screens.Open(GameScreens.Place.None);
			_game.Business.MarkShown(RoleIds.Barista);
			_game.StartShift(RoleIds.Barista);
			while (_game.Play.Job.Step == null) yield return null;
			_game.Play.GoTo(_game.Play.NextSpot());
			yield return Shot("s6-guest-waits", 4f);
			yield return Shot("s7-angry", 14f);
			while (_game.Business.MyOrder != null) yield return null;
			yield return Shot("s8-left", 0.3f);
			Application.Quit();
		}

		/// <summary>Only what goes wrong and what the programs record.</summary>
		IEnumerator Failures()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Cozy);
			_game.ChoosePlan(PlanIds.Pro);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 9 + 200);
			_screens.Open(GameScreens.Place.None);
			var theft = new ITKamianets.Engine.Journal.Activity { Kind = ActivityIds.DessertTheft, App = SoftwareIds.Stock, Money = -90, Count = 2, Negative = true };
			var stolen = false;
			_game.Crowd.Stolen += (what, place) => stolen = true;
			_game.Crowd.Thief(ShopPlaces.Display, theft);
			while (!stolen) yield return null;
			yield return Shot("f1-thief", 0.4f);
			var ran = false;
			_game.Crowd.RanOff += (sale, place) => ran = true;
			_game.Crowd.Serve(new Sale { Drink = "Latte", Amount = 85, Unpaid = true });
			while (!ran) yield return null;
			yield return Shot("f2-did-not-pay", 0.4f);
			_screens.Open(GameScreens.Place.Software);
			yield return Shot("f3-programs");
			_screens.Open(GameScreens.Place.Alerts);
			yield return Shot("f4-failures");
			var claim = business.State.Journal.Latest.Last(a => business.AnswerTo(a) == FailureAnswer.Claim);
			_game.HandleFailure(claim.Id);
			yield return Shot("f5-claimed", 0.4f);
			Press("Journal everything");
			yield return Shot("f6-everything");
			_screens.Open(GameScreens.Place.Reports);
			yield return Shot("f7-reports");
			_screens.Open(GameScreens.Place.None);
			var clock = CoffeeShopGame.Now;
			CoffeeShopGame.Now = () => clock() + 3 * 3600 * 1000;
			yield return Shot("f8-away", 1f);
			Application.Quit();
		}

		/// <summary>The start, the goals, the loan, and two shops.</summary>
		IEnumerator Goals()
		{
			yield return Shot("n1-start");
			Press("Start " + SourceIds.Loan);
			Press("Start " + LevelIds.Hard);
			yield return Shot("n2-loan-hard");
			Press("Start " + SourceIds.Partner);
			yield return Shot("n3-partner");
			Press("Start " + SourceIds.Loan);
			Press("Start " + LevelIds.Normal);
			CloseMessage();
			var business = _game.Business;
			_game.UseInterior(InteriorIds.Cozy);
			_screens.Open(GameScreens.Place.Reports);
			Press("Report goals");
			yield return Shot("n4-plan");
			_game.ChoosePlan(PlanIds.Start);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 40);
			_game.PlanAgain();
			yield return Shot("n5-plan-and-fact");
			business.State.Cash = 700000;
			_game.RepayLoan();
			yield return Shot("n6-bank");
			Press("Report money");
			yield return Shot("n7-money");
			Take(RoleIds.Manager);
			_screens.Open(GameScreens.Place.Interior);
			Press("Tab place");
			Press("Place " + LocationIds.Office);
			yield return Shot("n8-second");
			Press("Second shop");
			yield return Shot("n9-sure");
			Press("Second shop");
			_screens.Open(GameScreens.Place.Reports);
			Press("Report goals");
			yield return Shot("na-two-shops");
			_game.GoToOther();
			_game.Business.State.ReadyDay = 0;
			_screens.Open(GameScreens.Place.None);
			_game.OpenShop();
			_game.Business.Advance(200);
			_game.Crowd.Rebuild(_game.Business.State);
			yield return Shot("nb-other-shop", 1.5f);
			Application.Quit();
		}

		/// <summary>The regular guests: their list without and with loyalty cards, one of them in the shop, and the usual.</summary>
		IEnumerator RegularGuests()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 900000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Garden);
			_game.OpenShop();
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Barista, RoleIds.Cashier, RoleIds.Cleaner }) Take(role);
			business.State.Cash = 900000;
			business.Advance(Business.DayTicks * 35 + 200);
			_screens.Open(GameScreens.Place.Page);
			Press("Page people");
			yield return Shot("g1-names");
			_game.ChoosePlan(PlanIds.Start);
			business.Regulars[1].LastDay = business.Day - 8;
			business.Regulars[2].LastDay = business.Day - 9;
			business.Regulars[2].InvitedDay = business.Day - 1;
			_screens.Open(GameScreens.Place.None);
			_screens.Open(GameScreens.Place.Page);
			yield return Shot("g2-cards");
			Press("Page feedback");
			yield return Shot("g3-feedback");
			_screens.Open(GameScreens.Place.None);
			var greeted = false;
			_game.Crowd.Greeted += (_, __) => greeted = true;
			// Straight to the next visit: some days nobody is due for hours.
			for (var i = 0; i < Business.DayTicks * 3 && !business.State.Regulars.Any(r => r.Due > business.State.Tick && r.Due - business.State.Tick < 5); i++) business.Advance(1);
			_game.Crowd.Rebuild(business.State);
			for (var i = 0; i < 2000 && !greeted; i++) yield return null;
			yield return Shot("g4-hello", 0.3f);
			foreach (var regular in business.State.Regulars) regular.Known = true;
			business.MarkShown(RoleIds.Barista);
			// Somebody with a name is the next in the line.
			var known = business.State.Regulars[0];
			business.State.Line.Clear();
			business.State.Line.Add(new ITKamianets.Engine.Service.Waiter { Number = -known.Id, Since = business.State.Tick, Patience = 600 });
			business.State.Queue = 1;
			_game.Crowd.Rebuild(business.State);
			_game.StartShift(RoleIds.Barista);
			var end = Time.time + 30f;
			while (Time.time < end && !(business.MyOrder?.Regular != null && _game.Play.Job.Step?.Question != null))
			{
				if (_game.Play.Job.Step != null) AutoWorker.Work(_game.Play);
				yield return null;
			}
			if (_game.Play.Job.Step != null) _game.Play.GoTo(_game.Play.NextSpot());
			yield return Shot("g5-usual", 1f);
			Application.Quit();
		}

		/// <summary>Rain, snow, a warm day with a terrace, a power cut without and with a backup, and the pages about them.</summary>
		IEnumerator OutsideWorld()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 900000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Garden);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			_game.BuyTerrace();
			// The first message opened the interiors: the street has to be seen.
			_screens.Open(GameScreens.Place.None);
			void GoTo(long from, Func<DayOutside, bool> what, Func<DayOutside, int> hour)
			{
				var day = from;
				while (!what(business.OutsideOn(day))) day++;
				business.State.Cash = 900000;
				business.State.Tick = (day - 1) * Business.DayTicks + hour(business.OutsideOn(day)) * 60;
				_game.SetPowerCuts(true);
				business.Advance(30);
				_game.Crowd.Rebuild(business.State);
			}
			GoTo(30, d => d.Weather == Weather.Rain, d => 3);
			yield return Shot("o1-rain", 1.5f);
			GoTo(110, d => d.Weather == Weather.Sun && d.Degrees > 20, d => 4);
			yield return Shot("o2-terrace", 1.5f);
			GoTo(280, d => d.Weather == Weather.Snow && !d.HasCut, d => 3);
			yield return Shot("o3-snow", 1.5f);
			GoTo(280, d => d.HasCut && d.CutFrom > 1, d => d.CutFrom);
			yield return Shot("o4-dark", 1.5f);
			_screens.Open(GameScreens.Place.Interior);
			Press("Tab equipment");
			Press("Equipment " + EquipmentKinds.Backup);
			yield return Shot("o5-backups");
			Press("Get " + BackupIds.Burner);
			_screens.Open(GameScreens.Place.None);
			business.Advance(5);
			yield return Shot("o6-candles", 1.5f);
			_screens.Open(GameScreens.Place.Interior);
			Press("Tab place");
			yield return Shot("o7-place");
			_screens.Open(GameScreens.Place.Menu);
			yield return Shot("o8-menu");
			Application.Quit();
		}

		/// <summary>The machines: their page, a worn and a broken one, each look, and the cleaning in the evening.</summary>
		IEnumerator Equipment()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 900000;
			_game.ChoosePlan(PlanIds.Start);
			_game.ChoosePlan(PlanIds.Pro);
			_game.UseInterior(InteriorIds.Garden);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 31 + 200);
			business.Owned(EquipmentKinds.Machine).Wear = 0.47;
			_screens.Open(GameScreens.Place.Interior);
			Press("Tab equipment");
			yield return Shot("e1-machine");
			Press("Equipment " + EquipmentKinds.Grinder);
			yield return Shot("e2-grinder");
			business.Break(EquipmentKinds.Machine);
			_game.ShowGoods();
			Press("Equipment " + EquipmentKinds.Machine);
			yield return Shot("e3-broken");
			_screens.Open(GameScreens.Place.None);
			yield return Shot("e4-smoke", 1.5f);
			_screens.Open(GameScreens.Place.Interior);
			foreach (var model in new[] { "machine-one", "machine-two", "machine-three" })
			{
				Press("Get " + model);
				yield return Shot("e5-" + model);
			}
			_screens.Open(GameScreens.Place.Reports);
			yield return Shot("e6-reports");
			_screens.Open(GameScreens.Place.None);
			business.Advance(Business.OpenTicks - 50 - business.State.Tick % Business.DayTicks);
			_game.StartShift(RoleIds.Barista);
			yield return Shot("e7-cleaning", 1f);
			Application.Quit();
		}

		/// <summary>Every place: its page and its street.</summary>
		IEnumerator Place()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 900000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Loft);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 9 + 200);
			_screens.Open(GameScreens.Place.Interior);
			yield return Shot("l0-interior");
			Press("Tab place");
			var number = 0;
			foreach (var location in Business.Locations)
			{
				_screens.Open(GameScreens.Place.Interior);
				Press("Place " + location.Id);
				yield return Shot("l" + ++number + "-" + location.Id);
				if (location == business.Location) continue;
				if (number % 2 == 0) Press("Count people");
				Press("Move");
				yield return Shot("l" + number + "-" + location.Id + "-sure");
				Press("Move");
				if (number == 2) yield return Shot("l2-moving");
				business.Advance(Business.DayTicks * (location.Days + 1));
				_screens.Open(GameScreens.Place.None);
				_game.Crowd.Rebuild(business.State);
				yield return Shot("l" + number + "-" + location.Id + "-street", 2f);
			}
			Application.Quit();
		}

		/// <summary>What stands around the shop on every street: from the game's own view, from near, and at night.</summary>
		IEnumerator Streets()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 9_000_000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks + 200);
			var canvas = FindObjectsByType<Canvas>().Where(one => one.isRootCanvas).ToArray();
			var lens = _screens.Lens;
			foreach (var view in FindObjectsByType<PlaceView>(FindObjectsInactive.Include).OrderBy(view => view.LocationId))
			{
				foreach (var other in FindObjectsByType<PlaceView>(FindObjectsInactive.Include)) other.gameObject.SetActive(other == view);
				_game.DayLight.Tint = view.Tint;
				_screens.Open(GameScreens.Place.None);
				yield return Shot(view.LocationId + "-1-game", 1f);
				var near = _screens.Overhead.Distance;
				_screens.Overhead.Distance = _screens.Overhead.MaxDistance;
				yield return Shot(view.LocationId + "-1-game-far", 1f);
				_screens.Overhead.Distance = near;
				foreach (var one in canvas) one.enabled = false;
				// The screens would switch the view of the game on again.
				_screens.enabled = false;
				_screens.Overhead.enabled = false;
				foreach (var (name, from, to) in new[]
				{
					("2-walk", new Vector3(-9f, 1.7f, -17f), new Vector3(2f, 2.5f, 4f)),
					("3-behind", new Vector3(-7f, 5f, 3f), new Vector3(2f, 4f, 17f)),
					("4-road", new Vector3(-13f, 2f, -14.5f), new Vector3(-3f, 0.8f, -9f)),
				})
				{
					lens.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
					yield return Shot(view.LocationId + "-" + name, 0.3f);
				}
				_game.DayLight.enabled = false;
				_game.enabled = false;
				_game.DayLight.Show(22);
				yield return Shot(view.LocationId + "-5-night", 0.3f);
				_game.DayLight.Show(12);
				_game.Terrace.SetActive(true);
				var terrace = new Vector3(-3.5f, 2.2f, -13f);
				lens.transform.SetPositionAndRotation(terrace, Quaternion.LookRotation(new Vector3(2f, 1f, -6.5f) - terrace));
				yield return Shot(view.LocationId + "-6-terrace", 0.3f);
				lens.transform.SetPositionAndRotation(new Vector3(-20f, 3f, -5f), Quaternion.LookRotation(new Vector3(9f, -2f, 8f)));
				yield return Shot(view.LocationId + "-7-lawn", 0.3f);
				var above = new Vector3(-13f, 15f, -17f);
				lens.transform.SetPositionAndRotation(above, Quaternion.LookRotation(new Vector3(0f, 0f, 1f) - above));
				_game.Weather.Show(Fall.Snow, true);
				yield return Shot(view.LocationId + "-8-snow", 0.3f);
				_game.DayLight.Show(20);
				yield return Shot(view.LocationId + "-9-snow-evening", 0.3f);
				_game.DayLight.Show(12);
				_game.Weather.Show(Fall.Nothing, false);
				// What somebody sees from the pavement in front of the door.
				foreach (var side in _game.Play.Across) side.SetActive(true);
				var angle = lens.fieldOfView;
				lens.fieldOfView = 68f;
				foreach (var (name, yaw) in new[] { ("left", -90f), ("across", 180f), ("right", 90f), ("across-left", -130f), ("back-left", -55f), ("back-right", 55f) })
				{
					lens.transform.SetPositionAndRotation(new Vector3(yaw < 0f && yaw > -60f ? -8f : yaw == 55f ? 8f : -4f, 1.5f, -6.6f), Quaternion.Euler(1f, yaw, 0f));
					yield return Shot(view.LocationId + "-door-" + name, 0.3f);
				}
				_game.Weather.Show(Fall.Snow, true);
				_game.DayLight.Clouds = 1f;
				_game.DayLight.Show(20);
				lens.transform.SetPositionAndRotation(new Vector3(-4f, 1.5f, -6.6f), Quaternion.Euler(1f, 90f, 0f));
				yield return Shot(view.LocationId + "-door-snow-evening", 0.3f);
				_game.DayLight.Clouds = 0f;
				_game.DayLight.Show(12);
				_game.Weather.Show(Fall.Nothing, false);
				lens.fieldOfView = angle;
				foreach (var side in _game.Play.Across) side.SetActive(false);
				_game.enabled = true;
				_game.DayLight.enabled = true;
				_screens.Overhead.enabled = true;
				_screens.enabled = true;
				foreach (var one in canvas) one.enabled = true;
			}
			Application.Quit();
		}

		/// <summary>The menu, a long menu with its stock and board, and a new drink made by hand.</summary>
		IEnumerator Menu()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 7 + 200);
			_screens.Open(GameScreens.Place.Shop);
			yield return Shot("m1-doors");
			Press("Shop menu");
			yield return Shot("m2-menu");
			foreach (var line in business.Menu) _game.SetOnMenu(line.Id, true);
			_game.SetCombo(true);
			_game.SetPrice("latte", 130);
			yield return Shot("m3-new");
			business.Advance(Business.DayTicks * 6);
			_game.ShowGoods();
			_game.SetPrice("latte", 105);
			yield return Shot("m4-long");
			Press("App Stock");
			yield return Shot("m5-stock");
			_screens.Open(GameScreens.Place.None);
			yield return Shot("m6-board", 1f);
			Application.Quit();
		}

		/// <summary>Only the goods: the stock, a delivery, an empty display and what is sold out.</summary>
		IEnumerator Stock()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Start);
			_game.ChoosePlan(PlanIds.Pro);
			_game.UseInterior(InteriorIds.Cozy);
			_game.OpenShop();
			Take(RoleIds.Barista);
			Take(RoleIds.Cashier);
			business.Advance(Business.DayTicks * 9 + 200);
			_screens.Open(GameScreens.Place.Shop);
			yield return Shot("g1-shop");
			Press("App Stock");
			yield return Shot("g2-stock");
			business.State.Stock.Find(s => s.Id == GoodsIds.Milk).Batches.Clear();
			business.State.Stock.Find(s => s.Id == GoodsIds.Desserts).Batches.Clear();
			business.State.FreshDesserts = 0;
			business.State.FreshDessertsValue = 0;
			Press("Days more");
			Press("Goods " + GoodsIds.Desserts);
			Press("Order now");
			yield return Shot("g3-sold-out");
			_screens.Open(GameScreens.Place.Shop);
			Press("Shop doors");
			yield return Shot("g4-advice");
			_screens.Open(GameScreens.Place.None);
			var brought = false;
			_game.Crowd.Brought += (delivery, place) => brought = true;
			var express = new ITKamianets.Engine.Stock.Delivery { SupplierId = SupplierIds.Wholesale };
			express.Lines.Add(new ITKamianets.Engine.Stock.DeliveryLine { Id = GoodsIds.Milk, Amount = 20000, Price = 0.042 });
			_game.Crowd.Deliver(express);
			yield return Shot("g5-supplier", 5.5f);
			while (!brought) yield return null;
			yield return Shot("g6-brought", 0.4f);
			_screens.Open(GameScreens.Place.Reports);
			yield return Shot("g7-reports");
			Press("Report receipts");
			yield return Shot("g7-receipts");
			Press("Report money");
			_screens.Open(GameScreens.Place.Alerts);
			Press("Journal everything");
			yield return Shot("g8-activities");
			_screens.Open(GameScreens.Place.None);
			var clock = CoffeeShopGame.Now;
			CoffeeShopGame.Now = () => clock() + 3 * 3600 * 1000;
			yield return Shot("g9-away", 1f);
			Application.Quit();
		}

		/// <summary>Somebody who starts today; two people for a place that is open the whole week.</summary>
		void Take(string role)
		{
			for (var i = 0; i < (Business.WorksInHalves(role) ? 2 : 1); i++)
			{
				if (_game.Business.WhyNotHire(role) != null) return;
				var person = _game.Business.Candidates(role).First();
				person.StartDay = _game.Business.Day;
				_game.Hire(person);
			}
		}

		/// <summary>Only the people: the team, the plan of the week and somebody who is tired.</summary>
		IEnumerator Team()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 400000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Loft);
			_game.ChoosePlan(PlanIds.Start);
			_game.OpenShop();
			foreach (var role in Catalog.Roles) Take(role.Id);
			business.Advance(Business.DayTicks * 30 + 150);
			var baristas = business.State.Team.FindAll(e => e.RoleId == RoleIds.Barista);
			baristas[0].Mood = 0.3;
			baristas[0].DayWage = 800;
			baristas[1].LeavingDay = business.Day + 9;
			_screens.Open(GameScreens.Place.Team);
			Press("Team people");
			yield return Shot("t1-people");
			Press("Role " + RoleIds.Manager);
			yield return Shot("t2-manager");
			Press("Team week");
			yield return Shot("t3-week");
			var free = Enumerable.Range(0, Business.WeekSlots).First(slot => (baristas[0].Week >> slot & 1) == 0);
			Press("Shift " + baristas[0].Id + " " + free);
			yield return Shot("t4-own-plan");
			Press("Team page");
			yield return Shot("t5-next-page");
			_screens.Open(GameScreens.Place.Shop);
			yield return Shot("t6-advice");
			_screens.Open(GameScreens.Place.None);
			for (var i = 0; i < 4000 && !(business.IsHere(baristas[0]) && business.State.Open && business.ClockHours < 19); i++) business.Advance(1);
			yield return Shot("t7-tired", 1.5f);
			_screens.Open(GameScreens.Place.Alerts);
			Press("Journal everything");
			yield return Shot("t8-activities");
			Application.Quit();
		}

		/// <summary>Only the bills, the taxes and the contracts.</summary>
		IEnumerator Bills()
		{
			CloseMessage();
			var business = _game.Business;
			business.State.Cash = 150000;
			_game.ChoosePlan(PlanIds.Start);
			_game.UseInterior(InteriorIds.Garden);
			_game.ChoosePlan(PlanIds.Pro);
			_game.OpenShop();
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Cashier, RoleIds.Accountant, RoleIds.Marketing }) Take(role);
			business.Advance(Business.DayTicks * 61 + 100);
			_screens.Open(GameScreens.Place.Reports);
			yield return Shot("b1-money");
			Press("Report bills");
			yield return Shot("b2-bills");
			business.State.Bills[0].Due = business.Day - 4;
			business.State.Bills[0].Late = true;
			business.State.Cash = 3000;
			Press("Tax group");
			yield return Shot("b3-late");
			_screens.Open(GameScreens.Place.Shop);
			yield return Shot("b4-advice");
			business.State.Cash = 150000;
			_screens.Open(GameScreens.Place.Team);
			Press("Team people");
			Press("Role " + RoleIds.Accountant);
			yield return Shot("b5-contract");
			Press("Contract 2");
			yield return Shot("b6-outside");
			_screens.Open(GameScreens.Place.Alerts);
			Press("Journal everything");
			yield return Shot("b7-activities");
			Application.Quit();
		}

		static void Press(string name)
		{
			foreach (var button in FindObjectsByType<UnityEngine.UI.Button>())
				if (button.name == name) { button.onClick.Invoke(); return; }
		}

		static IEnumerator Next(RolePlay play)
		{
			while (play.Playing && play.Job.Step == null) yield return null;
			if (play.NextSpot() != null) play.GoTo(play.NextSpot());
		}

		IEnumerator Start()
		{
			yield return null;
			_game = FindAnyObjectByType<CoffeeShopGame>();
			_screens = FindAnyObjectByType<GameScreens>();
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-crm") >= 0)
			{
				yield return Crm();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-owner") >= 0)
			{
				yield return Owner();
				Application.Quit();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-service") >= 0)
			{
				yield return Service();
				Application.Quit();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-door") >= 0)
			{
				yield return Door();
				Application.Quit();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-devices") >= 0)
			{
				yield return Devices();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-roles") >= 0)
			{
				yield return Roles();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-social") >= 0)
			{
				yield return Social();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-failures") >= 0)
			{
				yield return Failures();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-stock") >= 0)
			{
				yield return Stock();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-goals") >= 0)
			{
				yield return Goals();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-guests") >= 0)
			{
				yield return RegularGuests();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-streets") >= 0)
			{
				yield return Streets();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-outside") >= 0)
			{
				yield return OutsideWorld();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-equipment") >= 0)
			{
				yield return Equipment();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-place") >= 0)
			{
				yield return Place();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-menu") >= 0)
			{
				yield return Menu();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bills") >= 0)
			{
				yield return Bills();
				yield break;
			}
			if (Array.IndexOf(Environment.GetCommandLineArgs(), "-team") >= 0)
			{
				yield return Team();
				yield break;
			}
			yield return Shot("01-welcome", 1.5f);
			CloseMessage();
			yield return Shot("02-interior-panel");
			_screens.Open(GameScreens.Place.None);
			yield return Shot("03-empty-room");
			_game.Business.State.Cash = 400000;
			_game.UseInterior(InteriorIds.Cozy);
			_screens.Open(GameScreens.Place.Software);
			yield return Shot("04-software");
			_game.ChoosePlan(PlanIds.Pro);
			_screens.Open(GameScreens.Place.None);
			yield return Shot("05-cozy-closed");
			_game.OpenShop();
			yield return new WaitForSecondsRealtime(12f);
			yield return Shot("06-cozy-alone");
			foreach (var role in Catalog.Roles)
				for (var i = 0; i < role.Limit; i++) Take(role.Id);
			_screens.Open(GameScreens.Place.Team);
			Press("Team people");
			yield return Shot("07-team");
			_screens.Open(GameScreens.Place.Shop);
			yield return Shot("08-shop-panel");
			_screens.Open(GameScreens.Place.None);
			yield return Until(12);
			yield return new WaitForSecondsRealtime(8f);
			yield return Shot("09-cozy-busy");
			foreach (var id in new[] { InteriorIds.Loft, InteriorIds.Garden })
			{
				_game.Business.State.Cash = 400000;
				_game.UseInterior(id);
				yield return new WaitForSecondsRealtime(12f);
				yield return Shot("10-" + id);
			}
			yield return Until(19.4);
			yield return new WaitForSecondsRealtime(4f);
			yield return Shot("11-evening");
			var canvas = _screens.GetComponentInChildren<Canvas>();
			_game.Business.State.Cash = 400000;
			_game.Business.State.Rating = 4.8;
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				yield return Until(12);
				yield return new WaitForSecondsRealtime(9f);
				canvas.enabled = false;
				yield return Shot("20-clean-" + interior.Id, 0.1f);
				canvas.enabled = true;
			}
			_time += 8 * 3600;
			yield return Shot("12-away", 1f);
			CloseMessage();
			_screens.Open(GameScreens.Place.Reports);
			yield return Shot("13-reports");
			_screens.Open(GameScreens.Place.Menu);
			yield return Shot("14-menu");
			_screens.Open(GameScreens.Place.None);
			yield return new WaitForSecondsRealtime(3f);
			yield return Shot("15-end");
			Debug.Log("[CoffeeShop] Tour finished, " + Mathf.RoundToInt(1f / Time.smoothDeltaTime) + " fps");
			Application.Quit();
		}
	}
}
#endif

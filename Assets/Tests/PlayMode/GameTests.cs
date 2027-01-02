using System.Collections;
using System.IO;
using System.Linq;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Street;
using ITKamianets.Engine.Work;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The real scene, played through its own buttons, with its own save folder and clock.</summary>
	public sealed class GameTests
	{
		const long Minute = 60_000;
		string _directory;
		long _now;
		CoffeeShopGame _game;

		[SetUp]
		public void SetUp()
		{
			_directory = Path.Combine(Application.temporaryCachePath, "coffee-shop-tests-" + Guid.NewGuid().ToString("N"));
			_now = 1_800_000_000_000;
			CoffeeShopGame.SaveDirectory = _directory;
			CoffeeShopGame.Now = () => _now;
			CoffeeShopGame.NewSeed = () => 0;
			CoffeeShopGame.Today = () => new System.DateTime(2027, 3, 1);
			Say.Fixed = Language.English;
		}

		[TearDown]
		public void TearDown()
		{
			if (_game != null) UnityEngine.Object.DestroyImmediate(_game.gameObject);
			CoffeeShopGame.SaveDirectory = null;
			Say.Fixed = null;
			Say.Use(Language.English);
			CoffeeShopGame.Now = CoffeeShopGame.RealNow;
			if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
		}

		IEnumerator Load()
		{
			yield return SceneManager.LoadSceneAsync("Main");
			_game = UnityEngine.Object.FindAnyObjectByType<CoffeeShopGame>();
			yield return null;
			yield return null;
		}

		static Button Find(string name)
		{
			foreach (var button in UnityEngine.Object.FindObjectsByType<Button>())
				if (button.name == name) return button;
			return null;
		}

		static IEnumerator Press(string name)
		{
			var button = Find(name);
			Assert.IsNotNull(button, "No button: " + name);
			Assert.IsTrue(button.interactable, "Cannot press: " + name);
			button.onClick.Invoke();
			yield return null;
			yield return null;
		}

		IEnumerator StartBusiness()
		{
			yield return Press("Choose an interior");
			yield return Press("Tab interior");
			yield return Press("Look " + InteriorIds.Cozy);
			yield return Press("Order the work");
			yield return Press("Choose a CRM plan");
			yield return Press("Choose " + PlanIds.Start);
			_game.OpenShop();
			yield return null;
		}

		[UnityTest]
		public IEnumerator FirstSteps_OpenAShopThatServesPeople()
		{
			yield return Load();
			yield return StartBusiness();
			Assert.IsTrue(_game.Business.State.Open);
			yield return Press("Hire your first barista");
			var candidate = _game.Business.Candidates(RoleIds.Barista)[0];
			yield return Press("Hire " + candidate.Id);
			Assert.AreEqual(1, _game.Business.Count(RoleIds.Barista));

			for (var i = 0; i < 200; i++)
			{
				_now += 1000;
				yield return null;
			}
			Assert.Greater(_game.Business.State.Total.Served, 0);
		}

		[UnityTest]
		public IEnumerator ClosedGame_CalculatesTheTimeAwayWhenItOpens()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Save();
			var cash = _game.Business.State.Cash;
			UnityEngine.Object.DestroyImmediate(_game.gameObject);

			_now += 8 * 60 * Minute;
			yield return Load();
			var state = _game.Business.State;
			Assert.AreEqual(_now, state.CalculatedToMs);
			Assert.Greater(state.Total.Served, 100);
			Assert.AreNotEqual(cash, state.Cash);
			Assert.IsNotNull(Find("Back to work"), "The report is on the screen");
			yield return Press("Back to work");
			Assert.IsNull(Find("Back to work"));
		}

		[UnityTest]
		public IEnumerator EveryPlace_OpensInEveryInterior()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				Assert.AreEqual(interior.Id, _game.Business.State.InteriorId);
				foreach (GameScreens.Place place in Enum.GetValues(typeof(GameScreens.Place)))
				{
					screens.Open(place);
					yield return null;
				}
			}
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Nothing on the screen or on the signs may stay English or be cut off. These words are the same in every language.</summary>
		static void AssertUkrainian(string where)
		{
			Canvas.ForceUpdateCanvases();
			var texts = new System.Collections.Generic.List<string>();
			foreach (var label in UnityEngine.Object.FindObjectsByType<Text>())
			{
				texts.Add(label.text);
				var drawn = label.cachedTextGenerator;
				if (label.isActiveAndEnabled && drawn.characterCount > 0 && label.text.Length > 0)
					Assert.GreaterOrEqual(drawn.characterCountVisible, label.text.Length, where + " cuts off: " + label.text);
			}
			foreach (var sign in UnityEngine.Object.FindObjectsByType<TextMesh>()) texts.Add(sign.text);
			foreach (var text in texts)
			{
				var rest = System.Text.RegularExpressions.Regex.Replace(text, "Language|CRM|VRoom|QR|^(Start|Pro)(?= оплачено)|: (Start|Pro)\\.$|^(Start|Pro|Free)(?= оплачено)|Waiter Cloud( Pro| Start)?|waiter\\.cloud|^Start$|^Pro$|тариф Pro|Тариф Pro|тарифом Pro|POS|EduDB|edudb\\.webart\\.work|W A S D|\\[E\\]|\\[V\\]|^X$", "");
				Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(rest, "[A-Za-z]"), where + " still shows: " + text);
			}
		}

		[UnityTest]
		public IEnumerator Ukrainian_LeavesNoEnglishOnTheScreen()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			AssertUkrainian("Welcome");
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.ChoosePlan(PlanIds.Pro);
			foreach (var role in Catalog.Roles) _game.Hire(_game.Business.Candidates(role.Id)[0]);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				foreach (GameScreens.Place place in Enum.GetValues(typeof(GameScreens.Place)))
				{
					screens.Open(place);
					yield return new WaitForSecondsRealtime(0.3f);
					AssertUkrainian(interior.Id + ", " + place);
				}
			}
			screens.Open(GameScreens.Place.Team);
			yield return Press("Team people");
			foreach (var role in Catalog.Roles)
			{
				yield return Press("Role " + role.Id);
				AssertUkrainian(role.Id);
			}
			_now += 8 * 60 * Minute;
			yield return null;
			yield return null;
			AssertUkrainian("Away report");
		}

		/// <summary>Putting a device away belongs to the game, so its button is not on the screen of the device.</summary>
		static void AssertNothingClosesTheScreen()
		{
			var device = Find("Put away").transform.parent;
			var screen = device.Find("Screen");
			foreach (var button in device.GetComponentsInChildren<Button>())
			{
				Assert.AreNotEqual("X", button.name);
				if (button.name == "Put away") Assert.IsFalse(button.transform.IsChildOf(screen));
			}
			var corners = new Vector3[4];
			((RectTransform)Find("Put away").transform).GetWorldCorners(corners);
			foreach (var corner in corners)
			{
				Assert.IsFalse(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)device, corner), "Next to the device");
				Assert.IsTrue(new Rect(0, 0, Screen.width, Screen.height).Contains(corner), "On the picture: " + corner);
			}
		}

		static string[] RoleNames() => Array.ConvertAll(System.Linq.Enumerable.ToArray(Catalog.Roles), r => r.Id);

		/// <summary>Every role in first person, from its button to finished tasks, through the same places and presses as a player.</summary>
		[UnityTest]
		public IEnumerator EveryRole_CanBePlayedInFirstPerson([Values(Language.English, Language.Ukrainian)] Language language, [ValueSource(nameof(RoleNames))] string roleId)
		{
			Say.Fixed = language;
			yield return Load();
			yield return StartBusiness();
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			var overhead = screens.Lens.fieldOfView;
			var role = Catalog.Role(roleId);
			_game.Business.MarkShown(role.Id);
			screens.Open(GameScreens.Place.Work);
			yield return Press("Play " + role.Id);
			var play = _game.Play;
			Assert.IsTrue(play.Playing, role.Id);
			Assert.AreEqual(1.5f, screens.Lens.transform.position.y, 0.15f, "The eyes of a person: " + role.Id);
			Assert.Greater(screens.Lens.fieldOfView, 60f);

			var frames = 0;
			var end = Time.realtimeSinceStartup + 90f;
			var seen = new System.Collections.Generic.HashSet<object>();
			while (play.Job.Done < 2 && frames++ < 60000 && Time.realtimeSinceStartup < end)
			{
				// The guests of the barista and the cashier come with the time of the shop.
				if (play.Job.Step == null && _game.Business.MyOrder == null) _now += 1000;
				if (play.Job is GuestJob && play.Job.Step != null && _game.Business.MyOrder is Order { Way: VisitWay.Queue } && _game.Crowd.HeldPlace is Vector3 guest)
					Assert.Greater(guest.z, -0.5f, "The guest orders only after coming to the queue");
				AutoWorker.Work(play);
				yield return null;
				if (language == Language.Ukrainian && play.Playing && play.Job.Step != null && seen.Add(play.Job.Step))
				{
					yield return null;
					yield return null;
					AssertUkrainian(role.Id + ", " + play.Job.Step?.Text);
					if (play.Job.Asking)
					{
						yield return null;
						AssertUkrainian(role.Id + " question");
					}
				}
			}
			Assert.AreEqual(2, play.Job.Done, role.Id + " is stuck at: " + play.Job.Step?.Text + " " + play.Job.Waiting);
			Assert.Greater(play.Job.AverageQuality, 0.8, role.Id);

			_game.EndShift();
			yield return null;
			yield return null;
			Assert.IsFalse(play.Playing);
			Assert.AreEqual(overhead, screens.Lens.fieldOfView, 0.01f, "Back above the shop");
			if (language == Language.Ukrainian)
			{
				yield return new WaitForSecondsRealtime(0.3f);
				AssertUkrainian("End of the shift");
			}
			yield return Press(FindEnd());
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>A colleague shows the first task of every role in the scene, then the player gets the next one with help.</summary>
		[UnityTest]
		public IEnumerator Colleague_ShowsTheFirstTaskOfEveryRole()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.Hire(_game.Business.Candidates(RoleIds.Cleaner)[0]);
			try
			{
				foreach (var role in Catalog.Roles)
				{
					_game.StartShift(role.Id);
					var play = _game.Play;
					Assert.IsTrue(play.Mentor.Here);
					// The cleaner may have the day off by now.
					Assert.AreEqual(Texts.It(role.Id == RoleIds.Cleaner && _game.Business.IsHere(_game.Business.State.Team[0]) ? _game.Business.State.Team[0].Name : "Trainer"), play.Mentor.Name);
					var end = Time.realtimeSinceStartup + 80f;
					var seen = new System.Collections.Generic.HashSet<object>();
					while (!_game.Business.WasShown(role.Id) && Time.realtimeSinceStartup < end)
					{
						if (play.Job.Step == null && _game.Business.MyOrder == null) _now += 1000;
						Time.timeScale = play.Job.Running && play.Job.Step.Kind == StepKind.Timing ? 3f : 10f;
						yield return null;
						Assert.IsFalse(play.Job.Asking, "Nothing to answer while watching");
						if (play.Job.Showing && seen.Add(play.Job.Step))
						{
							yield return null;
							AssertUkrainian(role.Id + " is shown");
							Assert.IsNull(play.Focus);
						}
					}
					Assert.IsTrue(_game.Business.WasShown(role.Id), role.Id + " was not shown: " + play.Job.Step?.Text);
					Assert.AreEqual(0, play.Job.Done);
					Assert.AreEqual(0, _game.Business.LearnedPart(role.Id));
					Assert.IsTrue(play.Mentor.Here);
					Assert.IsNotNull(play.Mentor.Line, "Now you: " + role.Id);
					_game.EndShift();
					Assert.IsFalse(play.Mentor.Here);
					yield return null;
				}
			}
			finally
			{
				Time.timeScale = 1f;
			}
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The help gets less: told, checked, alone; the colleague leaves at the end.</summary>
		[UnityTest]
		public IEnumerator Colleague_LeavesWhenThePlayerKnowsTheWork()
		{
			yield return Load();
			yield return StartBusiness();
			_game.StartShift(RoleIds.Cleaner);
			var play = _game.Play;
			while (play.Job.Step == null) yield return null;
			Assert.IsTrue(play.Job.Showing);
			play.TakeOver();
			Assert.IsFalse(play.Job.Showing);
			Assert.IsTrue(_game.Business.WasShown(RoleIds.Cleaner));

			var skill = Learning.Find(RoleIds.Cleaner, "Safe cleaning");
			for (var task = 0; task < skill.Needed; task++)
			{
				while (play.Job.Step == null) yield return null;
				Assert.AreEqual(task < 2 ? Help.Tell : Help.Check, play.Job.Help);
				Assert.AreEqual(task < 2, play.Guided);
				Assert.IsTrue(play.Mentor.Here);
				var end = Time.realtimeSinceStartup + 40f;
				while (play.Job.Done == task && Time.realtimeSinceStartup < end)
				{
					AutoWorker.Work(play);
					yield return null;
				}
				Assert.AreEqual(task + 1, _game.Business.Learned(skill));
			}
			while (play.Job.Step == null) yield return null;
			Assert.AreEqual(Help.Alone, play.Job.Help);
			Assert.IsFalse(play.Guided);
			Time.timeScale = 10f;
			for (var end = Time.realtimeSinceStartup + 10f; (play.Mentor.Here || !play.Guided) && Time.realtimeSinceStartup < end;) yield return null;
			Assert.IsFalse(play.Mentor.Here, "The colleague went home");
			Assert.IsTrue(play.Guided, "After a long pause the next place is marked again");
			Time.timeScale = 1f;
			_game.EndShift();
			yield return null;
			_game.StartShift(RoleIds.Cleaner);
			Assert.IsFalse(play.Mentor.Here);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The colleague never walks through the counter, a desk or a table.</summary>
		[UnityTest]
		public IEnumerator Colleague_WalksAroundTheFurniture()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			foreach (var role in new[] { RoleIds.Accountant, RoleIds.Marketing, RoleIds.Purchasing }) _game.Hire(_game.Business.Candidates(role)[0]);
			var bad = new System.Collections.Generic.HashSet<string>();
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				yield return null;
				Physics.SyncTransforms();
				foreach (var list in new[] { _game.Layout.Spots, _game.Play.Stains, _game.Play.Guests })
					foreach (var from in list)
						foreach (var other in new[] { _game.Layout.Spots, _game.Play.Stains, _game.Play.Guests })
							foreach (var to in other)
							{
								// Only the tables that are ever wiped.
								if ((from.Id == Spot.Table && from.Index >= CleanerJob.Tables) || (to.Id == Spot.Table && to.Index >= CleanerJob.Tables)) continue;
								var at = from.Stand;
								foreach (var point in _game.Layout.Plan.Way(from.Stand, to.Stand))
								{
									for (var part = 0f; part <= 1f; part += 0.05f)
										if (Physics.CheckCapsule(Vector3.Lerp(at, point, part) + Vector3.up * 0.3f, Vector3.Lerp(at, point, part) + Vector3.up * 1.2f, 0.12f)) bad.Add(interior.Id + ": " + from.name + " to " + to.name);
									at = point;
								}
							}
			}
			Assert.AreEqual(0, bad.Count, string.Join("\n", System.Linq.Enumerable.Take(bad, 25)));
		}

		/// <summary>The player takes an order and does nothing: the guest leaves on screen too, and the page tells about it.</summary>
		[UnityTest]
		public IEnumerator IdlePlayer_LosesTheGuestAndReadsAboutIt()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			_game.Business.MarkShown(RoleIds.Barista);
			_game.StartShift(RoleIds.Barista);
			var left = 0;
			_game.Crowd.GaveUp += place => left++;
			Time.timeScale = 5f;
			var end = Time.realtimeSinceStartup + 60f;
			while (_game.Play.Job.Step == null && Time.realtimeSinceStartup < end)
			{
				if (_game.Business.MyOrder == null) _now += 1000;
				yield return null;
			}
			Time.timeScale = 1f;
			Assert.IsNotNull(_game.Play.Job.Step);
			for (var i = 0; i < 120 && left == 0; i++)
			{
				_now += 1000;
				yield return null;
				if (i == 30) AssertUkrainian("The guest gets angry");
			}
			Assert.Greater(left, 0);
			yield return null;
			AssertUkrainian("The guest left");
			_game.EndShift();
			yield return null;

			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			Assert.Greater(_game.Business.State.Reviews.Unseen, 0);
			screens.Open(GameScreens.Place.Page);
			yield return null;
			AssertUkrainian("Page");
			yield return Press("Page feedback");
			AssertUkrainian("Feedback");
			Assert.AreEqual(0, _game.Business.State.Reviews.Unseen);
			var review = _game.Business.State.Reviews.Latest.Find(v => v.StaffId == Business.OwnerId);
			Assert.IsNotNull(review);
			yield return Press("Answer review " + review.Id);
			Assert.IsTrue(review.Answered);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>A post of the player shows the photo from the place where it was taken, also in another interior later.</summary>
		[UnityTest]
		public IEnumerator Page_ShowsThePhotos()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.Business.MarkShown(RoleIds.Marketing);
			_game.StartShift(RoleIds.Marketing);
			var end = Time.realtimeSinceStartup + 40f;
			while (_game.Play.Job.Done < 1 && Time.realtimeSinceStartup < end)
			{
				AutoWorker.Work(_game.Play);
				yield return null;
			}
			_game.EndShift();
			// In the morning it waits for the time when people look.
			if (_game.Business.State.Planned.Count > 0) _game.PostNow(_game.Business.State.Planned[0]);
			var post = _game.Business.State.Page.Posts[_game.Business.State.Page.Posts.Count - 1];
			Assert.AreEqual(6, post.View.Length);
			_game.UseInterior(InteriorIds.Loft);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Page);
			yield return null;
			AssertUkrainian("Page");
			yield return Press("Post " + post.Id);
			AssertUkrainian("Post");
			var photo = UnityEngine.Object.FindAnyObjectByType<RawImage>();
			Assert.IsNotNull(photo.texture);
			Assert.IsTrue(_game.Layout.gameObject.activeSelf);
			Assert.IsFalse(_game.Play.Room.activeSelf);
			yield return Press("Page back");
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>Somebody on a pause is shown to the owner, who can call them back.</summary>
		[UnityTest]
		public IEnumerator PauseOfTheTeam_CanBeEnded()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.Hire(_game.Business.Candidates(RoleIds.Barista)[0]);
			for (var i = 0; i < 30000 && _game.Business.Idle.Count == 0; i++) _game.Business.Advance(1);
			Assert.AreEqual(1, _game.Business.Idle.Count);
			yield return new WaitForSecondsRealtime(0.4f);
			AssertUkrainian("Pause");
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Team);
			yield return null;
			AssertUkrainian("Team");
			yield return Press("Call back");
			Assert.AreEqual(0, _game.Business.Idle.Count);
			yield return new WaitForSecondsRealtime(0.4f);
			Assert.IsNull(Find("Call back"));
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>A guest runs away without paying, a thief comes in, and the journal of the programs shows it all in red.</summary>
		[UnityTest]
		public IEnumerator Goods_AreOnTheShelfAndCanBeOrdered([Values(Language.English, Language.Ukrainian)] Language language)
		{
			Say.Fixed = language;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			_game.ShowGoods();
			Assert.IsTrue(Array.Exists(_game.Layout.Cakes, c => c.activeSelf), "Desserts are on the display");
			Assert.IsTrue(Array.Exists(_game.Layout.Milk, m => m.activeSelf), "Milk is on the shelf");

			foreach (var stock in business.State.Stock)
				if (stock.Id == GoodsIds.Desserts || stock.Id == GoodsIds.Milk) stock.Batches.Clear();
			business.State.FreshDesserts = 0;
			business.State.FreshDessertsValue = 0;
			_game.ShowGoods();
			Assert.IsFalse(Array.Exists(_game.Layout.Cakes, c => c.activeSelf), "Sold out means an empty display");
			Assert.IsFalse(Array.Exists(_game.Layout.Milk, m => m.activeSelf), "No milk, nothing on the shelf");

			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Shop);
			yield return null;
			yield return Press("App Stock");
			foreach (var goods in Catalog.Ingredients)
			{
				// Only what the menu needs is in the list.
				if (business.UsedPerDay(goods.Id) <= 0 && business.Left(goods.Id) <= 0) continue;
				yield return Press("Goods " + goods.Id);
				if (language == Language.Ukrainian) AssertUkrainian("Stock, " + goods.Id);
			}
			yield return Press("Goods " + GoodsIds.Milk);
			var days = business.RuleOf(GoodsIds.Milk).Days;
			yield return Press("Days less");
			Assert.AreEqual(Math.Max(1, days - 1), business.RuleOf(GoodsIds.Milk).Days);
			yield return Press("Order automatically");
			Assert.IsFalse(business.State.OrderRules.ContainsKey(GoodsIds.Milk));
			yield return Press("Order now");
			Assert.Greater(business.Ordered(GoodsIds.Milk), 0);
			if (language == Language.Ukrainian) AssertUkrainian("Ordered");

			var brought = false;
			_game.Crowd.Brought += (delivery, place) => brought = true;
			for (var i = 0; i < 80; i++)
			{
				_now += 1000;
				yield return null;
			}
			for (var i = 0; i < 1500 && !brought; i++) yield return null;
			Assert.IsTrue(brought, "The courier came to the shelf");
			Assert.Greater(business.Left(GoodsIds.Milk), 0);
			yield return Press("App Shop");
			yield return Press("Shop doors");
			if (language == Language.Ukrainian) AssertUkrainian("Doors and prices");
		}

		[UnityTest]
		public IEnumerator AStartWithALoan_AndASecondShop()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			AssertUkrainian("Start");
			yield return Press("Start " + SourceIds.Loan);
			yield return Press("Start " + LevelIds.Normal);
			AssertUkrainian("Loan and normal");
			Assert.AreEqual(150000, _game.Business.State.Cash);
			yield return StartBusiness();
			var business = _game.Business;
			Assert.IsTrue(business.State.OpeningPaid);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Reports);
			yield return null;
			yield return Press("Report goals");
			AssertUkrainian("Goals");
			business.State.Cash = 1_000_000;
			_game.ShowGoods();
			screens.Open(GameScreens.Place.Reports);
			yield return null;
			yield return Press("Pay everything back");
			Assert.IsNull(business.State.Loan);
			Assert.Greater(business.GoalDay(GoalIds.NoDebts), 0);

			business.Advance(Business.DayTicks);
			business.State.Goals[GoalIds.FirstProfit] = 1;
			var manager = business.Candidates(RoleIds.Manager)[0];
			manager.StartDay = business.Day;
			_game.Hire(manager);
			business.State.Cash = 1_000_000;
			screens.Open(GameScreens.Place.Interior);
			yield return null;
			yield return Press("Tab place");
			yield return Press("Place " + LocationIds.Office);
			AssertUkrainian("Second shop");
			yield return Press("Second shop");
			yield return Press("Second shop");
			Assert.IsNotNull(_game.Company.Other);
			screens.Open(GameScreens.Place.None);
			yield return null;
			AssertUkrainian("Other shop");
			yield return Press("Go to the other");
			Assert.AreEqual(LocationIds.Office, _game.Business.Location.Id);
			_game.OpenShop();
			Assert.IsTrue(_game.Business.State.Open);
			screens.Open(GameScreens.Place.Reports);
			yield return null;
			AssertUkrainian("Goals of two shops");

			// Away: one report for both shops, and the save brings both back.
			var served = _game.Company.Shops[0].State.Total.Served;
			_now += 3 * 60 * Minute;
			for (var i = 0; i < 5; i++) yield return null;
			AssertUkrainian("Away with two shops");
			Assert.Greater(_game.Company.Shops[0].State.Total.Served, served);
			_game.Save();
			var loaded = new BusinessSave(_directory).LoadOrNew();
			Assert.AreEqual(2, loaded.Shops.Count);
			Assert.AreEqual(1, loaded.Active);
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator RegularGuests_AreKnown()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			_game.ChoosePlan(PlanIds.Start);
			for (var i = 0; i < 4; i++)
				business.State.Regulars.Add(new Regular { Id = ++business.State.LastRegularId, Name = Catalog.GuestNames[i], Drink = "latte", Budget = 300, Hour = i, Trust = 0.2 + 0.2 * i, LastDay = business.Day - (i == 1 ? 8 : 1), Visits = i + 1, Known = true });
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Page);
			yield return null;
			yield return Press("Page people");
			AssertUkrainian("Guests");
			yield return Press("Person 2");
			Assert.AreEqual(business.Day, business.Regulars[1].InvitedDay);
			screens.Open(GameScreens.Place.None);

			// The first one waits, and the barista has to remember the usual drink.
			business.State.Line.Clear();
			business.State.Line.Add(new ITKamianets.Engine.Service.Waiter { Number = -business.Regulars[0].Id, Since = business.State.Tick, Patience = 600 });
			business.State.Queue = 1;
			_game.Crowd.Rebuild(business.State);
			business.MarkShown(RoleIds.Barista);
			_game.StartShift(RoleIds.Barista);
			for (var i = 0; i < 900 && _game.Play.Job.Step == null; i++)
			{
				// The clock of the test stands still: a minute has to pass before the order is taken.
				if (business.MyOrder == null) _now += 1000;
				yield return null;
			}
			Assert.AreSame(business.Regulars[0], business.MyOrder?.Regular);
			var question = _game.Play.Job.Step.Question;
			Assert.IsNotNull(question);
			Assert.AreEqual(Texts.It("Latte"), question.Options[question.Right]);
			AssertUkrainian("The usual");
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Outside_IsShown()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			long Find(Func<DayOutside, bool> what)
			{
				for (var day = 270L; day < 2000; day++)
					if (what(business.OutsideOn(day))) return day;
				return 0;
			}
			IEnumerator GoTo(long day, int tick)
			{
				business.State.Tick = (day - 1) * Business.DayTicks + tick;
				_game.SetPowerCuts(true);
				business.Advance(1);
				yield return null;
				yield return new WaitForSecondsRealtime(0.4f);
			}
			yield return GoTo(Find(d => d.Weather == Weather.Snow && d.Degrees < 0), 0);
			Assert.IsTrue(_game.Weather.Snow[0].gameObject.activeSelf);
			Assert.IsFalse(_game.Weather.Rain[0].gameObject.activeSelf);
			Assert.IsTrue(_game.Weather.Cover.activeSelf);
			Assert.IsTrue(GameObject.Find("World/Grass/Blades") != null, "grass looks out of the snow");
			AssertUkrainian("Snow");
			yield return GoTo(Find(d => d.Weather == Weather.Rain), 0);
			Assert.IsTrue(_game.Weather.Rain[0].gameObject.activeSelf);
			Assert.IsFalse(_game.Weather.Cover.activeSelf);
			var dark = Find(d => d.HasCut && d.CutFrom > 0);
			yield return GoTo(dark, business.OutsideOn(dark).CutFrom * 60);
			Assert.AreEqual(Supply.Closed, business.SupplyNow);
			Assert.AreEqual(0f, _game.DayLight.Lamps);
			AssertUkrainian("No power");
			screens.Open(GameScreens.Place.Interior);
			yield return null;
			yield return Press("Tab equipment");
			yield return Press("Equipment " + EquipmentKinds.Backup);
			AssertUkrainian("Backups");
			yield return Press("Get " + BackupIds.Generator);
			Assert.AreEqual(BackupIds.Generator, business.Backup.Id);
			yield return Press("Tab place");
			yield return Press("Terrace");
			Assert.IsTrue(business.HasTerrace);
			AssertUkrainian("Terrace");
			yield return GoTo(Find(d => d.Weather == Weather.Sun && d.Degrees > 20 && business.MonthIndex(d.Day) == 4), 0);
			Assert.IsTrue(_game.Terrace.activeSelf);
			screens.Open(GameScreens.Place.Menu);
			yield return null;
			yield return Press("Power cuts");
			Assert.IsFalse(business.State.PowerCuts);
			AssertUkrainian("Menu");
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Equipment_CanBeBoughtAndServed()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Interior);
			yield return null;
			yield return Press("Tab equipment");
			foreach (var kind in EquipmentKinds.All)
			{
				business.Owned(kind).Wear = 0.4;
				yield return Press("Equipment " + kind);
				AssertUkrainian(kind);
			}
			yield return Press("Equipment " + EquipmentKinds.Machine);
			yield return Press("Call service");
			Assert.Less(business.Owned(EquipmentKinds.Machine).Wear, 0.1);
			yield return Press("Auto service");
			Assert.IsFalse(business.State.AutoService);
			yield return Press("Get machine-two");
			Assert.AreEqual("machine-two", business.Model(EquipmentKinds.Machine).Id);
			_game.ShowGoods();
			Assert.IsTrue(_game.Layout.Machines[2].activeSelf);
			Assert.IsFalse(_game.Layout.Machines[0].activeSelf);
			business.Break(EquipmentKinds.Machine);
			_game.ShowGoods();
			Assert.IsTrue(_game.Layout.Broken.activeSelf);
			yield return null;
			AssertUkrainian("Broken");
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Reports);
			yield return null;
			AssertUkrainian("Reports with machines");
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Shop_CanMove()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			business.Advance(Business.DayTicks + 100);
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Interior);
			yield return null;
			AssertUkrainian("Interior");
			yield return Press("Tab place");
			foreach (var location in Business.Locations)
			{
				yield return Press("Place " + location.Id);
				AssertUkrainian(location.Id);
			}
			yield return Press("Count people");
			Assert.IsTrue(business.Counted(LocationIds.Kiosk));
			AssertUkrainian("Counted");
			yield return Press("Move");
			Assert.AreEqual(LocationIds.Estate, business.Location.Id, "The first press only asks");
			yield return Press("Move");
			Assert.AreEqual(LocationIds.Kiosk, business.Location.Id);
			Assert.IsTrue(business.Moving);
			AssertUkrainian("Moving");
			Assert.IsFalse(_game.Layout.Tables.activeSelf, "A kiosk has no tables");
			Assert.AreEqual(LocationIds.Kiosk, Array.Find(_game.Places, p => p.gameObject.activeSelf).LocationId);
			Assert.AreEqual(1, Array.FindAll(_game.Places, p => p.gameObject.activeSelf).Length);
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Menu_CanBeChanged()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 200_000;
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Shop);
			yield return null;
			yield return Press("Shop menu");
			AssertUkrainian("Menu");
			var latte = business.OnMenu("latte").Price;
			yield return Press("Dearer latte");
			Assert.AreEqual(latte + 5, business.OnMenu("latte").Price);
			var board = UnityEngine.Object.FindAnyObjectByType<MenuBoard>().GetComponent<TextMesh>();
			StringAssert.Contains((latte + 5).ToString(), board.text);
			yield return Press("Menu tea");
			Assert.IsFalse(business.OnMenu("tea").On);
			StringAssert.DoesNotContain(business.ItemName("tea"), board.text);
			foreach (var line in business.Menu)
				if (!line.On && line.Id != Business.DishLine) yield return Press("Menu " + line.Id);
			AssertUkrainian("Everything on the menu");
			Assert.AreEqual(business.Menu.Count - 1, business.MenuLength);
			Assert.IsNull(Find("Menu " + Business.DishLine), "There is no kitchen without a chef");
			yield return Press("App Stock");
			AssertUkrainian("Stock of everything");
			yield return Press("App Shop");
			yield return Press("Shop menu");
			yield return Press("Add item");
			AssertUkrainian("A new item");
			UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single(f => f.name == "Item name").text = "Raf";
			yield return Press("Like cappuccino");
			yield return Press("Extra " + Extra.Syrup);
			yield return new WaitForSecondsRealtime(0.4f);
			yield return Press("Add to the menu");
			var own = business.Menu.Single(m => m.Id.StartsWith("own-"));
			Assert.AreEqual("Raf", business.ItemName(own.Id));
			yield return Press("Menu page");
			AssertUkrainian("The second page of the menu");
			yield return Press("Menu page");
			yield return Press("Remove " + own.Id);
			Assert.IsFalse(business.Menu.Any(m => m.Id == own.Id));
			yield return Press("Combo");
			yield return Press("Happy hour");
			Assert.IsTrue(business.State.Combo && business.State.HappyHour);
			yield return Press("Prices 1");
			Assert.AreEqual(latte, business.OnMenu("latte").Price);
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Bills_AndContractsCanBeChosen()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			foreach (var role in new[] { RoleIds.Barista, RoleIds.Accountant })
			{
				var candidate = business.Candidates(role)[0];
				candidate.StartDay = business.Day;
				_game.Hire(candidate);
			}
			// March is over.
			business.Advance(Business.DayTicks * 31 + 60);
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Reports);
			yield return null;
			AssertUkrainian("Money");
			yield return Press("Report bills");
			AssertUkrainian("Bills");
			var bills = business.State.Bills.Count;
			Assert.Greater(bills, 3);
			yield return Press("Pay " + BillIds.Rent);
			Assert.AreEqual(bills - 1, business.State.Bills.Count);
			yield return Press("Tax group");
			Assert.AreEqual(3, business.State.TaxGroup);
			AssertUkrainian("Group 3");

			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Team);
			yield return Press("Team people");
			yield return Press("Role " + RoleIds.Accountant);
			for (var i = 2; i >= 0; i--)
			{
				yield return Press("Contract " + i);
				Assert.AreEqual((Contract)i, business.State.Team.Find(e => e.RoleId == RoleIds.Accountant).Contract);
				AssertUkrainian("Contract " + i);
			}
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Week_CanBePlannedByHandAndByItself()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			_game.ChooseTaxGroup(3);
			for (var i = 0; i < 2; i++)
				foreach (var role in Catalog.Roles)
				{
					var candidate = business.Candidates(role.Id)[0];
					candidate.StartDay = business.Day;
					_game.Hire(candidate);
				}
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Team);
			yield return null;
			AssertUkrainian("EduDB");
			yield return Press("Team people");
			AssertUkrainian("People");
			yield return Press("Find people");
			yield return Press("Role " + RoleIds.Waiter);
			// Both places are taken: the list says so, and a free place lets somebody in.
			Assert.IsFalse(Find("Hire " + _game.Business.Candidates(RoleIds.Waiter)[0].Id).interactable);
			AssertUkrainian("No free place");
			_game.LetGo(_game.Business.State.Team.Find(e => e.RoleId == RoleIds.Waiter).Id);
			yield return null;
			yield return null;
			var waiter = _game.Business.Candidates(RoleIds.Waiter)[0].Id;
			yield return Press("Hire " + waiter);
			Assert.IsTrue(_game.Business.State.Team.Exists(e => e.Id == waiter));
			AssertUkrainian("Hired");
			_game.LetGo(waiter);
			yield return Press("Team week");
			AssertUkrainian("Week");
			var person = business.State.Team[0];
			var works = (person.Week & 1) != 0;
			yield return Press("Shift " + person.Id + " 0");
			Assert.AreEqual(!works, (person.Week & 1) != 0);
			Assert.IsTrue(business.OwnPlan);
			AssertUkrainian("Own plan");
			yield return Press("Team page");
			AssertUkrainian("Second page");
			yield return Press("Plan it for me");
			Assert.IsFalse(business.OwnPlan);
			yield return Press("Care for the team");
			Assert.IsFalse(business.State.CareForTeam);

			// Only those who have a shift now stand in the shop.
			business.Advance(Business.HalfTicks + 1);
			yield return null;
			yield return null;
			Assert.AreEqual(business.PeopleHere + 1, _game.Staff.Tags.Count);
			yield return Press("Team people");
			AssertUkrainian("People again");
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Receipts_AreShownAndTheTillIsClosedByHand()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.Advance(Business.OpenTicks - 40);
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Reports);
			yield return null;
			AssertUkrainian("Reports");
			yield return Press("Report receipts");
			AssertUkrainian("Receipts");
			yield return Press("Report money");
			_game.StartShift(RoleIds.Cashier);
			for (var i = 0; i < 200 && !business.Counting; i++) yield return null;
			Assert.IsTrue(business.Counting, "The last hour begins with the drawer");
			AssertUkrainian("Closing the till");
		}

		[UnityTest]
		public IEnumerator Failures_AreSeenAndCanBeHandled()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.Hire(_game.Business.Candidates(RoleIds.Barista)[0]);
			_game.Hire(_game.Business.Candidates(RoleIds.Cashier)[0]);
			var (ran, stolen) = (0, 0);
			_game.Crowd.RanOff += (sale, place) => ran++;
			_game.Crowd.Stolen += (what, place) => stolen++;
			var people = _game.Crowd.People;
			_game.Crowd.Thief(ShopPlaces.Display, new ITKamianets.Engine.Journal.Activity { Kind = ActivityIds.DessertTheft, Money = -60, Count = 2, Negative = true });
			Assert.AreEqual(people + 1, _game.Crowd.People);
			_game.Crowd.Serve(new Sale { Drink = "Latte", Amount = 85, Unpaid = true });
			var end = Time.realtimeSinceStartup + 40f;
			while ((ran == 0 || stolen == 0) && Time.realtimeSinceStartup < end) yield return null;
			Assert.AreEqual(1, ran);
			Assert.AreEqual(1, stolen);
			yield return null;
			AssertUkrainian("Thief");

			var business = _game.Business;
			ITKamianets.Engine.Journal.Activity Claimable() => business.State.Journal.Latest.Find(a => business.AnswerTo(a) == FailureAnswer.Claim);
			for (var i = 0; i < Business.DayTicks * 60 && (Claimable() == null || business.BlindSpot(out _) == null); i++) business.Advance(1);
			var failure = Claimable();
			Assert.Greater(business.State.Journal.UnseenFailures, 0);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Software);
			yield return null;
			AssertUkrainian("Programs");
			yield return Press("In your shop");
			AssertUkrainian("In your shop");
			screens.OpenDevice(RoleIds.Manager, GameScreens.Place.Alerts);
			yield return null;
			yield return null;
			Assert.AreEqual(0, business.State.Journal.UnseenFailures);
			AssertUkrainian("Failures");
			yield return Press("Handle activity " + failure.Id);
			Assert.IsTrue(failure.Handled);
			Assert.IsNull(Find("Handle activity " + failure.Id));
			yield return Press("Journal everything");
			AssertUkrainian("Everything");
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Reports);
			yield return null;
			AssertUkrainian("Reports");
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The bar at the bottom has no shop and no reports: they are on the tablets of the manager and the owner.</summary>
		/// <summary>A program that draws everything itself.</summary>
		sealed class OwnPages : CrmSoftware
		{
			public readonly System.Collections.Generic.List<string> Drawn = new System.Collections.Generic.List<string>();
			public int Lives;
			public override string Id => "own-pages";
			public override string Name => "Own pages";
			public override string Kind => "For tests";
			public override string About => "For tests";
			public override string Site => "https://example.com";
			public override System.Collections.Generic.IReadOnlyDictionary<string, string> Ukrainian { get; } = new System.Collections.Generic.Dictionary<string, string>();
			public override CrmTheme Theme { get; } = new CrmTheme { Back = Color.magenta };
			public override System.Collections.Generic.IReadOnlyList<Plan> Plans { get; } = new[] { new Plan { Id = "own-pages-free", Name = "Free", Adds = "", Parts = Catalog.SoftwareList.Select(s => s.Id).ToArray() } };
			public override bool Page(GameScreens.Place page, CrmPage on)
			{
				Drawn.Add(page + " " + on.RoleId);
				return page == GameScreens.Place.Software;
			}
			public override bool Device(string roleId, CrmPage on)
			{
				Drawn.Add(roleId);
				on.Live = () => Lives++;
				return true;
			}
		}

		[UnityTest]
		public IEnumerator Devices_CanBeDrawnByTheProgram()
		{
			yield return Load();
			yield return StartBusiness();
			var program = new OwnPages();
			using (SoftwareLibrary.With(program))
			{
				_game.Business.State.ProgramPlan = "own-pages-free";
				var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
				screens.Open(GameScreens.Place.Software);
				yield return null;
				CollectionAssert.Contains(program.Drawn, "Software ", "The CRM panel belongs to nobody");
				var panel = UnityEngine.Object.FindObjectsByType<Image>().Last(image => image.name == "Panel");
				Assert.AreEqual(Color.magenta, panel.color, "It has the colours of the program at once");
				screens.Open(GameScreens.Place.None);
				foreach (var role in new[] { RoleIds.Cashier, RoleIds.Cleaner, RoleIds.Marketing })
				{
					_game.Business.MarkShown(role);
					var lives = program.Lives;
					_game.StartShift(role);
					for (var end = Time.realtimeSinceStartup + 2f; program.Lives == lives && Time.realtimeSinceStartup < end;) yield return null;
					CollectionAssert.Contains(program.Drawn, role);
					Assert.Greater(program.Lives, lives, role);
					if (role != RoleIds.Marketing) continue;
					var drawn = program.Drawn.Count;
					for (var i = 0; i < 10; i++) yield return null;
					Assert.LessOrEqual(program.Drawn.Count - drawn, 1, "Not drawn again in every frame");
				}
				_game.Play.End();
				_game.Business.State.ProgramPlan = PlanIds.Free;
				yield return null;
			}
		}

		[UnityTest]
		public IEnumerator Devices_HoldWhatTheBarDoesNot()
		{
			Say.Fixed = Language.Ukrainian;
			yield return Load();
			yield return StartBusiness();
			Assert.IsNull(Find("Shop"));
			Assert.IsNull(Find("Brand"));
			Assert.IsNull(Find("Reports"));
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Work);
			yield return Press("Tablet " + RoleIds.Manager);
			Assert.AreEqual(GameScreens.Place.Dashboard, screens.Current);
			AssertUkrainian("Dashboard of the manager");
			yield return Press("Open the stock");
			Assert.AreEqual(GameScreens.Place.Stock, screens.Current);
			Assert.IsNull(Find("App Reports"), "Only the owner sees the reports");
			yield return Press("App Brand");
			yield return Press("App Alerts");
			yield return Press("App Page");
			yield return Press("Put away");
			Assert.AreEqual(GameScreens.Place.None, screens.Current);
			yield return Press("Work");
			yield return Press("Tablet " + RoleIds.Owner);
			Assert.AreEqual(GameScreens.Place.Dashboard, screens.Current);
			AssertUkrainian("Dashboard of the owner");
			foreach (var role in Catalog.Roles)
				foreach (var app in GameScreens.AppsOf(role.Id)) Assert.IsNotNull(Find("App " + app), "The owner has everything: " + app);
			foreach (var app in GameScreens.AppsOf(RoleIds.Owner))
			{
				yield return Press("App " + app);
				if (app != GameScreens.Place.Page) AssertUkrainian(app + " of the owner");
			}
			AssertNothingClosesTheScreen();
			yield return Press("Put away");

			// In a shift everybody has the page, and only the owner the reports.
			_game.Hire(_game.Business.Candidates(RoleIds.Barista)[0]);
			foreach (var role in System.Linq.Enumerable.Concat(Catalog.Visitors, Catalog.Roles))
			{
				_game.Business.MarkShown(role.Id);
				_game.StartShift(role.Id);
				yield return null;
				yield return null;
				Assert.AreEqual(role.Id, _game.Play.RoleId);
				// With an order in work there are steps that could be shown by mistake.
				if (role.Id == RoleIds.Barista || role.Id == RoleIds.Cashier)
				{
					for (var i = 0; i < 2000 && _game.Play.Job.Steps.Count == 0; i++)
					{
						_now += 1000;
						yield return null;
					}
					Assert.Greater(_game.Play.Job.Steps.Count, 0, role.Id);
					yield return null;
					yield return null;
				}
				Assert.AreEqual(RoleDevices.Of(role.Id) == RoleDevices.Kind.Screen, screens.DeviceScreen != null, role.Id);
				// The devices show the business, never how the work is done.
				var page = GameObject.Find("DevicePage");
				Assert.IsNotNull(page, role.Id);
				var words = page.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
				foreach (var step in _game.Play.Job.Steps) Assert.IsFalse(words.Contains(step.Text) || words.Contains(step.Tip), role.Id + ": " + step.Text);
				if (GameObject.Find("TabletInHand") is GameObject hand) Assert.AreEqual(1, hand.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Camera"), "One camera, however often the page is drawn");
				yield return Press("TakeDevice");
				Assert.IsTrue(_game.Play.OnDevice, role.Id);
				var tablet = role.Id == RoleIds.Manager || role.Id == RoleIds.Owner;
				Assert.AreEqual(tablet, GameObject.Find("Tablet") != null, role.Id);
				Assert.AreEqual(!tablet, GameObject.Find("Phone") != null, role.Id);
				yield return Press("App Page");
				AssertNothingClosesTheScreen();
				Assert.AreEqual(role.Id == RoleIds.Owner, Find("App Reports") != null, role.Id);
				Assert.AreEqual(role.Id == RoleIds.Owner || role.Id == RoleIds.Manager || role.Id == RoleIds.Marketing, Find("App Brand") != null, role.Id);
				yield return Press("Put away");
				Assert.IsFalse(_game.Play.OnDevice, role.Id);
				_game.EndShift();
				yield return null;
			}
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator Door_OwnerTakesOverAnyWork()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.Advance(60);
			foreach (var role in Catalog.Roles) _game.Business.MarkShown(role.Id);
			_game.StartShift(RoleIds.Owner);
			yield return null;
			var play = _game.Play;
			foreach (var role in Catalog.Roles)
			{
				var before = play.Motor.transform.position;
				yield return Press("TakeDevice");
				yield return Press("App Shifts");
				yield return Press("TakeOver-" + role.Id);
				Assert.AreEqual(role.Id, play.RoleId);
				Assert.AreEqual(role.Id, _game.Business.ShiftRole);
				Assert.IsFalse(play.OnDevice, role.Id);
				Assert.Less(Vector3.Distance(before, play.Motor.transform.position), 0.5f, role.Id + ": the owner goes on from where they stand");
				Assert.AreEqual(RoleDevices.Of(role.Id) == RoleDevices.Kind.Screen, UnityEngine.Object.FindAnyObjectByType<GameScreens>().DeviceScreen != null, role.Id);
				yield return Press("TakeDevice");
				Assert.IsNotNull(GameObject.Find("Tablet"), role.Id);
				Assert.IsNotNull(Find("App Reports"), role.Id);
				yield return Press("Put away");
				yield return Press("Finish this work");
				Assert.AreEqual(RoleIds.Owner, play.RoleId, role.Id);
				Assert.IsNull(_game.Business.ShiftRole, role.Id);
			}
			yield return Press("Back to the business");
			Assert.IsFalse(play.Playing);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The player comes in, orders, waits for the team, drinks and reads the own review.</summary>
		[UnityTest]
		public IEnumerator Door_OpensFromTheMainScreen_AndInTheShop()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.Advance(Business.DayTicks);
			_game.CloseShop();
			yield return new WaitForSeconds(0.6f);
			Assert.Greater(_game.Business.State.Total.Served, 0, "Only the barista is left of the first steps");
			Assert.IsNotNull(Find("OpenDoors"), "The first steps do not open the shop any more");
			_game.Hire(_game.Business.Candidates(RoleIds.Barista)[0]);
			yield return new WaitForSeconds(0.6f);
			yield return Press("OpenDoors");
			Assert.IsTrue(_game.Business.State.Open);
			yield return new WaitForSeconds(0.6f);
			Assert.IsNull(Find("OpenDoors"), "An open shop needs no button for it");

			Assert.IsFalse(RenderSettings.fog, "From above there is no haze");
			_game.CloseShop();
			_game.StartShift(RoleIds.Owner);
			yield return null;
			yield return null;
			Assert.IsTrue(_game.Play.Playing);
			Assert.IsTrue(RenderSettings.fog, "The end of the street is in haze");
			yield return Press("OpenDoors");
			Assert.IsTrue(_game.Business.State.Open);
			yield return null;
			Assert.IsNull(Find("OpenDoors"));
			_game.EndShift();
			yield return null;
			Assert.IsFalse(RenderSettings.fog);
		}

		[UnityTest]
		public IEnumerator Door_LeadsToTheStreet_AndAwayFromWork()
		{
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			while (!business.DoorsAreOpen) business.Advance(1);
			var play = _game.Play;
			_game.StartShift(RoleIds.Client);
			yield return null;
			Assert.IsTrue(play.Outside, "A guest comes from the street");
			yield return DoorIs(true);
			Assert.IsNotNull(play.Job.Step);
			while (business.DoorsAreOpen) business.Advance(1);
			yield return null;
			yield return null;
			Assert.IsTrue(play.DoorIsShut);
			Assert.IsNull(play.Job.Step, "Nothing to choose at a shut door");
			yield return DoorIs(false);
			StringAssert.Contains("Night", play.Job.Waiting);
			// Somebody who is inside can always go out.
			play.Motor.Teleport(ShopPlaces.DoorInside, 180f);
			yield return null;
			yield return null;
			yield return DoorIs(true);
			StringAssert.Contains("go out", play.Job.Waiting);
			play.Motor.Teleport(new Vector3(ShopPlaces.DoorX, 0f, -4.4f), 180f);
			yield return WalkAlong(Vector3.back, 0.9f);
			Assert.Less(play.Motor.transform.position.z, -ShopPlaces.HalfDepth - 0.5f, "The door let the guest out");
			Assert.IsTrue(play.DoorIsShut);
			yield return WalkAlong(Vector3.forward, 0.9f);
			Assert.IsTrue(play.Outside, "And it stays shut behind them");
			_game.EndShift();
			yield return null;

			foreach (var role in new[] { RoleIds.Manager, RoleIds.Owner, RoleIds.Client })
			{
				while (!business.DoorsAreOpen) business.Advance(1);
				business.MarkShown(role);
				_game.StartShift(role);
				yield return null;
				play.Motor.Teleport(ShopPlaces.DoorOutside, 180f);
				yield return null;
				yield return null;
				Assert.IsTrue(play.Playing, "Still at the door: " + role);
				Assert.AreEqual(ShopPlaces.DoorOutside.y, play.Motor.transform.position.y, 0.1f, "The street carries " + role);
				play.Motor.Teleport(ShopPlaces.DoorOutside + Vector3.back * RolePlay.LeavesAt, 180f);
				yield return null;
				yield return null;
				Assert.IsFalse(play.Playing, "Went away: " + role);
				Assert.IsNull(business.ShiftRole, role);
				Assert.IsNull(business.Visit, role);
			}
		}

		/// <summary>Real steps, with everything that stands in the way.</summary>
		IEnumerator WalkAlong(Vector3 way, float seconds)
		{
			var motor = _game.Play.Motor;
			// The controls would stop the player in every frame without a key.
			motor.SimulateInUpdate = false;
			for (var i = 0; i < seconds * 50f; i++)
			{
				motor.Simulate(new ITKamianets.Engine.Character.CharacterCommand { Move = way, Yaw = motor.Yaw }, 0.02f);
				yield return null;
			}
			motor.SimulateInUpdate = true;
		}

		/// <summary>Whether somebody fits through the entrance.</summary>
		IEnumerator DoorIs(bool open)
		{
			Physics.SyncTransforms();
			var from = new Vector3(ShopPlaces.DoorX, 0.4f, -6.2f);
			Assert.AreEqual(!open, Physics.CapsuleCast(from, from + Vector3.up * 1.1f, 0.3f, Vector3.forward, 1.3f, ~0, QueryTriggerInteraction.Ignore), open ? "Nothing stands in the door" : "The door is shut");
			yield return null;
		}

		[UnityTest]
		public IEnumerator Client_VisitsTheOwnShop([Values(Language.English, Language.Ukrainian)] Language language, [Values] VisitWay way)
		{
			AutoWorker.Taste = (int)way;
			Say.Fixed = language;
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.Hire(_game.Business.Candidates(RoleIds.Barista)[0]);
			_game.Hire(_game.Business.Candidates(RoleIds.Cashier)[0]);
			_game.ChoosePlan(PlanIds.Pro);
			for (var i = 0; i < 60; i++) _game.Business.Advance(1);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			_game.StartShift(RoleIds.Client);
			var play = _game.Play;
			Assert.IsNull(_game.Business.ShiftRole, "The team works as usual");
			var seen = new System.Collections.Generic.HashSet<object>();
			var end = Time.realtimeSinceStartup + 90f;
			var frame = 0;
			while (play.Job.Done == 0 && Time.realtimeSinceStartup < end)
			{
				if (++frame % 4 == 0) _now += 1000;
				AutoWorker.Work(play);
				yield return null;
				if (play.Job.Step == null || !seen.Add(play.Job.Step)) continue;
				yield return null;
				yield return null;
				if (language == Language.Ukrainian) AssertUkrainian("Client, " + play.Job.Step?.Text);
			}
			AutoWorker.Taste = 0;
			Assert.AreEqual(1, play.Job.Done, "Stuck at " + play.Job.Step?.Text + " " + play.Job.Waiting + ", queue " + _game.Business.State.Queue + ", last visit " + ((ClientJob)play.Job).LastVisit?.State + " " + _game.Business.ClockHours + ", focus " + play.Focus + ", next " + play.NextSpot());
			Assert.AreEqual(way, ((ClientJob)play.Job).LastVisit.Way);
			end = Time.realtimeSinceStartup + 10f;
			while (screens.Current != GameScreens.Place.Visit && Time.realtimeSinceStartup < end) yield return null;
			Assert.AreEqual(GameScreens.Place.Visit, screens.Current, "The review opens by itself");
			yield return null;
			if (language == Language.Ukrainian) AssertUkrainian("Review");
			yield return Press("Put away");
			_game.EndShift();
			yield return null;
			yield return null;
			if (language == Language.Ukrainian) AssertUkrainian("End of the visit");
			yield return Press(FindEnd());
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The words of the guest are over their head, and the order is pressed on the real buttons of the till.</summary>
		[UnityTest]
		public IEnumerator Till_IsPressedByHand()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.MarkShown(RoleIds.Cashier);
			_game.StartShift(RoleIds.Cashier);
			var play = _game.Play;
			var end = Time.realtimeSinceStartup + 60f;
			while (!play.Job.Asking && Time.realtimeSinceStartup < end)
			{
				if (play.Job.Step == null) _now += 1000;
				AutoWorker.Work(play);
				yield return null;
			}
			yield return null;
			yield return null;
			var step = play.Job.Step;
			Assert.AreEqual(StepKind.Enter, step.Kind);
			var bubble = GameObject.Find("Bubble");
			Assert.IsNotNull(bubble, "The guest speaks");
			Assert.IsTrue(bubble.GetComponentsInChildren<Text>().Any(t => t.text == step.Says));
			foreach (var id in step.Wanted) yield return Press("Key " + id);
			yield return Press("Remove " + step.Wanted[0]);
			Assert.AreEqual(step.Wanted.Length - 1, play.Job.Entered.Count);
			yield return Press("Key " + step.Wanted[0]);
			// The menu gets dearer now, not the order that is taken already.
			var order = _game.Business.MyOrder;
			var line = _game.Business.OnMenu(order.Drink.Id);
			line.Price += 40;
			yield return Press("Confirm order");
			var receipt = GameObject.Find("DevicePage").GetComponentsInChildren<Text>().Where(t => t.transform.parent.name == "Receipt").Select(t => t.text).ToList();
			CollectionAssert.Contains(receipt, UiKit.Money(order.Price));
			CollectionAssert.DoesNotContain(receipt, UiKit.Money(line.Price));
			Assert.AreNotSame(step, play.Job.Step);
			while (play.Job.Done == 0 && Time.realtimeSinceStartup < end)
			{
				AutoWorker.Work(play);
				yield return null;
			}
			Assert.Greater(play.Job.AverageQuality, 0.9);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The page of the order is open while the drink is made; when it is there, the guest sits and can call the waiter.</summary>
		[UnityTest]
		public IEnumerator PageOfTheOrder_CallsTheWaiterWhenTheDrinkIsThere()
		{
			yield return Load();
			yield return StartBusiness();
			var business = _game.Business;
			business.State.Cash = 1_000_000;
			_game.Hire(business.Candidates(RoleIds.Barista)[0]);
			_game.Hire(business.Candidates(RoleIds.Cashier)[0]);
			_game.ChoosePlan(PlanIds.Pro);
			for (var i = 0; i < 60; i++) business.Advance(1);
			_game.StartShift(RoleIds.Client);
			Assert.IsTrue(business.OrderByPhone("latte", Snack.None, false, 30));
			Assert.IsTrue(business.Visit.Reserved);
			UnityEngine.Object.FindAnyObjectByType<GameScreens>().Open(GameScreens.Place.Visit);
			yield return null;
			yield return null;
			Assert.IsNull(Find("Call the waiter"));
			for (var i = 0; i < 200 && business.Visit.State != VisitState.Served; i++) business.Advance(1);
			Assert.AreEqual(VisitState.Served, business.Visit.State);
			// The page looks at the business a few times in a second.
			yield return new WaitForSecondsRealtime(1f);
			yield return Press("Call the waiter");
			Assert.IsTrue(business.WaiterComes);
			_game.EndShift();
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The guest says yes to the cake and pays with a banknote: their answer does not hide the money.</summary>
		[UnityTest]
		public IEnumerator Till_GivesChangeAfterAnAnswer()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.MarkShown(RoleIds.Cashier);
			_game.StartShift(RoleIds.Cashier);
			var play = _game.Play;
			var end = Time.realtimeSinceStartup + 90f;
			while (!(play.Job.Asking && play.Job.Step?.Kind == StepKind.Change && ((JobStep)play.Job.Step).Says != null) && Time.realtimeSinceStartup < end)
			{
				if (_game.Business.MyOrder != null) _game.Business.MyOrder.Card = false;
				if (play.Job.Step == null) _now += 1000;
				AutoWorker.Work(play);
				yield return null;
			}
			Assert.AreEqual(StepKind.Change, play.Job.Step?.Kind, "Nobody took the advice");
			yield return null;
			yield return null;
			var step = play.Job.Step;
			var left = ((JobStep)step).Change;
			foreach (var money in CashierJob.Money)
				for (; left >= money; left -= money) yield return Press("Money " + money);
			yield return Press("Give the change");
			Assert.AreNotSame(step, play.Job.Step);
			LogAssert.NoUnexpectedReceived();
		}

		/// <summary>The owner switches a way to order off, and the guest does not get it any more.</summary>
		[UnityTest]
		public IEnumerator Service_IsSetByTheOwner([Values(Language.English, Language.Ukrainian)] Language language)
		{
			Say.Fixed = language;
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			_game.ChoosePlan(PlanIds.Pro);
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.OpenDevice(RoleIds.Owner);
			yield return null;
			yield return Press("App Service");
			if (language == Language.Ukrainian) AssertUkrainian("Service");
			Assert.IsTrue(_game.Business.Offers(ServiceOption.PhoneOrders));
			yield return Press("Service " + ServiceOption.PhoneOrders);
			Assert.IsFalse(_game.Business.Offers(ServiceOption.PhoneOrders));
			if (language == Language.Ukrainian) AssertUkrainian("Service without the phone");
			yield return Press("Service " + ServiceOption.PhoneOrders);
			Assert.IsTrue(_game.Business.Offers(ServiceOption.PhoneOrders));
			LogAssert.NoUnexpectedReceived();
		}

		static string FindEnd() => Find("Back to the business").name;

		/// <summary>The whole way on foot: the player can reach every place of every role in every interior.</summary>
		[UnityTest]
		public IEnumerator EveryPlace_CanBeReachedOnFoot()
		{
			yield return Load();
			yield return StartBusiness();
			_game.Business.State.Cash = 1_000_000;
			foreach (var interior in Catalog.Interiors)
			{
				_game.UseInterior(interior.Id);
				// All three desks stand in the way only when somebody works there.
				foreach (var role in new[] { RoleIds.Accountant, RoleIds.Marketing, RoleIds.Purchasing })
					if (_game.Business.Count(role) == 0) _game.Hire(_game.Business.Candidates(role)[0]);
				yield return null;
				Physics.SyncTransforms();
				const float step = 0.2f;
				var free = new System.Collections.Generic.HashSet<Vector2Int>();
				var open = new System.Collections.Generic.Queue<Vector2Int>();
				bool Free(Vector2Int cell) => !Physics.CheckCapsule(new Vector3(cell.x * step, 0.35f, cell.y * step), new Vector3(cell.x * step, 1.4f, cell.y * step), 0.24f);
				var start = new Vector2Int(-10, 18);
				Assert.IsTrue(Free(start));
				free.Add(start);
				open.Enqueue(start);
				var street = false;
				while (open.Count > 0)
				{
					var cell = open.Dequeue();
					// The street begins behind the door, and there is no other way to it.
					if (cell.y * step < -ShopPlaces.HalfDepth)
					{
						Assert.Less(Mathf.Abs(cell.x * step - ShopPlaces.DoorX), 1f, interior.Id + ": a hole in the wall at " + (Vector2)cell * step);
						street = true;
						continue;
					}
					foreach (var way in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
						if (!free.Contains(cell + way) && Free(cell + way))
						{
							free.Add(cell + way);
							open.Enqueue(cell + way);
						}
				}
				Assert.Less(free.Count, 4000, "Nobody can leave the shop except by the door");
				Assert.IsTrue(street, interior.Id + ": the door is open");
				foreach (var list in new[] { _game.Layout.Spots, _game.Play.Stains, _game.Play.Guests })
					foreach (var spot in list)
					{
						var near = false;
						foreach (var cell in free)
							if (Vector2.Distance((Vector2)cell * step, new Vector2(spot.Stand.x, spot.Stand.z)) < spot.Reach * 0.7f) { near = true; break; }
						Assert.IsTrue(near, interior.Id + ": nobody can get to " + spot.name);
					}
			}
		}

		[UnityTest]
		public IEnumerator Shift_EndsWhenTheGameSleeps()
		{
			yield return Load();
			yield return StartBusiness();
			_game.StartShift(RoleIds.Barista);
			yield return null;
			_now += 60 * Minute;
			yield return null;
			yield return null;
			Assert.IsFalse(_game.Play.Playing);
			Assert.IsNull(_game.Business.ShiftRole);
			Assert.IsNotNull(Find("Back to work"));
			Assert.IsTrue(ITKamianets.Engine.Input.EngineInput.Default.PlayerEnabled);
		}

		[UnityTest]
		public IEnumerator Language_ChangesAtOnceAndBack()
		{
			yield return Load();
			yield return StartBusiness();
			var screens = UnityEngine.Object.FindAnyObjectByType<GameScreens>();
			screens.Open(GameScreens.Place.Menu);
			yield return null;
			// Not through the button: that would remember the choice on the developer's computer.
			Say.Use(Language.Ukrainian);
			screens.Open(GameScreens.Place.Menu);
			yield return new WaitForSecondsRealtime(0.3f);
			Assert.AreEqual("Меню", Find("Menu").GetComponentInChildren<Text>().text);
			Say.Use(Language.English);
			screens.Open(GameScreens.Place.Menu);
			yield return null;
			Assert.AreEqual("Menu", Find("Menu").GetComponentInChildren<Text>().text);
			Assert.IsNotNull(Find("Language / Мова: English"));
		}
	}
}

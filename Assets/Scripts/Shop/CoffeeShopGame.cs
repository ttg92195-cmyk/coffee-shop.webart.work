using System;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Social;
using ITKamianets.Engine.Stock;
using ITKamianets.Engine.Street;
using ITKamianets.Engine.Update;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The game: owns the business, moves it with real time, saves it and tells the views. The clock on the wall decides how
	/// much time passed, never the frame, so a sleeping phone and a closed game are the same thing: time away.
	/// </summary>
	public sealed class CoffeeShopGame : MonoBehaviour, IBusinessListener
	{
		/// <summary>A gap longer than this was not watched: it is calculated at once and shown as a report.</summary>
		const long AwayMs = 60_000;
		const float SaveSeconds = 15f;
		public const string Repo = "WebArtWork/coffee-shop.webart.work";
		public const string Website = "https://coffee-shop.webart.work";

		public ShopLayout[] Layouts = new ShopLayout[0];
		/// <summary>What stands behind the shop in each place.</summary>
		public PlaceView[] Places = new PlaceView[0];
		public WeatherView Weather;
		public GameObject Terrace;
		public CrowdView Crowd;
		public StaffView Staff;
		public DayLight DayLight;
		public ShopSounds Sounds;
		public AutoUpdater Updater;
		public RolePlay Play;

		/// <summary>Set before the scene loads to keep tests away from the player's save.</summary>
		public static string SaveDirectory;
		/// <summary>Real time in UTC milliseconds. Tests replace it to travel in time.</summary>
		public static Func<long> Now = RealNow;

		public Company Company { get; private set; }
		/// <summary>The shop the owner is in.</summary>
		public Business Business => Company.Current;
		public bool IsNew { get; private set; }
		/// <summary>The interior in the scene now.</summary>
		public ShopLayout Layout { get; private set; }
		ShopPlan Plan => Layout != null ? Layout.Plan : StandardPlan.Shared;
		/// <summary>The interiors from VRoom.</summary>
		public RoomLibrary Rooms { get; private set; }

		/// <summary>Something was bought, hired or changed: screens draw themselves again.</summary>
		public event Action Changed;
		public event Action<AwayReport> CameBack;
		public event Action<Ledger> DayFinished;
		public event Action<string> ClosedByGame;
		public event Action<string> OtherClosed;
		/// <summary>A guest wrote about the shop while we watch.</summary>
		public event Action<Review> Reviewed;
		public event Action PagePosted;
		/// <summary>Something went wrong while we watch; true when a program recorded it.</summary>
		public event Action<Activity, bool> FailureHappened;
		/// <summary>No power, a blogger, an inspection.</summary>
		public event Action<Activity> OutsideHappened;
		/// <summary>The player begins again with a new business.</summary>
		public event Action Restarted;
		/// <summary>The owner asked for money back: how much came.</summary>
		public event Action<double> Claimed;

		BusinessSave _save;
		OtherShop _other;
		int _idleVersion;
		float _nextSave;
		float _nextGoods;
		float _nextEngine;

		/// <summary>The weather of a new shop. Tests and pictures always use the same.</summary>
		public static Func<long> NewSeed = () => 1 + RealNow() / 1000 % 9973;

		/// <summary>The date a business begins on.</summary>
		public static Func<DateTime> Today = () => DateTime.Today;

		public static long RealNow() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

		void Awake()
		{
			Application.targetFrameRate = 60;
			Texts.Load();
			_save = new BusinessSave(SaveDirectory);
			var saved = _save.LoadOrNew();
			// Both shops of a company have the same dates.
			var first = Business.FirstDateOf(saved.Shops[0], Today());
			foreach (var shop in saved.Shops) Business.BeginOn(shop, first);
			Company = new Company(saved);
			var state = Business.State;
			IsNew = state.CalculatedToMs == 0;
			if (IsNew) state.Seed = NewSeed();
			Crowd.OrderHanded += (sale, place) => Sounds.Play(ShopSound.Coin);
			Updater.Repo = Repo;
			Rooms = RoomLibrary.Create(this);
		}

		void Start()
		{
			// The first Update finds the gap since the last save and reports it.
			Refresh();
			ShowCrowd();
			Crowd.Knows = number => Business.RegularOf(number);
			if (!Application.isEditor) Updater.Check();
		}

		void Update()
		{
			var now = Now();
			if (Company.AnyOpen && Company.CalculatedToMs > 0 && now - Company.CalculatedToMs > AwayMs)
			{
				// Nobody works by hand while the game sleeps.
				Play.End();
				var won = Company.Shops[0].Won;
				var report = AwayReport.Calculate(Company, now);
				if (report != null) report.Won = !won && Company.Shops[0].Won;
				Refresh();
				ShowCrowd();
				Save();
				if (report != null) CameBack?.Invoke(report);
			}
			else
			{
				Company.AdvanceTo(now, this, _other ?? (_other = new OtherShop(this)));
			}

			// Somebody started or ended a pause.
			if (_idleVersion != Business.IdleVersion) ShowTeam();
			if (_half != Business.WorksDone >= 0.5)
			{
				Refresh();
				ShowCrowd();
			}
			var outside = Business.Outside;
			DayLight.Clouds = outside.Weather == WebArtWork.CoffeeShop.Weather.Sun ? 0f : outside.Weather == WebArtWork.CoffeeShop.Weather.Clouds ? 0.5f : 1f;
			DayLight.Lamps = !Business.NoPowerNow ? 1f : Business.Backup.Id == BackupIds.Generator ? 0.8f : Business.Backup.Id == BackupIds.None ? 0f : 0.35f;
			DayLight.Show(Business.ClockHours);
			if (Weather != null) Weather.Show(OutsideTexts.FallOf(outside.Weather), outside.Weather == WebArtWork.CoffeeShop.Weather.Snow && outside.Degrees <= 0);
			if (Terrace != null && Terrace.activeSelf != Business.TerraceIsOpen) Terrace.SetActive(!Terrace.activeSelf);
			if (Business.GeneratorRuns && Time.unscaledTime >= _nextEngine)
			{
				_nextEngine = Time.unscaledTime + ShopSounds.GeneratorSeconds;
				Sounds.Play(ShopSound.Generator);
			}
			if (Time.unscaledTime >= _nextGoods) ShowGoods();
			if (Time.unscaledTime >= _nextSave) Save();
		}

		void OnApplicationPause(bool paused)
		{
			if (paused) Save();
		}

		void OnApplicationFocus(bool focused)
		{
			if (!focused) Save();
		}

		void OnApplicationQuit() => Save();

		public void Save()
		{
			_nextSave = Time.unscaledTime + SaveSeconds;
			if (_save != null && Company != null) _save.Write(Company.State);
		}

		/// <summary>False when the save comes from a newer version of the game and is left alone.</summary>
		public bool CanSave => _save.CanWrite;

		// ---- The player's decisions ----

		/// <summary>For tests and the photo tour: an interior without a look at it and without days of work.</summary>
		public void UseInterior(string id)
		{
			Play.End();
			Preview = null;
			var problem = Business.UseInterior(id);
			if (problem == null) Business.FinishWorks();
			Decide(problem, ShopSound.Buy, true);
		}

		public void CountPeople(string locationId) => Decide(Business.CountPeople(locationId), ShopSound.Buy, false);

		public void BuyEquipment(string modelId) => Decide(Business.BuyEquipment(modelId), ShopSound.Buy, false);
		public void CallService(string kind) => Decide(Business.CallService(kind), ShopSound.Hire, false);

		public void SetAutoService(bool on)
		{
			Business.SetAutoService(on);
			Decide(null, ShopSound.Click, false);
		}

		public void InviteGuest(int id) => Decide(Business.Invite(id), ShopSound.Good, false);

		public void BuyTerrace() => Decide(Business.BuyTerrace(), ShopSound.Buy, false);

		public void SetPowerCuts(bool on)
		{
			Business.SetPowerCuts(on);
			Decide(null, ShopSound.Click, false);
		}

		public void Move(string locationId)
		{
			Preview = null;
			Play.End();
			Decide(Company.WhyNotMove(locationId) ?? Business.Move(locationId), ShopSound.Buy, true);
		}

		public void Prefer(GameSoftware software)
		{
			Business.Prefer(software);
			Decide(null, ShopSound.Click, false);
		}

		public void ChoosePlan(string id) => Decide(Business.ChoosePlan(id), ShopSound.Buy, false);
		public void Hire(Employee candidate) => Decide(Business.Hire(candidate), ShopSound.Hire, false);
		public void LetGo(string id) => Decide(Business.LetGo(id) ? null : "Not here", ShopSound.Click, false);

		/// <summary>Back to work, and fewer pauses for some days.</summary>
		public void Talk(string employeeId) => Decide(Business.Talk(employeeId) ? null : "Not here", ShopSound.Hire, false);

		public void Raise(string employeeId) => Decide(Business.Raise(employeeId) ? null : "Not here", ShopSound.Hire, false);
		public void SetShift(string employeeId, int slot, bool works) => Decide(Business.SetShift(employeeId, slot, works) ? null : "Not here", ShopSound.Click, false);

		public void PlanByItself()
		{
			Business.PlanByItself();
			Decide(null, ShopSound.Click, false);
		}

		public void SetContract(string employeeId, Contract contract) => Decide(Business.SetContract(employeeId, contract), ShopSound.Click, false);
		public void PayBill(string kind) => Decide(Business.PayBill(kind, this) ? null : "Not enough money", ShopSound.Coin, false);
		public void ChooseTaxGroup(int group) => Decide(Business.ChooseTaxGroup(group), ShopSound.Click, false);

		public void ChooseStart(string source, string level) => Decide(Business.ChooseStart(source, level), ShopSound.Click, false);
		public void SetPlan(OwnerPlan plan) => Decide(Business.SetPlan(plan), ShopSound.Click, false);

		public void PlanAgain()
		{
			Business.PlanAgain();
			Decide(null, ShopSound.Click, false);
		}

		public void TakeLoan(double amount) => Decide(Business.TakeLoan(amount), ShopSound.Coin, false);
		public void RepayLoan() => Decide(Business.RepayLoan(this), ShopSound.Coin, false);
		public void BuyOut() => Decide(Business.BuyOut(this), ShopSound.Coin, false);
		public void TakeInvestor(InvestorOffer offer) => Decide(Business.TakeInvestor(offer), ShopSound.Coin, false);
		public void PutIn(double amount) => Decide(Business.PutIn(amount), ShopSound.Coin, false);
		public void TakeOut(double amount) => Decide(Business.TakeOut(amount), ShopSound.Coin, false);
		public void BuyBrand(string id) => Decide(Business.BuyBrand(id), ShopSound.Buy, false);
		public void StartCampaign(string id) => Decide(Business.StartCampaign(id), ShopSound.Buy, false);
		/// <summary>The name or the colour is another one.</summary>
		public void BrandChanged() => Decide(null, ShopSound.Click, false);
		public void OpenSecond(string locationId) => Decide(Company.OpenSecond(locationId, this), ShopSound.Buy, false);

		public void GoToOther()
		{
			Preview = null;
			Play.End();
			Rooms.Stop();
			Decide(Company.GoToOther() ? null : "Only one shop", ShopSound.DoorBell, true);
		}

		public void SetCareForTeam(bool on)
		{
			Business.SetCareForTeam(on);
			Decide(null, ShopSound.Click, false);
		}

		public string AddItem(string name, string like, Extra extra, int price)
		{
			var problem = Business.AddItem(name, like, extra, price);
			Decide(problem, ShopSound.Good, false);
			return problem;
		}
		public void RemoveItem(string id) => Decide(Business.RemoveItem(id) ? null : "One drink has to stay", ShopSound.Click, false);

		// The plan draws itself again when it changed; everything else on the screen stays.
		public void SetPostsAWeek(int posts) => ChangePosts(() => Business.SetPostsAWeek(posts));
		public void MovePost(PlannedPost post, bool later) => ChangePosts(() => Business.MovePost(post, later));
		public void PostNow(PlannedPost post) => ChangePosts(() => Business.PostNow(post, this));
		public void DropPost(PlannedPost post) => ChangePosts(() => Business.DropPost(post));

		void ChangePosts(Action change)
		{
			change();
			Save();
			Changed?.Invoke();
		}

		public void AnswerReview(long id) => Decide(Business.Answer(id) ? null : "Answered", ShopSound.Good, false);

		/// <summary>Asks for the money of a failure, or talks to the person behind it.</summary>
		public void HandleFailure(long id)
		{
			var claim = Business.State.Journal.Find(id) is Activity activity && Business.AnswerTo(activity) == FailureAnswer.Claim;
			if (!Business.Handle(id, out var returned)) { Decide("Handled", ShopSound.No, false); return; }
			if (claim) Claimed?.Invoke(returned);
			Decide(null, claim && returned <= 0 ? ShopSound.Click : ShopSound.Good, false);
		}

		public void OrderNow(string goodsId) => Decide(Business.OrderNow(goodsId), ShopSound.Buy, false);
		public void ChooseSupplier(string id) => Decide(Business.ChooseSupplier(id) ? null : "Unknown supplier", ShopSound.Click, false);

		public void SetOrderRule(string goodsId, int level, int days)
		{
			Business.SetOrderRule(goodsId, level, days);
			Decide(null, ShopSound.Click, false);
		}

		public void OrderAutomatically(string goodsId)
		{
			Business.OrderAutomatically(goodsId);
			Decide(null, ShopSound.Click, false);
		}

		public void SetPriceLevel(int level)
		{
			Business.SetPriceLevel(level);
			Decide(null, ShopSound.Click, false);
		}

		public void SetPrice(string id, int price)
		{
			Business.SetPrice(id, price);
			Decide(null, ShopSound.Click, false);
		}

		public void SetOnMenu(string id, bool on) => Decide(Business.SetOnMenu(id, on), ShopSound.Click, false);

		public void SetCombo(bool on)
		{
			Business.SetCombo(on);
			Decide(null, ShopSound.Click, false);
		}

		public void SetHappyHour(bool on)
		{
			Business.SetHappyHour(on);
			Decide(null, ShopSound.Click, false);
		}

		public void OpenShop() => Decide(Business.OpenShop() ? null : "Not ready", ShopSound.DoorBell, true);

		public void CloseShop()
		{
			Preview = null;
			Play.End();
			Business.CloseShop();
			Decide(null, ShopSound.Click, true);
		}

		/// <summary>The player works in this role, in first person.</summary>
		public void StartShift(string roleId) => StartShift(roleId, roleId == RoleIds.Owner, null, 0f, 0f);

		/// <summary>The owner takes over the work of a role, right where they stand. The tablet of the owner stays in the hand.</summary>
		public void TakeOver(string roleId)
		{
			if (Business.WhyNotWork(roleId) is string problem)
			{
				Decide(problem, ShopSound.DoorBell, false);
				return;
			}
			Vector3? at = null;
			float yaw = 0f, pitch = 0f;
			if (Play.Playing && Play.AsOwner)
			{
				at = Play.Motor.transform.position;
				var look = Play.Lens.transform.eulerAngles;
				(yaw, pitch) = (look.y, Mathf.DeltaAngle(0f, look.x));
				Play.End(true);
			}
			StartShift(roleId, true, at, yaw, pitch);
		}

		/// <summary>The work is done: the owner walks on through the shop, everybody else goes back to the view from above.</summary>
		public void FinishWork()
		{
			if (Play.Playing && Play.AsOwner && Play.RoleId != RoleIds.Owner) TakeOver(RoleIds.Owner);
			else EndShift();
		}

		void StartShift(string roleId, bool asOwner, Vector3? at, float yaw, float pitch)
		{
			Play.End();
			EndPreview();
			var problem = Rooms.IsHere(Business.State.InteriorId) ? Business.StartShift(roleId) : "The interior is still loading";
			Decide(problem, ShopSound.DoorBell, false);
			if (problem != null) return;
			Play.Begin(roleId, Layout, asOwner, at, yaw, pitch);
			ShowTeam();
		}

		/// <summary>Back to the view from above.</summary>
		public void EndShift()
		{
			if (!Play.Playing) return;
			Play.End();
			Decide(null, ShopSound.Click, false);
		}

		public void ChooseLanguage(Language language)
		{
			Say.Choose(language);
			Refresh();
		}

		public void StartOver()
		{
			Preview = null;
			Play.End();
			Company = new Company(new BusinessState { StartDate = Business.NumberOf(Today()), CalculatedToMs = Now(), Seed = NewSeed() });
			Decide(null, ShopSound.Click, true);
			Restarted?.Invoke();
		}

		void Decide(string problem, ShopSound sound, bool rebuildCrowd)
		{
			Sounds.Play(problem == null ? sound : ShopSound.No);
			if (problem != null) return;
			Refresh();
			if (rebuildCrowd) ShowCrowd();
			Save();
		}

		/// <summary>A room from VRoom was read: the rules learn what is in it, and the scene shows it when the shop is in it. What is wrong with it, or null.
		/// <paramref name="newest"/>: the version to build, not the one the shop is in. <paramref name="news"/>: VRoom was asked just now.</summary>
		public string RoomArrived(RoomInterior room, ShopLayout layout, bool newest, bool news)
		{
			var saved = Business.State.Rooms.Find(known => known.Id == room.Id);
			// The workers build what was paid for, not what was drawn since then.
			if (newest && Business.State.Works is Works works && works.InteriorId == room.Id)
			{
				var bought = works.Room ?? saved;
				if (bought != null && bought.Revision != room.Revision)
				{
					Destroy(layout.gameObject);
					return "The workers are still building";
				}
			}
			// The copy of the version that was paid for is lost: another one stands in for it, and the shop keeps what it has.
			var standsIn = !newest && saved != null && saved.Revision != room.Revision;
			if (standsIn) layout.Revision = saved.Revision;
			foreach (var shop in Company.Shops)
				// News from VRoom is for both shops. A room that is loaded again belongs only to this one.
				if (shop == Business ? !standsIn : news && shop.State.Rooms.Exists(known => known.Id == room.Id)) shop.PutRoom(shop == Business ? room : room.Copy(), newest);
			// The shop stays in the old version until workers have built the new one.
			var state = Business.State;
			var waits = state.ChangedRoom?.Id == room.Id || state.Works?.Room != null && state.Works.InteriorId == room.Id;
			if (newest && waits)
			{
				layout.InteriorId += RoomInterior.NewMark;
				ReplaceLayout(layout.InteriorId, layout);
				var look = state.ChangedRoom != null;
				if (look) LookAt(room.Id);
				Refresh();
				if (look) ShowCrowd();
				Save();
				return null;
			}
			// The player works between the old walls.
			if (Layout != null && Layout.InteriorId == room.Id) Play.End();
			ReplaceLayout(room.Id, layout);
			var isHere = state.InteriorId == room.Id;
			// Who opens a room wants to see it.
			var opened = !isHere && state.Works == null && newest;
			if (opened) LookAt(room.Id);
			Refresh();
			if (isHere || opened) ShowCrowd();
			Save();
			return null;
		}

		/// <summary>Nothing loads any more: is what the scene needs now here?</summary>
		public void RoomLoaded()
		{
			var before = Layout;
			Refresh();
			if (Layout != before) ShowCrowd();
		}

		// ---- Looking at an interior before it is built ----

		/// <summary>The interior the player looks at; null while the shop is shown as it is.</summary>
		public string Preview { get; private set; }

		/// <summary>Nobody works in a room that is only looked at.</summary>
		void LookAt(string id)
		{
			Play.End();
			Preview = id;
		}

		public void StartPreview(string id)
		{
			if (Business.InteriorToBuild(id) == null) return;
			LookAt(id);
			Sounds.Play(ShopSound.Click);
			Refresh();
			ShowCrowd();
		}

		public event Action PreviewLeft;

		/// <summary><paramref name="back"/>: to the panel with the interiors.</summary>
		public void EndPreview(bool back = false)
		{
			if (Preview == null) return;
			Preview = null;
			Refresh();
			ShowCrowd();
			if (back) PreviewLeft?.Invoke();
		}

		public void Renovate(bool tell)
		{
			var id = Preview;
			var problem = Business.Renovate(id, tell);
			if (problem == null) Preview = null;
			Decide(problem, ShopSound.Buy, true);
		}

		/// <summary>Nobody sits in a room that is only looked at, or in one full of ladders.</summary>
		void ShowCrowd()
		{
			if (Preview != null || Business.Renovating) Crowd.Clear();
			else Crowd.Rebuild(Business.State);
		}

		/// <summary>What stands in the scene now: the look, or the new room when half of the work is done.</summary>
		string Shown
		{
			get
			{
				var state = Business.State;
				var works = state.Works;
				var id = Preview ?? (works != null && _half ? works.InteriorId : state.InteriorId) ?? "";
				var newer = id == state.InteriorId && (Preview != null ? state.ChangedRoom != null : works?.Room != null && _half);
				return newer ? id + RoomInterior.NewMark : id;
			}
		}

		bool _half;

		/// <summary>Null takes the old one away.</summary>
		public void ReplaceLayout(string id, ShopLayout layout)
		{
			var all = new System.Collections.Generic.List<ShopLayout>();
			foreach (var known in Layouts)
				if (known.InteriorId != id) all.Add(known);
				else Destroy(known.gameObject);
			if (layout != null) all.Add(layout);
			Layouts = all.ToArray();
		}

		void Refresh()
		{
			var state = Business.State;
			_half = Business.WorksDone >= 0.5;
			var newer = state.InteriorId + RoomInterior.NewMark;
			if (state.ChangedRoom == null && state.Works?.Room == null && Array.Find(Layouts, layout => layout.InteriorId == newer) is ShopLayout built)
			{
				// The workers are ready: the new version is the room now. In the other shop it is not.
				if (Business.CurrentRoom?.Revision == built.Revision)
				{
					ReplaceLayout(state.InteriorId, null);
					built.InteriorId = state.InteriorId;
				}
				else if (built != Layout) ReplaceLayout(newer, null);
			}
			var id = Shown;
			// Until a room from VRoom is there, the empty shop stands in for it.
			if (!Rooms.IsHere(id)) id = id != state.InteriorId && state.InteriorId != null && Rooms.IsHere(state.InteriorId) ? state.InteriorId : "";
			var current = Array.Find(Layouts, layout => layout.InteriorId == id);
			// Who works or looks around does it between the walls they came into.
			if (Layout != current && Play.Playing) Play.End();
			foreach (var layout in Layouts)
			{
				var isCurrent = layout == current;
				layout.gameObject.SetActive(isCurrent);
			}
			if (Layout != current)
			{
				Layout = current;
				Crowd.Use(current);
				Rooms.Surround(current);
			}
			if (current != null && current.Tables != null) current.Tables.SetActive(Business.Location.Room > 0);
			foreach (var place in Places)
			{
				var here = place.LocationId == Business.Location.Id;
				place.gameObject.SetActive(here);
				if (here) DayLight.Tint = place.Tint;
			}
			DayLight.Use(current.Lamps);
			ShowTeam();
			ShowGoods();
			Changed?.Invoke();
		}

		/// <summary>The shelf and the display show what is really there.</summary>
		public void ShowGoods()
		{
			_nextGoods = Time.unscaledTime + 0.5f;
			if (Layout == null) return;
			Layout.ShowCakes(Business.DessertsOnDisplay);
			Layout.ShowMachine(Business.Model(EquipmentKinds.Machine).Look, Business.IsBroken(EquipmentKinds.Machine));
			// While the player counts, the shelf stays as it was at the first look.
			if (Play.Job is PurchasingJob) return;
			Layout.ShowStock(PurchasingJob.OnShelf(Business, GoodsIds.Beans, out _), PurchasingJob.OnShelf(Business, GoodsIds.Milk, out _), PurchasingJob.OnShelf(Business, GoodsIds.Cups, out _));
		}

		void ShowTeam()
		{
			_idleVersion = Business.IdleVersion;
			Staff.Refresh(Business, Layout, Preview == null && !Business.Renovating, Play.Playing);
		}

		// ---- What the business reports while we watch ----

		void IBusinessListener.CustomerJoined()
		{
			if (Preview != null) return;
			var line = Business.State.Line;
			Crowd.Join(line.Count > 0 ? Business.RegularOf(line[line.Count - 1].Number) : null);
		}
		void IBusinessListener.CustomerLost()
		{
			if (Preview == null) Crowd.TurnAway();
		}

		void IBusinessListener.CustomerServed(Sale sale)
		{
			if (Preview == null) Crowd.Serve(sale);
		}

		void IBusinessListener.CustomerLeft(bool mine, Review review)
		{
			var visit = Business.Visit;
			if (visit != null && Crowd.PlayerWaits && (visit.State == VisitState.Left || visit.State == VisitState.SoldOut))
			{
				Crowd.PlayerLeaves();
				Sounds.Play(ShopSound.No);
				return;
			}
			if (Preview == null) Crowd.GiveUp(mine);
			if (mine) Sounds.Play(ShopSound.No);
		}

		void IBusinessListener.ReviewWritten(Review review) => Reviewed?.Invoke(review);
		void IBusinessListener.Posted(SocialPost post) => PagePosted?.Invoke();

		void IBusinessListener.Failed(Activity activity, bool recorded)
		{
			// Who does not pay runs away with the order: the crowd shows it at the counter.
			if (Preview != null) { }
			else if (activity.Kind == ActivityIds.TillTheft) Crowd.Thief(Plan.BesideTill, activity);
			else if (activity.Kind == ActivityIds.DessertTheft) Crowd.Thief(Plan.Display, activity);
			FailureHappened?.Invoke(activity, recorded);
		}

		void IBusinessListener.Delivered(Delivery delivery)
		{
			// During a renovation the goods are left with the workers: only they are inside.
			if (Preview == null && !Business.Renovating) Crowd.Deliver(delivery);
		}

		void IBusinessListener.Happened(Activity activity)
		{
			OutsideHappened?.Invoke(activity);
			if (activity.Kind == ActivityIds.WorksDone)
			{
				Refresh();
				ShowCrowd();
				Sounds.Play(ShopSound.DoorBell);
				Save();
				return;
			}
			Changed?.Invoke();
		}

		void IBusinessListener.DayEnded(Ledger day)
		{
			Crowd.SendHome();
			Sounds.Play(ShopSound.DayEnd);
			DayFinished?.Invoke(day);
		}

		void IBusinessListener.ShopClosed(string reason)
		{
			Play.End();
			Refresh();
			Save();
			ClosedByGame?.Invoke(reason);
		}

		/// <summary>The shop where the owner is not: nobody sees it, but the owner hears when it closes.</summary>
		sealed class OtherShop : IBusinessListener
		{
			readonly CoffeeShopGame _game;

			public OtherShop(CoffeeShopGame game) => _game = game;

			void IBusinessListener.CustomerJoined() { }
			void IBusinessListener.CustomerLost() { }
			void IBusinessListener.CustomerServed(Sale sale) { }
			void IBusinessListener.CustomerLeft(bool mine, Review review) { }
			void IBusinessListener.ReviewWritten(Review review) { }
			void IBusinessListener.Posted(SocialPost post) { }
			void IBusinessListener.Failed(Activity activity, bool recorded) { }
			void IBusinessListener.Delivered(Delivery delivery) { }
			void IBusinessListener.DayEnded(Ledger day) { }

			void IBusinessListener.Happened(Activity activity)
			{
				// The owner reaches the goals in either shop.
				if (activity.Kind == ActivityIds.GoalReached) _game.OutsideHappened?.Invoke(activity);
			}

			void IBusinessListener.ShopClosed(string reason)
			{
				_game.Save();
				_game.OtherClosed?.Invoke(reason);
			}
		}
	}
}

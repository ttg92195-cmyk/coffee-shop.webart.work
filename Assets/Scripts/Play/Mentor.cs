using ITKamianets.Engine.People;
using System.Collections.Generic;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The colleague next to a player who is new in a role: shows the first task, then says what to do, then only checks,
	/// and steps aside when the player knows it. It is the person hired for the role, or a trainer when there is none.
	/// </summary>
	public sealed class Mentor
	{
		const float Speed = 2.6f;

		readonly RolePlay _play;
		PersonView _view;
		JobStep _step;
		bool _wasShowing, _leaving, _acting;
		float _actAt;
		string _line;
		float _lineUntil;
		bool _corrected;
		/// <summary>Only a kind word: it gives way as soon as there is something useful to say.</summary>
		bool _polite;

		public Mentor(RolePlay play) => _play = play;

		/// <summary>Somebody helps in this shift.</summary>
		public bool Here { get; private set; }
		public string Name { get; private set; } = "";
		public Vector3 Place => _view.transform.position;
		RoleJob Job => _play.Job;
		ShopPlan Plan => _play.Game.Layout.Plan;

		/// <summary>What the colleague says now; null when they are quiet.</summary>
		public string Line
		{
			get
			{
				if (!Here) return null;
				if (Time.time < _lineUntil) return _line;
				if (_leaving || Job?.Step == null) return null;
				var speaks = Job.Showing || Job.Help == Help.Tell || (Job.Help == Help.Check && (_corrected || _play.Stuck));
				return speaks ? Job.Step.Tip : null;
			}
		}

		/// <summary>The words are about the step to do now, not only kind.</summary>
		public bool Teaches => Job?.Step?.Tip != null && Line == Job.Step.Tip;

		public void Begin(string roleId, Vector3 start)
		{
			var business = _play.Game.Business;
			_step = null;
			_leaving = _wasShowing = _acting = _corrected = false;
			_line = null;
			_lineUntil = 0f;
			// Nobody teaches the owner or a guest.
			Here = !Catalog.IsVisitor(roleId) && !business.KnowsAll(roleId);
			if (!Here) return;

			Employee colleague = null;
			foreach (var employee in business.State.Team)
				if (business.IsHere(employee) && employee.RoleId == roleId) { colleague = employee; break; }
			Name = Texts.It(colleague?.Name ?? "Trainer");
			if (_view == null) _view = Object.Instantiate(_play.Game.Crowd.PersonPrefab, _play.transform);
			_view.gameObject.SetActive(true);
			_view.Dress(_play.Game.Crowd.Basis, colleague == null ? 11 : StaffView.Look(colleague), true, colleague == null ? Palette.Terracotta : Palette.Brand);
			_view.Speed = Speed;
			_view.Working = _view.Pointing = false;
			_view.Place(Plan.Near(start, 1f, !business.WasShown(roleId)), 270f);
			Speak(business.WasShown(roleId) ? "Good to see you again. I am here if you need me." : "Hi! Watch me first, then you try it.", 4f);
		}

		public void End()
		{
			Here = false;
			if (_view != null) _view.gameObject.SetActive(false);
		}

		void Speak(string english, float seconds)
		{
			SpeakNow(Texts.It(english), seconds);
			_polite = true;
		}

		void SpeakNow(string text, float seconds)
		{
			_line = text;
			_polite = false;
			_lineUntil = Time.time + seconds;
		}

		/// <summary>A step was judged: a mistake is explained while the player still learns.</summary>
		public void Judged(double quality, string word)
		{
			if (!Here || Job.Showing || Job.Help == Help.Alone || quality >= Learning.GoodWork || Job.Step?.Tip == null) return;
			if (Texts.It(word) != Job.Step.Tip) SpeakNow(Texts.It("Not quite. {0}", Job.Step.Tip), 5f);
		}

		public void TaskFinished(WorkResult result)
		{
			if (!Here) return;
			if (result.Shown) Speak("Now you. I stay next to you.", 2.5f);
			else if (_play.Game.Business.KnowsAll(result.RoleId))
			{
				Speak("You do not need me any more. Good luck!", 5f);
				Leave();
			}
			else if (result.Mastered) SpeakNow(Texts.It("{0}: you know it now. No more help needed.", Texts.It(result.Skill.Name)), 5f);
			else if (result.Skill != null && _play.Game.Business.HelpWith(result.Skill) == Help.Check && _play.Game.Business.Learned(result.Skill) * 3 - 3 < result.Skill.Needed && result.Quality >= Learning.GoodWork)
				Speak("You are doing well. From now on I only watch.", 5f);
		}

		void Leave()
		{
			_leaving = true;
			_view.Working = _view.Pointing = false;
			var way = new List<Vector3>(Plan.Leave(Place)) { Plan.StreetLeft };
			_view.Walk(() =>
			{
				Here = false;
				_view.gameObject.SetActive(false);
			}, way.ToArray());
		}

		/// <summary>Called every frame of a shift that is not paused.</summary>
		public void Update()
		{
			if (!Here || _leaving) return;
			var step = Job.Step;
			if (_polite && !Job.Showing && ((step != _step && _step != null && step != null) || Job.Asking)) _lineUntil = 0f;
			if (step != _step || Job.Showing != _wasShowing)
			{
				_step = step;
				_wasShowing = Job.Showing;
				_corrected = _acting = false;
				_view.Working = _view.Pointing = false;
				_view.Cup.SetActive(Job.Showing && (step.Hand == Item.Cup || step.Hand == Item.Coffee));
				_actAt = 0f;
				if (step != null) GoTo(step);
			}
			if (step == null)
			{
				LookAtPlayer();
				return;
			}
			if (_view.Moving) return;
			if (Job.Showing) Show(step);
			else if (Job.Help != Help.Alone)
			{
				var spot = _play.NextSpot();
				if (spot == null) return;
				_view.Pointing = Line == step.Tip && step.Tip != null && !Job.Asking;
				if (_view.Pointing) LookAt(spot.transform.position);
				else LookAtPlayer();
			}
		}

		void GoTo(JobStep step)
		{
			var spot = _play.NextSpot();
			if (spot == null) return;
			var to = Job.Showing ? spot.Stand : Job.Help == Help.Alone ? Plan.Rest : Beside(spot);
			if (step.Kind == StepKind.Photo) to = Plan.PhotoStand(spot) + (Job.Showing ? Vector3.zero : new Vector3(0.9f, 0f, 0f));
			var far = to - Place;
			far.y = 0f;
			// A step at the same place: nobody shuffles around.
			if (far.magnitude < 0.25f) return;
			_view.Walk(null, Plan.Way(Place, to).ToArray());
		}

		/// <summary>Next to the place, on the far side from the player, so the player sees who is talking.</summary>
		Vector3 Beside(WorkSpot spot)
		{
			var stand = spot.Stand;
			// Between two people who talk nobody stands.
			if (spot.Id == Spot.Guest) return Plan.NearGuest(stand);
			return Plan.Near(stand, stand.x >= _play.Motor.transform.position.x ? 1f : -1f, false);
		}

		/// <summary>Does the step like a player would, slowly enough to follow.</summary>
		void Show(JobStep step)
		{
			var spot = _play.NextSpot();
			if (spot == null) return;
			LookAt(spot.transform.position);
			if (_actAt <= 0f)
			{
				_actAt = Mathf.Max(Time.time, _lineUntil) + Mathf.Clamp(1.2f + (step.Tip?.Length ?? 0) * 0.04f, 1.6f, 4.5f);
				_view.Pointing = true;
			}
			if (Time.time < _actAt) return;
			_view.Pointing = false;
			_view.Working = true;
			switch (step.Kind)
			{
				case StepKind.Timing:
					if (!Job.Running)
					{
						Job.Press(step.Spot);
						_play.Game.Sounds.Play(step.Sound);
					}
					else if (Job.Progress >= (step.From + step.To) / 2) Job.Press(step.Spot);
					break;
				case StepKind.Wait:
					if (!Job.Running) Job.Press(step.Spot);
					break;
				case StepKind.Hold:
					Job.Hold(Time.deltaTime);
					break;
				case StepKind.Recipe:
					_actAt = Time.time + 0.45f;
					_play.Game.Sounds.Play(ShopSound.Click);
					Job.Press(spot.Id);
					break;
				case StepKind.Ask:
				case StepKind.Change:
				case StepKind.Enter:
					if (!_acting)
					{
						// Says the answer aloud first.
						_acting = true;
						_actAt = Time.time + 2.2f;
						SpeakNow(step.Kind == StepKind.Enter ? step.Tip : step.Kind == StepKind.Ask ? Texts.It("{0} So: {1}", step.Tip, step.Question.Options[step.Question.Right]) : Texts.It("{0} So: {1}", step.Tip, UiKit.Money(step.Change)), 2.2f);
					}
					else Job.ShowAnswer();
					break;
				default:
					Job.Press(step.Spot);
					break;
			}
		}

		void LookAtPlayer() => LookAt(_play.Motor.transform.position);

		void LookAt(Vector3 point)
		{
			var to = point - Place;
			_view.Face(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
		}
	}
}

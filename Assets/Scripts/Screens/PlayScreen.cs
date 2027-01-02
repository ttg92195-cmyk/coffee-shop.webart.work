using System.Collections.Generic;
using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Work;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What is on the screen during a shift: the steps, what a press does, the needle, questions, and sticks on a touch screen.</summary>
	public sealed class PlayScreen
	{
		const float WordSeconds = 1.8f;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		readonly Camera _lens;
		readonly RectTransform _root, _safe;
		readonly List<(RectTransform Card, Text Name)> _markers = new List<(RectTransform, Text)>();

		readonly RoleDevices _devices;
		readonly TillPad _pad;
		int _padVersion;
		RectTransform _bubble;
		Text _bubbleName, _bubbleText, _whisper;
		object _saysStep;
		float _saysUntil;
		RectTransform _question, _beside, _needleBar, _needle, _green;
		Text _prompt, _word, _paid;
		RectTransform _promptCard, _speechCard, _thoughtCard;
		Text _learned, _thought, _thoughtTitle;
		Text _speech, _speaker, _time, _mood;
		RectTransform _moodCard, _moodBar;
		float _moodWidth;
		Image _flash;
		GameObject _touch;
		GameObject _openShop;
		object _askedStep;
		/// <summary>Only answers are open: the question is in a bubble.</summary>
		bool _answers;
		bool _wasPaused;
		float _wordBorn = -10f;

		/// <summary>The player presses the button of the phone or the tablet.</summary>
		public event System.Action DeviceAsked;
		public MountedScreen Screen => _devices.Screen;

		RolePlay Play => _game.Play;
		RoleJob Job => Play.Job;

		public PlayScreen(MmKit kit, CoffeeShopGame game, Camera lens, Transform canvas, Transform safe)
		{
			_kit = kit;
			_game = game;
			_lens = lens;
			_root = Layer("PlayScreen", canvas);
			_root.SetSiblingIndex(safe.GetSiblingIndex());
			_safe = Layer("PlaySafe", safe);
			_pad = new TillPad(kit, game);
			_devices = new RoleDevices(kit, game, lens, _safe, _pad);

			_flash = UiBuilder.Box("Flash", _root, Vector2.zero, Vector2.one, Color.clear).GetComponent<Image>();
			_flash.raycastTarget = false;
			var dot = UiBuilder.Box("Crosshair", _root, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(1f, 1f, 1f, 0.9f));
			dot.GetComponent<Image>().sprite = UiShapes.Circle(true);
			dot.GetComponent<Image>().raycastTarget = false;
			Centre((RectTransform)dot.transform, 0f, 0f, 12f, 12f);

			_promptCard = Centre(_kit.Card("Prompt", _root, 0, 0, 640, 64, Palette.BrandDark), 0f, -190f, 640f, 64f);
			_promptCard.GetComponent<Image>().raycastTarget = false;
			_prompt = _kit.Text(_promptCard, "", 16, 0, 608, 64, 28, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			_word = Outlined(_kit.Text(_root, "", 0, 0, 900, 90, 34, Palette.Cream, TextAnchor.MiddleCenter, true));
			Centre(_word.rectTransform, 0f, 150f, 900f, 90f);

			// What a guest or a colleague behind the counter says, over their head.
			_bubble = _kit.Card("Bubble", _root, 0, 0, 640, 128, Color.white, 1.2f);
			_bubble.anchorMin = _bubble.anchorMax = Vector2.one * 0.5f;
			_bubble.pivot = new Vector2(0.5f, 0f);
			_bubble.GetComponent<Image>().raycastTarget = false;
			var tail = UiBuilder.Box("Tail", _bubble, Vector2.right * 0.5f, Vector2.right * 0.5f, Color.white);
			tail.GetComponent<Image>().raycastTarget = false;
			var tip = (RectTransform)tail.transform;
			tip.pivot = Vector2.one * 0.5f;
			tip.anchoredPosition = new Vector2(0f, 2f);
			tip.sizeDelta = Vector2.one * 26f;
			tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
			tip.SetAsFirstSibling();
			_bubbleName = _kit.Text(_bubble, "", 26, 8, 588, 30, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_bubbleText = _kit.Text(_bubble, "", 26, 38, 588, 80, 28, Palette.Ink, TextAnchor.MiddleLeft, true);

			// What the colleague says, below everything that can be pressed.
			_speechCard = _kit.Card("Speech", _root, 0, 0, 980, 116, Palette.Cream);
			_speechCard.anchorMin = _speechCard.anchorMax = _speechCard.pivot = new Vector2(0.5f, 0f);
			_speechCard.anchoredPosition = new Vector2(0f, 36f);
			_speechCard.GetComponent<Image>().raycastTarget = false;
			_speaker = _kit.Text(_speechCard, "", 30, 8, 920, 34, 25, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_speech = _kit.Text(_speechCard, "", 30, 42, 920, 68, 27, Palette.Ink, TextAnchor.UpperLeft);
			_learned = _kit.Text(_speechCard, "", 560, 8, 390, 34, 20, Palette.Good, TextAnchor.MiddleRight, true, false);

			// What the player thinks: a cloud with two small ones below it, so nobody takes it for a page of a program.
			_thoughtCard = _kit.Card("Thought", _root, 0, 0, 900, 122, Color.white, 2.2f);
			_thoughtCard.anchorMin = _thoughtCard.anchorMax = _thoughtCard.pivot = new Vector2(0.5f, 0f);
			_thoughtCard.GetComponent<Image>().raycastTarget = false;
			foreach (var (x, y, round) in new[] { (-34f, -16f, 26f), (-52f, -36f, 14f) })
			{
				var puff = Centre(_kit.Card("Puff", _thoughtCard, 0, 0, round, round, Color.white), x, 0f, round, round);
				puff.anchorMin = puff.anchorMax = new Vector2(0.5f, 0f);
				puff.anchoredPosition = new Vector2(x, y);
				puff.GetComponent<Image>().sprite = UiShapes.Circle(true);
				puff.GetComponent<Image>().raycastTarget = false;
			}
			_thoughtTitle = _kit.Text(_thoughtCard, "", 50, 10, 800, 34, 25, Palette.Brand, TextAnchor.MiddleCenter, true, false);
			_thought = _kit.Text(_thoughtCard, "", 50, 44, 800, 68, 26, Palette.Ink, TextAnchor.UpperCenter);

			_needleBar = Centre(_kit.Card("Needle", _root, 0, 0, 560, 44, Palette.Cream), 0f, -110f, 560f, 44f);
			_green = _kit.Card("Green", _needleBar, 0, 6, 10, 32, Palette.Good, 0.4f);
			_needle = _kit.Card("Mark", _needleBar, 0, -6, 10, 56, Palette.Terracotta, 0.2f);

			_time = Outlined(_kit.Text(_root, "", 0, 0, 560, 44, 30, Palette.Cream, TextAnchor.MiddleCenter, true, false));
			Centre(_time.rectTransform, 0f, -62f, 560f, 44f);

			// How long the guest still waits.
			_moodCard = _kit.Card("Patience", _root, 0, 0, 400, 62, Palette.Cream);
			_moodCard.anchorMin = _moodCard.anchorMax = _moodCard.pivot = new Vector2(0.5f, 1f);
			_moodCard.anchoredPosition = new Vector2(0f, -148f);
			_moodCard.GetComponent<Image>().raycastTarget = false;
			_mood = _kit.Text(_moodCard, "", 20, 4, 360, 32, 22, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			_moodWidth = 360f;
			_kit.Card("Back", _moodCard, 20, 40, _moodWidth, 12, Palette.Line, 0.25f);
			_moodBar = _kit.Card("Bar", _moodCard, 20, 40, _moodWidth, 12, Palette.Good, 0.25f);

			game.Reviewed += review =>
			{
				if (Play.Playing && review.StaffId == Business.OwnerId && review.Bad) Tell(Texts.It("Bad review: {0}", Texts.It(SocialTexts.Of(review))), false);
			};
			game.Play.Started += Open;
			game.Play.Ended += summary => Close();
			game.Play.TaskFinished += result => Tell(result.Shown ? null : Result(result, game.Business), result.Failure == null);
			Close();
		}

		static RectTransform Layer(string name, Transform parent)
		{
			var layer = new GameObject(name, typeof(RectTransform));
			layer.transform.SetParent(parent, false);
			var rect = (RectTransform)layer.transform;
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = rect.offsetMax = Vector2.zero;
			return rect;
		}

		static RectTransform Centre(RectTransform rect, float x, float y, float width, float height)
		{
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
			rect.anchoredPosition = new Vector2(x, y);
			rect.sizeDelta = new Vector2(width, height);
			return rect;
		}

		static Text Outlined(Text text)
		{
			var outline = text.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.85f);
			outline.effectDistance = new Vector2(2f, -2f);
			return text;
		}

		void Open()
		{
			_root.gameObject.SetActive(true);
			_safe.gameObject.SetActive(true);
			_word.text = "";
			_askedStep = null;
			Job.Marked += (quality, word) => Tell(Texts.It(word), quality >= 0.6);
			Job.StepDone += step =>
			{
				if (step.Kind == StepKind.Photo) _flash.color = Color.white;
			};
			if (CameraPad.IsTouch) BuildTouch();
			var leave = _kit.Button(_safe, EndText, 0, 0, 280, 64, UiKit.Look.Quiet, _game.FinishWork, 25);
			var rect = (RectTransform)leave.transform;
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
			rect.anchoredPosition = new Vector2(-24f, -148f);
			var device = RoleDevices.HasTablet(Play.DeviceOf) ? Texts.It("Tablet") : Texts.It("Phone");
			var take = _kit.Button(_safe, CameraPad.IsTouch ? device : device + "  [V]", 0, 0, 280, 64, UiKit.Look.Accent, () => DeviceAsked?.Invoke(), 25);
			take.name = "TakeDevice";
			rect = (RectTransform)take.transform;
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
			rect.anchoredPosition = new Vector2(-24f, -224f);
			_devices.Open();
			// Whoever runs the shop opens it from where they stand.
			_openShop = null;
			if (!Play.AsOwner && Play.RoleId != RoleIds.Manager) return;
			_openShop = _kit.Button(_safe, "Open the shop", 0, 0, 280, 64, UiKit.Look.Primary, _game.OpenShop, 25).gameObject;
			_openShop.name = "OpenDoors";
			rect = (RectTransform)_openShop.transform;
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
			rect.anchoredPosition = new Vector2(-24f, -300f);
			ShowDoors();
		}

		void ShowDoors()
		{
			if (_openShop == null) return;
			var closed = !_game.Business.State.Open && _game.Business.CanOpen;
			if (_openShop.activeSelf != closed) _openShop.SetActive(closed);
		}

		void Close()
		{
			_root.gameObject.SetActive(false);
			_safe.gameObject.SetActive(false);
			for (var i = _safe.childCount - 1; i >= 0; i--) Object.Destroy(_safe.GetChild(i).gameObject);
			_devices.Close();
			CloseQuestion();
			if (_touch != null) Object.Destroy(_touch);
			_touch = null;
		}

		// ---- Touch ----

		void BuildTouch()
		{
			// Dragging anywhere else looks around; the stick and the button lie above it.
			_touch = UiBuilder.Box("LookArea", _root, Vector2.zero, Vector2.one, Color.clear);
			_touch.transform.SetAsFirstSibling();
			_touch.AddComponent<TouchLookArea>();

			var pad = Corner(_kit.Card("StickPad", _safe, 0, 0, 240, 240, new Color(1f, 1f, 1f, 0.35f)), Vector2.zero, 48f, 48f, 240f);
			pad.GetComponent<Image>().sprite = UiShapes.Circle(true);
			var knob = Centre(_kit.Card("Stick", pad, 0, 0, 110, 110, Palette.Cream), 0f, 0f, 110f, 110f);
			knob.GetComponent<Image>().sprite = UiShapes.Circle(true);
			On<OnScreenStick>(knob.gameObject, EngineTouchControls.Move).movementRange = 80f;

			var act = Corner(_kit.Card("Act", _safe, 0, 0, 190, 190, Palette.Amber), Vector2.right, -64f, 72f, 190f);
			act.GetComponent<Image>().sprite = UiShapes.Circle(true);
			_kit.Text(act, "Do it", 20, 0, 150, 190, 34, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			On<OnScreenButton>(act.gameObject, EngineTouchControls.Interact);
		}

		/// <summary>The control has to know its path before it is switched on.</summary>
		static T On<T>(GameObject target, string control) where T : OnScreenControl
		{
			target.SetActive(false);
			var part = target.AddComponent<T>();
			part.controlPath = EngineTouchControls.Path(control);
			target.SetActive(true);
			return part;
		}

		static RectTransform Corner(RectTransform rect, Vector2 corner, float x, float y, float size)
		{
			rect.anchorMin = rect.anchorMax = rect.pivot = corner;
			rect.anchoredPosition = new Vector2(x, y);
			rect.sizeDelta = Vector2.one * size;
			return rect;
		}

		// ---- Questions, change and the pause ----

		RectTransform Dialog(string title, string text, float height)
		{
			CloseQuestion();
			_question = Centre(_kit.Card("Question", _safe, 0, 0, 820, height, Palette.Cream), 0f, -40f, 820f, height);
			_kit.Text(_question, title, 44, 24, 732, 52, 36, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_question, text, 44, 84, 732, 110, 28, Palette.Ink, TextAnchor.UpperLeft);
			return _question;
		}

		void CloseQuestion()
		{
			if (_question != null) Object.Destroy(_question.gameObject);
			_question = null;
			_paid = null;
			_answers = false;
			_whisper = null;
			_beside = null;
		}

		void OpenQuestion(JobStep step)
		{
			var question = step.Question;
			if (step.Says != null && Play.Speaker is Vector3 face)
			{
				// Eye to eye: the words stand over the head, the answers under it.
				Play.Face(face);
				if (step.Kind == StepKind.Enter) OpenPad();
				// "Yes, please!", and they pay with a banknote: the money is on the table, not an answer.
				else if (step.Kind == StepKind.Change) GiveChange(question);
				else Answers(question);
				SelectForGamepad();
				return;
			}
			if (step.Kind == StepKind.Enter)
			{
				OpenPad();
				SelectForGamepad();
				return;
			}
			if (step.InApp || InProgram(step))
			{
				OpenPage(step);
				SelectForGamepad();
				return;
			}
			if (step.Kind == StepKind.Choose || step.Spot == Spot.Cleaning)
			{
				// The player asks themselves: the question is a thought, and here are the answers.
				Answers(question);
				SelectForGamepad();
				return;
			}
			if (step.Kind == StepKind.Change)
			{
				GiveChange(question);
			}
			else
			{
				// A menu is longer than a question: it gets two columns.
				var columns = question.Options.Length > 5 ? 2 : 1;
				var rows = (question.Options.Length + columns - 1) / columns;
				var wide = (732f - (columns - 1) * 16f) / columns;
				var top = step.Kind == StepKind.Choose ? 144 : 202;
				var card = Dialog(question.Title, question.Text, top + 24 + rows * 86);
				for (var i = 0; i < question.Options.Length; i++)
				{
					var option = i;
					Texts.Raw(_kit.Button(card, "", 44 + i % columns * (wide + 16f), top + i / columns * 86, wide, 74, UiKit.Look.Quiet, () => Job.Answer(option), 27), question.Options[i]).name = "Answer " + i;
				}
			}
			SelectForGamepad();
		}

		/// <summary>Counting, bills, papers and posts are work in the program.</summary>
		bool InProgram(JobStep step) => step.Kind == StepKind.Ask && (Play.RoleId == RoleIds.Purchasing || Play.RoleId == RoleIds.Accountant || Play.RoleId == RoleIds.Marketing || (Play.RoleId == RoleIds.Cashier && step.Spot == Spot.Till));

		/// <summary>A page of the CRM to press: on the phone of a guest, or on the screen at the desk.</summary>
		void OpenPage(JobStep step)
		{
			CloseQuestion();
			var question = step.Question;
			var phone = step.InApp;
			var edge = phone ? 14f : 22f;
			var width = phone ? 520f : 900f;
			var inner = width - edge * 2f;
			var last = phone && question.Options.Length == 1;
			var lines = question.Text.Split('\n').Length;
			var text = question.Text == "" ? 0f : last ? lines * 40f + 20f : phone ? 50f : 104f;
			var cart = step.Cart == null || last ? 0f : step.Cart.Split('\n').Length * 30f + 24f;
			var row = Mathf.Min(phone ? 72f : 80f, 610f / question.Options.Length);
			var height = edge * 2f + 98f + 16f + text + question.Options.Length * row + cart + 26f;
			_question = Centre(HandDevice.Shell(_kit.Engine, "Question", _safe, width, height, phone ? 2.4f : 1.6f, 4f), 0f, -20f, width, height);
			_kit.Crm(true, () =>
			{
				var page = _kit.Card("QuestionPage", _question, edge, edge, inner, height - edge * 2f, CrmLook.Back, phone ? 1.4f : 0.8f);
				MmKit.Header(_kit, page, inner, 24, question.Title, phone ? BrandView.NameOf(_game.Business) : _kit.Program().Name, null, 24);
				var y = 98f + 12f;
				if (text > 0f) _kit.Text(page, question.Text, 24, y, inner - 48, text, last ? 27 : 24, Palette.Ink, last ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
				y += text;
				for (var i = 0; i < question.Options.Length; i++)
				{
					var option = i;
					var button = Texts.Raw(_kit.Button(page, "", 20, y, inner - 40, row - 8f, last ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Job.Answer(option), 25), step.Prices == null ? question.Options[i] : "");
					button.name = "Answer " + i;
					if (step.Prices != null)
					{
						_kit.Raw(button.transform, question.Options[i], 18, 0, inner - 180, row - 8f, 24, Palette.Ink, TextAnchor.MiddleLeft, true, false);
						_kit.Text(button.transform, step.Prices[i], inner - 180, 0, 122, row - 8f, 24, CrmLook.Primary, TextAnchor.MiddleRight, true, false);
					}
					y += row;
				}
				if (cart <= 0f) return;
				var card = _kit.Card("Cart", page, 20, y + 6, inner - 40, cart - 8f, CrmLook.Pale);
				_kit.Text(card, step.Cart, 18, 4, inner - 76, cart - 16f, 20, CrmLook.PrimaryDark, TextAnchor.MiddleLeft, true);
			});
		}

		RectTransform Low(string name, RectTransform card, float width, float height)
		{
			card.name = name;
			card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0f);
			card.anchoredPosition = new Vector2(0f, 22f);
			card.sizeDelta = new Vector2(width, height);
			return card;
		}

		/// <summary>The till in the hands of the cashier, or the phone of the waiter: every button is a real one.</summary>
		void OpenPad()
		{
			CloseQuestion();
			_padVersion = _pad.Version;
			var waiter = Play.RoleId == RoleIds.Waiter;
			var size = waiter ? new Vector2(560f, 650f) : new Vector2(1180f, 520f);
			var edge = waiter ? 14f : 22f;
			_question = Low("Question", HandDevice.Shell(_kit.Engine, "Pad", _safe, size.x, size.y, waiter ? 2.4f : 1.6f, 4f), size.x, size.y);
			var page = _kit.Card("PadPage", _question, edge, edge, size.x - edge * 2f, size.y - edge * 2f, CrmLook.Back, waiter ? 1.4f : 0.8f);
			_kit.Crm(true, () => _pad.Draw(page, size.x - edge * 2f, size.y - edge * 2f, waiter, true));
		}

		/// <summary>The banknotes and coins for a guest who pays in cash.</summary>
		void GiveChange(WorkQuestion question)
		{
			var card = Dialog(question.Title, question.Text, 560);
			_paid = _kit.Text(card, "", 44, 190, 732, 60, 40, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < CashierJob.Money.Length; i++)
			{
				var money = CashierJob.Money[i];
				_kit.Button(card, UiKit.Money(money), 44 + i % 4 * 186, 262 + i / 4 * 84, 174, 72, money > 10 ? UiKit.Look.Quiet : UiKit.Look.Accent, () => Job.Pay(money), 30).name = "Money " + money;
			}
			_kit.Button(card, "Start again", 44, 446, 300, 76, UiKit.Look.Quiet, () => Job.Pay(0), 28);
			_kit.Button(card, "Give the change", 360, 446, 416, 76, UiKit.Look.Primary, () => Job.GiveChange(), 30);
		}

		/// <summary>What the player can answer to somebody who speaks: only the answers, the question is in the bubble.</summary>
		void Answers(WorkQuestion question)
		{
			CloseQuestion();
			var columns = question.Options.Length > 5 ? 2 : 1;
			var rows = (question.Options.Length + columns - 1) / columns;
			var wide = (852f - (columns - 1) * 14f) / columns;
			var step = rows > 5 ? 66f : 80f;
			_answers = true;
			var hint = Play.Mentor.Line != null ? 62f : 0f;
			_question = Low("Question", _kit.Card("Question", _safe, 0, 0, 900, 100, Palette.Cream), 900f, rows * step + 40f + hint);
			// The colleague whispers it here: their own card would be behind this one.
			_whisper = hint > 0f ? _kit.Text(_question, "", 28, rows * step + 22f, 844, 60, 23, Palette.Brand, TextAnchor.MiddleLeft) : null;
			for (var i = 0; i < question.Options.Length; i++)
			{
				var option = i;
				Texts.Raw(_kit.Button(_question, "", 24 + i % columns * (wide + 14f), 24 + i / columns * step, wide, step - 10f, UiKit.Look.Quiet, () => Job.Answer(option), 27), question.Options[i]).name = "Answer " + i;
			}
		}

		/// <summary>The colleague has something to say while the till or the answers are open: a line over them.</summary>
		void Whisper()
		{
			var width = _question.sizeDelta.x;
			_beside = _kit.Card("Whisper", _question, 0, -78f, width, 68f, Palette.Cream);
			_whisper = _kit.Text(_beside, "", 22, 4, width - 44, 60, 23, Palette.Brand, TextAnchor.MiddleLeft);
		}

		string SpeakerName()
		{
			if (Job is CashierJob) return Texts.It(_game.Business.MyOrder?.Regular?.Name ?? "Guest");
			if (Job is WaiterJob) return Texts.It(_game.Business.TableOrder?.Regular?.Name ?? "Guest");
			return Texts.It(Job is ClientJob client && client.Way == VisitWay.Table ? "Waiter" : "Cashier");
		}

		void ShowBubble()
		{
			var step = Job.Step;
			if (_saysStep != step)
			{
				_saysStep = step;
				// Somebody at a table calls until the waiter is there.
				_saysUntil = Time.time + (step?.Kind == StepKind.Wait ? 60f : 6f);
			}
			// While the money is counted, the dialog has the words.
			var on = step?.Says != null && _paid == null && !Play.Paused && !Play.OnDevice && Play.Speaker != null && (Job.Asking || Job.Running || Time.time < _saysUntil);
			_bubble.gameObject.SetActive(on);
			if (!on) return;
			UiBuilder.SetText(_bubbleName, SpeakerName());
			UiBuilder.SetText(_bubbleText, step.Says);
			var at = OnScreen(Play.Speaker.Value);
			var half = _root.rect.size / 2f;
			at.x = Mathf.Clamp(at.x, -half.x + 340f, 320f);
			// Under the day and the rating, and always over the answers, also when somebody small sits at a table.
			var least = _question != null ? _question.sizeDelta.y + (_beside != null ? _beside.sizeDelta.y + 10f : 0f) + 44f - half.y : -half.y + 60f;
			at.y = Mathf.Clamp(at.y, least, Mathf.Max(least, half.y - 350f));
			_bubble.anchoredPosition = at;
		}

		void ShowThought()
		{
			var thought = Play.Thought;
			_thoughtCard.gameObject.SetActive(thought != null);
			if (thought == null) return;
			var (title, text) = thought.Value;
			// In the queue nobody has an app for it: the guest counts the people.
			if (Job is ClientJob && _game.Business.Visit is Visit visit && !visit.Asked && _game.Business.BeforeVisitor >= 0)
				text = Texts.It("Before you: {0}. You wait {1} min", _game.Business.BeforeVisitor, _game.Business.State.Tick - visit.Since);
			UiBuilder.SetText(_thoughtTitle, title);
			UiBuilder.SetText(_thought, text);
			// Over the answers when there are some.
			_thoughtCard.anchoredPosition = new Vector2(Mathf.Max(0f, _devices.Edge - (_root.rect.width - _thoughtCard.sizeDelta.x) / 2f), _question != null ? _question.sizeDelta.y + 72f : 60f);
		}

		void OpenPause()
		{
			var card = Dialog(Texts.It("Take a break?"), Texts.It("The shop keeps working. What you have done so far stays."), 420);
			_kit.Button(card, "Keep working", 44, 206, 732, 76, UiKit.Look.Primary, () => Play.Paused = false, 30);
			_kit.Button(card, EndText, 44, 296, 732, 76, UiKit.Look.Quiet, _game.FinishWork, 30);
			SelectForGamepad();
		}

		void SelectForGamepad()
		{
			if (EngineInput.Default.Scheme == InputScheme.Gamepad) UiBuilder.Select(_question.gameObject);
		}

		// ---- Words ----

		void Tell(string text, bool good)
		{
			if (string.IsNullOrEmpty(text)) return;
			_word.text = text;
			_word.color = good ? Palette.Cream : Palette.Amber;
			_wordBorn = Time.unscaledTime;
		}

		public static string Result(WorkResult result, Business business)
		{
			switch (result.Failure?.Kind)
			{
				case ActivityIds.Unpaid: return Texts.It("The guest ran away without paying {0}", UiKit.Money(-result.Failure.Money));
				case ActivityIds.Refund: return Texts.It("The guest gave the drink back. You return {0}", UiKit.Money(-result.Failure.Money));
				case ActivityIds.ShortChange: return Texts.It("You gave {0} too much change", UiKit.Money(-result.Failure.Money));
			}
			if (result.Review != null) return Texts.It("Sold for {0}. The guest wrote: {1}", UiKit.Money(result.Sale.Value.Amount), Texts.It(SocialTexts.Of(result.Review)));
			if (result.Sale != null) return result.Tip > 0 ? Texts.It("Sold for {0}, tip {1}", UiKit.Money(result.Sale.Value.Amount), UiKit.Money(result.Tip)) : Texts.It("Sold for {0}, no tip", UiKit.Money(result.Sale.Value.Amount));
			if (result.Visit != null) return Texts.It("Your honest review: {0} of 5", result.Visit.Stars);
			if (result.Counted) return Texts.It("The till is closed. Tomorrow everybody is more careful with cash.");
			if (result.Cleaned) return Texts.It("The machine is clean. It lives twice as long like this.");
			switch (result.RoleId)
			{
				case RoleIds.Manager when result.Serviced != null: return Texts.It("The service comes: {0}", Texts.It(EquipmentKinds.Name(result.Serviced)));
				case RoleIds.Manager when result.Taught != null: return Texts.It("{0} learned something from you.", Texts.It(result.Taught));
				case RoleIds.Manager: return Texts.It(result.Quality >= 0.5 ? "Solved. The rating goes up." : "They are still upset. The rating goes down.");
				case RoleIds.PastryCook: return result.Desserts > 0 ? Texts.It("Fresh desserts: {0}", result.Desserts) : Texts.It("No desserts this time");
				case RoleIds.Purchasing: return result.Ordered > 0 ? Texts.It("Ordered for {0}, cheaper than usual", UiKit.Money(result.Ordered)) : Texts.It("Nothing is missing. Less goes bad for {0} min more", result.Minutes);
				case RoleIds.Accountant when result.PaidBill != null: return Texts.It("Paid: {0}, {1}. Papers in order for {2} min more", Texts.It(BillsPanel.Name(result.PaidBill)), UiKit.Money(result.Paid), result.Minutes);
				case RoleIds.Accountant: return Texts.It("Almost no fines for {0} min more", result.Minutes);
				case RoleIds.Marketing: return result.PostDay == 0 ? Texts.It("The post is online.") : Texts.It("The post is ready. It goes out on {0} at 10:00.", business.Written(result.PostDay));
				default: return Texts.It("The shop is {0}% cleaner", System.Math.Round(result.Clean * 100));
			}
		}

		/// <summary>The owner and a guest have no shift.</summary>
		string EndText => Catalog.IsVisitor(Play.RoleId) ? "Back to the business" : Play.AsOwner ? "Finish this work" : "Finish the shift";

		string Prompt()
		{
			var job = Job;
			if (job.Showing) return job.Running ? null : Texts.It("Let me try");
			if (job.Running) return job.Step.Kind == StepKind.Wait ? null : Texts.It("Stop in the green part");
			var focus = Play.Focus;
			if (job.Step != null && job.Step.Anywhere) return job.Step.Text;
			if (focus == null || job.Step == null || job.Step.Kind == StepKind.Watch) return null;
			var step = job.Step;
			if (step.Kind != StepKind.Recipe) return step.Kind == StepKind.Hold ? Texts.It("Hold: {0}", step.Text) : step.Text;
			foreach (var part in step.Recipe)
				if (part.Spot == focus.Id) return Texts.It("Add {0}: {1} of {2}", Name(focus.Id), job.InBowl(focus.Id), part.Count);
			return null;
		}

		static string Name(Spot spot)
		{
			switch (spot)
			{
				case Spot.Flour: return Texts.It("flour");
				case Spot.Eggs: return Texts.It("eggs");
				case Spot.Butter: return Texts.It("butter");
				case Spot.Sugar: return Texts.It("sugar");
				default: return "";
			}
		}

		// ---- Every frame ----

		/// <summary>Escape, or the pause button of a gamepad.</summary>
		public void TogglePause() => Play.Paused = !Play.Paused;

		public void Update()
		{
			if (!Play.Playing) return;
			var job = Job;
			_devices.Update();
			ShowDoors();
			// The colleague speaks beside the device, also on a narrow screen.
			_speechCard.anchoredPosition = new Vector2(Mathf.Max(0f, _devices.Edge - (_root.rect.width - _speechCard.sizeDelta.x) / 2f), 36f);

			// The dialog follows the job, never the other way round.
			var asked = job.Asking ? job.Step : null;
			if (Play.Paused != _wasPaused || asked != _askedStep)
			{
				_wasPaused = Play.Paused;
				_askedStep = asked;
				CloseQuestion();
				if (Play.Paused) OpenPause();
				else if (asked != null) OpenQuestion((JobStep)asked);
			}
			if (asked?.Kind == StepKind.Enter && !Play.Paused && _padVersion != _pad.Version)
			{
				OpenPad();
				SelectForGamepad();
			}
			ShowBubble();
			if (_paid != null) UiBuilder.SetText(_paid, Texts.It("In your hand: {0}", UiKit.Money(job.Paid)));

			var line = Play.Paused ? null : Play.Mentor.Line;
			// Never behind the answers.
			var low = _question != null && (Job.Step?.Says != null || _answers);
			if (low && line != null && _whisper == null) Whisper();
			if (low && _whisper != null) UiBuilder.SetText(_whisper, line == null ? "" : Texts.It(Play.Mentor.Name) + ": " + line);
			if (_beside != null) _beside.gameObject.SetActive(line != null);
			_speechCard.gameObject.SetActive(line != null && !low && !Play.IsLeaving && !Play.OnDevice);
			if (line != null)
			{
				// The step to do, in the words of the colleague.
				var teaches = Play.Mentor.Teaches;
				UiBuilder.SetText(_speaker, teaches ? Play.Mentor.Name + ": " + job.Step.Text : Play.Mentor.Name);
				UiBuilder.SetText(_speech, line);
				UiBuilder.SetText(_learned, teaches && job.Skill != null ? Texts.It("{0}: learned {1} of {2}", Texts.It(job.Skill.Name), _game.Business.Learned(job.Skill), job.Skill.Needed) : "");
			}
			ShowThought();

			var prompt = _question == null ? Prompt() : null;
			_promptCard.gameObject.SetActive(prompt != null);
			if (prompt != null) UiBuilder.SetText(_prompt, Key() + prompt);

			var step = job.Step;
			var bar = _question == null && step != null && (job.Running || (step.Kind == StepKind.Hold && job.Progress > 0));
			_needleBar.gameObject.SetActive(bar);
			if (bar)
			{
				var hold = step.Kind == StepKind.Hold || step.Kind == StepKind.Wait;
				var width = _needleBar.sizeDelta.x;
				_green.anchoredPosition = new Vector2(hold ? 0f : (float)step.From * width, -6f);
				_green.sizeDelta = new Vector2((float)(hold ? job.Progress : step.To - step.From) * width, 32f);
				_needle.gameObject.SetActive(!hold);
				_needle.anchoredPosition = new Vector2((float)job.Progress * width - 5f, 6f);
			}

			_time.gameObject.SetActive(bar && step.RealSeconds > 0);
			if (_time.gameObject.activeSelf) UiBuilder.SetText(_time, Texts.Stopwatch(job.Progress * step.RealSeconds, step.RealSeconds >= 100));

			var business = _game.Business;
			var waits = business.MyOrder != null && !business.GuestIsCalm;
			var ignored = business.PlayerIsIdle && job.Step != null;
			_moodCard.gameObject.SetActive(waits || ignored);
			if (waits || ignored)
			{
				var part = waits ? (float)business.MyGuestPatience : 0f;
				UiBuilder.SetText(_mood, Texts.It(!ignored ? "The guest is waiting" : waits ? "You do nothing: the guest gets angry" : "You do nothing: guests notice it"));
				_mood.color = ignored ? Palette.Danger : Palette.Ink;
				_moodBar.sizeDelta = new Vector2(_moodWidth * part, 12f);
				_moodBar.GetComponent<Image>().color = part > 0.5f ? Palette.Good : part > 0.25f ? Palette.Amber : Palette.Danger;
			}

			var age = Time.unscaledTime - _wordBorn;
			_word.gameObject.SetActive(age < WordSeconds + 0.8f);
			var fade = _word.color;
			fade.a = Mathf.Clamp01((WordSeconds + 0.8f - age) / 0.4f);
			_word.color = fade;
			_flash.color = new Color(1f, 1f, 1f, Mathf.Max(0f, _flash.color.a - Time.unscaledDeltaTime * 3f));
			ShowMarkers();
		}

		static string Key()
		{
			switch (EngineInput.Default.Scheme)
			{
				case InputScheme.KeyboardMouse: return "[E]  ";
				default: return "";
			}
		}

		/// <summary>Points at the next place, also when it is behind the player.</summary>
		void ShowMarkers()
		{
			var count = 0;
			if (_question == null && !Play.OnDevice && !Job.Running && Play.Guided)
				foreach (var target in Play.Targets())
				{
					if (target == Play.Focus) continue;
					if (count == _markers.Count) _markers.Add(MakeMarker());
					var (card, name) = _markers[count++];
					card.gameObject.SetActive(true);
					UiBuilder.SetText(name, Name(target.Id));
					card.anchoredPosition = OnScreen(target.transform.position + Vector3.up * 0.28f);
				}
			for (var i = count; i < _markers.Count; i++) _markers[i].Card.gameObject.SetActive(false);
		}

		(RectTransform, Text) MakeMarker()
		{
			var card = Centre(_kit.Card("Marker", _root, 0, 0, 30, 30, Palette.Amber), 0f, 0f, 30f, 30f);
			card.GetComponent<Image>().sprite = UiShapes.Circle(true);
			card.GetComponent<Image>().raycastTarget = false;
			card.SetAsFirstSibling();
			if (_touch != null) _touch.transform.SetAsFirstSibling();
			var name = Outlined(_kit.Text(card, "", 0, 0, 180, 40, 24, Palette.Cream, TextAnchor.MiddleCenter, true, false));
			Centre(name.rectTransform, 0f, 34f, 180f, 40f);
			return (card, name);
		}

		Vector2 OnScreen(Vector3 world)
		{
			var view = _lens.WorldToViewportPoint(world);
			var at = new Vector2(view.x - 0.5f, view.y - 0.5f);
			if (view.z < 0f) at = -at;
			// Behind the player or outside of the picture: at the edge, on the side to turn to.
			var over = Mathf.Max(Mathf.Abs(at.x) / 0.44f, Mathf.Abs(at.y) / 0.36f);
			if (view.z < 0f && over < 1f) at = new Vector2(Mathf.Sign(at.x) * 0.44f, at.y);
			else if (over > 1f) at /= over;
			var size = _root.rect.size;
			return new Vector2(at.x * size.x, at.y * size.y);
		}
	}
}

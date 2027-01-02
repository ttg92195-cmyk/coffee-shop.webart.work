using System;
using ITKamianets.Engine.Journal.UI;
using ITKamianets.Engine.Journal;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What the programs of the shop recorded: fills the list of 3d-unity-journal with the activities of the business.</summary>
	public sealed class JournalPanel : IJournalSkin
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		readonly JournalView _view;

		Business Business => _game.Business;

		public JournalPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
			_view = new JournalView(this, new JournalColours { Card = Color.white, Ink = CrmLook.Ink, Muted = CrmLook.Muted, Good = Palette.Good, Bad = CrmLook.Danger });
			_view.Pressed = _game.HandleFailure;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, float height, Action rebuild)
		{
			var journal = Business.State.Journal;
			var last = journal.LastId;
			_view.Draw(panel, x, y, width, height, Content());
			journal.MarkSeen();
			return () =>
			{
				if (Business.State.Journal.LastId != last) rebuild();
			};
		}

		JournalContent Content()
		{
			var journal = Business.State.Journal;
			var content = new JournalContent { OnlyFailures = Texts.It("Only failures"), Everything = Texts.It("Everything"), Empty = Texts.It("Nothing is recorded yet.") };
			var blind = Business.BlindSpot(out var missing);
			if (blind != null) content.Note = Texts.It("{0} disappeared and nobody knows why. This plan would record it: {1}.", UiKit.Money(missing), blind.FullName);
			for (var i = journal.Latest.Count - 1; i >= 0; i--)
			{
				var activity = journal.Latest[i];
				var answer = Business.AnswerTo(activity);
				content.Rows.Add(new JournalRow
				{
					Id = activity.Id, Negative = activity.Negative, Title = JournalTexts.Title(activity), About = About(activity), When = When(activity.Tick), Money = UiKit.Signed(activity.Money),
					Action = answer == FailureAnswer.Claim ? Texts.It("Get it back") : answer == FailureAnswer.Talk ? Texts.It("Talk") : null,
					Done = activity.Handled ? Done(journal, activity) : null,
				});
			}
			return content;
		}

		static string Done(ActivityBook journal, Activity activity)
		{
			if (Failure.Of(activity.Kind)?.Talk == true) return Texts.It("Talked");
			var back = journal.Latest.Find(a => a.About == activity.Id);
			return back == null ? Texts.It("Nothing came back") : Texts.It("Came back: {0}", UiKit.Money(back.Money));
		}

		/// <summary>The program, and who it is about.</summary>
		static string About(Activity activity)
		{
			var app = Texts.It(Catalog.Software(activity.App)?.Name ?? activity.App);
			var receipt = JournalTexts.Receipt(activity);
			if (receipt != null) app += ", " + receipt;
			if (activity.PersonId == null) return app;
			var name = activity.PersonId == Business.OwnerId ? Texts.It("you") : Texts.It(activity.PersonName);
			var role = Catalog.Role(activity.RoleId);
			return app + ". " + (role == null ? name : name + " (" + Texts.It(role.Name) + ")");
		}

		string When(long tick)
		{
			var minutes = Math.Min(tick % Business.DayTicks, Business.OpenTicks);
			return _game.Business.Written(tick / Business.DayTicks + 1) + ", " + UiKit.Clock(Business.OpeningHour + minutes / 60.0);
		}

		RectTransform IJournalSkin.Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner) =>
			_kit.Card(name, parent, x, y, width, height, colour, corner);

		Text IJournalSkin.Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor, bool bold, bool wrap) =>
			_kit.Text(parent, text, x, y, width, height, size, colour, anchor, bold, wrap);

		Button IJournalSkin.Button(Transform parent, string name, string text, float x, float y, float width, float height, bool primary, int size, Action onClick)
		{
			var button = _kit.Button(parent, text, x, y, width, height, primary ? UiKit.Look.Primary : UiKit.Look.Quiet, onClick, size);
			button.name = name;
			return button;
		}
	}
}

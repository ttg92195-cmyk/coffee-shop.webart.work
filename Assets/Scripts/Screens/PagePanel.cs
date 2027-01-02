using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Social.UI;
using ITKamianets.Engine.Social;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The social page of the shop: fills the page of 3d-unity-social with the posts and the reviews of the business.</summary>
	public sealed class PagePanel : ISocialSkin
	{
		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		readonly SocialPageView _view;
		readonly PhotoBooth _booth;
		Business _drawn;

		Business Business => _game.Business;

		public PagePanel(UiKit kit, CoffeeShopGame game, PhotoBooth booth)
		{
			_kit = kit;
			_game = game;
			_booth = booth;
			_view = new SocialPageView(this, new SocialColours
			{
				Brand = Palette.Brand, OnBrand = Palette.Cream, Card = Palette.Oat, Ink = Palette.Ink, Muted = Palette.Muted,
				Good = Palette.Good, Bad = Palette.Danger, Star = Palette.Amber, NoStar = Palette.Disabled, Heart = Palette.Terracotta,
			});
			_view.Pressed = _game.AnswerReview;
			_view.PersonPressed = id => _game.InviteGuest((int)id);
			_view.FeedbackSeen = () => Business.State.Reviews.MarkSeen();
		}

		public void Show(bool feedback) => _view.Show(feedback);

		public Action Fill(RectTransform panel, Action rebuild)
		{
			// After starting over the numbers of the posts begin again.
			if (_drawn != null && _drawn != Business) _booth.Forget();
			_drawn = Business;
			var (posts, reviews, people) = (Business.State.Page.LastId, Business.State.Reviews.LastId, PeopleVersion);
			var edge = panel.sizeDelta.x < Panels.Width ? 20 : 32;
			_view.Draw(panel, edge, 24, panel.sizeDelta.x - edge * 2, panel.sizeDelta.y - 44, Content());
			return () =>
			{
				// Something new appears while the page is open.
				if (Business.State.Page.LastId != posts || Business.State.Reviews.LastId != reviews || PeopleVersion != people) rebuild();
			};
		}

		/// <summary>Somebody new, somebody gone, or a new day.</summary>
		long PeopleVersion => (Business.Day * 1000 + Business.State.RegularsEver) * 1000 + Business.State.RegularsLost;

		SocialContent Content()
		{
			var state = Business.State;
			var page = state.Page;
			var content = new SocialContent
			{
				Name = BrandView.NameOf(Business),
				About = Say.It("Coffee, cakes and good company"),
				Badge = BrandView.LettersOf(Business),
				Stats = new[]
				{
					(UiKit.Whole(page.Published), Say.It("posts")),
					(UiKit.Whole(page.Followers), Say.It("followers")),
					(state.Rating.ToString("0.0"), Say.It("rating")),
				},
				PostsTab = Say.It("Our posts"),
				FeedbackTab = state.Reviews.Unseen > 0 ? Say.It("Feedback ({0} new)", state.Reviews.Unseen) : Say.It("Feedback"),
				Back = Say.It("All posts"),
				NoPosts = Say.It("No posts yet. Work a shift in marketing, or hire a specialist for half a day."),
				NoFeedback = Say.It("Nobody has written anything yet."),
				PeopleTab = Say.It("Guests ({0})", Business.Regulars.Count),
				NoPeople = Say.It("Nobody comes regularly yet. Quick service, good coffee and a clean room bring people back."),
				PeopleNote = Business.HasSoftware(SoftwareIds.Loyalty) ? Say.It("Who stays away for ten days gets an invitation by itself.") : Say.It("Loyalty cards show who stays away, and can invite them."),
			};
			for (var i = page.Posts.Count - 1; i >= 0; i--)
			{
				var post = page.Posts[i];
				var comments = Business.Comments(post);
				var card = new SocialPostCard
				{
					Id = post.Id, Photo = _booth.Photo(post), Text = Say.It(post.Text), When = Ago(post.Tick),
					Author = post.AuthorName == null ? Say.It("Posted by you") : Say.It("Posted by: {0}", Say.It(post.AuthorName)),
					Likes = UiKit.Whole(Business.Likes(post)), Comments = Say.It("Comments: {0}", comments),
					Replies = new string[Math.Min(2, comments)],
				};
				for (var r = 0; r < card.Replies.Length; r++)
					card.Replies[r] = Say.It(SocialTexts.Guest((int)(post.Id * 7 + r * 5))) + ": " + Say.It(SocialTexts.Comment(post.Quality, (int)post.Id + r, post.TooMany > 0));
				content.Posts.Add(card);
			}
			var guests = new System.Collections.Generic.List<Regular>(Business.Regulars);
			var cards = Business.HasSoftware(SoftwareIds.Loyalty);
			guests.Sort((a, b) => cards && Business.IsMissing(a) != Business.IsMissing(b) ? (Business.IsMissing(a) ? -1 : 1) : a.Trust != b.Trust ? b.Trust.CompareTo(a.Trust) : a.Id.CompareTo(b.Id));
			foreach (var guest in guests)
			{
				var missing = cards && Business.IsMissing(guest);
				var why = Business.WhyNotInvite(guest);
				content.People.Add(new SocialPersonCard
				{
					Id = guest.Id, Name = Say.It(guest.Name), Trust = (float)guest.Trust, Alert = missing,
					Text = Say.It("{0}, about {1}:00", Business.ItemName(guest.Drink), Business.OpeningHour + guest.Hour),
					About = missing ? Say.It("Has not come for {0} days", Business.DaysAway(guest)) : cards ? Say.It("Visits: {0}, spent {1}", guest.Visits, UiKit.Money(guest.Spent)) : Say.It("Visits: {0}", guest.Visits),
					Action = missing && why == null ? Say.It("Invite") : null,
					Done = missing && why != null ? Say.It("Invited") : null,
				});
			}
			for (var i = state.Reviews.Latest.Count - 1; i >= 0; i--)
			{
				var review = state.Reviews.Latest[i];
				content.Feedback.Add(new SocialReviewCard
				{
					Id = review.Id, Stars = review.Stars, Guest = Say.It(review.Guest ?? SocialTexts.Guest(review.Variant)), When = Ago(review.Tick),
					Text = Say.It(SocialTexts.Of(review)), About = About(review),
					Action = review.Answered ? null : Say.It(review.Bad ? "Say sorry" : "Say thank you"),
					Done = review.Answered ? Say.It("You answered") : null,
				});
			}
			return content;
		}

		/// <summary>Who the review is about, for example "About: Olena, barista".</summary>
		public static string About(Review review)
		{
			if (review.StaffId == null) return Say.It("About the shop");
			var name = review.StaffId == Business.OwnerId ? Say.It("you") : Say.It(review.StaffName);
			var role = Catalog.Role(review.RoleId);
			return role == null ? Say.It("About: {0}", name) : Say.It("About: {0} ({1})", name, Say.It(role.Name));
		}

		string Ago(long tick)
		{
			var minutes = Business.State.Tick - tick;
			if (minutes < 60) return Say.It("just now");
			var days = Business.State.Tick / Business.DayTicks - tick / Business.DayTicks;
			return days == 0 ? Say.It("today") : days == 1 ? Say.It("yesterday") : Say.It("{0} days ago", days);
		}

		// ---- The look of the game for the page ----

		RectTransform ISocialSkin.Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner) =>
			_kit.Card(name, parent, x, y, width, height, colour, corner);

		Text ISocialSkin.Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor, bool bold, bool wrap) =>
			_kit.Raw(parent, text, x, y, width, height, size, colour, anchor, bold, wrap);

		Button ISocialSkin.Button(Transform parent, string name, string text, float x, float y, float width, float height, bool primary, int size, Action onClick)
		{
			var button = _kit.Button(parent, "", x, y, width, height, primary ? UiKit.Look.Primary : UiKit.Look.Quiet, onClick, size);
			UiKit.Raw(button, text).name = name;
			return button;
		}
	}
}

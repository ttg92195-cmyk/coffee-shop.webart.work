using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ITKamianets.Engine.Social.UI
{
	/// <summary>How the game draws cards, texts and buttons. Places are in units from the top left corner of the parent.</summary>
	public interface ISocialSkin
	{
		RectTransform Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner);
		Text Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor, bool bold, bool wrap);
		Button Button(Transform parent, string name, string text, float x, float y, float width, float height, bool primary, int size, Action onClick);
	}

	public struct SocialColours
	{
		public Color Brand, OnBrand, Card, Ink, Muted, Good, Bad, Star, NoStar, Heart;
	}

	/// <summary>Everything on the page, already in the player's language.</summary>
	public sealed class SocialContent
	{
		public string Name, About, Badge;
		public (string Value, string Label)[] Stats = new (string, string)[0];
		public string PostsTab, FeedbackTab, Back, NoPosts, NoFeedback;
		public List<SocialPostCard> Posts = new List<SocialPostCard>();
		public List<SocialReviewCard> Feedback = new List<SocialReviewCard>();
		/// <summary>The name of a third tab with people the business knows; null for no such tab.</summary>
		public string PeopleTab;
		public string NoPeople;
		/// <summary>One line above the people; null for none.</summary>
		public string PeopleNote;
		public List<SocialPersonCard> People = new List<SocialPersonCard>();
	}

	public sealed class SocialPostCard
	{
		public long Id;
		public Texture Photo;
		public string Text, Author, When, Likes, Comments;
		/// <summary>What people wrote under the post.</summary>
		public string[] Replies = new string[0];
	}

	public sealed class SocialReviewCard
	{
		public long Id;
		public int Stars;
		public string Guest, When, Text, About;
		/// <summary>Null when there is nothing to press.</summary>
		public string Action;
		/// <summary>Written instead of the button.</summary>
		public string Done;
	}

	/// <summary>Somebody who comes often.</summary>
	public sealed class SocialPersonCard
	{
		public long Id;
		public string Name, Text, About;
		/// <summary>0 to 1: how much they like the business.</summary>
		public float Trust;
		public bool Alert;
		/// <summary>Null when there is nothing to press.</summary>
		public string Action;
		public string Done;
	}

	/// <summary>
	/// The page of a business as people know it from their phones: a profile, a grid of photos, one open post and the feedback
	/// of guests. It keeps the open tab, the open post and the place in the list while the game draws it again.
	/// </summary>
	public sealed class SocialPageView
	{
		const float Header = 128f;
		const float Tabs = 52f;
		const float Gap = 8f;

		readonly ISocialSkin _skin;
		readonly SocialColours _colours;
		static Sprite _circle, _star, _heart;

		RectTransform _root;
		SocialContent _content;
		float _width, _height;
		int _tab;
		long _open;
		readonly float[] _scrolled = { 1f, 1f, 1f };

		/// <summary>The player pressed the button of a review.</summary>
		public Action<long> Pressed;
		/// <summary>The player pressed the button of a person.</summary>
		public Action<long> PersonPressed;
		/// <summary>The feedback was opened: the player sees the new reviews now.</summary>
		public Action FeedbackSeen;

		const int PostsTab = 0, FeedbackTab = 1, PeopleTab = 2;

		public bool ShowsFeedback => _tab == FeedbackTab;

		public SocialPageView(ISocialSkin skin, SocialColours colours)
		{
			_skin = skin;
			_colours = colours;
		}

		/// <summary>Which half is shown the next time the page is drawn.</summary>
		public void Show(bool feedback)
		{
			_tab = feedback ? FeedbackTab : PostsTab;
			_open = 0;
		}

		public void Draw(RectTransform parent, float x, float y, float width, float height, SocialContent content)
		{
			_content = content;
			if (content.PeopleTab == null && _tab == PeopleTab) _tab = PostsTab;
			_width = width;
			_height = height;
			_root = _skin.Card("SocialPage", parent, x, y, width, height, Color.clear, 1f);
			Fill();
		}

		void Again()
		{
			for (var i = _root.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_root.GetChild(i).gameObject);
			Fill();
		}

		void Fill()
		{
			DrawHeader();
			var top = Header + Tabs + 14f;
			var post = _tab != PostsTab ? null : _content.Posts.Find(p => p.Id == _open);
			if (post != null) DrawPost(post, top);
			else if (_tab == FeedbackTab) DrawFeedback(top);
			else if (_tab == PeopleTab) DrawPeople(top);
			else DrawGrid(top);
			if (_tab == FeedbackTab) FeedbackSeen?.Invoke();
		}

		void DrawHeader()
		{
			Round(_skin.Card("Ring", _root, 0, 4, 108, 108, _colours.Star, 1f), Circle());
			Round(_skin.Card("Avatar", _root, 6, 10, 96, 96, _colours.Brand, 1f), Circle());
			_skin.Text(_root, _content.Badge, 6, 10, 96, 96, 38, _colours.OnBrand, TextAnchor.MiddleCenter, true, false);
			_skin.Text(_root, _content.Name, 128, 0, _width - 128, 36, 28, _colours.Ink, TextAnchor.MiddleLeft, true, false);
			_skin.Text(_root, _content.About, 128, 34, _width - 128, 28, 20, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			var step = (_width - 128f) / Mathf.Max(1, _content.Stats.Length);
			for (var i = 0; i < _content.Stats.Length; i++)
			{
				_skin.Text(_root, _content.Stats[i].Value, 128 + i * step, 64, step - 6, 32, 27, _colours.Ink, TextAnchor.MiddleLeft, true, false);
				_skin.Text(_root, _content.Stats[i].Label, 128 + i * step, 94, step - 6, 26, 19, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			}
			var tabs = _content.PeopleTab == null ? 2 : 3;
			var part = (_width - Gap * (tabs - 1)) / tabs;
			_skin.Button(_root, "Page posts", _content.PostsTab, 0, Header, part, Tabs, _tab == PostsTab, 24, () => Go(PostsTab));
			_skin.Button(_root, "Page feedback", _content.FeedbackTab, part + Gap, Header, part, Tabs, _tab == FeedbackTab, 24, () => Go(FeedbackTab));
			if (tabs == 3) _skin.Button(_root, "Page people", _content.PeopleTab, 2 * (part + Gap), Header, part, Tabs, _tab == PeopleTab, 24, () => Go(PeopleTab));
		}

		/// <summary>As narrow as a phone: photos over texts, and more lines for a card.</summary>
		bool Narrow => _width < 640f;

		void Go(int to)
		{
			_tab = to;
			_open = 0;
			Again();
		}

		RectTransform Scroll(float top, float inside)
		{
			var height = _height - top;
			var window = _skin.Card("Scroll", _root, 0, top, _width, height, Color.clear, 1f);
			window.gameObject.AddComponent<RectMask2D>();
			var list = _skin.Card("List", window, 0, 0, _width, Mathf.Max(inside, height), Color.clear, 1f);
			var scroll = window.gameObject.AddComponent<ScrollRect>();
			scroll.content = list;
			scroll.viewport = window;
			scroll.horizontal = false;
			scroll.movementType = ScrollRect.MovementType.Clamped;
			scroll.scrollSensitivity = 40f;
			var tab = _tab;
			scroll.verticalNormalizedPosition = _scrolled[tab];
			scroll.onValueChanged.AddListener(at => _scrolled[tab] = at.y);
			if (inside > height)
			{
				// A thin bar tells that there is more below.
				var size = height * height / inside;
				var bar = _skin.Card("Bar", window, _width - 6, 0, 6, size, _colours.Muted, 0.2f);
				bar.GetComponent<Image>().raycastTarget = false;
				void Put(float at) => bar.anchoredPosition = new Vector2(_width - 6, -(1f - Mathf.Clamp01(at)) * (height - size));
				Put(_scrolled[tab]);
				scroll.onValueChanged.AddListener(at => Put(at.y));
			}
			return list;
		}

		void DrawGrid(float top)
		{
			if (_content.Posts.Count == 0)
			{
				_skin.Text(_root, _content.NoPosts, 60, top + 60, _width - 120, 140, 26, _colours.Muted, TextAnchor.MiddleCenter, false, true);
				return;
			}
			const int columns = 3;
			var size = (_width - 12f - Gap * (columns - 1)) / columns;
			var rows = (_content.Posts.Count + columns - 1) / columns;
			var list = Scroll(top, rows * (size + Gap) - Gap);
			for (var i = 0; i < _content.Posts.Count; i++)
			{
				var post = _content.Posts[i];
				var cell = _skin.Button(list, "Post " + post.Id, "", i % columns * (size + Gap), i / columns * (size + Gap), size, size, false, 20, () =>
				{
					_open = post.Id;
					Again();
				});
				Photo((RectTransform)cell.transform, post.Photo, 0, 0, size);
				var strip = _skin.Card("Likes", cell.transform, 8, size - 40, 96, 32, new Color(0f, 0f, 0f, 0.55f), 0.5f);
				strip.GetComponent<Image>().raycastTarget = false;
				Icon(strip, Heart(), _colours.Heart, 8, 6, 20);
				_skin.Text(strip, post.Likes, 34, 0, 58, 32, 20, Color.white, TextAnchor.MiddleLeft, true, false);
			}
		}

		void DrawPost(SocialPostCard post, float top)
		{
			if (Narrow)
			{
				DrawTallPost(post, top);
				return;
			}
			var size = Mathf.Min(_height - top, _width * 0.58f);
			Photo(_root, post.Photo, 0, top, size);
			var x = size + 22f;
			var width = _width - x;
			_skin.Text(_root, post.Author, x, top, width, 32, 23, _colours.Ink, TextAnchor.MiddleLeft, true, false);
			_skin.Text(_root, post.When, x, top + 30, width, 26, 19, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			_skin.Text(_root, post.Text, x, top + 64, width, 110, 24, _colours.Ink, TextAnchor.UpperLeft, false, true);
			Icon(_root, Heart(), _colours.Heart, x, top + 183, 24);
			_skin.Text(_root, post.Likes, x + 32, top + 178, 80, 34, 23, _colours.Ink, TextAnchor.MiddleLeft, true, false);
			_skin.Text(_root, post.Comments, x + 112, top + 178, width - 112, 34, 21, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			for (var i = 0; i < post.Replies.Length; i++)
				_skin.Text(_root, post.Replies[i], x, top + 218 + i * 54, width, 50, 20, _colours.Ink, TextAnchor.UpperLeft, false, true);
			_skin.Button(_root, "Page back", _content.Back, x, top + size - 58, width, 58, true, 24, () =>
			{
				_open = 0;
				Again();
			});
		}

		void DrawTallPost(SocialPostCard post, float top)
		{
			const float below = 352f;
			var size = Mathf.Min(_width, _height - top - below);
			Photo(_root, post.Photo, (_width - size) / 2f, top, size);
			var y = top + size + 8f;
			Icon(_root, Heart(), _colours.Heart, 0, y + 5, 24);
			_skin.Text(_root, post.Likes, 32, y, 80, 34, 23, _colours.Ink, TextAnchor.MiddleLeft, true, false);
			_skin.Text(_root, post.Comments, 116, y, _width - 116, 34, 21, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			_skin.Text(_root, post.Author, 0, y + 36, _width * 0.66f, 32, 23, _colours.Ink, TextAnchor.MiddleLeft, true, false);
			_skin.Text(_root, post.When, _width * 0.66f, y + 36, _width * 0.34f, 32, 19, _colours.Muted, TextAnchor.MiddleRight, false, false);
			_skin.Text(_root, post.Text, 0, y + 72, _width, 90, 24, _colours.Ink, TextAnchor.UpperLeft, false, true);
			for (var i = 0; i < post.Replies.Length; i++)
				_skin.Text(_root, post.Replies[i], 0, y + 168 + i * 54, _width, 50, 20, _colours.Ink, TextAnchor.UpperLeft, false, true);
			_skin.Button(_root, "Page back", _content.Back, 0, y + 282, _width, 58, true, 24, () =>
			{
				_open = 0;
				Again();
			});
		}

		void DrawFeedback(float top)
		{
			if (_content.Feedback.Count == 0)
			{
				_skin.Text(_root, _content.NoFeedback, 60, top + 60, _width - 120, 140, 26, _colours.Muted, TextAnchor.MiddleCenter, false, true);
				return;
			}
			var card = Narrow ? 194f : 124f;
			var lower = card - 48f;
			var list = Scroll(top, _content.Feedback.Count * (card + Gap) - Gap);
			var width = _width - 14f;
			for (var i = 0; i < _content.Feedback.Count; i++)
			{
				var review = _content.Feedback[i];
				var box = _skin.Card("Review", list, 0, i * (card + Gap), width, card, _colours.Card, 1f);
				for (var star = 0; star < 5; star++) Icon(box, Star(), star < review.Stars ? _colours.Star : _colours.NoStar, 18 + star * 26, 12, 24);
				_skin.Text(box, review.Guest, 160, 8, Narrow ? width - 320 : 220, 32, 22, _colours.Ink, TextAnchor.MiddleLeft, true, false);
				_skin.Text(box, review.When, Narrow ? width - 158 : width - 218, 8, Narrow ? 140 : 200, 32, 19, _colours.Muted, TextAnchor.MiddleRight, false, false);
				_skin.Text(box, review.Text, 18, 42, width - 36, Narrow ? 62 : 34, 22, _colours.Ink, TextAnchor.MiddleLeft, false, Narrow);
				_skin.Text(box, review.About, 18, Narrow ? 108 : 80, Narrow ? width - 36 : width - 236, 32, 21, review.Stars >= 4 ? _colours.Good : review.Stars <= 2 ? _colours.Bad : _colours.Muted, TextAnchor.MiddleLeft, true, false);
				var id = review.Id;
				if (review.Action != null) _skin.Button(box, "Answer review " + id, review.Action, width - 198, lower, 184, 40, true, 20, () => Pressed?.Invoke(id));
				else if (review.Done != null) _skin.Text(box, review.Done, width - 218, lower + 4, 200, 32, 19, _colours.Muted, TextAnchor.MiddleRight, false, false);
			}
		}

		void DrawPeople(float top)
		{
			if (_content.PeopleNote != null)
			{
				_skin.Text(_root, _content.PeopleNote, 4, top - 4, _width - 8, 30, 20, _colours.Muted, TextAnchor.MiddleLeft, false, false);
				top += 34f;
			}
			if (_content.People.Count == 0)
			{
				_skin.Text(_root, _content.NoPeople, 60, top + 60, _width - 120, 140, 26, _colours.Muted, TextAnchor.MiddleCenter, false, true);
				return;
			}
			var card = Narrow ? 134f : 84f;
			// Under the name on a phone, beside it on a wide page.
			var (left, down, rest) = Narrow ? (18f, 50f, 36f) : (214f, 0f, 420f);
			var list = Scroll(top, _content.People.Count * (card + Gap) - Gap);
			var width = _width - 14f;
			for (var i = 0; i < _content.People.Count; i++)
			{
				var person = _content.People[i];
				var box = _skin.Card("Person", list, 0, i * (card + Gap), width, card, _colours.Card, 1f);
				_skin.Text(box, person.Name, 18, 8, 190, 34, 23, _colours.Ink, TextAnchor.MiddleLeft, true, false);
				for (var heart = 0; heart < 5; heart++) Icon(box, Heart(), heart < Mathf.RoundToInt(person.Trust * 5f) ? _colours.Heart : _colours.NoStar, Narrow ? width - 150 + heart * 26 : 18 + heart * 26, Narrow ? 14 : 46, 22);
				_skin.Text(box, person.Text, left, down + 8 - (Narrow ? 12 : 0), width - rest, 34, 21, _colours.Ink, TextAnchor.MiddleLeft, false, false);
				_skin.Text(box, person.About, left, down + 42, Narrow ? width - 236 : width - rest, 32, 20, person.Alert ? _colours.Bad : _colours.Muted, TextAnchor.MiddleLeft, person.Alert, false);
				var id = person.Id;
				if (person.Action != null) _skin.Button(box, "Person " + id, person.Action, width - 198, Narrow ? card - 56 : 18, 184, 48, true, 20, () => PersonPressed?.Invoke(id));
				else if (person.Done != null) _skin.Text(box, person.Done, width - 198, Narrow ? card - 56 : 18, 184, 48, 19, _colours.Muted, TextAnchor.MiddleRight, false, false);
			}
		}

		// ---- Pictures ----

		void Photo(RectTransform parent, Texture photo, float x, float y, float size)
		{
			var box = _skin.Card("Photo", parent, x, y, size, size, _colours.Card, 0.1f).gameObject;
			UnityEngine.Object.DestroyImmediate(box.GetComponent<Image>());
			var image = box.AddComponent<RawImage>();
			image.texture = photo;
			image.color = photo == null ? _colours.NoStar : Color.white;
			image.raycastTarget = false;
		}

		void Icon(Transform parent, Sprite sprite, Color colour, float x, float y, float size) => Round(_skin.Card("Icon", parent, x, y, size, size, colour, 1f), sprite);

		static void Round(RectTransform card, Sprite sprite)
		{
			var image = card.GetComponent<Image>();
			image.sprite = sprite;
			image.type = Image.Type.Simple;
			image.raycastTarget = false;
		}

		static Sprite Circle() => _circle != null ? _circle : _circle = Shape("Circle", (x, y) => 0.96f - Mathf.Sqrt(x * x + y * y));

		static Sprite Star() => _star != null ? _star : _star = Shape("Star", (x, y) =>
		{
			// The distance to the edge of a star with five points.
			var angle = Mathf.Repeat(Mathf.Atan2(x, y), Mathf.PI * 2f / 5f) - Mathf.PI / 5f;
			var far = Mathf.Sqrt(x * x + y * y);
			var outer = new Vector2(Mathf.Sin(Mathf.PI / 5f), Mathf.Cos(Mathf.PI / 5f)) * 0.98f;
			var inner = new Vector2(0f, 0.42f);
			var at = new Vector2(Mathf.Abs(Mathf.Sin(angle)), Mathf.Cos(angle)) * far;
			var side = outer - inner;
			return -((at.y - inner.y) * side.x - (at.x - inner.x) * side.y) / side.magnitude;
		});

		static Sprite Heart() => _heart != null ? _heart : _heart = Shape("Heart", (x, y) =>
		{
			x *= 1.2f;
			y = y * 1.15f + 0.12f;
			var a = x * x + y * y - 1f;
			return -(a * a * a - x * x * y * y * y) * 0.6f;
		});

		/// <summary>A white picture from a function that is above zero inside of the shape; x and y run from -1 to 1, y up.</summary>
		static Sprite Shape(string name, Func<float, float, float> inside)
		{
			const int size = 64;
			var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = name };
			for (var y = 0; y < size; y++)
				for (var x = 0; x < size; x++)
				{
					// Four samples a pixel: a soft edge whatever the function looks like.
					var part = 0;
					for (var s = 0; s < 4; s++)
						if (inside((x + 0.25f + s % 2 * 0.5f) / size * 2f - 1f, (y + 0.25f + s / 2 * 0.5f) / size * 2f - 1f) > 0f) part++;
					texture.SetPixel(x, y, new Color(1f, 1f, 1f, part / 4f));
				}
			texture.Apply();
			var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
			sprite.name = name;
			return sprite;
		}
	}
}

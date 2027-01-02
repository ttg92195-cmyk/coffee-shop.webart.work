using System;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The posts of the next days: when each one goes online, and how many a week the specialist makes.</summary>
	public sealed class PostsPanel
	{
		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		Business Business => _game.Business;

		public PostsPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var phone = width < 600f;
			var (version, day, posts) = (Business.PlanVersion, Business.Day, Business.State.Page.LastId);
			var hired = Business.Count(RoleIds.Marketing) > 0;

			// ---- How many ----
			var head = _kit.Card("Rhythm", panel, x, y, width, 76, Palette.Oat);
			_kit.Text(head, "Posts a week", 20, 6, width - 240, 34, 25, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(head, hired ? "The marketing specialist makes them." : "Work a shift in marketing, or hire a specialist for half a day.", 20, 38, width - 240, 32, 18, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			void Change(int by) => _game.SetPostsAWeek(Business.State.PostsAWeek + by);
			var less = _kit.Button(head, "-", width - 206, 12, 56, 52, UiKit.Look.Quiet, () => Change(-1), 32);
			less.name = "Fewer posts";
			Texts.SetState(less, Business.State.PostsAWeek > 1, UiKit.Look.Quiet, "-");
			_kit.Text(head, Business.State.PostsAWeek.ToString(), width - 146, 12, 66, 52, 32, Palette.Ink, TextAnchor.MiddleCenter, true, false);
			var more = _kit.Button(head, "+", width - 76, 12, 56, 52, UiKit.Look.Quiet, () => Change(1), 32);
			more.name = "More posts";
			Texts.SetState(more, Business.State.PostsAWeek < Business.MostPostsAWeek, UiKit.Look.Quiet, "+");

			// ---- The days ----
			y += 86f;
			var step = Mathf.Min(phone ? 76f : 58f, (panel.sizeDelta.y - y - 16f) / Business.PlanDays);
			for (var i = 0; i < Business.PlanDays; i++) Row(panel, Business.Day + i, x, y + i * step, width, step - 6f, phone);
			return () =>
			{
				if (Business.PlanVersion != version || Business.Day != day || Business.State.Page.LastId != posts) rebuild();
			};
		}

		void Row(RectTransform panel, long day, float x, float y, float width, float height, bool phone)
		{
			var post = Business.PlannedOn(day);
			var posted = day == Business.Day ? Business.PostedOn(day) : null;
			var full = post != null || posted != null;
			var row = _kit.Card("Day " + (day - Business.Day), panel, x, y, width, height, full ? Palette.Oat : Palette.Cream, 0.8f);
			_kit.Text(row, OutsideTexts.Weekday(Business, day) + ", " + Business.Written(day).Substring(0, 5), 16, 0, 112, height, phone ? 21 : 23, full ? Palette.Ink : Palette.Muted, TextAnchor.MiddleLeft, true, false);
			const float button = 44f, gap = 6f;
			var now = phone ? 84f : 112f;
			var tools = post == null ? 0f : now + (button + gap) * 3 + 10f;
			var room = width - 134f - tools - 10f;
			if (!full)
			{
				_kit.Text(row, "No post", 134, 0, room, height, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				return;
			}
			// The specialist makes them all, so only what the player wrote says whose it is.
			var note = post == null ? "Is online" : post.AuthorName == null ? "By you" : null;
			_kit.Text(row, post != null ? post.Text : posted.Text, 134, 3, room, note == null ? height - 6 : height * 0.56f, phone ? 17 : 19, Palette.Ink, TextAnchor.MiddleLeft, false, true);
			if (note != null) _kit.Text(row, note, 134, height * 0.58f, room, height * 0.36f, 16, post == null ? Palette.Good : Palette.Muted, TextAnchor.MiddleLeft, false, false);
			if (post == null) return;
			var high = Mathf.Min(44f, height - 8f);
			var top = (height - high) / 2f;
			var left = width - tools;
			void Move(bool later)
			{
				var move = _kit.Button(row, "", left, top, button, high, UiKit.Look.Quiet, () => _game.MovePost(post, later));
				move.name = later ? "Later" : "Earlier";
				var can = Business.DayFor(post, later) != null;
				Texts.SetState(move, can, UiKit.Look.Quiet, "");
				UiKit.Arrow(move.transform, 24, can ? Palette.Ink : Palette.Muted).localRotation = Quaternion.Euler(0, 0, later ? 180 : 0);
				left += button + gap;
			}
			Move(false);
			Move(true);
			_kit.Button(row, "Post now", left, top, now, high, UiKit.Look.Primary, () => _game.PostNow(post), 18).name = "Post now";
			_kit.Button(row, "X", left + now + gap, top, button, high, UiKit.Look.Quiet, () => _game.DropPost(post), 20).name = "Drop post";
		}
	}
}

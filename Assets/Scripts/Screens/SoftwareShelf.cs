using System.Collections.Generic;
using System;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The list of the programs that do the same job, for the player to choose from. While there is only one, nobody sees it:
	/// there is no button to open it.
	/// </summary>
	public sealed class SoftwareShelf
	{
		/// <summary>On one page.</summary>
		const int Rows = 4;
		const float High = 116f;

		readonly MmKit _kit;
		int _page;

		public bool IsOpen { get; private set; }

		public SoftwareShelf(MmKit kit) => _kit = kit;

		/// <summary>The way to the list, only when there is something to choose.</summary>
		public void Button<T>(Transform parent, IReadOnlyList<T> list, float x, float y, float width, float height, Action rebuild) where T : GameSoftware
		{
			if (list.Count < 2) return;
			_kit.Button(parent, "Other programs", x, y, width, height, UiKit.Look.Accent, () =>
			{
				IsOpen = true;
				_page = 0;
				rebuild();
			}, 19).name = "Other software";
		}

		public void Fill<T>(RectTransform panel, string title, IReadOnlyList<T> list, T used, float x, float y, float width, Func<T, string> note, Action<T> pick, Action rebuild) where T : GameSoftware
		{
			_kit.Text(panel, title, x, y, width - 140, 40, 28, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, "Each of them is a real product. You can change your mind later.", x, y + 40, width - 140, 30, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Button(panel, "Back", x + width - 126, y + 6, 126, 52, UiKit.Look.Quiet, () =>
			{
				IsOpen = false;
				rebuild();
			}, 22).name = "Software back";
			var pages = (list.Count + Rows - 1) / Rows;
			_page = Mathf.Clamp(_page, 0, pages - 1);
			var line = y + 80f;
			for (var i = _page * Rows; i < list.Count && i < (_page + 1) * Rows; i++)
			{
				var software = list[i];
				var card = _kit.Card("Software " + software.Id, panel, x, line, width, High, Palette.Oat);
				_kit.Picture(card, "Logo", software.Logo, 14, 14, 88);
				var room = width - 116f - 190f;
				_kit.Text(card, software.Name, 116, 6, room, 38, 27, Palette.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, note?.Invoke(software) ?? software.Kind, 116, 42, room, 26, 19, Palette.Good, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, software.About, 116, 68, room, 46, 17, Palette.Muted, TextAnchor.UpperLeft);
				_kit.Button(card, software == used ? "You use it" : "Choose", width - 180, 30, 166, 56, software == used ? UiKit.Look.Quiet : UiKit.Look.Primary, () =>
				{
					IsOpen = false;
					pick(software);
					rebuild();
				}, 21).name = "Choose software " + software.Id;
				line += High + 8f;
			}
			for (var i = 0; pages > 1 && i < pages; i++)
			{
				var page = i;
				_kit.Button(panel, (i + 1).ToString(), x + i * 64f, line, 56, 46, i == _page ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					_page = page;
					rebuild();
				}, 21).name = "Software page " + i;
			}
		}
	}
}

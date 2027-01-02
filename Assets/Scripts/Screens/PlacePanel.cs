using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Where the shop is: five places with their people, hours, rent and competitors, and the way to move.</summary>
	public sealed class PlacePanel
	{
		const float List = 178f;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		string _chosen;
		/// <summary>The place the player was asked about: moving costs money and days.</summary>
		string _sure;

		Business Business => _game.Business;

		public PlacePanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var business = Business;
			var at = Business.LocationOf(_chosen ?? business.State.LocationId);
			for (var i = 0; i < Business.Locations.Count; i++)
			{
				var location = Business.Locations[i];
				var here = location == business.Location;
				var button = _kit.Button(panel, location.Name, x, y + i * 74, List - 12, 66, location == at ? UiKit.Look.Primary : here ? UiKit.Look.Accent : UiKit.Look.Quiet, () =>
				{
					_chosen = location.Id;
					_sure = null;
					rebuild();
				}, 20);
				button.name = "Place " + location.Id;
			}

			var left = x + List;
			var wide = width - List;
			_kit.Text(panel, at.Name, left, y, wide, 34, 27, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(panel, at.About, left, y + 36, wide, 50, 20, Palette.Ink, TextAnchor.UpperLeft);
			var line = y + 92;
			void Row(string name, string value, bool bad = false)
			{
				_kit.Text(panel, name, left, line, wide * 0.6f, 28, 20, Palette.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Text(panel, value, left + wide * 0.45f, line, wide * 0.55f, 28, 20, bad ? Palette.Danger : Palette.Ink, TextAnchor.MiddleRight, true, false);
				line += 29;
			}
			var counted = business.Counted(at.Id);
			Row("Rent, a day", UiKit.Money(at.Rent));
			Row("Seats", UiKit.Whole((business.CurrentInterior?.Seats ?? 0) * at.Room));
			Row("People pay", at.Wallet > 1.05 ? Texts.It("more than usual") : at.Wallet < 0.97 ? Texts.It("less than usual") : Texts.It("the usual prices"));
			Row("Terrace allowed", at.Terrace > 0 ? Texts.It("from April to September") : Texts.It("no"));
			Row("At the weekend", at.Weekend > 1.05 ? Texts.It("more people") : Texts.It("fewer people"));
			Row("Guests for you, a day", counted ? Texts.It("about {0}", Math.Round(business.GuestsAt(at))) : at.People > 1.5 ? Texts.It("many") : at.People > 1 ? Texts.It("quite a few") : Texts.It("not so many"));

			line += 6;
			if (counted) Street(panel, at, left, line, wide);
			else
			{
				var card = _kit.Card("Count", panel, left, line, wide, 150, Palette.Oat);
				_kit.Text(card, "Real owners stand on the street and count people before they rent.", 18, 10, wide - 36, 62, 20, Palette.Ink, TextAnchor.UpperLeft);
				var count = _kit.Button(card, Texts.It("Count people  {0}", UiKit.Money(Business.CountingPrice)), 18, 84, wide - 36, 52, UiKit.Look.Accent, () => _game.CountPeople(at.Id), 22);
				count.name = "Count people";
				if (business.State.Cash < Business.CountingPrice) Texts.SetState(count, false, UiKit.Look.Quiet, "Not enough money");
			}
			line += 160;

			_kit.Text(panel, "Coffee shops nearby", left, line, wide, 28, 21, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			line += 31;
			var mine = at == business.Location;
			foreach (var rival in mine ? (System.Collections.Generic.IReadOnlyList<Rival>)business.State.Rivals : at.Rivals)
			{
				var isNew = mine && rival.Since > 0 && business.Day - rival.Since < 60;
				Row(isNew ? Texts.It("{0} (new)", Texts.It(rival.Name)) : Texts.It(rival.Name), Texts.It("{0} of 5, prices {1}%", rival.Rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), Math.Round(rival.Price * 100)), rival.Rating > business.State.Rating && mine);
			}

			var bottom = y + 548;
			if (mine)
			{
				if (!business.Moving && at.Terrace > 0)
				{
					if (business.HasTerrace) _kit.Text(panel, "Your terrace is open on warm dry days.", left, bottom, wide, 56, 21, Palette.Good, TextAnchor.MiddleLeft, true);
					else
					{
						var terrace = _kit.Button(panel, "", left, bottom, wide, 56, UiKit.Look.Accent, () => _game.BuyTerrace(), 22);
						terrace.name = "Terrace";
						var why = business.WhyNotTerrace();
						Texts.SetState(terrace, why == null, why == null ? UiKit.Look.Accent : UiKit.Look.Quiet, Texts.It("Summer terrace  {0}", UiKit.Money(Business.TerracePrice)));
					}
				}
				if (business.Moving) _kit.Text(panel, business.Renovating ? Texts.It("The workers are building. The doors open on {0}.", business.Written(business.State.ReadyDay)) : Texts.It("You are moving. The doors open on {0}.", business.Written(business.State.ReadyDay)), left, bottom, wide, 56, 21, Palette.Danger, TextAnchor.MiddleLeft, true);
				return null;
			}
			var problem = _game.Company.WhyNotMove(at.Id);
			// With one shop there are two ways into another street.
			var both = _game.Company.Other == null && business.State.Total.Served > 0;
			var moveWidth = both ? wide / 2f - 4f : wide;
			if (both)
			{
				var why = _game.Company.WhyNotOpenSecond(at.Id);
				var sure = _sure == "second " + at.Id;
				var second = _kit.Button(panel, "", left + moveWidth + 8f, bottom, moveWidth, 56, UiKit.Look.Accent, () =>
				{
					if (!sure)
					{
						_sure = "second " + at.Id;
						rebuild();
						return;
					}
					_sure = null;
					_game.OpenSecond(at.Id);
				}, 19);
				second.name = "Second shop";
				Texts.SetState(second, why == null, why != null ? UiKit.Look.Quiet : sure ? UiKit.Look.Danger : UiKit.Look.Accent, why ?? (sure ? Texts.It("Sure? {0}", UiKit.Money(Company.PriceOf(at.Id))) : Texts.It("Second shop  {0}", UiKit.Money(Company.PriceOf(at.Id)))));
			}
			var move = _kit.Button(panel, "", left, bottom, moveWidth, 56, UiKit.Look.Primary, () =>
			{
				if (_sure != at.Id)
				{
					_sure = at.Id;
					rebuild();
					return;
				}
				_sure = null;
				_game.Move(at.Id);
			}, both ? 19 : 22);
			move.name = "Move";
			var days = business.State.Total.Served > 0 ? at.Days : 0;
			Texts.SetState(move, problem == null, problem != null ? UiKit.Look.Quiet : _sure == at.Id ? UiKit.Look.Danger : UiKit.Look.Primary, problem ?? (_sure == at.Id ? Texts.It("Sure? Your guests stay in the old street") : days > 0 ? Texts.It("Move  {0}, {1} days closed", UiKit.Money(at.Price), days) : Texts.It("Move  {0}", UiKit.Money(at.Price))));
			return null;
		}

		/// <summary>People in each open hour, and who they are.</summary>
		void Street(RectTransform panel, Location at, float x, float y, float width)
		{
			var card = _kit.Card("Street", panel, x, y, width, 150, Palette.Oat);
			var step = (width - 24f) / Business.OpenHours;
			var most = 0.0;
			foreach (var hour in at.Hours) most = Math.Max(most, hour);
			for (var i = 0; i < Business.OpenHours; i++)
			{
				var size = Mathf.Max(3f, (float)(at.Hours[i] / most) * 72f);
				_kit.Card("Hour", card, 12 + i * step, 86 - size, step - 6f, size, Palette.Good, 0.2f);
				if (i % 2 == 0) _kit.Text(card, (Business.OpeningHour + i).ToString(), 6 + i * step, 88, step + 6f, 22, 15, Palette.Muted, TextAnchor.MiddleCenter, false, false);
			}
			_kit.Text(card, Texts.It("In a hurry {0}%, at a table {1}%, with a laptop {2}%", Math.Round(at.Hurry * 100), Math.Round(at.Table * 100), Math.Round(at.Laptop * 100)), 12, 114, width - 24, 28, 17, Palette.Ink, TextAnchor.MiddleLeft, false, false);
		}
	}
}

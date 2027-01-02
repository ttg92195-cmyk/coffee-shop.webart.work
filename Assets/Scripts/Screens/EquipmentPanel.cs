using System.Collections.Generic;
using System.Linq;
using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The machines of the shop: how worn they are, their service, and what else can be bought.</summary>
	public sealed class EquipmentPanel
	{
		const float List = 178f;

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		string _chosen = EquipmentKinds.Machine;

		Business Business => _game.Business;

		public EquipmentPanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		/// <summary>The line under the title of the panel.</summary>
		public string About() => Texts.It("Electric power: {0} of {1} kW in this place.", Number(Business.PowerUsed), Business.Location.Power);

		static string Number(double value) => value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

		public Action Fill(RectTransform panel, float x, float y, float width, Action rebuild)
		{
			var business = Business;
			for (var i = 0; i < EquipmentKinds.All.Length; i++)
			{
				var kind = EquipmentKinds.All[i];
				var bad = business.IsBroken(kind) || business.Owned(kind).Wear > 0.6;
				_kit.Button(panel, EquipmentKinds.Name(kind), x, y + i * 60, List - 12, 53, kind == _chosen ? UiKit.Look.Primary : bad ? UiKit.Look.Danger : UiKit.Look.Quiet, () =>
				{
					_chosen = kind;
					rebuild();
				}, 19).name = "Equipment " + kind;
			}

			var left = x + List;
			var wide = width - List;
			var owned = business.Owned(_chosen);
			var model = business.Model(_chosen);
			_kit.Text(panel, model.Name, left, y, wide, 32, 24, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			var broken = business.IsBroken(_chosen);
			if (model.Life > 0)
			{
				_kit.Text(panel, broken ? Texts.It("Broken. It works again on {0}.", Business.Written(owned.RepairedDay)) : Texts.It("Worn: {0}%", Math.Round(owned.Wear * 100)), left, y + 32, wide, 28, 20, broken ? Palette.Danger : Palette.Ink, TextAnchor.MiddleLeft, broken, false);
				_kit.Card("Bar", panel, left, y + 63, wide, 14, Palette.Line, 0.3f);
				if (owned.Wear > 0.01) _kit.Card("Wear", panel, left, y + 63, wide * (float)owned.Wear, 14, owned.Wear > 0.6 ? Palette.Danger : owned.Wear > 0.35 ? Palette.Amber : Palette.Good, 0.3f);
			}
			else if (_chosen == EquipmentKinds.Backup) _kit.Text(panel, model.Id == BackupIds.None ? "Without power nobody can make coffee, and the doors close for some hours." : string.Join(", ", Effects(model)), left, y + 32, wide, 52, 18, Palette.Muted, TextAnchor.UpperLeft);
			var half = (wide - 8f) / 2f;
			var service = _kit.Button(panel, "", left, y + 86, half, 48, UiKit.Look.Accent, () => _game.CallService(_chosen), 18);
			service.name = "Call service";
			if (model.Rent > 0) Texts.SetState(service, false, UiKit.Look.Quiet, "The supplier looks after it");
			else if (model.Service == 0) Texts.SetState(service, false, UiKit.Look.Quiet, "Not needed");
			else Texts.SetState(service, !broken && owned.Wear > 0.05, UiKit.Look.Accent, broken ? "Being repaired" : owned.Wear <= 0.05 ? "Not needed" : Texts.It("Service now  {0}", UiKit.Money(business.ServicePrice(_chosen))));
			var auto = business.State.AutoService;
			_kit.Button(panel, auto ? "Service by itself: on" : "Service by itself: off", left + half + 8f, y + 86, half, 48, auto ? UiKit.Look.Primary : UiKit.Look.Quiet, () => _game.SetAutoService(!auto), 18).name = "Auto service";

			var at = y + 144;
			_kit.Text(panel, "What you can get", left, at, wide, 28, 20, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			at += 32;
			foreach (var other in Business.Models)
			{
				if (other.Kind != _chosen || other == model || other.Price == 0) continue;
				Offer(panel, other, left, at, wide);
				at += 104;
			}
			var (day, wear) = (business.Day, Math.Round(owned.Wear * 100));
			return () =>
			{
				if (business.Day != day || broken != business.IsBroken(_chosen) || Math.Abs(Math.Round(owned.Wear * 100) - wear) > 0) rebuild();
			};
		}

		void Offer(RectTransform panel, EquipmentModel model, float x, float y, float width)
		{
			var card = _kit.Card("Model", panel, x, y, width, 98, Palette.Oat);
			_kit.Text(card, model.Name, 14, 4, width - 28, 28, 20, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, string.Join(", ", Effects(model)), 14, 32, width - 200, 62, 17, Palette.Muted, TextAnchor.UpperLeft);
			var buy = _kit.Button(card, "", width - 178, 38, 166, 50, UiKit.Look.Primary, () => _game.BuyEquipment(model.Id), 19);
			buy.name = "Get " + model.Id;
			var problem = Business.WhyNotBuyEquipment(model.Id);
			Texts.SetState(buy, problem == null, problem == null ? UiKit.Look.Primary : UiKit.Look.Quiet, problem ?? UiKit.Money(Math.Max(0, model.Price - Business.WorthOf(model.Kind))));
		}

		static IEnumerable<string> Effects(EquipmentModel model)
		{
			if (model.Rent > 0) yield return Texts.It("{0} a day", UiKit.Money(model.Rent));
			if (model.Speed > 1) yield return Texts.It("{0}% quicker", Math.Round((model.Speed - 1) * 100));
			if (model.Quality > 0) yield return Texts.It("better coffee");
			if (model.Cups > 0) yield return Texts.It("up to {0} drinks an hour", model.Cups);
			if (model.Id == "fridge-new") yield return Texts.It("half of the milk accidents");
			if (model.Id == "display-lit") yield return Texts.It("18% more desserts");
			if (model.Id == "oven-air") yield return Texts.It("the cook sells 12% more desserts");
			if (model.Id == "dishwasher") yield return Texts.It("the shop stays cleaner");
			switch (model.Id)
			{
				case BackupIds.Burner: yield return Texts.It("tea and filter coffee by candlelight, for cash"); break;
				case BackupIds.Battery: yield return Texts.It("a small machine works for 3 hours, then tea and filter coffee"); break;
				case BackupIds.Generator:
					yield return Texts.It("everything works, with machines up to 5 kW");
					yield return Texts.It("{0} an hour for fuel", UiKit.Money(Business.FuelPerHour));
					break;
			}
			if (model.Power >= 1) yield return Texts.It("{0} kW", Number(model.Power));
		}
	}
}

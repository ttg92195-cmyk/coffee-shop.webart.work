using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The settings of the service on the tablet of the owner: which ways to order there are, and what the team does.</summary>
	public sealed class ServicePanel
	{
		static readonly (ServiceOption Option, string Name, string About)[] Rows =
		{
			(ServiceOption.PhoneOrders, "Orders from the phone", "Guests order before they come and take it from the shelf, without the queue."),
			(ServiceOption.OrderForTime, "Orders for a time", "The guest says when. The drink is made just before that."),
			(ServiceOption.TableOrders, "QR codes on the tables", "Guests scan the code and the order comes to the table."),
			(ServiceOption.CallWaiter, "Call the waiter", "A button in the phone of the guest. A waiter comes in a minute."),
			(ServiceOption.Reservations, "Keep tables", "Who orders from the phone can have a table kept. Works best with a waiter."),
			(ServiceOption.TakeAway, "Orders to go", "In one package. Without them guests in a hurry stay away."),
			(ServiceOption.Suggest, "Suggest something more", "The team offers a dessert or a sandwich. More of them are sold."),
		};

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;

		public ServicePanel(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, Action rebuild)
		{
			const float left = 30f, step = 92f;
			var business = _game.Business;
			var inner = panel.sizeDelta.x - left * 2f;
			CrmLook.Header(_kit, panel, panel.sizeDelta.x, left, "Service", Texts.It("How guests can order. You decide what your shop offers."), Catalog.PersonName(RoleIds.Owner), left);
			for (var i = 0; i < Rows.Length; i++)
			{
				var (option, name, about) = Rows[i];
				var on = business.IsOn(option);
				var why = business.WhyNotOffer(option) ?? (option == ServiceOption.OrderForTime && !business.IsOn(ServiceOption.PhoneOrders) ? "It needs orders from the phone" : null);
				var card = _kit.Card("Option", panel, left, 112 + i * step, inner, step - 8, Palette.Oat);
				_kit.Text(card, name, 20, 5, inner - 180, 34, 26, on ? Palette.Ink : Palette.Muted, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, why ?? about, 20, 38, inner - 180, 42, 20, why != null ? Palette.Danger : Palette.Muted, TextAnchor.UpperLeft);
				_kit.Button(card, on ? "On" : "Off", inner - 140, 16, 124, 52, on ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					business.SetOffer(option, !on);
					rebuild();
				}, 25).name = "Service " + option;
			}
			return null;
		}
	}
}

using System.Collections.Generic;
using System;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The program that runs the shop: the till, stock, shifts, bills. The shop has one of them at a time, by its plan. What the parts do
	/// is the same for all (<see cref="SoftwareIds"/>): a program differs in its plans, its prices, its look and its own pages.
	/// </summary>
	public abstract class CrmSoftware : GameSoftware, IProgramLook
	{
		/// <summary>From the cheapest to the dearest, at most three. The first one is free: it is what is left when nobody pays.</summary>
		public abstract IReadOnlyList<Plan> Plans { get; }
		public abstract CrmTheme Theme { get; }

		public Plan FreePlan => Plans[0];

		/// <summary>The cheapest plan that opens all of these parts; null when there is none.</summary>
		public Plan PlanWith(params string[] parts)
		{
			foreach (var plan in Plans)
				if (Array.TrueForAll(parts, plan.Has)) return plan;
			return null;
		}

		/// <summary>
		/// Draws a page of the tablet, the phone or the CRM panel in its own way. False leaves it to the page that all programs share.
		/// </summary>
		public virtual bool Page(GameScreens.Place page, CrmPage on) => false;

		/// <summary>Draws what somebody at work sees on their device, under its header. The till of the cashier and the watch of the
		/// cleaner have no header: there it gets the whole screen. False leaves it to the shared page.</summary>
		public virtual bool Device(string roleId, CrmPage on) => false;
	}

	/// <summary>A place to draw on, for a program with its own pages.</summary>
	public sealed class CrmPage
	{
		public MmKit Kit;
		public CoffeeShopGame Game;
		public RectTransform Panel;
		/// <summary>The free part of the panel: x and y from the top left corner.</summary>
		public Rect Area;
		/// <summary>The role that holds the device; null in the CRM panel.</summary>
		public string RoleId;
		/// <summary>Draws the page again, for example after a tab was pressed.</summary>
		public Action Rebuild;
		/// <summary>What changes while the page is open. Called a few times a second: it writes numbers, it makes no objects.</summary>
		public Action Live;

		/// <summary>The numbers of the shop. A page shows them and changes nothing: changes go through <see cref="Game"/>.</summary>
		public Business Business => Game.Business;
	}
}

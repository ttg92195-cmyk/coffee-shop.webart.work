using System.Collections.Generic;
using ITKamianets.Engine.SimUi;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Stable ids of the plans. They go into the save: never rename them. A new program begins its own with its id: "my-crm-free".</summary>
	public static class PlanIds
	{
		public const string Free = "free";
		public const string Start = "start";
		public const string Pro = "pro";
	}

	/// <summary>Waiter Cloud by Web Art Work. Name, words, prices and colours are those of https://waiter.cloud (read on 2026-12-29).</summary>
	public sealed class WaiterCloud : CrmSoftware
	{
		public override string Id => "waiter-cloud";
		public override string Name => "Waiter Cloud";
		public override string Kind => "Cloud system for coffee shops and restaurants";
		public override string About => "The till, fiscal receipts, QR menu, online orders, stock, staff and reports in one simple service.";
		public override string Site => "https://waiter.cloud";
		public override IReadOnlyDictionary<string, string> Ukrainian => WaiterCloudTexts.Ukrainian;

		public override IReadOnlyList<Plan> Plans { get; } = new[]
		{
			new Plan { Id = PlanIds.Free, Name = "Free", MonthFee = 0, Adds = "QR menu, website and online orders. No till: receipts are written by hand", Parts = new[] { SoftwareIds.OnlineOrders } },
			new Plan { Id = PlanIds.Start, Name = "Start", MonthFee = 690, Adds = "Adds the till, shifts, receipts, dashboard and loyalty", Parts = new[] { SoftwareIds.OnlineOrders, SoftwareIds.Pos, SoftwareIds.Shifts, SoftwareIds.Loyalty } },
			new Plan { Id = PlanIds.Pro, Name = "Pro", MonthFee = 1290, Adds = "Adds stock, money and reports with tax records", Parts = new[] { SoftwareIds.OnlineOrders, SoftwareIds.Pos, SoftwareIds.Shifts, SoftwareIds.Loyalty, SoftwareIds.Stock, SoftwareIds.Accounting } },
		};

		public override CrmTheme Theme { get; } = new CrmTheme
		{
			Primary = CrmTheme.Hex(0xA8560A), PrimaryDark = CrmTheme.Hex(0x8C4708), Pale = CrmTheme.Hex(0xFBEBDA),
			Back = CrmTheme.Hex(0xF7F4F0), Soft = CrmTheme.Hex(0xFBF8F4), Border = CrmTheme.Hex(0xEBE3DA), Off = CrmTheme.Hex(0xF1ECE6),
			Ink = CrmTheme.Hex(0x24170F), Muted = CrmTheme.Hex(0x7D736B), Danger = CrmTheme.Hex(0xC62828), DangerPale = CrmTheme.Hex(0xFDECEA),
		};
	}
}

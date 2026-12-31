using NUnit.Framework;

namespace ITKamianets.Engine.Till
{
	public sealed class TillTests
	{
		[Test]
		public void Receipt_AddsUpItsLines()
		{
			var receipt = new Receipt { Discount = 15 };
			receipt.Add("latte", 95);
			receipt.Add("cake", 110);
			Assert.AreEqual(190, receipt.Pay(PaymentKind.Card));
			Assert.AreEqual(190, receipt.Total);
		}

		[Test]
		public void Book_KeepsTheLatestAndNeverRepeatsANumber()
		{
			var book = new ReceiptBook { Most = 3 };
			for (var i = 0; i < 10; i++) book.Next().Add("tea", i);
			Assert.AreEqual(3, book.Latest.Count);
			Assert.AreEqual(8, book.Latest[0].Number);
			Assert.AreEqual(1, book.Latest[0].Lines.Count, "A reused receipt starts empty");
			Assert.IsNull(book.Find(7));
			Assert.AreEqual(9, book.Find(9).Number);
			Assert.IsNull(book.Find(11));
		}

		[Test]
		public void Drawer_FindsWhatIsMissing()
		{
			var drawer = new Drawer();
			drawer.Open(1000);
			drawer.Take(95);
			drawer.Give(20);
			drawer.Lose(50);
			Assert.AreEqual(-50, drawer.Close(out var counted));
			Assert.AreEqual(1025, counted);
			Assert.AreEqual(0, drawer.Money);
		}
	}
}

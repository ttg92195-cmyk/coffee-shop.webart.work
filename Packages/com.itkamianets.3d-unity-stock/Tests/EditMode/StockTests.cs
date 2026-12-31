using NUnit.Framework;

namespace ITKamianets.Engine.Stock
{
	public sealed class StockTests
	{
		[Test]
		public void OldestBatch_GoesFirst()
		{
			var shelf = new Shelf();
			shelf.Put(10, 3);
			shelf.Put(10, 2, 9);
			shelf.Put(10, 1, 5);
			Assert.AreEqual(10 * 1 + 5 * 2, shelf.Take(15), 1e-9);
			Assert.AreEqual(9, shelf.Batches[0].LastDay);
			Assert.AreEqual(15, shelf.Left());
			Assert.AreEqual(5 * 2 + 10 * 3, shelf.Value(), 1e-9);
		}

		[Test]
		public void Take_GivesOnlyWhatIsThere()
		{
			var shelf = new Shelf();
			shelf.Put(4, 2);
			Assert.IsTrue(shelf.Has(4));
			Assert.IsFalse(shelf.Has(5));
			Assert.AreEqual(8, shelf.Take(100), 1e-9);
			Assert.AreEqual(0, shelf.Batches.Count);
			Assert.IsTrue(shelf.Has(0));
		}

		[Test]
		public void Expire_ThrowsAwayWhatIsTooOld()
		{
			var shelf = new Shelf();
			shelf.Put(1, 10, 2);
			shelf.Put(2, 10, 3);
			shelf.Put(4, 10);
			Assert.AreEqual(10, shelf.Expire(2, out var amount), 1e-9);
			Assert.AreEqual(1, amount);
			shelf.Expire(1000, out amount);
			Assert.AreEqual(2, amount);
			Assert.AreEqual(4, shelf.Left(), "What never goes bad stays");
		}

		[Test]
		public void SameGoods_AreOneBatch()
		{
			var shelf = new Shelf();
			shelf.Put(1, 10, 2);
			shelf.Put(2, 10, 2);
			Assert.AreEqual(1, shelf.Batches.Count);
		}

		[Test]
		public void Delivery_IsLateOnlyOnce()
		{
			var supplier = new Supplier { Late = 0.1, Short = 0.2 };
			var delivery = new Delivery();
			Assert.AreEqual(Arrival.Late, delivery.Judge(supplier, 0.05));
			delivery.Late = true;
			Assert.AreEqual(Arrival.OnTime, delivery.Judge(supplier, 0.05));
			Assert.AreEqual(Arrival.Short, delivery.Judge(supplier, 0.25));
			Assert.AreEqual(Arrival.OnTime, delivery.Judge(supplier, 0.35));
		}

		[Test]
		public void Packs_AreWhole()
		{
			Assert.AreEqual(0, Packs.For(-3, 10));
			Assert.AreEqual(10, Packs.For(1, 10));
			Assert.AreEqual(20, Packs.For(20, 10));
		}
	}
}

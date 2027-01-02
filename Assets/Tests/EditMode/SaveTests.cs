using System;
using System.IO;
using ITKamianets.Engine.Save;
using NUnit.Framework;

namespace WebArtWork.CoffeeShop.Tests
{
	public sealed class SaveTests
	{
		[Test]
		public void ASaveOfOneShop_BecomesACompany()
		{
			var folder = Path.Combine(Path.GetTempPath(), "coffee-shop-test-" + Guid.NewGuid().ToString("N"));
			try
			{
				var old = new BusinessState { Cash = 12345, Tick = 9000, InteriorId = InteriorIds.Cozy, OwnedInteriors = { InteriorIds.Cozy } };
				Assert.AreEqual(SaveStatus.Ok, new SaveStore(BusinessSave.GameId, folder, true).Save("business", old));
				var save = new BusinessSave(folder);
				var company = new Company(save.LoadOrNew());
				Assert.IsTrue(save.CanWrite);
				Assert.IsNull(company.Other);
				Assert.AreEqual(12345, company.Cash);
				Assert.AreEqual(9000, company.Current.State.Tick);
				Assert.IsTrue(save.Write(company.State));
				Assert.AreEqual(12345, new BusinessSave(folder).LoadOrNew().Shops[0].Cash);
			}
			finally
			{
				if (Directory.Exists(folder)) Directory.Delete(folder, true);
			}
		}
	}
}

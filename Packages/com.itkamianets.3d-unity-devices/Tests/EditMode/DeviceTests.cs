using NUnit.Framework;
using UnityEngine;

namespace ITKamianets.Engine.Devices
{
	public sealed class DeviceTests
	{
		[TestCase(0f, 0f, 3f, 0f)]
		[TestCase(0f, 3f, 0f, 90f)]
		[TestCase(90f, 0f, 3f, -90f)]
		[TestCase(350f, 0f, 3f, 10f)]
		public void Bearing_TurnsTheShortWay(float yaw, float x, float z, float turn)
		{
			var bearing = new Bearing(new Vector3(1f, 1.5f, 1f), yaw, new Vector3(1f + x, 0f, 1f + z));
			Assert.AreEqual(turn, bearing.Turn, 0.01f);
			Assert.AreEqual(3f, bearing.Distance, 0.01f);
		}

		[Test]
		public void Bearing_ToTheOwnPlaceIsAhead() => Assert.AreEqual(0f, new Bearing(Vector3.one, 45f, Vector3.one).Turn);

		[Test]
		public void HeldDevice_ComesUpWithANoticeAndGoesDown()
		{
			var device = new HeldDevice();
			var buzzed = 0;
			device.Buzzed += () => buzzed++;
			Assert.AreEqual(0f, device.Up);
			device.Notice(2f);
			Assert.AreEqual(1, buzzed);
			for (var i = 0; i < 10; i++) device.Update(0.1f);
			Assert.AreEqual(1f, device.Up);
			Assert.AreEqual(0f, device.Shake);
			for (var i = 0; i < 20; i++) device.Update(0.1f);
			Assert.AreEqual(0f, device.Up);
			device.Keep = true;
			for (var i = 0; i < 40; i++) device.Update(0.1f);
			Assert.AreEqual(1f, device.Up);
			device.PutAway();
			Assert.AreEqual(0f, device.Up);
		}
	}
}

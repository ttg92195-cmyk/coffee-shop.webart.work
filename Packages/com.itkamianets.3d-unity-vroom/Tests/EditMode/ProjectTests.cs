using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ITKamianets.Engine.VRoom.Tests
{
	public sealed class ProjectTests
	{
		const string Id = "0123456789abcdef0123456789abcdef";

		static string Part(string id, string parent, string data) => "{\"id\":\"" + id + "\",\"parentId\":\"" + parent + "\",\"name\":\"" + id + "\",\"metadata\":{\"properties\":{\"vroom\":" + data + "}}}";

		/// <summary>4 by 3 metres, listed out of order, with a door in the wall on the right.</summary>
		static string Room(string more = "") => "{\"sceneId\":\"" + Id + "\",\"objects\":[" + string.Join(",", new[]
		{
			"{\"id\":\"light\",\"name\":\"Not of VRoom\"}",
			Part("w3", "vroom-apartment", "{\"part\":\"exterior\",\"index\":3,\"width\":3,\"height\":3,\"angle\":90}"),
			Part("w0", "vroom-apartment", "{\"part\":\"exterior\",\"index\":0,\"width\":4,\"height\":3,\"angle\":90}"),
			Part("w1", "vroom-apartment", "{\"part\":\"exterior\",\"index\":1,\"width\":3,\"height\":3,\"angle\":90}"),
			Part("w2", "vroom-apartment", "{\"part\":\"exterior\",\"index\":2,\"width\":4,\"height\":3,\"angle\":90}"),
			Part("door", "w1", "{\"part\":\"opening\",\"index\":0,\"pos\":1,\"width\":1,\"height\":2.1,\"window\":false}"),
			Part("glass", "w1", "{\"part\":\"opening\",\"index\":1,\"pos\":2.2,\"width\":0.8,\"height\":1.2,\"sill\":0.9,\"window\":true}"),
			Part("table", "vroom-apartment", "{\"part\":\"piece\",\"index\":0,\"title\":\"Table\",\"url\":\"https://a.b/t.glb\",\"x\":1,\"y\":0,\"z\":2,\"angle\":30}"),
			"{\"id\":\"vroom-apartment\",\"name\":\"Home\",\"metadata\":{\"properties\":{\"vroom\":{\"format\":1,\"closed\":true,\"ox\":0,\"oz\":0,\"h0\":0,\"finFloor\":\"f-lam-oak\"}}}}",
		}) + more + "]}";

		static string Typed(string name) => "{\"fields\":{\"name\":{\"stringValue\":\"" + name + "\"},\"revision\":{\"integerValue\":\"12\"},\"scene\":{\"mapValue\":{\"fields\":{\"objects\":{\"arrayValue\":{\"values\":["
			+ "{\"mapValue\":{\"fields\":{\"id\":{\"stringValue\":\"vroom-apartment\"},\"metadata\":{\"mapValue\":{\"fields\":{\"properties\":{\"mapValue\":{\"fields\":{\"vroom\":{\"mapValue\":{\"fields\":{\"closed\":{\"booleanValue\":true},\"ox\":{\"doubleValue\":1.5}}}}}}}}}}}}}]}}}}}}}";

		[Test]
		public void Id_IsFoundInWhatPeoplePaste()
		{
			Assert.AreEqual(Id, VRoomProject.FindId(Id));
			Assert.AreEqual(Id, VRoomProject.FindId("  https://vroom.example/p/" + Id.ToUpperInvariant() + "?from=app "));
			Assert.IsNull(VRoomProject.FindId(Id + "0"), "Longer is something else");
			Assert.IsNull(VRoomProject.FindId("my cafe"));
			Assert.IsNull(VRoomProject.FindId(null));
		}

		[Test]
		public void Scene_GivesWallsInOrderWithTheirOpenings()
		{
			var project = VRoomProject.Read(Room());
			Assert.AreEqual("Home", project.Name);
			Assert.AreEqual(4, project.Walls.Count);
			Assert.AreEqual(4f, project.Walls[1].X1, 1e-4f);
			Assert.AreEqual(3f, project.Walls[1].Z2, 1e-4f);
			Assert.AreEqual(0f, project.Walls[3].X2, 1e-4f, "Ends where it began");
			Assert.AreEqual(2, project.Walls[1].Openings.Count);
			Assert.AreEqual(0f, project.Walls[1].Openings[0].Sill, "A door starts at the floor");
			Assert.AreEqual("f-lam-oak", project.Floor);
			Assert.AreEqual(12f, VRoomGeometry.Area(project), 1e-3f);
			Assert.AreEqual("https://a.b/t.glb", project.Pieces[0].Url);
		}

		[Test]
		public void FirestoreAnswer_IsReadToo()
		{
			var project = VRoomProject.Read(Typed("Cafe"));
			Assert.AreEqual("Cafe", project.Name);
			Assert.AreEqual(12, project.Revision);
			Assert.IsTrue(project.Closed);
		}

		[Test]
		public void AnythingElse_IsRefused()
		{
			Assert.Throws<FormatException>(() => VRoomProject.Read("<html>"));
			Assert.Throws<FormatException>(() => VRoomProject.Read("{}"));
			Assert.Throws<FormatException>(() => VRoomProject.Read("{\"objects\":[1,null,{\"metadata\":5}]}"));
		}

		[Test]
		public void Entrance_IsTurnedToTheStreet()
		{
			var placed = VRoomGeometry.FaceStreet(VRoomProject.Read(Room()), new Vector2(-4.8f, -5f));
			Assert.IsTrue(VRoomGeometry.Entrance(placed, out var wall, out var door));
			var at = VRoomGeometry.At(wall, door.At);
			Assert.AreEqual(-4.8f, at.x, 1e-3f);
			Assert.AreEqual(-5f, at.y, 1e-3f);
			Assert.Less(VRoomGeometry.Outward(placed, wall).y, -0.99f);
			var bounds = VRoomGeometry.Bounds(placed);
			Assert.AreEqual(-5f, bounds.yMin, 1e-3f, "Nothing stands in the street");
			// The table was 3 m from the wall with the door and 1 m along it from the door.
			Assert.AreEqual(-2f, placed.Pieces[0].Z, 1e-3f);
			Assert.AreEqual(-3.8f, placed.Pieces[0].X, 1e-3f);
			Assert.AreEqual(120f, placed.Pieces[0].Angle, 1e-3f);
		}

		[Test]
		public void Wall_IsSolidAroundItsOpenings()
		{
			var wall = VRoomProject.Read(Room()).Walls[1];
			var area = 0f;
			foreach (var part in VRoomGeometry.Solid(wall, 3f, 0f)) area += part.width * part.height;
			Assert.AreEqual(9f - 2.1f - 0.96f, area, 1e-3f);
			// A low edge has a gap for the door and none for the window.
			var low = 0f;
			foreach (var part in VRoomGeometry.Solid(wall, 0.4f, 0f)) low += part.width;
			Assert.AreEqual(2f, low, 1e-3f);
		}

		[Test]
		public void InnerWall_IsJoinedToTheOutsideWall()
		{
			var wall = "," + Part("i0", "vroom-apartment", "{\"part\":\"inner\",\"index\":0,\"x1\":2,\"z1\":0.2,\"x2\":2,\"z2\":1.5}") + "," + Part("d0", "i0", "{\"part\":\"opening\",\"index\":0,\"pos\":0.6,\"width\":0.8}");
			var inner = VRoomProject.Read(Room(wall)).Walls[4];
			Assert.AreEqual(0f, inner.Z1, 1e-4f);
			Assert.AreEqual(1.5f, inner.Z2, 1e-4f, "The outside wall is too far away");
			Assert.AreEqual(0.8f, inner.Openings[0].At, 1e-4f, "The door did not move");
		}

		[Test]
		public void Rooms_AreDividedByInnerWalls()
		{
			var wall = "," + Part("i0", "vroom-apartment", "{\"part\":\"inner\",\"index\":0,\"x1\":2,\"z1\":0,\"x2\":2,\"z2\":3}") + "," + Part("d0", "i0", "{\"part\":\"opening\",\"index\":0,\"pos\":1.5,\"width\":0.9}");
			var grid = new RoomGrid(VRoomProject.Read(Room(wall)));
			Assert.AreEqual(2, grid.Count, "A door does not join rooms");
			Assert.AreNotEqual(grid.RoomAt(new Vector2(1f, 1.5f)), grid.RoomAt(new Vector2(3f, 1.5f)));
			Assert.Less(grid.RoomAt(new Vector2(9f, 9f)), 0);
			var area = 0f;
			foreach (var part in grid.Rectangles(RoomGrid.Everything)) area += part.width * part.height;
			Assert.AreEqual(12f, area, 0.4f);
		}

		[Test]
		public void Ways_GoAroundAndNeverThrough()
		{
			var map = new WalkMap(new Rect(0f, 0f, 6f, 4f));
			map.BlockLine(new Vector2(3f, 0f), new Vector2(3f, 3f), 0.2f);
			map.BlockBox(new Vector2(5f, 1f), new Vector2(0.6f, 0.6f), 45f, 0.1f);
			map.Reach(new Vector2(1f, 1f));
			var from = new Vector2(1f, 1f);
			var way = map.Way(from, new Vector2(5f, 2.5f));
			Assert.AreEqual(new Vector2(5f, 2.5f), way[way.Length - 1]);
			Assert.LessOrEqual(way.Length, 5, "Straight pieces, not cells");
			var at = from;
			foreach (var point in way)
			{
				Assert.IsTrue(map.Clear(at, point), at + " to " + point);
				at = point;
			}
			Assert.IsFalse(map.CanStand(new Vector2(5f, 1f)));
			Assert.IsTrue(map.StandNear(new Vector2(5f, 1f), 1f).HasValue);
		}

		[Test]
		public void ClosedOffPart_IsNotReached()
		{
			var map = new WalkMap(new Rect(0f, 0f, 6f, 4f));
			map.BlockLine(new Vector2(3f, -1f), new Vector2(3f, 5f), 0.2f);
			map.Reach(new Vector2(1f, 1f));
			Assert.IsFalse(map.CanStand(new Vector2(5f, 1f)));
			// Never fails: the way just ends there.
			Assert.AreEqual(new Vector2(5f, 1f), map.Way(new Vector2(1f, 1f), new Vector2(5f, 1f))[^1]);
		}

		[Test]
		public void Catalog_KnowsAModelByBothOfItsFiles()
		{
			var catalog = VRoomCatalog.Read("[{\"document\":{\"fields\":{\"slug\":{\"stringValue\":\"chair\"},\"model\":{\"stringValue\":\"https://a/full.glb\"},\"modelLow\":{\"stringValue\":\"https://a/low.glb\"},\"tags\":{\"arrayValue\":{\"values\":[{\"stringValue\":\"coffee:seat\"}]}}}}},{\"readTime\":\"x\"}]");
			Assert.AreEqual(1, catalog.Count);
			Assert.AreEqual("chair", catalog.Find("https://a/low.glb").Slug);
			Assert.AreEqual("https://a/low.glb", catalog.FileFor("https://a/full.glb", true));
			Assert.AreEqual("https://a/full.glb", catalog.FileFor("https://a/low.glb", false));
			Assert.AreEqual("https://b/x.glb", catalog.FileFor("https://b/x.glb", true));
		}

		// ---- Loading ----

		[Test]
		public void Client_KeepsACopyAndSaysWhatIsWrong()
		{
			var folder = Path.Combine(Application.temporaryCachePath, "vroom-" + Guid.NewGuid().ToString("N"));
			var asked = new List<string>();
			var answer = new VRoomClient.Answer(200, Encoding.UTF8.GetBytes(Room()));
			var client = new VRoomClient(folder, (address, body) =>
			{
				asked.Add(address);
				return Task.FromResult(answer);
			});
			try
			{
				Assert.AreEqual(VRoomProblem.None, client.Project(Id, false).Result.Problem);
				Assert.AreEqual(1, asked.Count);
				StringAssert.EndsWith("/vroom_projects/" + Id, asked[0]);

				answer = new VRoomClient.Answer(0, null);
				Assert.AreEqual("Home", client.Project(Id, false).Result.Project.Name, "The copy needs no network");
				Assert.AreEqual(1, asked.Count);
				Assert.AreEqual(VRoomProblem.Offline, client.Project(Id, true).Result.Problem);
				answer = new VRoomClient.Answer(403, null);
				Assert.AreEqual(VRoomProblem.Private, client.Project(Id, true).Result.Problem);
				answer = new VRoomClient.Answer(404, null);
				Assert.AreEqual(VRoomProblem.NotFound, client.Project(Id, true).Result.Problem);
				LogAssert.Expect(LogType.Warning, "[VRoom] Not a VRoom project");
				answer = new VRoomClient.Answer(200, Encoding.UTF8.GetBytes("{}"));
				Assert.AreEqual(VRoomProblem.Unreadable, client.Project(Id, true).Result.Problem);
				Assert.AreEqual("Home", client.Project(Id, false).Result.Project.Name, "A bad answer never spoils the copy");
			}
			finally { Directory.Delete(folder, true); }
		}

		[Test]
		public void Client_LoadsOnlyModelsAndOnlyOverHttps()
		{
			var folder = Path.Combine(Application.temporaryCachePath, "vroom-" + Guid.NewGuid().ToString("N"));
			var asked = 0;
			var data = Encoding.ASCII.GetBytes("<html>this is not a model at all</html>");
			var client = new VRoomClient(folder, (address, body) =>
			{
				asked++;
				return Task.FromResult(new VRoomClient.Answer(200, data));
			});
			Assert.IsNull(client.Model("http://a/x.glb").Result);
			Assert.IsNull(client.Model("file:///c:/secret").Result);
			Assert.AreEqual(0, asked);
			Assert.IsNull(client.Model("https://a/x.glb").Result);
			Assert.AreEqual(1, asked);
			Assert.IsFalse(Directory.Exists(folder), "What is not a model is not kept");
		}

		[UnityTest]
		public IEnumerator Finishes_HaveAPictureOrAColour()
		{
			// Never wait for it on the main thread: it ends there.
			var prepared = FinishCatalog.Prepare(new[] { "f-lam-oak", "w-p-milk", "no such", "" });
			while (!prepared.IsCompleted) yield return null;
			Assert.IsNull(prepared.Exception);
			Assert.IsNotNull(FinishCatalog.TextureOf(FinishCatalog.Find("f-lam-oak")));
			Assert.IsNull(FinishCatalog.TextureOf(FinishCatalog.Find("w-p-milk")));
			foreach (var name in new[] { "Solid", "Cutout", "Glass" }) Assert.IsNotNull(Resources.Load<Material>("VRoom/" + name), name);
		}
	}
}

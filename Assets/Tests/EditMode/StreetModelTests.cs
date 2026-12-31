using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WebArtWork.CoffeeShop.Tests
{
	/// <summary>The models outside the shop have a real size, stand on the ground and stay light enough for a phone.</summary>
	public sealed class StreetModelTests
	{
		const string Folder = "Assets/Models/Street/";

		static IEnumerable<string> Ids => Directory.GetFiles(Folder, "*.glb").Select(Path.GetFileNameWithoutExtension);

		static Mesh Shape(string id) => AssetDatabase.LoadAllAssetsAtPath(Folder + id + ".glb").OfType<Mesh>().Single();

		[TestCase("block-of-flats", 9.1f)]
		[TestCase("car", 1.9f)]
		[TestCase("clock-tower", 13f)]
		[TestCase("office-glass", 14f)]
		[TestCase("old-house-gable", 7.5f)]
		[TestCase("pavement-sign", 1f)]
		[TestCase("station-building", 6.6f)]
		[TestCase("street-lamp", 3.3f)]
		[TestCase("train-wagon", 3.4f)]
		public void Model_HasItsRealHeight(string id, float height) => Assert.That(Shape(id).bounds.size.y, Is.EqualTo(height).Within(0.1f));

		[TestCaseSource(nameof(Ids))]
		public void Model_StandsOnTheGroundAndIsLight(string id)
		{
			var mesh = Shape(id);
			Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(0.02f), "stands on the ground");
			Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(3000));
			Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + id + ".jpg"), Is.Not.Null, "has its colours");
			if (File.Exists(Folder + id + "-normal.jpg")) Assert.That(mesh.tangents.Length, Is.EqualTo(mesh.vertexCount), "its small bumps need tangents");
		}

		[Test]
		public void Pictures_AreSmallAndSmallerOnPhones()
		{
			foreach (var path in Directory.GetFiles(Folder, "*.jpg"))
			{
				var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
				Assert.That(Mathf.Max(picture.width, picture.height), Is.LessThanOrEqualTo(2048), path);
				var importer = (TextureImporter)AssetImporter.GetAtPath(path);
				var phone = importer.GetPlatformTextureSettings("Android");
				Assert.That(phone.overridden, Is.True, path);
				Assert.That(phone.maxTextureSize, Is.EqualTo(1024), path);
				Assert.That(importer.textureType == TextureImporterType.NormalMap, Is.EqualTo(path.EndsWith("-normal.jpg")), path);
			}
		}
	}
}

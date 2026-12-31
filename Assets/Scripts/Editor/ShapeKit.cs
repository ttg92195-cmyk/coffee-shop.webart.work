using System.Collections.Generic;
using System.IO;
using ITKamianets.Engine.Graybox;
using ITKamianets.Engine.Graybox.EditorTools;
using UnityEditor;
using UnityEngine;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>
	/// The shapes everything is made of: boxes with soft edges next to 3d-unity-graybox's plain primitives, a material per
	/// colour and a few drawn textures. All of it is saved under <c>Assets/Generated</c> and made again by every build of the scene.
	/// </summary>
	public static class ShapeKit
	{
		public const string Folder = "Assets/Generated";
		const string MeshPath = Folder + "/Shapes.asset";
		const string MaterialFolder = Folder + "/Materials";

		static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

		public static void Begin()
		{
			Meshes.Clear();
			_lawn = _blades = null;
			GrayboxBuilder.EnsureFolder(Folder);
			GrayboxBuilder.EnsureFolder(MaterialFolder);
			if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) != null) AssetDatabase.DeleteAsset(MeshPath);
		}

		public static Material Paint(Color colour, float smoothness = 0.18f) =>
			GrayboxBuilder.Mat("Paint-" + ColorUtility.ToHtmlStringRGB(colour) + "-" + Mathf.RoundToInt(smoothness * 100f), colour, MaterialFolder, smoothness);

		public static Material Glow(Color colour, float strength)
		{
			var material = GrayboxBuilder.Mat("Glow-" + ColorUtility.ToHtmlStringRGB(colour), colour, MaterialFolder);
			material.EnableKeyword("_EMISSION");
			material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
			material.SetColor("_EmissionColor", colour * strength);
			return material;
		}

		/// <summary>A box with soft edges, centred on <paramref name="position"/>.</summary>
		public static GameObject Soft(Transform parent, string name, Vector3 position, Vector3 size, Color colour, float radius = 0.05f, float smoothness = 0.18f)
		{
			var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
			shape.transform.SetParent(parent, false);
			shape.transform.localPosition = position;
			shape.GetComponent<MeshFilter>().sharedMesh = SoftBox(size, radius);
			shape.GetComponent<MeshRenderer>().sharedMaterial = Paint(colour, smoothness);
			return shape;
		}

		public static GameObject Round(Transform parent, string name, Vector3 position, float diameter, float height, Color colour, float smoothness = 0.18f) =>
			GrayboxBuilder.Prim(PrimitiveType.Cylinder, name, parent, position, new Vector3(diameter, height * 0.5f, diameter), Paint(colour, smoothness));

		public static GameObject Ball(Transform parent, string name, Vector3 position, Vector3 size, Color colour) =>
			GrayboxBuilder.Prim(PrimitiveType.Sphere, name, parent, position, size, Paint(colour));

		public static Transform Group(Transform parent, string name, Vector3 position = default, float yaw = 0f, string assetId = null)
		{
			var group = new GameObject(name).transform;
			group.SetParent(parent, false);
			group.localPosition = position;
			group.localRotation = Quaternion.Euler(0f, yaw, 0f);
			// The id a real model will replace this shape by later.
			if (assetId != null) group.gameObject.AddComponent<AssetIdTag>().Id = assetId;
			return group;
		}

		static Mesh SoftBox(Vector3 size, float radius)
		{
			radius = Mathf.Min(radius, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.49f);
			var key = size.ToString("F3") + radius.ToString("F3");
			if (Meshes.TryGetValue(key, out var mesh)) return mesh;

			var half = size * 0.5f;
			var core = half - Vector3.one * radius;
			var vertices = new List<Vector3>();
			var normals = new List<Vector3>();
			var uv = new List<Vector2>();
			var triangles = new List<int>();
			for (var axis = 0; axis < 3; axis++)
				for (var side = -1; side <= 1; side += 2)
				{
					var u = (axis + 1) % 3;
					var v = (axis + 2) % 3;
					var us = Cuts(half[u], radius);
					var vs = Cuts(half[v], radius);
					var start = vertices.Count;
					foreach (var b in vs)
						foreach (var a in us)
						{
							var point = Vector3.zero;
							point[axis] = half[axis] * side;
							point[u] = a;
							point[v] = b;
							// Every point is pulled onto a sphere around the nearest point of the inner box.
							var inner = new Vector3(Mathf.Clamp(point.x, -core.x, core.x), Mathf.Clamp(point.y, -core.y, core.y), Mathf.Clamp(point.z, -core.z, core.z));
							var normal = (point - inner).normalized;
							vertices.Add(inner + normal * radius);
							normals.Add(normal);
							uv.Add(new Vector2(a, b));
						}
					for (var j = 0; j < vs.Length - 1; j++)
						for (var i = 0; i < us.Length - 1; i++)
						{
							var p = start + j * us.Length + i;
							var q = p + us.Length;
							if (side > 0) triangles.AddRange(new[] { p, p + 1, q + 1, p, q + 1, q });
							else triangles.AddRange(new[] { p, q + 1, p + 1, p, q, q + 1 });
						}
				}

			mesh = new Mesh { name = "Soft " + size.ToString("F2") };
			mesh.SetVertices(vertices);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
			if (Meshes.Count == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
			else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
			Meshes[key] = mesh;
			return mesh;
		}

		static Mesh Keep(string key, Mesh mesh)
		{
			mesh.RecalculateBounds();
			if (Meshes.Count == 0) AssetDatabase.CreateAsset(mesh, MeshPath);
			else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
			return Meshes[key] = mesh;
		}

		// ---- Grass ----

		/// <summary>A square with short blades in small bunches, a few triangles each.</summary>
		public static Mesh GrassSquare(int kind, float size)
		{
			var key = "Grass " + kind;
			if (Meshes.TryGetValue(key, out var mesh)) return mesh;
			var random = new System.Random(100 + kind);
			float Next(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
			var blades = new BladeMesh();
			for (var bunch = 0; bunch < 46; bunch++)
			{
				var middle = new Vector3(Next(-0.5f, 0.5f) * size, 0f, Next(-0.5f, 0.5f) * size);
				var shade = Next(0f, 0.7f);
				for (var i = 0; i < 6; i++)
					blades.Add(middle + new Vector3(Next(-0.09f, 0.09f), 0f, Next(-0.09f, 0.09f)), Next(0f, 360f), Next(0.09f, 0.19f), Next(0.03f, 0.05f), Next(0.02f, 0.09f), shade, false);
			}
			return Keep(key, blades.ToMesh(key));
		}

		/// <summary>One tall bunch with dry tips.</summary>
		public static Mesh GrassTuft(int kind)
		{
			var key = "Tuft " + kind;
			if (Meshes.TryGetValue(key, out var mesh)) return mesh;
			var random = new System.Random(200 + kind);
			float Next(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
			var blades = new BladeMesh();
			for (var i = 0; i < 22; i++)
			{
				var yaw = Next(0f, 360f);
				blades.Add(Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, Next(0f, 0.1f)), yaw, Next(0.22f, 0.46f), Next(0.03f, 0.045f), Next(0.06f, 0.24f), Next(0.45f, 1f), true);
			}
			return Keep(key, blades.ToMesh(key));
		}

		/// <summary>Blades bend to where they look. The light falls on them as on the ground, so a lawn is not full of dark specks.</summary>
		sealed class BladeMesh
		{
			readonly List<Vector3> _vertices = new List<Vector3>(), _normals = new List<Vector3>();
			readonly List<Vector2> _uv = new List<Vector2>();
			readonly List<int> _triangles = new List<int>();

			public void Add(Vector3 root, float yaw, float height, float width, float bend, float shade, bool curved)
			{
				var turn = Quaternion.Euler(0f, yaw, 0f);
				var start = _vertices.Count;
				void Point(float side, float up, float forward)
				{
					_vertices.Add(root + turn * new Vector3(side * width * 0.5f, up * height, forward * bend));
					_normals.Add((Vector3.up + turn * new Vector3(0f, 0f, 0.25f)).normalized);
					_uv.Add(new Vector2(Mathf.Lerp(0.02f, 0.98f, shade), Mathf.Lerp(0.02f, 0.98f, up)));
				}
				Point(-1f, 0f, 0f);
				Point(1f, 0f, 0f);
				if (curved)
				{
					Point(-0.8f, 0.6f, 0.35f);
					Point(0.8f, 0.6f, 0.35f);
					_triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
				}
				Point(0f, 1f, 1f);
				var tip = _vertices.Count - 1;
				_triangles.AddRange(new[] { tip - 2, tip, tip - 1 });
			}

			public Mesh ToMesh(string name)
			{
				var mesh = new Mesh { name = name };
				mesh.SetVertices(_vertices);
				mesh.SetNormals(_normals);
				mesh.SetUVs(0, _uv);
				mesh.SetTriangles(_triangles, 0);
				return mesh;
			}
		}

		static float[] Cuts(float half, float radius) => new[] { -half, -half + radius * 0.35f, -half + radius, half - radius, half - radius * 0.35f, half };

		// ---- Drawn textures ----

		public static Material Floor(InteriorLook look, float width, float depth)
		{
			var texture = Draw("Floor-" + look.FloorKind + "-" + ColorUtility.ToHtmlStringRGB(look.Floor), (x, y, random) => FloorPixel(look, x, y));
			return Textured("Floor-" + (look.Id == "" ? "bare" : look.Id), texture, new Vector2(width / 4f, depth / 4f), look.FloorKind == FloorKind.Terrazzo ? 0.42f : 0.25f);
		}

		/// <summary>The ground of a lawn, one picture for every five metres.</summary>
		public static Material Lawn() => _lawn != null ? _lawn : _lawn = Textured("Lawn", Draw("Lawn", LawnPixel), Vector2.one / 5f, 0.04f);

		/// <summary>The same ground with thin snow: white in patches, green between them.</summary>
		public static Material SnowyLawn() => Textured("LawnSnow", Draw("LawnSnow", (x, y, random) =>
		{
			var snow = 0.55f * Smooth(x + 17, y + 60, 128) + 0.3f * Smooth(x + 80, y + 5, 32) + 0.15f * Smooth(x, y + 33, 8);
			return Color.Lerp(LawnPixel(x, y, random), Color.white * 0.97f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.64f, snow)));
		}), Vector2.one / 5f, 0.04f);

		static Color LawnPixel(int x, int y, System.Random random)
		{
			// Large and small patches; both wrap, so the picture repeats without a seam.
			var patch = 0.6f * Smooth(x, y, 128) + 0.4f * Smooth(x + 40, y + 90, 32);
			return Color.Lerp(Palette.GrassDark, Palette.Grass, patch) * (0.84f + 0.3f * (float)random.NextDouble());
		}

		/// <summary>Dark at the root and light at the tip; from left to right the blades get drier.</summary>
		public static Material GrassBlades()
		{
			if (_blades != null) return _blades;
			_blades = Textured("GrassBlades", Draw("GrassBlades", (x, y, random) =>
			{
				float dry = x / 511f, up = y / 511f;
				return Color.Lerp(Color.Lerp(Palette.GrassDark * 0.85f, Palette.GrassDark, dry), Color.Lerp(Palette.Grass, Palette.GrassDry, dry), up);
			}), Vector2.one, 0.04f);
			// Both sides of a blade.
			_blades.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
			_blades.enableInstancing = true;
			return _blades;
		}

		static Material _lawn, _blades;

		/// <summary>Noise that is soft between the points of a grid and wraps at the edge of a picture.</summary>
		static float Smooth(int x, int y, int cell)
		{
			var cells = 512 / cell;
			x %= 512;
			y %= 512;
			float Point(int i, int j) => Hash((x / cell + i) % cells + cell, (y / cell + j) % cells + cell);
			float u = Mathf.SmoothStep(0f, 1f, x % cell / (float)cell), v = Mathf.SmoothStep(0f, 1f, y % cell / (float)cell);
			return Mathf.Lerp(Mathf.Lerp(Point(0, 0), Point(1, 0), u), Mathf.Lerp(Point(0, 1), Point(1, 1), u), v);
		}

		public static Material Bricks(InteriorLook look, float width, float height)
		{
			var texture = Draw("Bricks", (x, y, random) =>
			{
				const int brickHeight = 32, brickWidth = 85;
				var row = y / brickHeight;
				var along = (x + (row % 2) * brickWidth / 2) % 512;
				if (y % brickHeight < 3 || along % brickWidth < 3) return look.WallSecond;
				return look.Wall * (0.88f + 0.2f * Hash(along / brickWidth, row));
			});
			return Textured("Bricks", texture, new Vector2(width / 2.2f, height / 2.2f), 0.08f);
		}

		static Color FloorPixel(InteriorLook look, int x, int y)
		{
			switch (look.FloorKind)
			{
				case FloorKind.Planks:
				{
					const int plank = 64;
					var row = y / plank;
					var along = (x + row * 197) % 512;
					if (y % plank < 2 || along % 256 < 2) return look.FloorSecond * 0.72f;
					var grain = 0.035f * Mathf.Sin(y * 0.9f + 3f * Mathf.Sin(along * 0.02f + row));
					return Color.Lerp(look.Floor, look.FloorSecond, Hash(along / 256, row)) * (1f + grain);
				}
				case FloorKind.Tiles:
				{
					const int tile = 128;
					if (x % tile < 3 || y % tile < 3) return look.FloorSecond * 0.75f;
					return Color.Lerp(look.Floor, look.FloorSecond, Hash(x / tile, y / tile));
				}
				case FloorKind.Terrazzo:
				{
					const int cell = 26;
					// The nearest chip in this cell and the ones around it; the cells wrap, so the texture repeats without a seam.
					for (var j = -1; j <= 1; j++)
						for (var i = -1; i <= 1; i++)
						{
							const int cells = 512 / cell + 1;
							int cx = x / cell + i, cy = y / cell + j;
							int wx = (cx + cells) % cells, wy = (cy + cells) % cells;
							var chipX = (cx + 0.2f + 0.6f * Hash(wx, wy)) * cell;
							var chipY = (cy + 0.2f + 0.6f * Hash(wy + 31, wx)) * cell;
							var size = 2f + 5f * Hash(wx + 7, wy + 13);
							if ((x - chipX) * (x - chipX) + (y - chipY) * (y - chipY) > size * size) continue;
							var pick = Hash(wx + 3, wy + 5);
							return pick < 0.4f ? look.FloorSecond : pick < 0.7f ? Palette.Leaf * 1.2f : Palette.Muted;
						}
					return look.Floor;
				}
				default: return Color.Lerp(look.Floor, look.FloorSecond, Mathf.PerlinNoise(x * 0.03f, y * 0.03f));
			}
		}

		static float Hash(int x, int y)
		{
			unchecked
			{
				var h = (uint)(x * 374761393 + y * 668265263);
				h = (h ^ (h >> 13)) * 1274126177u;
				return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
			}
		}

		static Texture2D Draw(string name, System.Func<int, int, System.Random, Color> pixel)
		{
			GrayboxBuilder.EnsureFolder(Folder + "/Textures");
			var path = Folder + "/Textures/" + name + ".png";
			var texture = new Texture2D(512, 512, TextureFormat.RGB24, false);
			var random = new System.Random(1);
			for (var y = 0; y < 512; y++)
				for (var x = 0; x < 512; x++) texture.SetPixel(x, y, pixel(x, y, random));
			File.WriteAllBytes(path, texture.EncodeToPNG());
			Object.DestroyImmediate(texture);
			AssetDatabase.ImportAsset(path);
			return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
		}

		static Material Textured(string name, Texture2D texture, Vector2 tiling, float smoothness)
		{
			var material = GrayboxBuilder.Mat(name, new Color(1f, 1f, 1f), MaterialFolder, smoothness);
			material.SetTexture("_BaseMap", texture);
			material.SetTextureScale("_BaseMap", tiling);
			return material;
		}
	}
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>Model files as things in the scene. Each file is read once, however many pieces use it.</summary>
	public sealed class VRoomModels : IDisposable
	{
		readonly Func<string, Task<byte[]>> _model;
		readonly Dictionary<string, Task<GltfImport>> _files = new Dictionary<string, Task<GltfImport>>();
		readonly SemaphoreSlim _turn = new SemaphoreSlim(4);
		readonly VRoomMaterials _materials = new VRoomMaterials();
		bool _disposed;

		public VRoomModels(Func<string, Task<byte[]>> model) => _model = model;

		async Task<GltfImport> Read(string url)
		{
			await _turn.WaitAsync();
			try
			{
				var data = _disposed ? null : await _model(url);
				if (data == null || _disposed) return null;
				var import = new GltfImport(materialGenerator: _materials);
				if (await import.Load(data) && !_disposed) return import;
				import.Dispose();
				return null;
			}
			catch (Exception error)
			{
				// One broken model never stops a room.
				Debug.LogWarning("[VRoom] " + url + ": " + error.Message);
				return null;
			}
			finally { _turn.Release(); }
		}

		/// <summary>Puts the model under <paramref name="parent"/>, standing on it in the middle. Returns its size, or null when there is no model.</summary>
		public async Task<Bounds?> Put(string url, Transform parent)
		{
			if (!_files.TryGetValue(url, out var file)) _files[url] = file = Read(url);
			var import = await file;
			if (import == null || _disposed || parent == null) return null;
			var holder = new GameObject("Model").transform;
			holder.SetParent(parent, false);
			if (!await import.InstantiateMainSceneAsync(holder) || holder == null) return null;
			var bounds = SizeOf(holder);
			if (bounds == null)
			{
				UnityEngine.Object.Destroy(holder.gameObject);
				return null;
			}
			var box = bounds.Value;
			holder.localPosition = new Vector3(-box.center.x, -box.min.y, -box.center.z);
			return new Bounds(new Vector3(0f, box.extents.y, 0f), box.size);
		}

		/// <summary>From the meshes, because the renderers of something switched off have no size.</summary>
		static Bounds? SizeOf(Transform root)
		{
			Bounds? all = null;
			foreach (var part in root.GetComponentsInChildren<MeshFilter>(true))
			{
				if (part.sharedMesh == null) continue;
				var to = root.worldToLocalMatrix * part.transform.localToWorldMatrix;
				var box = part.sharedMesh.bounds;
				for (var i = 0; i < 8; i++)
				{
					var corner = to.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
					if (all == null) all = new Bounds(corner, Vector3.zero);
					else
					{
						var grown = all.Value;
						grown.Encapsulate(corner);
						all = grown;
					}
				}
			}
			return all;
		}

		public void Dispose()
		{
			_disposed = true;
			foreach (var file in _files.Values)
				if (file.Status == TaskStatus.RanToCompletion) file.Result?.Dispose();
			_files.Clear();
		}
	}
}

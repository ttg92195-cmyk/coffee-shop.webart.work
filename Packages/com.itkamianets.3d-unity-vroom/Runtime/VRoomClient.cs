using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace ITKamianets.Engine.VRoom
{
	public enum VRoomProblem
	{
		None,
		/// <summary>There is no project with this id.</summary>
		NotFound,
		/// <summary>The owner did not share it.</summary>
		Private,
		/// <summary>No answer, and no copy on this device.</summary>
		Offline,
		/// <summary>The answer is not a room this package can read.</summary>
		Unreadable,
	}

	/// <summary>
	/// Reads projects, the furniture catalog and model files, and keeps a copy of each on the device, so a room that was
	/// opened once opens without a network. It never signs in and never writes to VRoom.
	/// </summary>
	public sealed class VRoomClient
	{
		public const string Documents = "https://firestore.googleapis.com/v1/projects/vroom-8ef42/databases/(default)/documents";
		const int MostBytes = 48 * 1024 * 1024;

		public readonly struct Answer
		{
			/// <summary>The HTTP status; 0 when nothing answered.</summary>
			public readonly long Code;
			public readonly byte[] Data;
			public Answer(long code, byte[] data) { Code = code; Data = data; }
		}

		readonly string _folder;
		readonly Func<string, string, Task<Answer>> _ask;

		/// <param name="folder">Where the copies are kept.</param>
		/// <param name="ask">Address and body (null to only read) to an answer. Tests give their own.</param>
		public VRoomClient(string folder, Func<string, string, Task<Answer>> ask = null)
		{
			_folder = folder;
			_ask = ask ?? Ask;
		}

		static async Task<Answer> Ask(string address, string body)
		{
			using var request = body == null ? UnityWebRequest.Get(address) : UnityWebRequest.Post(address, body, "application/json");
			request.timeout = 60;
			var done = new TaskCompletionSource<bool>();
			request.SendWebRequest().completed += _ => done.TrySetResult(true);
			await done.Task;
			var arrived = request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError;
			return new Answer(arrived ? request.responseCode : 0, arrived ? request.downloadHandler.data : null);
		}

		string PathOf(string name) => Path.Combine(_folder, name);

		byte[] Copy(string name)
		{
			try { return File.Exists(PathOf(name)) ? File.ReadAllBytes(PathOf(name)) : null; }
			catch (IOException) { return null; }
		}

		void Keep(string name, byte[] data)
		{
			try
			{
				var path = PathOf(name);
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				// A half written file never takes the place of a good one.
				File.WriteAllBytes(path + ".new", data);
				if (File.Exists(path)) File.Delete(path);
				File.Move(path + ".new", path);
			}
			catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
			{
				Debug.LogWarning("[VRoom] No copy kept: " + error.Message);
			}
		}

		static VRoomProject Parse(byte[] data)
		{
			try { return VRoomProject.Read(Encoding.UTF8.GetString(data)); }
			catch (Exception error) when (error is FormatException || error is InvalidCastException || error is OverflowException || error is ArgumentException)
			{
				Debug.LogWarning("[VRoom] " + error.Message);
				return null;
			}
		}

		static string Version(string id, long revision) => Path.Combine("projects", id + "@" + revision + ".json");

		/// <summary>
		/// One project. The copy on the device is used unless <paramref name="fresh"/>. When a newer version comes, the older one is kept
		/// too: ask for its <paramref name="revision"/> to get the room as it was. Without that copy the newest one comes.
		/// </summary>
		public async Task<(VRoomProject Project, VRoomProblem Problem)> Project(string id, bool fresh, long? revision = null)
		{
			id = VRoomProject.FindId(id);
			if (id == null) return (null, VRoomProblem.NotFound);
			var name = Path.Combine("projects", id + ".json");
			var copy = Copy(name);
			var known = copy == null ? null : Parse(copy);
			if (!fresh && revision != null && known?.Revision != revision && Copy(Version(id, revision.Value)) is byte[] older && Parse(older) is VRoomProject before) return (before, VRoomProblem.None);
			if (!fresh && known != null) return (known, VRoomProblem.None);
			var answer = await _ask(Documents + "/vroom_projects/" + id, null);
			switch (answer.Code)
			{
				case 200:
					var project = Parse(answer.Data);
					if (project == null) return (null, VRoomProblem.Unreadable);
					if (known != null && known.Revision != project.Revision) Keep(Version(id, known.Revision), copy);
					Keep(name, answer.Data);
					return (project, VRoomProblem.None);
				case 401:
				case 403: return (null, VRoomProblem.Private);
				case 404: return (null, VRoomProblem.NotFound);
				default: return (null, VRoomProblem.Offline);
			}
		}

		/// <summary>What the pieces are. Never null: without a network and a copy it is empty.</summary>
		public async Task<VRoomCatalog> Catalog(bool fresh)
		{
			const string name = "catalog.json";
			var copy = Copy(name);
			if (!fresh && TryCatalog(copy, out var known)) return known;
			var answer = await _ask(Documents + ":runQuery", VRoomCatalog.Query);
			if (answer.Code == 200 && TryCatalog(answer.Data, out var catalog))
			{
				Keep(name, answer.Data);
				return catalog;
			}
			return TryCatalog(copy, out known) ? known : new VRoomCatalog();
		}

		static bool TryCatalog(byte[] data, out VRoomCatalog catalog)
		{
			catalog = null;
			if (data == null) return false;
			try { catalog = VRoomCatalog.Read(Encoding.UTF8.GetString(data)); }
			catch (Newtonsoft.Json.JsonException) { }
			return catalog != null && catalog.Count > 0;
		}

		/// <summary>The file of a model; null when it cannot be had. The address of a file never gets another content, so a copy is always good.</summary>
		public async Task<byte[]> Model(string url)
		{
			// The address comes from somebody's project.
			if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps) return null;
			string name;
			using (var hash = SHA256.Create()) name = Path.Combine("models", BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(url)), 0, 16).Replace("-", "").ToLowerInvariant() + ".glb");
			if (Copy(name) is byte[] copy && IsModel(copy)) return copy;
			var answer = await _ask(url, null);
			if (answer.Code != 200 || !IsModel(answer.Data)) return null;
			Keep(name, answer.Data);
			return answer.Data;
		}

		/// <summary>A binary glTF begins with its name.</summary>
		static bool IsModel(byte[] data) => data != null && data.Length > 20 && data.Length <= MostBytes && data[0] == 'g' && data[1] == 'l' && data[2] == 'T' && data[3] == 'F';
	}
}

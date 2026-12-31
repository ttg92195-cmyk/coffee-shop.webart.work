using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace ITKamianets.Engine.VRoom
{
	/// <summary>One model of the furniture catalog.</summary>
	public sealed class VRoomModel
	{
		public string Slug, Title, Full, Light;
		public string[] Tags = new string[0];
	}

	/// <summary>The public furniture of VRoom (Assetra): what a piece is, and which file this device should load.</summary>
	public sealed class VRoomCatalog
	{
		readonly Dictionary<string, VRoomModel> _byUrl = new Dictionary<string, VRoomModel>();

		public int Count { get; private set; }

		/// <summary>The question to Firestore: everything of the collection, only the fields used here.</summary>
		public const string Query = "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"assets\"}],\"where\":{\"fieldFilter\":{\"field\":{\"fieldPath\":\"collection\"},\"op\":\"EQUAL\",\"value\":{\"stringValue\":\"vroom\"}}},\"select\":{\"fields\":[{\"fieldPath\":\"slug\"},{\"fieldPath\":\"title\"},{\"fieldPath\":\"model\"},{\"fieldPath\":\"modelLow\"},{\"fieldPath\":\"tags\"}]}}}";

		public static VRoomCatalog Read(string json)
		{
			var catalog = new VRoomCatalog();
			foreach (var row in JArray.Parse(json))
			{
				if (!(row["document"]?["fields"] is JObject fields)) continue;
				string Text(string name) => (string)fields[name]?["stringValue"] ?? "";
				var tags = new List<string>();
				if (fields["tags"]?["arrayValue"]?["values"] is JArray values)
					foreach (var value in values) tags.Add((string)value["stringValue"] ?? "");
				catalog.Add(new VRoomModel { Slug = Text("slug"), Title = Text("title"), Full = Text("model"), Light = Text("modelLow"), Tags = tags.ToArray() });
			}
			return catalog;
		}

		public void Add(VRoomModel model)
		{
			Count++;
			if (!string.IsNullOrEmpty(model.Full)) _byUrl[model.Full] = model;
			if (!string.IsNullOrEmpty(model.Light)) _byUrl[model.Light] = model;
		}

		/// <summary>Null for a file that is not in the catalog (any more).</summary>
		public VRoomModel Find(string url) => url != null && _byUrl.TryGetValue(url, out var model) ? model : null;

		/// <summary>The file for this device: a project may have been saved with the other one.</summary>
		public string FileFor(string url, bool light)
		{
			var model = Find(url);
			if (model == null) return url;
			return light && !string.IsNullOrEmpty(model.Light) ? model.Light : string.IsNullOrEmpty(model.Full) ? url : model.Full;
		}
	}
}

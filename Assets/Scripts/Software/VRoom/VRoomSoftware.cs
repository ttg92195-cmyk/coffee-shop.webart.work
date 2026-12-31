using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITKamianets.Engine.VRoom;

namespace WebArtWork.CoffeeShop
{
	/// <summary>VRoom by IT Kamianets (https://github.com/IT-Kamianets/VRoom): rooms that somebody drew at home, by their project id.</summary>
	public sealed class VRoomSoftware : InteriorSoftware
	{
		public override string Id => "vroom";
		public override string Name => "VRoom";
		public override string Kind => "Rooms in 3D";
		public override string About => "Draw your coffee shop in 3D, paste its link here, look at it and order the workers.";
		public override string Site => "https://github.com/IT-Kamianets/VRoom";
		public override string Hint => "Paste the link or the id of a VRoom project";
		public override IReadOnlyDictionary<string, string> Ukrainian => VRoomTexts.Ukrainian;

		/// <summary>The VRoom team makes them for everybody: small, medium and big.</summary>
		public override IReadOnlyList<(string Name, string Project)> Templates { get; } = new[] { ("Small coffee shop", ""), ("Medium coffee shop", ""), ("Big coffee shop", "") };

		public override string FindId(string text) => VRoomProject.FindId(text);

		public override RoomSource Open(string folder, Func<string, string, Task<VRoomClient.Answer>> ask) => new Source(new VRoomClient(folder, ask));

		sealed class Source : RoomSource
		{
			readonly VRoomClient _client;

			public Source(VRoomClient client) => _client = client;

			public override async Task<(VRoomProject Project, string Problem)> Read(string id, bool fresh, long? revision)
			{
				var (project, problem) = await _client.Project(id, fresh, revision);
				switch (problem)
				{
					case VRoomProblem.None: return (project, null);
					case VRoomProblem.NotFound: return (null, "VRoom has no project with this id");
					case VRoomProblem.Private: return (null, "This project is private: share it by link in VRoom");
					case VRoomProblem.Offline: return (null, "VRoom does not answer. Check the internet and try again.");
					default: return (null, "This room cannot be read");
				}
			}

			public override Task<VRoomCatalog> Catalog(bool fresh) => _client.Catalog(fresh);
			public override Task<byte[]> Model(string url) => _client.Model(url);
		}
	}
}

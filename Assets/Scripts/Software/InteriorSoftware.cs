using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITKamianets.Engine.VRoom;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// A program to design rooms in. The player pastes a link, and the shop is built like the project. It hands over walls, doors and
	/// furniture as a <see cref="VRoomProject"/>, the format of the engine; the game works out places, price and guests by itself.
	/// </summary>
	public abstract class InteriorSoftware : GameSoftware
	{
		/// <summary>What stands in the empty field.</summary>
		public abstract string Hint { get; }
		/// <summary>Ready rooms for everybody. One without a project is not ready, and the player never sees it.</summary>
		public virtual IReadOnlyList<(string Name, string Project)> Templates => Array.Empty<(string, string)>();
		/// <summary>The rooms the player can open now.</summary>
		public List<(string Name, string Project)> ReadyTemplates()
		{
			var ready = new List<(string, string)>();
			foreach (var template in Templates)
				if (template.Project.Length > 0) ready.Add(template);
			return ready;
		}
		/// <summary>The id of a project in what the player pasted, a link or the id itself; null when there is none.</summary>
		public abstract string FindId(string text);
		/// <param name="folder">Where copies are kept, so that a room opens again without a network.</param>
		/// <param name="ask">Tests answer instead of the network; null in the game.</param>
		public abstract RoomSource Open(string folder, Func<string, string, Task<VRoomClient.Answer>> ask);
	}

	/// <summary>Reads projects of one program. It never signs in, never writes there and sends nothing about the player.</summary>
	public abstract class RoomSource
	{
		/// <summary>
		/// The project, or why there is none, as a sentence for the player. The copy on the device is enough unless <paramref name="fresh"/>.
		/// With a <paramref name="revision"/> it is the room as it was then, if there is a copy.
		/// </summary>
		public abstract Task<(VRoomProject Project, string Problem)> Read(string id, bool fresh, long? revision);
		/// <summary>What the furniture is, with the tags of the game (see RoomTags). Never null.</summary>
		public abstract Task<VRoomCatalog> Catalog(bool fresh);
		/// <summary>The glTF binary file of a piece; null when it cannot be had.</summary>
		public abstract Task<byte[]> Model(string url);
	}
}

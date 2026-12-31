using System;
using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// A real product that the player can use in the game. Each one lives in its own folder here, with its words, its logo and its
	/// code, and stands in <see cref="SoftwareLibrary"/>. Do not derive from this class: take one of the three kinds,
	/// <see cref="CrmSoftware"/>, <see cref="InteriorSoftware"/> or <see cref="HiringSoftware"/>.
	/// How to add one: https://coffee-shop.webart.work/en/developers/
	/// </summary>
	public abstract class GameSoftware
	{
		/// <summary>Small letters, digits and hyphens. It goes into the save: never rename it.</summary>
		public abstract string Id { get; }
		/// <summary>The real name of the product.</summary>
		public abstract string Name { get; }
		/// <summary>What it is, in a few words.</summary>
		public abstract string Kind { get; }
		/// <summary>What the player gets from it, in one or two sentences.</summary>
		public abstract string About { get; }
		/// <summary>The real site, with https.</summary>
		public abstract string Site { get; }
		/// <summary>The square picture in the folder Resources of this software, without .png.</summary>
		public virtual string Logo => Id;
		/// <summary>English to Ukrainian for every text of this software.</summary>
		public abstract IReadOnlyDictionary<string, string> Ukrainian { get; }

		/// <summary>The site as people write it.</summary>
		public string Address => new Uri(Site).Host;
	}
}

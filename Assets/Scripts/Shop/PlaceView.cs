using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>What stands behind the shop in one place, and the colour of its light.</summary>
	public sealed class PlaceView : MonoBehaviour
	{
		/// <summary>The id from <see cref="Business.Locations"/>.</summary>
		public string LocationId;
		public Color Tint = Color.white;
	}
}

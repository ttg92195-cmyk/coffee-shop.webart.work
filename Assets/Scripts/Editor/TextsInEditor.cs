using UnityEditor;

namespace WebArtWork.CoffeeShop.EditorTools
{
	/// <summary>Tests and tools in the editor speak the languages of the game too.</summary>
	static class TextsInEditor
	{
		[InitializeOnLoadMethod]
		static void Begin() => ShopTexts.Begin();
	}
}

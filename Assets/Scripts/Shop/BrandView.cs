using ITKamianets.Engine.Devices;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine.UI;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The sign of the brand on the street beside the door, with the name and the colour the player chose.</summary>
	public sealed class BrandView
	{
		public static readonly Color[] Colours = { Palette.Brand, Palette.Terracotta, new Color(0.17f, 0.36f, 0.6f), new Color(0.5f, 0.24f, 0.45f), Palette.Ink, new Color(0.75f, 0.52f, 0.1f) };

		readonly MmKit _kit;
		readonly CoffeeShopGame _game;
		GameObject _sign;
		string _shown;

		public BrandView(MmKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public static Color ColourOf(Business business) => Colours[business.State.Brand.Colour % Colours.Length];
		public static string NameOf(Business business) => business.State.Brand.Name ?? Texts.It("Our coffee shop");

		/// <summary>Two letters for a round logo.</summary>
		public static string LettersOf(Business business)
		{
			if (business.State.Brand.Name == null) return Texts.It("CS");
			var words = business.State.Brand.Name.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
			var letters = words.Length > 1 ? words[0].Substring(0, 1) + words[1].Substring(0, 1) : words[0].Substring(0, Mathf.Min(2, words[0].Length));
			return letters.ToUpperInvariant();
		}

		/// <summary>The logo: a round card with the letters.</summary>
		public static void Logo(MmKit kit, Transform parent, Business business, float x, float y, float size, bool turned = false)
		{
			var circle = kit.Card("BrandLogo", parent, x, y, size, size, turned ? Palette.Cream : ColourOf(business));
			circle.GetComponent<Image>().sprite = ITKamianets.Engine.UI.UiShapes.Circle(true);
			circle.GetComponent<Image>().type = Image.Type.Simple;
			kit.Text(circle, LettersOf(business), size * 0.14f, 0, size * 0.72f, size, Mathf.RoundToInt(size * 0.42f), turned ? ColourOf(business) : Palette.Cream, TextAnchor.MiddleCenter, true, false);
		}

		public void Update()
		{
			var business = _game.Business;
			var shown = business.HasBrand(BrandIds.Sign) && _game.Layout != null ? NameOf(business) + business.State.Brand.Colour : null;
			if (shown == _shown) return;
			_shown = shown;
			if (_sign != null) Object.Destroy(_sign);
			_sign = null;
			if (shown == null) return;
			_sign = new GameObject("BrandSign");
			_sign.transform.SetParent(_game.transform, false);
			var at = new Vector3(RoomPlan.Entrance.x + 2.3f, 0f, RoomPlan.Entrance.y - 0.7f);
			for (var side = -1; side <= 1; side += 2)
			{
				var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
				Object.Destroy(post.GetComponent<Collider>());
				post.transform.SetParent(_sign.transform, false);
				post.transform.position = at + new Vector3(side * 0.85f, 0.75f, 0.03f);
				post.transform.localScale = new Vector3(0.07f, 0.75f, 0.07f);
				post.GetComponent<Renderer>().sharedMaterial = Palette.Paint(_game.Crowd.Basis, Palette.Ink);
			}
			// A canvas is not shaded, so it shines in the evening by itself.
			var board = MountedScreen.Create("BrandBoard", _sign.transform, 2.1f, new Vector2(840f, 280f), Palette.Paint(_game.Crowd.Basis, Palette.Ink));
			board.Put(at + Vector3.up * 1.6f, at + Vector3.back * 5f);
			var face = _kit.Card("Face", board.Page, 0, 0, 840, 280, ColourOf(business), 0.1f);
			Logo(_kit, face, business, 30, 50, 180, true);
			_kit.Raw(face, NameOf(business), 236, 40, 580, 200, 96, Palette.Cream, TextAnchor.MiddleLeft, true);
		}
	}
}

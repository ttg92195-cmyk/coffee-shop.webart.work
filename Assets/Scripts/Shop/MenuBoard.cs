using ITKamianets.Engine.Language;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The board on the wall shows what is really on the menu and what it costs.</summary>
	[RequireComponent(typeof(WorldSign))]
	public sealed class MenuBoard : MonoBehaviour
	{
		/// <summary>More lines do not fit on the board in one column.</summary>
		const int Column = 7;

		CoffeeShopGame _game;
		TextMesh _text;
		float _size;

		void Start()
		{
			_text = GetComponent<TextMesh>();
			_size = _text.characterSize;
			_game = FindAnyObjectByType<CoffeeShopGame>();
			if (_game == null) return;
			_game.Changed += Show;
			Say.Changed += Show;
			Show();
		}

		void OnDestroy()
		{
			Say.Changed -= Show;
			if (_game != null) _game.Changed -= Show;
		}

		void Show()
		{
			var lines = "";
			var count = 0;
			foreach (var line in _game.Business.Menu)
			{
				if (!line.On || !line.Ready) continue;
				if (count > 0) lines += count % 2 == 1 && _game.Business.MenuLength > Column ? "      " : "\n";
				lines += _game.Business.ItemName(line.Id) + "   " + line.Price;
				count++;
			}
			_text.characterSize = count > Column ? _size * 0.68f : _size * Mathf.Min(1f, 5f / Mathf.Max(1, count));
			_text.text = lines;
		}
	}
}

using ITKamianets.Engine.Input;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Letters go into the field, not to the camera, while somebody types.</summary>
	public sealed class TypingGuard : MonoBehaviour
	{
		public InputField Field;
		bool _typing;

		void Update()
		{
			if (Field.isFocused == _typing) return;
			_typing = Field.isFocused;
			EngineInput.Default.PlayerEnabled = !_typing;
		}

		void OnDisable()
		{
			if (_typing) EngineInput.Default.PlayerEnabled = true;
			_typing = false;
		}
	}
}

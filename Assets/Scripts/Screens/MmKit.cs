using ITKamianets.Engine.Language;
using System;
using ITKamianets.Engine.SimUi;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The kit of the screens, wrapped so Myanmar draws itself. The engine's UiKit is sealed and its
	/// builder is private, so this thin wrapper stands between the panels and the engine: it translates
	/// the text first, then adapts the label the kit made — in Myanmar the label becomes a shaped
	/// <see cref="MyanmarText"/> on the Padauk font, and taller letters (် above, ့ below) draw a little
	/// past the box instead of being cut off. English and Ukrainian keep the plain Text the kit builds,
	/// so their look never changes.
	/// </summary>
	public sealed class MmKit
	{
		readonly UiKit _kit = new UiKit();

		/// <summary>Raised by every button before its own action (for the click sound).</summary>
		public Action Clicked;

		public MmKit() => _kit.Clicked += () => Clicked?.Invoke();

		/// <summary>The program of the business: its colours and its logo.</summary>
		public Func<IProgramLook> Program { get => _kit.Program; set => _kit.Program = value; }

		/// <summary>What is drawn now is a screen of the CRM and looks like it.</summary>
		public bool IsCrm => _kit.IsCrm;

		/// <summary>Draws a screen of the CRM, or something that is not one inside of it.</summary>
		public void Crm(bool on, Action draw) => _kit.Crm(on, draw);

		public RectTransform Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner = 1f) =>
			_kit.Card(name, parent, x, y, width, height, colour, corner);

		/// <summary>Every second row of a table.</summary>
		public void Stripe(Transform parent, float x, float y, float width, float height) => _kit.Stripe(parent, x, y, width, height);

		/// <summary>A square picture from Resources.</summary>
		public void Picture(Transform parent, string name, string resource, float x, float y, float size) => _kit.Picture(parent, name, resource, x, y, size);

		/// <summary>A text the player typed, or a text in the language of the player already: it is shown as it is.</summary>
		public Text Raw(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = true)
		{
			var label = Text(parent, "", x, y, width, height, size, colour, anchor, bold, wrap);
			label.text = text;
			return label;
		}

		public Text Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = true)
		{
			var label = _kit.Text(parent, Texts.It(text), x, y, width, height, size, colour, anchor, bold, wrap);
			Adapt(label, wrap);
			return label;
		}

		public Button Button(Transform parent, string text, float x, float y, float width, float height, UiKit.Look look, Action onClick, int size = 26)
		{
			var button = _kit.Button(parent, Texts.It(text), x, y, width, height, look, onClick, size);
			Adapt(button.GetComponentInChildren<Text>(), true);
			return button;
		}

		/// <summary>One line to type or paste in.</summary>
		public InputField Input(Transform parent, string name, string hint, string text, float x, float y, float width, float height, int size, Action<string> onChange)
		{
			var field = _kit.Input(parent, name, Texts.It(hint), text, x, y, width, height, size, onChange);
			if (Texts.IsMyanmar)
			{
				// SwapOn destroys the old Text, so the field must hold the shaped one afterwards.
				if (field.placeholder is Text placeholder) field.placeholder = Adapt(placeholder, false);
				if (field.textComponent is Text typed) field.textComponent = Adapt(typed, false);
			}
			return field;
		}

		/// <summary>In Myanmar the label becomes a shaped MyanmarText on the Padauk font; a row or a cell built for one line stays one line.</summary>
		static Text Adapt(Text label, bool wrap)
		{
			if (label == null || !Texts.IsMyanmar) return label;
			var mine = MyanmarText.SwapOn(label);
			mine.font = GameFont.For(Say.Language);
			mine.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
			mine.verticalOverflow = VerticalWrapMode.Overflow;
			return mine;
		}
	}
}

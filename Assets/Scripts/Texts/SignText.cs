using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A sign in the shop that follows the language. The menu board has a drink and its price in each line.</summary>
	[RequireComponent(typeof(TextMesh))]
	public sealed class SignText : MonoBehaviour
	{
		const string Gap = "   ";
		[TextArea] public string English;

		void OnEnable()
		{
			Say.Changed += Show;
			Show();
		}

		void OnDisable() => Say.Changed -= Show;

		void Show()
		{
			var mesh = GetComponent<TextMesh>();
			var font = GameFont.For(Say.Language);
			var myanmar = Say.Language == Language.Myanmar;
			var renderer = GetComponent<MeshRenderer>();
			var sign = GetComponent<MyanmarWorldText>();
			if (myanmar && sign == null) sign = gameObject.AddComponent<MyanmarWorldText>();
			if (mesh.font != font)
			{
				mesh.font = font;
				renderer.sharedMaterial = GameFont.WorldMaterial(font);
			}
			else if (mesh.font != null && mesh.font.material != null)
			{
				// The atlas of a dynamic font is rebuilt when new letters arrive: keep the sign on the fresh one.
				var material = renderer.sharedMaterial;
				if (material != null) material.mainTexture = mesh.font.material.mainTexture;
			}
			var lines = Say.It(English).Split('\n');
			for (var i = 0; i < lines.Length; i++)
			{
				var gap = lines[i].IndexOf(Gap, System.StringComparison.Ordinal);
				if (gap > 0) lines[i] = Say.It(lines[i].Substring(0, gap)) + lines[i].Substring(gap);
			}
			var text = string.Join("\n", lines);
			if (myanmar)
			{
				// The TextMesh's own mesh goes away; the renderer stays on for the Myanmar mesh.
				mesh.text = string.Empty;
				sign.SetText(text, font, mesh.characterSize, renderer.sharedMaterial);
			}
			else
			{
				renderer.enabled = true;
				mesh.text = text;
			}
		}
	}
}

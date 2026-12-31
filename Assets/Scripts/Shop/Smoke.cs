using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Grey puffs that rise from a broken machine.</summary>
	public sealed class Smoke : MonoBehaviour
	{
		public Transform[] Puffs = new Transform[0];

		void Update()
		{
			for (var i = 0; i < Puffs.Length; i++)
			{
				var part = Mathf.Repeat(Time.time * 0.35f + i / (float)Puffs.Length, 1f);
				Puffs[i].localPosition = new Vector3(Mathf.Sin(part * 5f + i) * 0.08f, part * 0.8f, 0f);
				Puffs[i].localScale = Vector3.one * Mathf.Lerp(0.1f, 0.28f, part) * Mathf.Clamp01((1f - part) * 4f);
			}
		}
	}
}

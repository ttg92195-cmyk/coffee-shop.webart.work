using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Sun, sky and lamps follow the shop's clock.</summary>
	public sealed class DayLight : MonoBehaviour
	{
		public Light Sun;
		public Camera Camera;

		/// <summary>The colour of the light in this place.</summary>
		public Color Tint { get; set; } = Color.white;

		/// <summary>0 for a blue sky, 1 for rain and snow.</summary>
		public float Clouds { get; set; }
		/// <summary>1 when there is light in the shop, 0 in a power cut.</summary>
		public float Lamps { get; set; } = 1f;

		ShopLayout _layout;

		public void Use(ShopLayout layout) => _layout = layout;

		public void Show(double hours)
		{
			var h = (float)hours;
			// 0 in full daylight, 1 at night; dusk from 17 to 21, dawn from 5 to 8.
			var dark = h >= 12f ? Mathf.InverseLerp(17.5f, 21f, h) : 1f - Mathf.InverseLerp(4.5f, 7.5f, h);
			var low = Mathf.Clamp01(1f - Mathf.Abs(h - 18.6f) / 2.4f);

			var sun = Color.Lerp(Color.Lerp(Palette.Sun, Palette.LowSun, low), Palette.Moon, dark);
			Sun.color = sun * Tint;
			Sun.intensity = Mathf.Lerp(1.35f, 0.35f, dark) * (1f - 0.45f * Clouds) * (0.55f + 0.45f * Lamps);
			Sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(50f, 32f, Mathf.Max(low, dark)), Mathf.Lerp(-20f, 22f, Mathf.InverseLerp(8f, 20f, h)), 0f);

			RenderSettings.ambientSkyColor = Color.Lerp(Palette.ShadeDay, Palette.ShadeNight, dark);
			RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(Palette.ShadeDay, Palette.Oat, 0.5f) * 0.85f, Palette.ShadeNight * 0.8f, dark);
			RenderSettings.ambientGroundColor = Color.Lerp(Palette.Bounce, Palette.Bounce * 0.4f, dark);
			Camera.backgroundColor = Color.Lerp(Color.Lerp(Palette.MorningSky, Palette.EveningSky, low), Palette.NightSky, dark);

			var grey = new Color(0.62f, 0.67f, 0.72f);
			Camera.backgroundColor = Color.Lerp(Camera.backgroundColor, grey * (1f - 0.8f * dark), Clouds * 0.7f);
			if (Lamps < 1f)
			{
				var left = 0.55f + 0.45f * Lamps;
				RenderSettings.ambientSkyColor *= left;
				RenderSettings.ambientEquatorColor *= left;
				RenderSettings.ambientGroundColor *= left;
			}

			if (_layout == null) return;
			var lamp = Mathf.Lerp(0.6f, 5.5f, Mathf.Max(dark, low * 0.7f, Clouds * 0.25f)) * Lamps;
			foreach (var light in _layout.Lamps) light.intensity = lamp;
		}
	}
}

using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Rain and snow around the shop, never inside: the room has no roof only for the camera.</summary>
	public sealed class WeatherView : MonoBehaviour
	{
		public Transform[] Rain = new Transform[0];
		public Transform[] Snow = new Transform[0];
		/// <summary>White ground in winter.</summary>
		public GameObject Cover;

		const float Top = 9f;
		Weather _weather;

		void Awake() => Show(Weather.Sun, 10);

		public void Show(Weather weather, int degrees)
		{
			var white = weather == Weather.Snow && degrees <= 0;
			if (Cover != null && Cover.activeSelf != white) Cover.SetActive(white);
			if (_weather == weather && Rain.Length > 0 && Rain[0].gameObject.activeSelf == (weather == Weather.Rain)) return;
			_weather = weather;
			foreach (var drop in Rain) drop.gameObject.SetActive(weather == Weather.Rain);
			foreach (var flake in Snow) flake.gameObject.SetActive(weather == Weather.Snow);
		}

		void Update()
		{
			if (_weather == Weather.Rain) Fall(Rain, 11f, 0f);
			else if (_weather == Weather.Snow) Fall(Snow, 1.3f, 0.4f);
		}

		static void Fall(Transform[] things, float speed, float sway)
		{
			for (var i = 0; i < things.Length; i++)
			{
				var place = things[i].localPosition;
				place.y = Top - Mathf.Repeat(Time.time * speed * (0.85f + i % 7 * 0.05f) + i * 1.37f, Top);
				if (sway > 0f) place.x += Mathf.Sin(Time.time + i) * sway * Time.deltaTime;
				things[i].localPosition = place;
			}
		}
	}
}

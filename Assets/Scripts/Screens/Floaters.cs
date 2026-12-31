using System.Collections.Generic;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Short texts over the shop: money that rises, names above the team and the banner at the end of a day.</summary>
	public sealed class Floaters
	{
		const float RiseSeconds = 1.3f;
		const float BannerSeconds = 4f;

		sealed class Rising
		{
			public RectTransform Card;
			public Text Text;
			public CanvasGroup Group;
			public Vector3 From;
			public float Born = -10f;
		}

		readonly UiKit _kit;
		readonly RectTransform _root;
		readonly Camera _camera;
		readonly List<Rising> _rising = new List<Rising>();
		readonly List<Text> _tags = new List<Text>();
		readonly RectTransform _banner;
		readonly Text _bannerText;
		float _bannerBorn = -10f;
		int _next;

		public Floaters(UiKit kit, RectTransform canvas, Camera camera)
		{
			_kit = kit;
			_camera = camera;
			var root = new GameObject("Floaters", typeof(RectTransform));
			root.transform.SetParent(canvas, false);
			_root = (RectTransform)root.transform;
			_root.anchorMin = Vector2.zero;
			_root.anchorMax = Vector2.one;
			_root.offsetMin = _root.offsetMax = Vector2.zero;

			for (var i = 0; i < 12; i++)
			{
				var card = Centered(_kit.Card("Rising", _root, 0, 0, 120, 46, Palette.Cream), Vector2.zero);
				card.GetComponent<Image>().raycastTarget = false;
				var text = _kit.Text(card, "", 0, 0, 120, 46, 26, Palette.Brand, TextAnchor.MiddleCenter, true, false);
				_rising.Add(new Rising { Card = card, Text = text, Group = card.gameObject.AddComponent<CanvasGroup>() });
				card.gameObject.SetActive(false);
			}

			_banner = Centered(_kit.Card("Banner", _root, 0, 0, 760, 84, Palette.Brand), new Vector2(0.5f, 1f));
			_banner.anchoredPosition = new Vector2(0f, -242f);
			_banner.GetComponent<Image>().raycastTarget = false;
			_bannerText = _kit.Text(_banner, "", 20, 0, 720, 84, 32, Palette.Cream, TextAnchor.MiddleCenter, true, false);
			_banner.gameObject.SetActive(false);
		}

		static RectTransform Centered(RectTransform rect, Vector2 anchor)
		{
			rect.anchorMin = rect.anchorMax = anchor;
			rect.pivot = new Vector2(0.5f, 0.5f);
			return rect;
		}

		public void Rise(string text, Vector3 from, Color colour)
		{
			var rising = _rising[_next++ % _rising.Count];
			// The scene is closing while somebody still walks out.
			if (rising.Card == null) return;
			var width = 44f + text.Length * 14f;
			rising.Card.sizeDelta = new Vector2(width, 46f);
			rising.Text.rectTransform.sizeDelta = rising.Card.sizeDelta;
			rising.Text.text = text;
			rising.Text.color = colour;
			rising.From = from;
			rising.Born = Time.unscaledTime;
			rising.Card.gameObject.SetActive(true);
		}

		public void Banner(string text, Color colour)
		{
			_bannerText.text = text;
			_banner.GetComponent<Image>().color = colour;
			_bannerBorn = Time.unscaledTime;
			_banner.gameObject.SetActive(true);
		}

		public void Update(IReadOnlyList<StaffView.Tag> tags)
		{
			var now = Time.unscaledTime;
			foreach (var rising in _rising)
			{
				if (!rising.Card.gameObject.activeSelf) continue;
				var t = (now - rising.Born) / RiseSeconds;
				if (t >= 1f || !Put(rising.Card, rising.From + Vector3.up * (0.9f * (1f - (1f - t) * (1f - t)))))
				{
					rising.Card.gameObject.SetActive(false);
					continue;
				}
				rising.Card.localScale = Vector3.one * Pop(t / 0.18f);
				rising.Group.alpha = Mathf.Clamp01((1f - t) / 0.35f);
			}

			for (var i = 0; i < Mathf.Max(tags.Count, _tags.Count); i++)
			{
				if (i >= _tags.Count) _tags.Add(MakeTag());
				var tag = _tags[i];
				var shown = i < tags.Count && tags[i].Who != null && Put(tag.rectTransform, tags[i].Who.position + Vector3.up * 2.05f);
				tag.enabled = shown;
				if (!shown) continue;
				UiBuilder.SetText(tag, tags[i].Text);
				tag.color = tags[i].Alert ? Palette.Amber : Palette.Cream;
			}

			if (!_banner.gameObject.activeSelf) return;
			var age = now - _bannerBorn;
			if (age > BannerSeconds) _banner.gameObject.SetActive(false);
			else _banner.localScale = Vector3.one * (age > BannerSeconds - 0.2f ? (BannerSeconds - age) / 0.2f : Pop(age / 0.35f));
		}

		Text MakeTag()
		{
			var tag = _kit.Text(_root, "", 0, 0, 220, 50, 19, Palette.Cream, TextAnchor.LowerCenter, true, false);
			Centered(tag.rectTransform, Vector2.zero);
			tag.rectTransform.SetAsFirstSibling();
			var outline = tag.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.85f);
			outline.effectDistance = new Vector2(1.5f, -1.5f);
			return tag;
		}

		/// <summary>0 to 1 with a small overshoot.</summary>
		static float Pop(float t)
		{
			if (t >= 1f) return 1f;
			var back = t - 1f;
			return 1f + 2.70158f * back * back * back + 1.70158f * back * back;
		}

		bool Put(RectTransform rect, Vector3 world)
		{
			var screen = _camera.WorldToScreenPoint(world);
			if (screen.z <= 0f) return false;
			var scale = _root.lossyScale.x;
			rect.anchoredPosition = new Vector2(screen.x / scale, screen.y / scale);
			return true;
		}
	}
}

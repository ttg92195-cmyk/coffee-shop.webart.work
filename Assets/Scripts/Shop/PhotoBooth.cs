using System.Collections.Generic;
using ITKamianets.Engine.Social;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// Draws the photos of the social page. A post keeps where the camera stood, not the picture, so the save stays small and
	/// the photo of the player looks exactly as they took it. The specialist's photos get an angle from the number of the post.
	/// </summary>
	public sealed class PhotoBooth : MonoBehaviour
	{
		const int Size = 384;
		const int Kept = SocialPage.Kept + 4;

		CoffeeShopGame _game;
		Camera _camera;
		readonly Dictionary<long, RenderTexture> _photos = new Dictionary<long, RenderTexture>();
		readonly Queue<long> _order = new Queue<long>();

		public static PhotoBooth Create(CoffeeShopGame game, Camera lens)
		{
			var booth = new GameObject("PhotoBooth").AddComponent<PhotoBooth>();
			booth.transform.SetParent(game.transform, false);
			booth._game = game;
			booth._camera = booth.gameObject.AddComponent<Camera>();
			booth._camera.CopyFrom(lens);
			booth._camera.enabled = false;
			booth._camera.nearClipPlane = 0.1f;
			booth._camera.aspect = 1f;
			return booth;
		}

		/// <summary>The view of a camera in six numbers.</summary>
		public static float[] ViewOf(Camera lens)
		{
			var at = lens.transform.position;
			var turn = lens.transform.eulerAngles;
			return new[] { at.x, at.y, at.z, turn.y, turn.x, 46f };
		}

		public Texture Photo(SocialPost post)
		{
			if (_photos.TryGetValue(post.Id, out var photo) && photo != null && photo.IsCreated()) return photo;
			var layout = LayoutOf(post.Place);
			if (layout == null) return null;
			var view = post.View != null && post.View.Length == 6 ? post.View : Usual(post, layout);
			if (view == null) return null;
			if (photo == null)
			{
				photo = new RenderTexture(Size, Size, 24) { name = "Post " + post.Id, antiAliasing = 4 };
				_order.Enqueue(post.Id);
				while (_order.Count > Kept)
				{
					var old = _order.Dequeue();
					if (_photos.TryGetValue(old, out var gone) && gone != null) Drop(gone);
					_photos.Remove(old);
				}
			}
			_photos[post.Id] = photo;
			Take(photo, layout, view);
			return photo;
		}

		/// <summary>Another business: its posts begin with the same numbers.</summary>
		public void Forget()
		{
			foreach (var photo in _photos.Values)
				if (photo != null) Drop(photo);
			_photos.Clear();
			_order.Clear();
		}

		void OnDestroy() => Forget();

		static void Drop(RenderTexture photo)
		{
			photo.Release();
			Destroy(photo);
		}

		ShopLayout LayoutOf(string interior)
		{
			foreach (var layout in _game.Layouts)
				if (layout.InteriorId == interior) return layout;
			return null;
		}

		static float[] Usual(SocialPost post, ShopLayout layout)
		{
			foreach (var spot in layout.Spots)
			{
				if (spot.Id.ToString() != post.Subject) continue;
				var look = spot.transform.position;
				var side = (post.Id * 5 % 3 - 1) * 0.8f;
				var from = layout.Plan.PhotoStand(spot) + new Vector3(layout.VRoom != null ? 0f : side, 1.55f, 0f);
				if (spot.Id == Spot.Table && layout.VRoom == null) from = new Vector3(look.x + 1.1f + side * 0.4f, 1.6f, look.z + 1.7f);
				from.x = Mathf.Clamp(from.x, layout.Plan.Area.xMin + 0.5f, layout.Plan.Area.xMax - 0.5f);
				var turn = Quaternion.LookRotation(look - from).eulerAngles;
				return new[] { from.x, from.y, from.z, turn.y, turn.x, 46f };
			}
			return null;
		}

		void Take(RenderTexture photo, ShopLayout layout, float[] view)
		{
			// The post may be older than the interior: put the old one back for one picture.
			var current = _game.Layout;
			var room = _game.Play.Room;
			var inside = _game.Play.Playing;
			if (current != layout)
			{
				if (current != null) current.gameObject.SetActive(false);
				layout.gameObject.SetActive(true);
			}
			layout.ShowInside(room, true);
			transform.SetPositionAndRotation(new Vector3(view[0], view[1], view[2]), Quaternion.Euler(view[4], view[3], 0f));
			_camera.fieldOfView = view[5];
			_camera.targetTexture = photo;
			// A photo is taken by a phone in the shop, from where the player stood: without the haze of the street.
			var haze = RenderSettings.fog;
			RenderSettings.fog = false;
			_camera.Render();
			RenderSettings.fog = haze;
			_camera.targetTexture = null;
			layout.ShowInside(room, inside && current == layout);
			if (current == layout) return;
			layout.gameObject.SetActive(false);
			if (current == null) return;
			current.gameObject.SetActive(true);
			current.ShowInside(room, inside);
		}
	}
}

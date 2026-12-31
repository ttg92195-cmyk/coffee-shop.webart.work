using UnityEngine;
using UnityEngine.UI;

namespace ITKamianets.Engine.Devices
{
	/// <summary>A tablet or a monitor that belongs to the room: a dark body with a canvas on its front. The game draws on <see cref="Page"/>.</summary>
	public sealed class MountedScreen : MonoBehaviour
	{
		const float Edge = 0.018f;
		const float Depth = 0.03f;

		/// <summary>The glass, in units of the canvas from the bottom left corner to the top right one.</summary>
		public RectTransform Page { get; private set; }
		/// <summary>Metres.</summary>
		public Vector2 Size { get; private set; }

		/// <param name="width">The glass in metres.</param>
		/// <param name="units">The glass in units of the canvas.</param>
		public static MountedScreen Create(string name, Transform parent, float width, Vector2 units, Material body)
		{
			var screen = new GameObject(name).AddComponent<MountedScreen>();
			screen.transform.SetParent(parent, false);
			screen.Size = new Vector2(width, width * units.y / units.x);

			var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
			back.name = "Body";
			Destroy(back.GetComponent<Collider>());
			back.transform.SetParent(screen.transform, false);
			back.transform.localPosition = new Vector3(0f, 0f, Depth / 2f + 0.002f);
			back.transform.localScale = new Vector3(screen.Size.x + Edge * 2f, screen.Size.y + Edge * 2f, Depth);
			back.GetComponent<Renderer>().sharedMaterial = body;

			var glass = new GameObject("Glass", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
			glass.transform.SetParent(screen.transform, false);
			glass.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
			// Letters stay sharp when somebody comes close.
			glass.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
			screen.Page = (RectTransform)glass.transform;
			screen.Page.sizeDelta = units;
			screen.Page.localScale = Vector3.one * (width / units.x);
			return screen;
		}

		/// <summary>Turns the glass towards somebody. <paramref name="lean"/> tips the top towards them, in degrees.</summary>
		public void Put(Vector3 place, Vector3 reader, float lean = 0f)
		{
			var way = place - reader;
			way.y = 0f;
			transform.SetPositionAndRotation(place, Quaternion.LookRotation(way) * Quaternion.Euler(-lean, 0f, 0f));
		}

		/// <summary>
		/// So far from the reader in this direction, or on the wall when there is one before that.
		/// </summary>
		public static Vector3 PlaceFor(Vector3 eye, Vector3 way, float far, out bool onWall)
		{
			way.y = 0f;
			way.Normalize();
			onWall = Physics.Raycast(eye, way, out var hit, far + Depth, ~0, QueryTriggerInteraction.Ignore);
			return eye + way * (onWall ? Mathf.Max(0.35f, hit.distance - Depth - 0.02f) : far);
		}
	}
}

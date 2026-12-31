using System;
using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	/// <summary>A person made of simple shapes: walks along points, sits, works and breathes. It knows nothing about the business.</summary>
	public sealed class PersonView : MonoBehaviour
	{
		public Transform Body;
		public Transform Head;
		public Transform LeftLeg;
		public Transform RightLeg;
		public Transform LeftArm;
		public Transform RightArm;
		public GameObject Cup;
		public GameObject Apron;
		public GameObject Cap;
		public Renderer[] SkinParts;
		public Renderer[] HairParts;
		public Renderer[] TopParts;
		public Renderer[] TrouserParts;
		public Renderer[] ApronParts;

		public float Speed = 2.3f;
		/// <summary>Hands move as if making something.</summary>
		public bool Working;
		/// <summary>The right arm shows at what the person looks at.</summary>
		public bool Pointing;
		/// <summary>Looks at a phone in the hand instead of working.</summary>
		public bool Texting;
		/// <summary>Both hands hold a box.</summary>
		public bool Carrying;
		/// <summary>The head hangs and the hands are slow.</summary>
		public bool Tired;
		/// <summary>Only keeps the place of the player, who has no body in first person.</summary>
		public bool Unseen;
		public bool Moving => _path.Count > 0;

		/// <summary>Everybody in the shop and on the street now.</summary>
		public static IReadOnlyList<PersonView> All => Everybody;
		static readonly List<PersonView> Everybody = new List<PersonView>();

		readonly Queue<Vector3> _path = new Queue<Vector3>();
		Action _arrived;
		float _phase;
		bool _sitting;
		float _turnTo;

		public void Dress(Material basis, int number, bool staff, Color apron)
		{
			// Different steps through each list, so neighbours rarely look alike.
			Paint(SkinParts, Palette.Paint(basis, Palette.Skin[number * 7 / 3 % Palette.Skin.Length]));
			Paint(HairParts, Palette.Paint(basis, Palette.Hair[number * 3 % Palette.Hair.Length]));
			Paint(TopParts, Palette.Paint(basis, staff ? Palette.Cream : Palette.Tops[number % Palette.Tops.Length]));
			Paint(TrouserParts, Palette.Paint(basis, Palette.Trousers[number % Palette.Trousers.Length]));
			Paint(ApronParts, Palette.Paint(basis, apron));
			Apron.SetActive(staff);
			Cap.SetActive(staff);
			Cup.SetActive(false);
			_phase = number * 1.7f;
		}

		public void Wear(Material basis, Color apron) => Paint(ApronParts, Palette.Paint(basis, apron));

		void OnEnable() => Everybody.Add(this);
		void OnDisable() => Everybody.Remove(this);

		/// <summary>Takes the body out of sight while the player stands in the same place.</summary>
		public void Hide(bool hidden)
		{
			hidden |= Unseen;
			if (Body.gameObject.activeSelf == hidden) Body.gameObject.SetActive(!hidden);
		}

		static void Paint(Renderer[] parts, Material material)
		{
			foreach (var part in parts) part.sharedMaterial = material;
		}

		/// <summary>Walks through the points; <paramref name="arrived"/> is called at the last one.</summary>
		public void Walk(Action arrived, params Vector3[] points)
		{
			Stand();
			_path.Clear();
			foreach (var point in points) _path.Enqueue(point);
			_arrived = arrived;
		}

		public void Place(Vector3 position, float yaw)
		{
			_path.Clear();
			_arrived = null;
			transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
			_turnTo = yaw;
		}

		public void Face(float yaw) => _turnTo = yaw;

		public void Sit(Transform seat)
		{
			Place(seat.position, seat.eulerAngles.y);
			_sitting = true;
		}

		void Stand()
		{
			if (!_sitting) return;
			_sitting = false;
			var position = transform.position;
			position.y = 0f;
			transform.position = position;
		}

		void Update()
		{
			var dt = Time.deltaTime;
			_phase += dt;
			if (_path.Count > 0) Step(dt);
			transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _turnTo, 0f), 1f - Mathf.Exp(-12f * dt));

			var swing = Moving ? Mathf.Sin(_phase * 11f) * 32f : 0f;
			var leg = _sitting ? -82f : 0f;
			LeftLeg.localRotation = Quaternion.Euler(leg + swing, 0f, 0f);
			RightLeg.localRotation = Quaternion.Euler(leg - swing, 0f, 0f);

			var carrying = Cup.activeSelf;
			var work = Working ? Mathf.Sin(_phase * (Tired ? 4.5f : 9f)) * (Tired ? 9f : 16f) : 0f;
			LeftArm.localRotation = Quaternion.Euler(Carrying ? -70f : Working ? -58f + work : -swing * 0.8f, 0f, 0f);
			RightArm.localRotation = Quaternion.Euler(Carrying ? -70f : Texting ? -72f + Mathf.Sin(_phase * 14f) * 1.5f : Pointing ? -78f + Mathf.Sin(_phase * 3f) * 4f : Working ? -58f - work : carrying ? -62f + Mathf.Sin(_phase * 0.9f) * 8f : swing * 0.8f, 0f, 0f);

			// Nobody is a statue: breathing when still, a small bounce when walking.
			var bob = Moving ? Mathf.Abs(Mathf.Sin(_phase * 11f)) * 0.035f : Mathf.Sin(_phase * 3f) * 0.008f;
			Body.localPosition = new Vector3(0f, bob, 0f);
			Head.localRotation = Quaternion.Euler(Texting ? 28f : Tired ? 20f : 0f, Moving || Texting ? 0f : Mathf.Sin(_phase * 0.7f) * 14f, 0f);
		}

		void Step(float dt)
		{
			var target = _path.Peek();
			var delta = target - transform.position;
			delta.y = 0f;
			var distance = delta.magnitude;
			var step = Speed * dt;
			if (distance > 0.02f) _turnTo = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
			if (distance > step)
			{
				transform.position += delta / distance * step;
				return;
			}
			transform.position = target;
			_path.Dequeue();
			if (_path.Count > 0) return;
			var arrived = _arrived;
			_arrived = null;
			arrived?.Invoke();
		}
	}
}

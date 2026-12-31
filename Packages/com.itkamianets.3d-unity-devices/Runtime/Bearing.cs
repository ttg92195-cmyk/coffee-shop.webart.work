using UnityEngine;

namespace ITKamianets.Engine.Devices
{
	/// <summary>From a person to a place on the floor, the way a watch or a map shows it.</summary>
	public readonly struct Bearing
	{
		/// <summary>Degrees to turn: 0 is straight ahead, 90 to the right, -90 to the left.</summary>
		public readonly float Turn;
		/// <summary>Metres along the floor.</summary>
		public readonly float Distance;

		public Bearing(Vector3 from, float yaw, Vector3 to)
		{
			var way = new Vector2(to.x - from.x, to.z - from.z);
			Distance = way.magnitude;
			Turn = Distance < 0.001f ? 0f : Mathf.DeltaAngle(yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
		}
	}
}

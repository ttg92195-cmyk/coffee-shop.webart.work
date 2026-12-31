using System;
using UnityEngine;

namespace ITKamianets.Engine.Devices
{
	/// <summary>
	/// A phone or a watch in the hand of the player: it buzzes and comes up with a notice, and goes down again when it was read.
	/// Only the motion; the game draws the device and moves it by <see cref="Up"/> and <see cref="Shake"/>.
	/// </summary>
	public sealed class HeldDevice
	{
		const float BuzzSeconds = 0.45f;

		/// <summary>Seconds from the pocket to the eyes.</summary>
		public float RaiseSeconds = 0.28f;
		/// <summary>Stays up as long as this is true.</summary>
		public bool Keep;
		float _left, _buzz, _part;

		/// <summary>Raised by a notice, for the sound.</summary>
		public event Action Buzzed;

		/// <summary>0 in the pocket, 1 before the eyes.</summary>
		public float Up => _part * _part * (3f - 2f * _part);
		/// <summary>-1 to 1 while it buzzes, then 0.</summary>
		public float Shake => _buzz <= 0f ? 0f : Mathf.Sin(_buzz * 90f) * (_buzz / BuzzSeconds);
		public bool IsUp => Keep || _left > 0f;

		/// <summary>Something new: it buzzes and stays up so long.</summary>
		public void Notice(float seconds)
		{
			_left = Mathf.Max(_left, seconds);
			_buzz = BuzzSeconds;
			Buzzed?.Invoke();
		}

		/// <summary>Back into the pocket at once.</summary>
		public void PutAway()
		{
			Keep = false;
			_left = _buzz = _part = 0f;
		}

		public void Update(float seconds)
		{
			_left = Mathf.Max(0f, _left - seconds);
			_buzz = Mathf.Max(0f, _buzz - seconds);
			_part = Mathf.MoveTowards(_part, IsUp ? 1f : 0f, seconds / RaiseSeconds);
		}
	}
}

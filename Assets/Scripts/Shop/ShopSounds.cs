using ITKamianets.Engine.Core;
using ITKamianets.Engine.Synth;
using UnityEngine;

namespace WebArtWork.CoffeeShop
{
	public enum ShopSound { Click, Coin, Buy, Hire, No, DoorBell, DayEnd, Grind, Pour, Scrub, Shutter, Good, Generator, Buzz }

	/// <summary>The sounds of the shop, made in code by 3d-unity-synth: no audio files.</summary>
	[RequireComponent(typeof(SoundBoard))]
	public sealed class ShopSounds : MonoBehaviour
	{
		/// <summary>The engine sound is played again and again while the generator runs.</summary>
		public const float GeneratorSeconds = 2f;
		const string MutedKey = "coffee-shop.muted";
		SoundBoard _board;
		float _lastCoin;

		public bool Muted { get; private set; }

		void Awake()
		{
			_board = GetComponent<SoundBoard>();
			_board.Init(Murmur(), new[]
			{
				Tone.Build("Click", 0.05f, t => Mathf.Sin(t * 5200f) * Tone.Envelope(t, 0.05f) * 0.25f),
				Notes("Coin", 0.09f, 0.28f, 1318f, 1976f),
				Notes("Buy", 0.09f, 0.3f, 784f, 988f, 1318f),
				Notes("Hire", 0.11f, 0.3f, 523f, 659f, 784f),
				Notes("No", 0.12f, 0.28f, 233f, 185f),
				Notes("DoorBell", 0.16f, 0.16f, 1568f, 1244f),
				Notes("DayEnd", 0.2f, 0.28f, 523f, 659f, 784f, 1047f),
				Rush("Grind", 1.5f, 0.2f, 0.55f, 38f),
				Rush("Pour", 1.6f, 0.16f, 0.9f, 3f),
				Rush("Scrub", 0.35f, 0.14f, 0.75f, 9f),
				Rush("Shutter", 0.09f, 0.3f, 0.2f, 60f),
				Notes("Good", 0.08f, 0.24f, 880f, 1175f),
				Rush("Generator", GeneratorSeconds + 0.15f, 0.09f, 0.95f, 24f),
				Tone.Build("Buzz", 0.42f, t => (t < 0.16f || t > 0.24f ? 1f : 0f) * Mathf.Sign(Mathf.Sin(t * 1130f)) * 0.07f * Mathf.Clamp01((0.42f - t) / 0.03f)),
			}, 0.16f);
			Mute(EngineStorage.Current.GetInt(MutedKey, 0) == 1);
		}

		public void Mute(bool muted)
		{
			Muted = muted;
			_board.SetVolumes(muted ? 0f : 0.8f, 0.9f);
			EngineStorage.Current.SetInt(MutedKey, muted ? 1 : 0);
			EngineStorage.Current.Save();
		}

		public void Play(ShopSound sound)
		{
			if (sound == ShopSound.Coin)
			{
				// A rush must not become an alarm clock.
				if (Time.unscaledTime - _lastCoin < 0.7f) return;
				_lastCoin = Time.unscaledTime;
			}
			_board.Play((int)sound, sound == ShopSound.Coin ? 0.45f : 0.8f);
		}

		static AudioClip Notes(string name, float each, float volume, params float[] notes)
		{
			var length = each * notes.Length + 0.15f;
			return Tone.Build(name, length, t =>
			{
				var sum = 0f;
				for (var i = 0; i < notes.Length; i++)
				{
					var at = t - i * each;
					if (at < 0f) break;
					var ring = Mathf.Clamp01(at / 0.004f) * Mathf.Exp(-at * 14f);
					sum += (Mathf.Sin(at * notes[i] * Mathf.PI * 2f) + 0.3f * Mathf.Sin(at * notes[i] * Mathf.PI * 4f)) * ring;
				}
				return sum * volume * Mathf.Clamp01((length - t) / 0.05f);
			});
		}

		/// <summary>Noise of a machine: <paramref name="soft"/> 0 is sharp, near 1 is dull; <paramref name="beat"/> shakes it.</summary>
		static AudioClip Rush(string name, float length, float volume, float soft, float beat)
		{
			var random = new System.Random(name.Length);
			var value = 0f;
			return Tone.Build(name, length, t =>
			{
				value = value * soft + Tone.Noise(random) * (1f - soft);
				var edge = Mathf.Clamp01(Mathf.Min(t, length - t) / Mathf.Min(0.12f, length * 0.3f));
				return value / Mathf.Sqrt(1f - soft + 0.05f) * (0.75f + 0.25f * Mathf.Sin(t * beat * Mathf.PI * 2f)) * edge * volume;
			});
		}

		/// <summary>A quiet room: soft brown noise that swells slowly, and loops without a click.</summary>
		static AudioClip Murmur()
		{
			const float length = 8f;
			var random = new System.Random(7);
			var value = 0f;
			return Tone.Build("Room", length, t =>
			{
				value = value * 0.985f + Tone.Noise(random) * 0.05f;
				var swell = 0.7f + 0.3f * Mathf.Sin(t / length * Mathf.PI * 4f);
				var edge = Mathf.Clamp01(Mathf.Min(t, length - t) / 0.25f);
				return value * swell * Mathf.Lerp(0.35f, 1f, edge);
			});
		}
	}
}

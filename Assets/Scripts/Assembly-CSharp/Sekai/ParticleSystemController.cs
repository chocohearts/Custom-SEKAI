using UnityEngine;

namespace Sekai
{
	public class ParticleSystemController : MonoBehaviour
	{
		private ParticleSystem particleSystem;

		private ParticleSystem[] particleSystems;

		private ParticleSystemRenderer[] renderers;

		private bool isPlayInternal;

		private ParticleSystem.MinMaxGradient[] originalStartColors;

		private bool hasStyleTint;

		private Color appliedStyleTint = Color.white;

		public bool IsPlaying
		{
			get
			{
				int particleCount = 0;
				if (particleSystems != null)
				{
					for (int i = 0; i < particleSystems.Length; i++)
					{
						if (particleSystems[i] != null)
						{
							particleCount += particleSystems[i].particleCount;
						}
					}
				}

				return particleCount > 0 || (particleSystem != null && particleSystem.isPlaying);
			}
		}

		private void Awake()
		{
			particleSystem = GetComponentInChildren<ParticleSystem>(true);
			particleSystems = GetComponentsInChildren<ParticleSystem>(true);
			renderers = GetComponentsInChildren<ParticleSystemRenderer>(true);

			if (particleSystem != null)
			{
				particleSystem.Clear(true);
				particleSystem.Stop(true);
			}

			if (particleSystems == null)
			{
				return;
			}

			for (int i = 0; i < particleSystems.Length; i++)
			{
				if (particleSystems[i] == null)
				{
					continue;
				}

				particleSystems[i].Clear(true);
				particleSystems[i].Stop(true);
			}
		}

		private void Update()
		{
			if (isPlayInternal && !IsPlaying)
			{
				Stop();
			}
		}

		/// <summary>
		/// Tints the particles with a note colour, so an effect matches the colour of its note. A
		/// note without a Next SEKAI style clears the tint, which keeps the effect colours of the
		/// original chart the same.
		/// </summary>
		public void SetStyleTint(Color tint, bool enabled)
		{
			EnsureTintCache();
			if (particleSystems == null || originalStartColors == null)
			{
				return;
			}

			if (!enabled)
			{
				if (!hasStyleTint)
				{
					return;
				}
				hasStyleTint = false;
			}
			else
			{
				if (hasStyleTint && appliedStyleTint == tint)
				{
					return;
				}
				hasStyleTint = true;
				appliedStyleTint = tint;
			}

			for (int i = 0; i < particleSystems.Length; i++)
			{
				if (particleSystems[i] == null)
				{
					continue;
				}

				ParticleSystem.MainModule main = particleSystems[i].main;
				main.startColor = enabled ? MultiplyColor(originalStartColors[i], tint) : originalStartColors[i];
			}
		}

		private void EnsureTintCache()
		{
			if (particleSystems == null)
			{
				particleSystems = GetComponentsInChildren<ParticleSystem>(true);
			}
			if (originalStartColors != null || particleSystems == null)
			{
				return;
			}

			originalStartColors = new ParticleSystem.MinMaxGradient[particleSystems.Length];
			for (int i = 0; i < particleSystems.Length; i++)
			{
				if (particleSystems[i] != null)
				{
					originalStartColors[i] = particleSystems[i].main.startColor;
				}
			}
		}

		private static ParticleSystem.MinMaxGradient MultiplyColor(ParticleSystem.MinMaxGradient source, Color tint)
		{
			switch (source.mode)
			{
				case ParticleSystemGradientMode.TwoColors:
					return new ParticleSystem.MinMaxGradient(MultiplyColor(source.colorMin, tint), MultiplyColor(source.colorMax, tint));
				case ParticleSystemGradientMode.Gradient:
					return new ParticleSystem.MinMaxGradient(MultiplyColor(source.gradient, tint));
				default:
					return new ParticleSystem.MinMaxGradient(MultiplyColor(source.color, tint));
			}
		}

		private static Color MultiplyColor(Color source, Color tint)
		{
			return new Color(source.r * tint.r, source.g * tint.g, source.b * tint.b, source.a * tint.a);
		}

		private static Gradient MultiplyColor(Gradient source, Color tint)
		{
			GradientColorKey[] colors = source.colorKeys;
			for (int i = 0; i < colors.Length; i++)
			{
				colors[i].color = MultiplyColor(colors[i].color, tint);
			}

			Gradient result = new Gradient();
			result.mode = source.mode;
			result.SetKeys(colors, source.alphaKeys);
			return result;
		}

		public void Play()
		{
			if (isPlayInternal)
			{
				if (particleSystem != null)
				{
					particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}

				if (particleSystems != null)
				{
					for (int i = 0; i < particleSystems.Length; i++)
					{
						particleSystems[i]?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
					}
				}
			}

			if (particleSystems != null)
			{
				for (int i = 0; i < particleSystems.Length; i++)
				{
					particleSystems[i]?.Play(true);
				}
			}

			if (particleSystem != null)
			{
				particleSystem.Play(true);
			}

			isPlayInternal = true;
		}

		public void Stop()
		{
			if (particleSystem != null)
			{
				particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}

			if (particleSystems != null)
			{
				for (int i = 0; i < particleSystems.Length; i++)
				{
					particleSystems[i]?.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
			}

			isPlayInternal = false;
		}

		public ParticleSystemController()
		{
		}
	}
}

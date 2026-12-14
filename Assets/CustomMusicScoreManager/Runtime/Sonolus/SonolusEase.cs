using System;

namespace Sekai.CustomMusicScoreManager.Sonolus
{
	/// <summary>
	/// The easing type of a Sonolus event. The numbers match the engine, so a chart value
	/// reads the same here. A value of NONE holds the start value.
	/// </summary>
	public enum SonolusEaseType
	{
		NONE = 0,
		LINEAR = 1,
		IN_QUAD = 2,
		OUT_QUAD = 3,
		IN_OUT_QUAD = 4,
		OUT_IN_QUAD = 5,
		IN_SINE = 6,
		OUT_SINE = 7,
		IN_OUT_SINE = 8,
		OUT_IN_SINE = 9,
		IN_CUBIC = 10,
		OUT_CUBIC = 11,
		IN_OUT_CUBIC = 12,
		OUT_IN_CUBIC = 13,
		IN_QUART = 14,
		OUT_QUART = 15,
		IN_OUT_QUART = 16,
		OUT_IN_QUART = 17,
		IN_QUINT = 18,
		OUT_QUINT = 19,
		IN_OUT_QUINT = 20,
		OUT_IN_QUINT = 21,
		IN_EXPO = 22,
		OUT_EXPO = 23,
		IN_OUT_EXPO = 24,
		OUT_IN_EXPO = 25,
		IN_CIRC = 26,
		OUT_CIRC = 27,
		IN_OUT_CIRC = 28,
		OUT_IN_CIRC = 29,
		IN_BACK = 30,
		OUT_BACK = 31,
		IN_OUT_BACK = 32,
		OUT_IN_BACK = 33,
		IN_ELASTIC = 34,
		OUT_ELASTIC = 35,
		IN_OUT_ELASTIC = 36,
		OUT_IN_ELASTIC = 37,
		IN_STEP = 38,
		OUT_STEP = 39,
		IN_OUT_STEP = 40,
		OUT_IN_STEP = 41
	}

	/// <summary>The shape family of a curved easing type.</summary>
	public enum SonolusEaseFamily
	{
		QUAD = 0,
		SINE = 1,
		CUBIC = 2,
		QUART = 3,
		QUINT = 4,
		EXPO = 5,
		CIRC = 6,
		BACK = 7,
		ELASTIC = 8,
		STEP = 9
	}

	/// <summary>Where a curved easing type bends: at the start, the end, or both.</summary>
	public enum SonolusEaseMode
	{
		IN = 0,
		OUT = 1,
		IN_OUT = 2,
		OUT_IN = 3
	}

	/// <summary>
	/// The easing curves of the Next SEKAI engine. The curves are the same penner curves the
	/// engine uses, so an event and a note move the same way here as they do in the engine.
	/// Every curve clamps its input to 0..1 and returns a value from 0 to 1, except the back
	/// and elastic curves, which move past that range on purpose.
	/// </summary>
	public static class SonolusEase
	{
		/// <summary>2^-21, the rounding error the in-out step uses around its jump.</summary>
		private const float StepToleranceScale = 1f / 2097152f;

		/// <summary>The family a curved easing type belongs to.</summary>
		public static SonolusEaseFamily Family(SonolusEaseType type)
		{
			return (SonolusEaseFamily)FloorDiv((int)type - (int)SonolusEaseType.IN_QUAD, 4);
		}

		/// <summary>Where a curved easing type bends.</summary>
		public static SonolusEaseMode Mode(SonolusEaseType type)
		{
			return (SonolusEaseMode)PositiveMod((int)type - (int)SonolusEaseType.IN_QUAD, 4);
		}

		/// <summary>True when the type is one of the curved curves.</summary>
		public static bool IsCurved(SonolusEaseType type)
		{
			return SonolusEaseType.IN_QUAD <= type && type <= SonolusEaseType.OUT_IN_ELASTIC;
		}

		/// <summary>True when the type holds one value and then jumps.</summary>
		public static bool IsStep(SonolusEaseType type)
		{
			return type == SonolusEaseType.NONE || type >= SonolusEaseType.IN_STEP;
		}

		/// <summary>True when the type holds its start value until the jump.</summary>
		public static bool IsInStep(SonolusEaseType type)
		{
			return type == SonolusEaseType.NONE || type == SonolusEaseType.IN_STEP;
		}

		/// <summary>The time in the middle of a segment, where an in-out step jumps.</summary>
		public static float InOutStepJumpTime(float tA, float tB)
		{
			return (tA + tB) * 0.5f;
		}

		/// <summary>
		/// The progress of an in-out step at one time. A time within rounding error of the jump
		/// counts as on the jump, unless <paramref name="exact"/> is true.
		/// </summary>
		public static float InOutStepProgress(float t, float tA, float tB, bool rightLimit, bool exact = false)
		{
			float jumpTime = InOutStepJumpTime(tA, tB);
			float tolerance = Math.Min(Math.Max(1f, Math.Abs(jumpTime)) * StepToleranceScale, (tB - tA) / 8f);
			if (exact)
			{
				tolerance = 0f;
			}
			if (rightLimit)
			{
				return t >= jumpTime - tolerance ? 1f : 0f;
			}
			return t > jumpTime + tolerance ? 1f : 0f;
		}

		/// <summary>
		/// The progress of an event at one time, from 0 at <paramref name="tA"/> to 1 at
		/// <paramref name="tB"/>. A segment with no length gives no progress.
		/// </summary>
		public static float EventProgress(SonolusEaseType type, float t, float tA, float tB, bool rightLimit, bool exact = false)
		{
			if (type == SonolusEaseType.IN_OUT_STEP)
			{
				return InOutStepProgress(t, tA, tB, rightLimit, exact);
			}
			float span = tB - tA;
			if (Math.Abs(span) < float.Epsilon)
			{
				return 1f;
			}
			return Evaluate(type, (t - tA) / span);
		}

		/// <summary>An upper bound on how far the curve moves past its end point.</summary>
		public static float Overshoot(SonolusEaseType type)
		{
			if (SonolusEaseType.IN_ELASTIC <= type && type <= SonolusEaseType.OUT_IN_ELASTIC)
			{
				return 0.374f;
			}
			if (SonolusEaseType.IN_BACK <= type && type <= SonolusEaseType.OUT_IN_BACK)
			{
				return 0.101f;
			}
			return 0f;
		}

		/// <summary>The value range an eased segment can reach between <paramref name="a"/> and <paramref name="b"/>.</summary>
		public static void EasedRange(float a, float b, SonolusEaseType type, out float min, out float max)
		{
			float margin = Overshoot(type) * Math.Abs(b - a);
			min = Math.Min(a, b) - margin;
			max = Math.Max(a, b) + margin;
		}

		/// <summary>The easing to use when the two end points swap places.</summary>
		public static SonolusEaseType Complement(SonolusEaseType type)
		{
			if (type == SonolusEaseType.NONE)
			{
				return SonolusEaseType.OUT_STEP;
			}
			if (type >= SonolusEaseType.IN_QUAD)
			{
				SonolusEaseMode mode = Mode(type);
				if (mode == SonolusEaseMode.IN)
				{
					return (SonolusEaseType)((int)type + 1);
				}
				if (mode == SonolusEaseMode.OUT)
				{
					return (SonolusEaseType)((int)type - 1);
				}
			}
			return type;
		}

		/// <summary>The place of <paramref name="x"/> between <paramref name="a"/> and <paramref name="b"/>.</summary>
		public static float SafeUnlerp(float a, float b, float x, float fallback = 0.5f)
		{
			if (Math.Abs(a - b) < 1e-6f)
			{
				return fallback;
			}
			return (x - a) / (b - a);
		}

		/// <summary>The place of <paramref name="x"/> between <paramref name="a"/> and <paramref name="b"/>, kept in 0..1.</summary>
		public static float SafeUnlerpClamped(float a, float b, float x, float fallback = 0.5f)
		{
			if (Math.Abs(a - b) < 1e-6f)
			{
				return fallback;
			}
			return Clamp01((x - a) / (b - a));
		}

		/// <summary>
		/// The progress of one easing type at <paramref name="x"/>. A step type holds its value
		/// and jumps once: 0 then 1 for the in step, 1 for the out step, 0 or 1 at the middle
		/// for the in-out step, and 0.5 for the out-in step. NONE holds 0.
		/// </summary>
		public static float Evaluate(SonolusEaseType type, float x)
		{
			switch (type)
			{
				case SonolusEaseType.LINEAR:
					return Linstep(x);
				case SonolusEaseType.IN_QUAD:
					return InQuad(x);
				case SonolusEaseType.OUT_QUAD:
					return OutQuad(x);
				case SonolusEaseType.IN_OUT_QUAD:
					return InOutQuad(x);
				case SonolusEaseType.OUT_IN_QUAD:
					return OutInQuad(x);
				case SonolusEaseType.IN_SINE:
					return InSine(x);
				case SonolusEaseType.OUT_SINE:
					return OutSine(x);
				case SonolusEaseType.IN_OUT_SINE:
					return InOutSine(x);
				case SonolusEaseType.OUT_IN_SINE:
					return OutInSine(x);
				case SonolusEaseType.IN_CUBIC:
					return InCubic(x);
				case SonolusEaseType.OUT_CUBIC:
					return OutCubic(x);
				case SonolusEaseType.IN_OUT_CUBIC:
					return InOutCubic(x);
				case SonolusEaseType.OUT_IN_CUBIC:
					return OutInCubic(x);
				case SonolusEaseType.IN_QUART:
					return InQuart(x);
				case SonolusEaseType.OUT_QUART:
					return OutQuart(x);
				case SonolusEaseType.IN_OUT_QUART:
					return InOutQuart(x);
				case SonolusEaseType.OUT_IN_QUART:
					return OutInQuart(x);
				case SonolusEaseType.IN_QUINT:
					return InQuint(x);
				case SonolusEaseType.OUT_QUINT:
					return OutQuint(x);
				case SonolusEaseType.IN_OUT_QUINT:
					return InOutQuint(x);
				case SonolusEaseType.OUT_IN_QUINT:
					return OutInQuint(x);
				case SonolusEaseType.IN_EXPO:
					return InExpo(x);
				case SonolusEaseType.OUT_EXPO:
					return OutExpo(x);
				case SonolusEaseType.IN_OUT_EXPO:
					return InOutExpo(x);
				case SonolusEaseType.OUT_IN_EXPO:
					return OutInExpo(x);
				case SonolusEaseType.IN_CIRC:
					return InCirc(x);
				case SonolusEaseType.OUT_CIRC:
					return OutCirc(x);
				case SonolusEaseType.IN_OUT_CIRC:
					return InOutCirc(x);
				case SonolusEaseType.OUT_IN_CIRC:
					return OutInCirc(x);
				case SonolusEaseType.IN_BACK:
					return InBack(x);
				case SonolusEaseType.OUT_BACK:
					return OutBack(x);
				case SonolusEaseType.IN_OUT_BACK:
					return InOutBack(x);
				case SonolusEaseType.OUT_IN_BACK:
					return OutInBack(x);
				case SonolusEaseType.IN_ELASTIC:
					return InElastic(x);
				case SonolusEaseType.OUT_ELASTIC:
					return OutElastic(x);
				case SonolusEaseType.IN_OUT_ELASTIC:
					return InOutElastic(x);
				case SonolusEaseType.OUT_IN_ELASTIC:
					return OutInElastic(x);
				default:
					// The step types keep their held value at 0 and 1.
					if (x < 0f)
					{
						return 0f;
					}
					if (x > 1f)
					{
						return 1f;
					}
					if (type == SonolusEaseType.OUT_STEP)
					{
						return 1f;
					}
					if (type == SonolusEaseType.IN_OUT_STEP)
					{
						return x < 0.5f ? 0f : 1f;
					}
					if (type == SonolusEaseType.OUT_IN_STEP)
					{
						return 0.5f;
					}
					return 0f;
			}
		}

		/// <summary>A straight line from 0 to 1.</summary>
		private static float Linstep(float x)
		{
			return Clamp01(x);
		}

		private static float InQuad(float x)
		{
			x = Clamp01(x);
			return x * x;
		}

		private static float OutQuad(float x)
		{
			x = Clamp01(x);
			float t = 1f - x;
			return 1f - t * t;
		}

		private static float InOutQuad(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				return 2f * x * x;
			}
			float t = -2f * x + 2f;
			return 1f - t * t * 0.5f;
		}

		private static float OutInQuad(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float t = 1f - 2f * x;
				return (1f - t * t) * 0.5f;
			}
			float u = 2f * x - 1f;
			return u * u * 0.5f + 0.5f;
		}

		private static float InSine(float x)
		{
			x = Clamp01(x);
			return 1f - (float)Math.Cos(x * Math.PI * 0.5);
		}

		private static float OutSine(float x)
		{
			x = Clamp01(x);
			return (float)Math.Sin(x * Math.PI * 0.5);
		}

		private static float InOutSine(float x)
		{
			x = Clamp01(x);
			return (float)(-(Math.Cos(Math.PI * x) - 1.0) * 0.5);
		}

		private static float OutInSine(float x)
		{
			x = Clamp01(x);
			float value = (float)Math.Sin(Math.PI * x) * 0.5f;
			if (x < 0.5f)
			{
				return value;
			}
			return 1f - value;
		}

		private static float InCubic(float x)
		{
			x = Clamp01(x);
			return x * x * x;
		}

		private static float OutCubic(float x)
		{
			x = Clamp01(x);
			float t = 1f - x;
			return 1f - t * t * t;
		}

		private static float InOutCubic(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				return 4f * x * x * x;
			}
			float t = -2f * x + 2f;
			return 1f - t * t * t * 0.5f;
		}

		private static float OutInCubic(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float t = 1f - 2f * x;
				return (1f - t * t * t) * 0.5f;
			}
			float u = 2f * x - 1f;
			return u * u * u * 0.5f + 0.5f;
		}

		private static float InQuart(float x)
		{
			x = Clamp01(x);
			float x2 = x * x;
			return x2 * x2;
		}

		private static float OutQuart(float x)
		{
			x = Clamp01(x);
			float t = 1f - x;
			float t2 = t * t;
			return 1f - t2 * t2;
		}

		private static float InOutQuart(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float x2 = x * x;
				return 8f * x2 * x2;
			}
			float t = -2f * x + 2f;
			float t2 = t * t;
			return 1f - t2 * t2 * 0.5f;
		}

		private static float OutInQuart(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float t = 1f - 2f * x;
				float t2 = t * t;
				return (1f - t2 * t2) * 0.5f;
			}
			float u = 2f * x - 1f;
			float u2 = u * u;
			return u2 * u2 * 0.5f + 0.5f;
		}

		private static float InQuint(float x)
		{
			x = Clamp01(x);
			float x2 = x * x;
			return x2 * x2 * x;
		}

		private static float OutQuint(float x)
		{
			x = Clamp01(x);
			float t = 1f - x;
			float t2 = t * t;
			return 1f - t2 * t2 * t;
		}

		private static float InOutQuint(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float x2 = x * x;
				return 16f * x2 * x2 * x;
			}
			float t = -2f * x + 2f;
			float t2 = t * t;
			return 1f - t2 * t2 * t * 0.5f;
		}

		private static float OutInQuint(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float t = 1f - 2f * x;
				float t2 = t * t;
				return (1f - t2 * t2 * t) * 0.5f;
			}
			float u = 2f * x - 1f;
			float u2 = u * u;
			return u2 * u2 * u * 0.5f + 0.5f;
		}

		private static float InExpo(float x)
		{
			x = Clamp01(x);
			if (x <= 0f)
			{
				return 0f;
			}
			return (float)Math.Pow(2.0, 10.0 * x - 10.0);
		}

		private static float OutExpo(float x)
		{
			x = Clamp01(x);
			if (x >= 1f)
			{
				return 1f;
			}
			return 1f - (float)Math.Pow(2.0, -10.0 * x);
		}

		private static float InOutExpo(float x)
		{
			x = Clamp01(x);
			if (x <= 0f || x >= 1f)
			{
				return x;
			}
			if (x < 0.5f)
			{
				return (float)Math.Pow(2.0, 20.0 * x - 10.0) * 0.5f;
			}
			return (2f - (float)Math.Pow(2.0, -20.0 * x + 10.0)) * 0.5f;
		}

		private static float OutInExpo(float x)
		{
			x = Clamp01(x);
			if (x <= 0f || x >= 1f)
			{
				return x;
			}
			if (x < 0.5f)
			{
				return (1f - (float)Math.Pow(2.0, -20.0 * x)) * 0.5f;
			}
			return (float)Math.Pow(2.0, 20.0 * x - 20.0) * 0.5f + 0.5f;
		}

		private static float InCirc(float x)
		{
			x = Clamp01(x);
			return 1f - (float)Math.Sqrt(1.0 - x * x);
		}

		private static float OutCirc(float x)
		{
			x = Clamp01(x);
			float t = x - 1f;
			return (float)Math.Sqrt(1.0 - t * t);
		}

		private static float InOutCirc(float x)
		{
			x = Clamp01(x);
			if (x < 0.5f)
			{
				float t = 2f * x;
				return (1f - (float)Math.Sqrt(1.0 - t * t)) * 0.5f;
			}
			float u = 2f * x - 2f;
			return ((float)Math.Sqrt(1.0 - u * u) + 1f) * 0.5f;
		}

		private static float OutInCirc(float x)
		{
			x = Clamp01(x);
			float t = 2f * x - 1f;
			if (x < 0.5f)
			{
				return (float)Math.Sqrt(1.0 - t * t) * 0.5f;
			}
			return (1f - (float)Math.Sqrt(1.0 - t * t)) * 0.5f + 0.5f;
		}

		private static float InBack(float x)
		{
			x = Clamp01(x);
			const float c1 = 1.70158f;
			const float c3 = c1 + 1f;
			return c3 * x * x * x - c1 * x * x;
		}

		private static float OutBack(float x)
		{
			x = Clamp01(x);
			const float c1 = 1.70158f;
			const float c3 = c1 + 1f;
			float t = x - 1f;
			return 1f + c3 * t * t * t + c1 * t * t;
		}

		private static float InOutBack(float x)
		{
			x = Clamp01(x);
			const float c1 = 1.70158f;
			const float c2 = c1 * 1.525f;
			if (x < 0.5f)
			{
				float t = 2f * x;
				return t * t * ((c2 + 1f) * 2f * x - c2) * 0.5f;
			}
			float u = 2f * x - 2f;
			return (u * u * ((c2 + 1f) * u + c2) + 2f) * 0.5f;
		}

		private static float OutInBack(float x)
		{
			x = Clamp01(x);
			const float c1 = 1.70158f;
			const float c3 = c1 + 1f;
			float t = 2f * x - 1f;
			if (x < 0.5f)
			{
				return (1f + c3 * t * t * t + c1 * t * t) * 0.5f;
			}
			return (c3 * t * t * t - c1 * t * t) * 0.5f + 0.5f;
		}

		private static float InElastic(float x)
		{
			x = Clamp01(x);
			if (x <= 0f || x >= 1f)
			{
				return x;
			}
			double c4 = 2.0 * Math.PI / 3.0;
			return -(float)Math.Pow(2.0, 10.0 * x - 10.0) * (float)Math.Sin((x * 10.0 - 10.75) * c4);
		}

		private static float OutElastic(float x)
		{
			x = Clamp01(x);
			if (x <= 0f || x >= 1f)
			{
				return x;
			}
			double c4 = 2.0 * Math.PI / 3.0;
			return (float)Math.Pow(2.0, -10.0 * x) * (float)Math.Sin((x * 10.0 - 0.75) * c4) + 1f;
		}

		private static float InOutElastic(float x)
		{
			x = Clamp01(x);
			if (x <= 0f || x >= 1f)
			{
				return x;
			}
			double c5 = 2.0 * Math.PI / 4.5;
			if (x < 0.5f)
			{
				return -(float)Math.Pow(2.0, 20.0 * x - 10.0) * (float)Math.Sin((20.0 * x - 11.125) * c5) * 0.5f;
			}
			return (float)Math.Pow(2.0, -20.0 * x + 10.0) * (float)Math.Sin((20.0 * x - 11.125) * c5) * 0.5f + 1f;
		}

		private static float OutInElastic(float x)
		{
			x = Clamp01(x);
			double c4 = 2.0 * Math.PI / 3.0;
			if (x < 0.5f)
			{
				if (x <= 0f)
				{
					return 0f;
				}
				return (float)Math.Pow(2.0, -20.0 * x) * (float)Math.Sin((20.0 * x - 0.75) * c4) * 0.5f + 0.5f;
			}
			if (x >= 1f)
			{
				return 1f;
			}
			return -(float)Math.Pow(2.0, 10.0 * (2.0 * x - 1.0) - 10.0) * (float)Math.Sin((20.0 * x - 20.75) * c4) * 0.5f + 0.5f;
		}

		private static float Clamp01(float x)
		{
			if (x < 0f)
			{
				return 0f;
			}
			return x > 1f ? 1f : x;
		}

		/// <summary>Integer division that rounds toward minus infinity, as the engine does.</summary>
		private static int FloorDiv(int left, int right)
		{
			int quotient = left / right;
			if ((left % right != 0) && ((left < 0) != (right < 0)))
			{
				quotient--;
			}
			return quotient;
		}

		/// <summary>Remainder that stays positive, as the engine does.</summary>
		private static int PositiveMod(int left, int right)
		{
			int remainder = left % right;
			return remainder < 0 ? remainder + right : remainder;
		}
	}
}

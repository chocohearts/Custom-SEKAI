using UnityEngine;

namespace Sekai.Live
{
	/// <summary>
	/// The Next SEKAI note styles. A chart can give a note a colour, and the note keeps its shape
	/// and its brightness while the colour replaces the colour of the skin sprite.
	/// </summary>
	public static class LiveNoteStyle
	{
		public const int Default = 0;

		public const int Neutral = 1;

		public const int Red = 2;

		public const int Green = 3;

		public const int Blue = 4;

		public const int Yellow = 5;

		public const int Purple = 6;

		public const int Cyan = 7;

		public const int Black = 8;

		private static readonly Color[] Colors =
		{
			Color.white,
			new Color(0.95f, 0.95f, 0.95f, 1f),
			new Color(0.95f, 0.30f, 0.32f, 1f),
			new Color(0.30f, 0.85f, 0.38f, 1f),
			new Color(0.32f, 0.55f, 0.95f, 1f),
			new Color(0.98f, 0.82f, 0.30f, 1f),
			new Color(0.66f, 0.42f, 0.95f, 1f),
			new Color(0.30f, 0.85f, 0.88f, 1f),
			new Color(0.16f, 0.16f, 0.20f, 1f)
		};

		public static bool IsStyled(int style)
		{
			return style > Default && style < Colors.Length;
		}

		public static Color GetColor(int style)
		{
			return IsStyled(style) ? Colors[style] : Color.white;
		}
	}
}

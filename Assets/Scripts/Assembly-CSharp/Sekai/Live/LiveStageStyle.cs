using System;
using System.Collections.Generic;
using Sekai.CustomMusicScoreManager.Sonolus;
using UnityEngine;

namespace Sekai.Live
{
	/// <summary>
	/// One stage style move: the lane colour and the lane and judge line visibility of a dynamic
	/// stage. A style stays until the next style, and the curve of the move shapes the change.
	/// </summary>
	[Serializable]
	public class LiveStageStyleEvent
	{
		public float time;

		/// <summary>The lane colour, as a Next SEKAI note style. 0 keeps the stage colour.</summary>
		public int laneColor;

		/// <summary>Visibility of the lane background, from 0 to 1.</summary>
		public float laneAlpha = 1f;

		/// <summary>Visibility of the judge line, from 0 to 1.</summary>
		public float judgeLineAlpha = 1f;

		/// <summary>Visibility of the lane dividers, from 0 to 1.</summary>
		public float divisionLineAlpha = 1f;

		/// <summary>Visibility of the notes on this stage, from 0 to 1.</summary>
		public float noteAlpha = 1f;

		/// <summary>The curve from this move to the next one, as a Sonolus ease index.</summary>
		public int ease = 1;

		/// <summary>Colour of the judge line. JudgeLineColor: 0 is neutral, 7 is black.</summary>
		public int judgeLineColor;

		/// <summary>How the judge line is drawn. 0 is the normal line, 1 is a single line.</summary>
		public int judgeLineStyle;

		/// <summary>Border style of the left stage edge. 0 default, 1 light, 2 off, 3 medium.</summary>
		public int leftBorderStyle;

		/// <summary>Border style of the right stage edge.</summary>
		public int rightBorderStyle;

		/// <summary>True when the lane art hides and only the judge line stays.</summary>
		public int fullWidth;
	}

	/// <summary>
	/// One stage pivot move: the lane numbering of the stage and the height of its judge line.
	/// A pivot stays until the next pivot, and the curve of the move shapes the change.
	/// </summary>
	[Serializable]
	public class LiveStagePivotEvent
	{
		public float time;

		/// <summary>Lane that counts as lane 0 of the stage.</summary>
		public float lane;

		/// <summary>The number of lanes between lane dividers.</summary>
		public float divisionSize = 1f;

		/// <summary>0 puts divisions on whole lanes, 1 puts them between lanes.</summary>
		public int divisionParity;

		/// <summary>Height of the judge line, as a fraction of the note travel.</summary>
		public float yOffset;

		/// <summary>The curve from this move to the next one, as a Sonolus ease index.</summary>
		public int ease = 1;
	}

	/// <summary>
	/// The time window in which the chart draws its dynamic stage. A chart with no window
	/// header keeps its stage for the whole chart, the way a plain stage does.
	/// </summary>
	[Serializable]
	public class LiveStageWindow
	{
		public int fromStart;

		public int untilEnd;

		public int hasMask;

		public float firstMaskTime;

		public float lastMaskTime;
	}

	/// <summary>
	/// One stage mask move: the stage shows only the lanes inside the mask, so the rest of the
	/// stage disappears.
	/// </summary>
	[Serializable]
	public class LiveStageMaskEvent
	{
		public float time;

		/// <summary>Centre of the shown band, in stage lanes. 0 is the stage centre.</summary>
		public float lane;

		/// <summary>Half width of the shown band, in lanes.</summary>
		public float size = 6f;

		/// <summary>True when notes outside the band are hidden too.</summary>
		public int maskNotes;

		/// <summary>The curve from this move to the next one, as a Sonolus ease index.</summary>
		public int ease = 1;
	}

	/// <summary>
	/// The stage style and stage mask tracks of a Next SEKAI chart. Both tracks move with the
	/// curve stored on each move, the same way the camera and the stage moves do.
	/// </summary>
	public static class LiveStageStyleTimeline
	{
		/// <summary>The lane of the stage centre, where a mask lane of 0 sits.</summary>
		public const float StageCentreLane = 5.5f;

		/// <summary>The number of lanes a full stage shows.</summary>
		public const float StageLaneCount = 12f;

		private static List<LiveStageStyleEvent> styles;

		private static List<LiveStageMaskEvent> masks;

		private static List<LiveStagePivotEvent> pivots;

		/// <summary>True when the chart changes the stage style.</summary>
		public static bool HasStyle { get; private set; }

		/// <summary>True when the chart hides part of the stage.</summary>
		public static bool HasMask { get; private set; }

		public static int LaneColor { get; private set; }

		public static float LaneAlpha { get; private set; } = 1f;

		public static float JudgeLineAlpha { get; private set; } = 1f;

		public static float DivisionLineAlpha { get; private set; } = 1f;

		public static float NoteAlpha { get; private set; } = 1f;

		/// <summary>Colour of the judge line. 0 is neutral, 7 is black.</summary>
		public static int JudgeLineColor { get; private set; }

		/// <summary>0 is the normal judge line, 1 is a single line.</summary>
		public static int JudgeLineStyle { get; private set; }

		/// <summary>0 default, 1 light, 2 off, 3 medium.</summary>
		public static int LeftBorderStyle { get; private set; }

		/// <summary>0 default, 1 light, 2 off, 3 medium.</summary>
		public static int RightBorderStyle { get; private set; }

		/// <summary>True when the lane art hides and only the judge line stays.</summary>
		public static bool FullWidth { get; private set; }

		/// <summary>True when the chart moves the stage pivot.</summary>
		public static bool HasPivot { get; private set; }

		/// <summary>Lane that counts as lane 0 of the stage.</summary>
		public static float PivotLane { get; private set; }

		/// <summary>Height of the judge line, as a fraction of the note travel.</summary>
		public static float PivotYOffset { get; private set; }

		/// <summary>The number of lanes between lane dividers.</summary>
		public static float DivisionSize { get; private set; } = 1f;

		/// <summary>0 puts divisions on whole lanes, 1 puts them between lanes.</summary>
		public static int DivisionParity { get; private set; }

		/// <summary>
		/// The stage-space offset of the pivot, in live units. The notes and the lane dividers
		/// move with it, so a chart keeps its note lanes about the stage pivot.
		/// </summary>
		public static Vector2 PivotWorldOffset
		{
			get
			{
				float travel = 8.42f;
				if (LiveConfig.JudgmentPositions != null && LiveConfig.JudgmentPositions.Length > 0)
				{
					travel = LiveConfig.SpawnPosition.y - LiveConfig.JudgmentPositions[0].y;
				}
				return new Vector2(PivotLane * LiveConfig.widthX, PivotYOffset * travel);
			}
		}

		public static bool MaskNotes { get; private set; }

		/// <summary>True when the chart gives the stage a draw window.</summary>
		public static bool HasWindow { get; private set; }

		/// <summary>First time the stage draws, as chart seconds.</summary>
		public static float WindowStart { get; private set; } = float.NegativeInfinity;

		/// <summary>Last time the stage draws, as chart seconds.</summary>
		public static float WindowEnd { get; private set; } = float.PositiveInfinity;

		/// <summary>Left edge of the shown band, as a lane index from 0 to 12.</summary>
		public static float MaskLeftLane { get; private set; }

		/// <summary>Right edge of the shown band, as a lane index from 0 to 12.</summary>
		public static float MaskRightLane { get; private set; } = StageLaneCount;

		public static void SetStyles(List<LiveStageStyleEvent> source)
		{
			styles = source;
			HasStyle = source != null && source.Count > 0;
			if (!HasStyle)
			{
				LaneColor = 0;
				LaneAlpha = 1f;
				JudgeLineAlpha = 1f;
				DivisionLineAlpha = 1f;
				NoteAlpha = 1f;
				JudgeLineColor = 0;
				JudgeLineStyle = 0;
				LeftBorderStyle = 0;
				RightBorderStyle = 0;
				FullWidth = false;
			}
		}

		public static void SetMasks(List<LiveStageMaskEvent> source)
		{
			masks = source;
			HasMask = source != null && source.Count > 0;
			if (!HasMask)
			{
				MaskNotes = false;
				MaskLeftLane = 0f;
				MaskRightLane = StageLaneCount;
			}
		}

		/// <summary>Arms the stage pivot track. An empty list leaves the pivot still.</summary>
		public static void SetPivots(List<LiveStagePivotEvent> source)
		{
			pivots = source;
			HasPivot = source != null && source.Count > 0;
			if (!HasPivot)
			{
				PivotLane = 0f;
				PivotYOffset = 0f;
				DivisionSize = 1f;
				DivisionParity = 0;
			}
		}

		/// <summary>Arms the stage draw window, or clears it when null.</summary>
		public static void SetWindow(LiveStageWindow window)
		{
			HasWindow = window != null;
			if (!HasWindow)
			{
				WindowStart = float.NegativeInfinity;
				WindowEnd = float.PositiveInfinity;
				return;
			}

			WindowStart = window.fromStart != 0
				? float.NegativeInfinity
				: (window.hasMask != 0 ? window.firstMaskTime : float.PositiveInfinity);
			WindowEnd = window.untilEnd != 0
				? float.PositiveInfinity
				: (window.hasMask != 0 ? window.lastMaskTime : float.NegativeInfinity);
		}

		/// <summary>True when the stage draws at the given chart time.</summary>
		public static bool IsStageVisible(float time)
		{
			return time >= WindowStart && time <= WindowEnd;
		}

		public static void Evaluate(float time)
		{
			EvaluateStyle(time);
			EvaluateMask(time);
			EvaluatePivot(time);
		}

		private static void EvaluateStyle(float time)
		{
			if (styles == null || styles.Count == 0)
			{
				return;
			}

			FindPair(styles, time, move => move.time, out LiveStageStyleEvent left, out LiveStageStyleEvent right);
			if (left == null)
			{
				left = styles[0];
			}
			if (right == null || right == left)
			{
				right = left;
			}

			float t = Progress(left.ease, time, left.time, right.time);
			LaneColor = left.laneColor;
			LaneAlpha = Mathf.Clamp01(Mathf.Lerp(left.laneAlpha, right.laneAlpha, t));
			JudgeLineAlpha = Mathf.Clamp01(Mathf.Lerp(left.judgeLineAlpha, right.judgeLineAlpha, t));
			DivisionLineAlpha = Mathf.Clamp01(Mathf.Lerp(left.divisionLineAlpha, right.divisionLineAlpha, t));
			NoteAlpha = Mathf.Clamp01(Mathf.Lerp(left.noteAlpha, right.noteAlpha, t));
			LiveStageStyleEvent shown = t < 0.5f ? left : right;
			JudgeLineColor = shown.judgeLineColor;
			JudgeLineStyle = shown.judgeLineStyle;
			LeftBorderStyle = shown.leftBorderStyle;
			RightBorderStyle = shown.rightBorderStyle;
			FullWidth = Mathf.Lerp(left.fullWidth, right.fullWidth, t) >= 0.5f;
		}

		private static void EvaluatePivot(float time)
		{
			if (pivots == null || pivots.Count == 0)
			{
				return;
			}

			FindPair(pivots, time, move => move.time, out LiveStagePivotEvent left, out LiveStagePivotEvent right);
			if (left == null)
			{
				left = pivots[0];
			}
			if (right == null || right == left)
			{
				right = left;
			}

			float t = Progress(left.ease, time, left.time, right.time);
			PivotLane = Mathf.Lerp(left.lane, right.lane, t);
			PivotYOffset = Mathf.Lerp(left.yOffset, right.yOffset, t);
			DivisionSize = Mathf.Max(0.01f, Mathf.Lerp(left.divisionSize, right.divisionSize, t));
			DivisionParity = t < 0.5f ? left.divisionParity : right.divisionParity;
		}

		private static void EvaluateMask(float time)
		{
			if (masks == null || masks.Count == 0)
			{
				return;
			}

			FindPair(masks, time, move => move.time, out LiveStageMaskEvent left, out LiveStageMaskEvent right);
			if (left == null)
			{
				left = masks[0];
			}
			if (right == null || right == left)
			{
				right = left;
			}

			float t = Progress(left.ease, time, left.time, right.time);
			float lane = Mathf.Lerp(left.lane, right.lane, t);
			float size = Mathf.Lerp(left.size, right.size, t);
			MaskNotes = left.maskNotes != 0;
			MaskLeftLane = Mathf.Clamp(StageCentreLane + lane - size, 0f, StageLaneCount);
			MaskRightLane = Mathf.Clamp(StageCentreLane + lane + size, 0f, StageLaneCount);
		}

		/// <summary>True when the given lane sits inside the shown band.</summary>
		public static bool IsLaneVisible(float lane)
		{
			if (!HasMask)
			{
				return true;
			}
			return lane + 0.5f > MaskLeftLane && lane + 0.5f <= MaskRightLane;
		}

		private static float Progress(int ease, float time, float from, float to)
		{
			if (to - from <= 0.0001f)
			{
				return 1f;
			}
			int clamped = ease < 0 || ease > 41 ? 0 : ease;
			return SonolusEase.EventProgress((SonolusEaseType)clamped, time, from, to, false);
		}

		private static void FindPair<T>(List<T> moves, float time, Func<T, float> timeOf, out T left, out T right) where T : class
		{
			left = null;
			right = null;
			foreach (T move in moves)
			{
				if (move == null)
				{
					continue;
				}
				if (timeOf(move) <= time)
				{
					left = move;
					continue;
				}
				right = move;
				break;
			}
			if (right == null)
			{
				right = left;
			}
		}
	}
}

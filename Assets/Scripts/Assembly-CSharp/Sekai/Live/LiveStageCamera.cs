using System;
using System.Collections.Generic;
using Sekai.CustomMusicScoreManager.Sonolus;
using UnityEngine;

namespace Sekai.Live
{
	/// <summary>
	/// One Next SEKAI camera move. The camera pans, zooms, rotates and tilts the stage; the notes
	/// keep their lanes, so the stage moves under the fingers.
	/// </summary>
	[Serializable]
	public class LiveStageCameraEvent
	{
		public float time;

		public float lane;

		public float size = 6f;

		public float zoom = 1f;

		public float rotate;

		public float tilt = 1f;

		/// <summary>The lane that the zoom focuses on, relative to the camera lane.</summary>
		public float zoomTargetLane;

		/// <summary>The height that the zoom focuses on, as a fraction of the note travel.</summary>
		public float zoomTargetY;

		/// <summary>0 keeps the focus on the judge line, 1 puts it at the screen centre.</summary>
		public int zoomVerticalAlign;

		/// <summary>
		/// The curve from this move to the next one, as a Sonolus ease index. The engine reads 0
		/// as a step, so the value holds until the next move.
		/// </summary>
		public int ease = 1;
	}

	/// <summary>
	/// One move of a dynamic stage. The stage turns, moves in lane widths and rises. The camera
	/// tilt shapes the rise, so a flat stage lifts less than a tilted one.
	/// </summary>
	[Serializable]
	public class LiveStageTransformEvent
	{
		public float time;

		/// <summary>Turn of the stage in degrees.</summary>
		public float rotate;

		/// <summary>Side move of the stage in lane widths.</summary>
		public float xLaneTranslate;

		/// <summary>Depth move of the stage in lane widths.</summary>
		public float yLaneTranslate;

		/// <summary>Rise of the stage in lane widths.</summary>
		public float elevation;

		/// <summary>0 counts from the stage point, 1 from the stage centre.</summary>
		public int anchor;

		/// <summary>0 is the stage mask center, 1 the stage center, 2 the screen center, 3 the vanishing point.</summary>
		public int rotationCenter;

		public float rotationCenterXOffset;

		public float rotationCenterYOffset;

		/// <summary>The curve from this move to the next one, as a Sonolus ease index.</summary>
		public int ease = 1;
	}

	/// <summary>
	/// The current Next SEKAI camera and dynamic stage state, shared by the stage view and the
	/// input mapping. The camera mapping is a 2D affine about the judge line, which is the closest
	/// a fixed 12-lane stage can get to the 3D camera of the engine. The stage mapping adds the
	/// turn, the move and the rise of a dynamic stage.
	/// </summary>
	public static class LiveStageCameraTimeline
	{
		/// <summary>Half-width of the full stage, in lanes.</summary>
		public const float StageHalfWidth = 6f;

		/// <summary>Default stage tilt, where the stage keeps its normal perspective.</summary>
		public const float DefaultTilt = 1f;

		/// <summary>Judge line centre in live space: the point the camera moves about.</summary>
		public static readonly Vector2 Pivot = new Vector2(0f, -2.96f);

		private static LiveStageCameraEvent current = new LiveStageCameraEvent();

		private static List<LiveStageCameraEvent> events;

		private static LiveStageTransformEvent stageCurrent = new LiveStageTransformEvent();

		private static List<LiveStageTransformEvent> stageEvents;

		// The engine stage math, which turns the camera and the stage moves into one mapping.
		private static readonly SonolusStageTimeline stageTimeline = new SonolusStageTimeline();

		public static bool IsActive { get; private set; }

		/// <summary>True when the chart moves a dynamic stage.</summary>
		public static bool HasStage { get; private set; }

		/// <summary>True when the chart moves the camera or a dynamic stage.</summary>
		public static bool HasAny => IsActive || HasStage;

		public static float Lane => current.lane;

		public static float PanX => -current.lane * LiveConfig.widthX;

		public static float Scale => Mathf.Clamp(StageHalfWidth / Mathf.Max(0.5f, current.size) * Mathf.Max(0.1f, current.zoom), 0.25f, 4f);

		/// <summary>
		/// How much the stage shrinks from top to bottom. A tilt of 1 keeps the normal view and a
		/// tilt of 0 lays the stage flat, which a small floor keeps drawable.
		/// </summary>
		public static float VerticalScale => Mathf.Clamp(current.tilt, 0.05f, 1f);

		public static float RotateDegrees => current.rotate;

		/// <summary>Height of the note travel, from the spawn point to the judge line.</summary>
		public static float TravelHeight => LiveConfig.SpawnPosition.y - Pivot.y;

		/// <summary>
		/// The point the zoom keeps in place. The engine reads the focus lane relative to the
		/// camera lane and the focus height along the approach, so a zoom can frame any part of
		/// the stage instead of the judge line centre.
		/// </summary>
		public static Vector2 FocusPoint => new Vector2(
			Mathf.Clamp(current.zoomTargetLane, -12f, 12f) * LiveConfig.widthX,
			Pivot.y + Mathf.Clamp(current.zoomTargetY, -4f, 4f) * TravelHeight);

		/// <summary>Side move of the dynamic stage in live units, from the engine stage mapping.</summary>
		public static float StageOffsetX => Mathf.Clamp(stageCurrent.xLaneTranslate, -4f, 4f) * LiveConfig.widthX;

		/// <summary>Up move of the dynamic stage in live units, from the engine stage mapping.</summary>
		public static float StageOffsetY => Mathf.Clamp(stageCurrent.yLaneTranslate, -4f, 4f) * LiveConfig.widthX;

		public static float StageRotateDegrees => stageCurrent.rotate;

		/// <summary>
		/// The point the dynamic stage turns about, in live space. The engine turns a stage about
		/// lane 0 at the judge line, and the mapping already folds the chosen rotation centre and
		/// its offsets into the move, so the live stage turns at the same point.
		/// </summary>
		public static Vector2 StagePivot => Pivot;

		public static void Set(List<LiveStageCameraEvent> source)
		{
			events = source;
			IsActive = source != null && source.Count > 0;
			if (!IsActive)
			{
				current = new LiveStageCameraEvent();
			}
		}

		/// <summary>Arms the dynamic stage track. An empty list leaves the stage still.</summary>
		public static void SetStage(List<LiveStageTransformEvent> source)
		{
			stageEvents = source;
			HasStage = source != null && source.Count > 0;
			stageTimeline.SetTransforms(HasStage ? ToKeys(source) : null);
			if (!HasStage)
			{
				stageCurrent = new LiveStageTransformEvent();
			}
		}

		public static void Evaluate(float time)
		{
			EvaluateCamera(time);
			EvaluateStage(time);
		}

		private static void EvaluateCamera(float time)
		{
			if (events == null || events.Count == 0)
			{
				current = new LiveStageCameraEvent();
				return;
			}

			LiveStageCameraEvent left = events[0];
			LiveStageCameraEvent right = events[0];
			for (int i = 0; i < events.Count; i++)
			{
				LiveStageCameraEvent candidate = events[i];
				if (candidate == null)
				{
					continue;
				}
				if (candidate.time <= time)
				{
					left = candidate;
					right = candidate;
					continue;
				}
				right = candidate;
				break;
			}

			// The engine blends a move with the curve stored on it, so a step move holds its
			// value until the next move and a curved move eases into it.
			float span = right.time - left.time;
			float t = span > 0.0001f
				? SonolusEase.EventProgress((SonolusEaseType)ClampEase(left.ease), time, left.time, right.time, false)
				: 1f;
			current = new LiveStageCameraEvent
			{
				time = time,
				lane = Mathf.Lerp(left.lane, right.lane, t),
				size = Mathf.Lerp(left.size, right.size, t),
				zoom = Mathf.Lerp(left.zoom, right.zoom, t),
				rotate = Mathf.Lerp(left.rotate, right.rotate, t),
				tilt = Mathf.Lerp(left.tilt, right.tilt, t),
				zoomTargetLane = Mathf.Lerp(left.zoomTargetLane, right.zoomTargetLane, t),
				zoomTargetY = Mathf.Lerp(left.zoomTargetY, right.zoomTargetY, t),
				zoomVerticalAlign = t < 0.5f ? left.zoomVerticalAlign : right.zoomVerticalAlign,
				ease = left.ease
			};
		}

		/// <summary>
		/// Evaluates the stage moves with the engine math. The camera tilt, the zoom and the
		/// rotation centre shape the result, so a stage on a flat camera lifts less than a stage
		/// on a tilted one.
		/// </summary>
		private static void EvaluateStage(float time)
		{
			if (stageEvents == null || stageEvents.Count == 0)
			{
				stageCurrent = new LiveStageTransformEvent();
				return;
			}

			SonolusCameraState cameraState = new SonolusCameraState
			{
				Lane = current.lane,
				Size = current.size,
				Zoom = current.zoom,
				ZoomTargetLane = 0f,
				ZoomTargetY = 0f,
				ZoomVerticalAlign = 0,
				Rotate = current.rotate * Mathf.Deg2Rad,
				StageTilt = current.tilt
			};
			SonolusLayoutTransform layout = stageTimeline.BuildCameraLayout(cameraState);
			SonolusStageTransform transform = stageTimeline.EvaluateStageTransform(layout, time, out float elevation);
			SonolusStageScreenTransform screen = transform.ToScreenTransform();
			float scale = Mathf.Max(0.0001f, Mathf.Abs(layout.WScale));

			// The mapping mixes lane terms and screen terms, both scaled by the lane width, so a
			// divide by that width reads the move back in lane units.
			stageCurrent = new LiveStageTransformEvent
			{
				time = time,
				rotate = transform.Sr * Mathf.Rad2Deg,
				xLaneTranslate = screen.A02 / scale,
				yLaneTranslate = screen.A12 / scale,
				elevation = elevation,
				ease = 1
			};
		}

		private static List<SonolusStageTransformKey> ToKeys(List<LiveStageTransformEvent> source)
		{
			List<SonolusStageTransformKey> keys = new List<SonolusStageTransformKey>(source.Count);
			foreach (LiveStageTransformEvent move in source)
			{
				if (move == null)
				{
					continue;
				}
				keys.Add(new SonolusStageTransformKey
				{
					Time = move.time,
					Rotate = move.rotate * Mathf.Deg2Rad,
					XLaneTranslate = move.xLaneTranslate,
					YLaneTranslate = move.yLaneTranslate,
					Elevation = move.elevation,
					Anchor = move.anchor == 1 ? SonolusStageTransformAnchor.Center : SonolusStageTransformAnchor.Default,
					RotationCenter = move.rotationCenter >= 1 && move.rotationCenter <= 3
						? (SonolusStageRotationCenter)move.rotationCenter
						: SonolusStageRotationCenter.MaskCenter,
					RotationCenterXOffset = move.rotationCenterXOffset,
					RotationCenterYOffset = move.rotationCenterYOffset,
					Ease = (SonolusEaseType)ClampEase(move.ease)
				});
			}
			return keys;
		}

		/// <summary>Maps a live-space point to the screen-space point the camera shows.</summary>
		public static Vector2 ToViewSpace(Vector2 stagePosition)
		{
			Vector2 view = stagePosition;
			if (IsActive)
			{
				Vector2 focus = FocusPoint;
				Vector2 anchor = ZoomAnchor(focus);
				Vector2 delta = stagePosition - focus;
				delta = new Vector2(delta.x * Scale, delta.y * Scale * VerticalScale);
				delta = Rotate(delta, -RotateDegrees);
				view = anchor + delta;
			}
			return ApplyStage(view);
		}

		/// <summary>Maps a screen-space point back to live space, so a touch keeps its lane.</summary>
		public static Vector2 ToStageSpace(Vector2 viewPosition)
		{
			Vector2 stage = UnapplyStage(viewPosition);
			if (!IsActive)
			{
				return stage;
			}

			Vector2 focus = FocusPoint;
			Vector2 anchor = ZoomAnchor(focus);
			Vector2 delta = stage - anchor;
			delta = Rotate(delta, RotateDegrees);
			delta = new Vector2(delta.x / Scale, delta.y / (Scale * VerticalScale));
			return focus + delta;
		}

		/// <summary>
		/// The screen point that the zoom keeps in place. A normal zoom keeps the focus where
		/// it was; a centre zoom lifts it to the middle of the screen, the way the engine does.
		/// </summary>
		private static Vector2 ZoomAnchor(Vector2 focus)
		{
			Vector2 delta = focus - Pivot;
			delta = new Vector2(delta.x * Scale, delta.y * Scale * VerticalScale);
			delta = Rotate(delta, -RotateDegrees);
			Vector2 anchor = Pivot + delta + new Vector2(PanX, 0f);
			if (current.zoomVerticalAlign == 1)
			{
				anchor.y = 0f;
			}
			return anchor;
		}

		private static Vector2 ApplyStage(Vector2 viewPosition)
		{
			if (!HasStage)
			{
				return viewPosition;
			}

			Vector2 pivot = StagePivot;
			Vector2 delta = Rotate(viewPosition - pivot, -StageRotateDegrees);
			return pivot + delta + new Vector2(StageOffsetX, StageOffsetY);
		}

		private static Vector2 UnapplyStage(Vector2 viewPosition)
		{
			if (!HasStage)
			{
				return viewPosition;
			}

			Vector2 pivot = StagePivot;
			Vector2 delta = Rotate(viewPosition - pivot - new Vector2(StageOffsetX, StageOffsetY), StageRotateDegrees);
			return pivot + delta;
		}

		private static int ClampEase(int ease)
		{
			return ease < 0 || ease > 41 ? 0 : ease;
		}

		private static Vector2 Rotate(Vector2 value, float degrees)
		{
			if (Mathf.Approximately(degrees, 0f))
			{
				return value;
			}

			float radians = degrees * Mathf.Deg2Rad;
			float cos = Mathf.Cos(radians);
			float sin = Mathf.Sin(radians);
			return new Vector2(value.x * cos - value.y * sin, value.x * sin + value.y * cos);
		}
	}
}

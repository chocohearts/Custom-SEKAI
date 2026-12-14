using System;
using System.Collections.Generic;

namespace Sekai.CustomMusicScoreManager.Sonolus
{
	/// <summary>Where a zoom keeps its target when the camera changes.</summary>
	public enum SonolusZoomVerticalAlign
	{
		Default = 0,
		Center = 1
	}

	/// <summary>One Next SEKAI camera move, in chart time.</summary>
	public sealed class SonolusCameraKey
	{
		public float Time;

		public float Lane;

		public float Size = 6f;

		public float Zoom = 1f;

		public float ZoomTargetLane;

		public float ZoomTargetY;

		public int ZoomVerticalAlign;

		/// <summary>Turn of the camera in radians.</summary>
		public float Rotate;

		/// <summary>Stage tilt: 0 is flat, 1 is the normal perspective.</summary>
		public float StageTilt = 1f;

		/// <summary>The curve from this move to the next one. The engine reads 0 as a step.</summary>
		public SonolusEaseType Ease = SonolusEaseType.NONE;
	}

	/// <summary>One stage transform move of a dynamic stage, in chart time.</summary>
	public sealed class SonolusStageTransformKey
	{
		public float Time;

		/// <summary>Turn of the stage in radians.</summary>
		public float Rotate;

		/// <summary>Side move of the stage in lane widths.</summary>
		public float XLaneTranslate;

		/// <summary>Depth move of the stage in lane widths.</summary>
		public float YLaneTranslate;

		/// <summary>Rise of the stage in lane widths.</summary>
		public float Elevation;

		public SonolusStageTransformAnchor Anchor;

		public SonolusStageRotationCenter RotationCenter;

		public float RotationCenterXOffset;

		public float RotationCenterYOffset;

		/// <summary>The curve from this move to the next one. The engine reads 0 as a step.</summary>
		public SonolusEaseType Ease = SonolusEaseType.NONE;
	}

	/// <summary>The camera at one chart time, before the layout terms are built.</summary>
	public struct SonolusCameraState
	{
		public float Lane;

		public float Size;

		public float Zoom;

		public float ZoomTargetLane;

		public float ZoomTargetY;

		public int ZoomVerticalAlign;

		public float Rotate;

		public float StageTilt;

		public static SonolusCameraState Default
		{
			get
			{
				return new SonolusCameraState
				{
					Lane = 0f,
					Size = 6f,
					Zoom = 1f,
					ZoomTargetLane = 0f,
					ZoomTargetY = 0f,
					ZoomVerticalAlign = 0,
					Rotate = 0f,
					StageTilt = 1f
				};
			}
		}
	}

	/// <summary>
	/// The camera and dynamic stage tracks of a Next SEKAI chart. Each track is a list of moves
	/// sorted by time. Two moves blend with the curve of the earlier move, which is how the
	/// engine plays them, so a chart with a step curve holds its value until the next move.
	/// </summary>
	public sealed class SonolusStageTimeline
	{
		/// <summary>The smallest camera size the engine reads.</summary>
		public const float CameraMinSize = 0.01f;

		/// <summary>The smallest camera zoom the engine reads.</summary>
		public const float CameraMinZoom = 0.01f;

		/// <summary>Width of one lane as a factor of the field width.</summary>
		public const float FieldWFactor = 1.15875f * (1420f / 1176f) / (16f / 9f) / 12f;

		private readonly List<SonolusCameraKey> cameras_ = new List<SonolusCameraKey>();

		private readonly List<SonolusStageTransformKey> transforms_ = new List<SonolusStageTransformKey>();

		/// <summary>The field width of the level, in Sonolus screen units.</summary>
		public float FieldWidth { get; set; } = 1f;

		/// <summary>The field height of the level, in Sonolus screen units.</summary>
		public float FieldHeight { get; set; } = 1f;

		/// <summary>The approach start of the level.</summary>
		public float ApproachStart { get; set; }

		/// <summary>The stage math of the engine, fed with this level's field terms.</summary>
		public SonolusStageGeometry Geometry { get; } = new SonolusStageGeometry();

		/// <summary>The camera moves, sorted by time.</summary>
		public List<SonolusCameraKey> Cameras => cameras_;

		/// <summary>The stage transform moves, sorted by time.</summary>
		public List<SonolusStageTransformKey> Transforms => transforms_;

		public bool HasCameras => cameras_.Count > 0;

		public bool HasTransforms => transforms_.Count > 0;

		/// <summary>True when the chart moves the camera or a dynamic stage.</summary>
		public bool HasAny => HasCameras || HasTransforms;

		/// <summary>Replaces the camera track with the given moves.</summary>
		public void SetCameras(IEnumerable<SonolusCameraKey> keys)
		{
			cameras_.Clear();
			if (keys != null)
			{
				foreach (SonolusCameraKey key in keys)
				{
					if (key != null)
					{
						cameras_.Add(key);
					}
				}
			}
			cameras_.Sort((left, right) => left.Time.CompareTo(right.Time));
			FeedGeometry();
		}

		/// <summary>Replaces the stage transform track with the given moves.</summary>
		public void SetTransforms(IEnumerable<SonolusStageTransformKey> keys)
		{
			transforms_.Clear();
			if (keys != null)
			{
				foreach (SonolusStageTransformKey key in keys)
				{
					if (key != null)
					{
						transforms_.Add(key);
					}
				}
			}
			transforms_.Sort((left, right) => left.Time.CompareTo(right.Time));
			FeedGeometry();
		}

		public void Clear()
		{
			cameras_.Clear();
			transforms_.Clear();
			FeedGeometry();
		}

		/// <summary>The camera at the given chart time, with the move curve applied.</summary>
		public SonolusCameraState EvaluateCamera(float time)
		{
			if (cameras_.Count == 0)
			{
				return SonolusCameraState.Default;
			}

			FindPair(cameras_, time, key => key.Time, out SonolusCameraKey left, out SonolusCameraKey right);
			if (left == null)
			{
				left = cameras_[0];
			}
			if (right == null || right == left)
			{
				right = left;
			}

			float progress = right == left ? 0f : Progress(left.Ease, time, left.Time, right.Time);
			return new SonolusCameraState
			{
				Lane = Lerp(left.Lane, right.Lane, progress),
				Size = Math.Max(CameraMinSize, Lerp(left.Size, right.Size, progress)),
				Zoom = Math.Max(CameraMinZoom, Lerp(left.Zoom, right.Zoom, progress)),
				ZoomTargetLane = Lerp(left.ZoomTargetLane, right.ZoomTargetLane, progress),
				ZoomTargetY = Lerp(left.ZoomTargetY, right.ZoomTargetY, progress),
				ZoomVerticalAlign = left.ZoomVerticalAlign,
				Rotate = Lerp(left.Rotate, right.Rotate, progress),
				StageTilt = Lerp(left.StageTilt, right.StageTilt, progress)
			};
		}

		/// <summary>
		/// Builds the camera terms the stage math uses from one camera state. It applies the
		/// field size, the pan, the zoom about its target and the stage tilt.
		/// </summary>
		public SonolusLayoutTransform BuildCameraLayout(SonolusCameraState camera)
		{
			float size = Math.Max(CameraMinSize, camera.Size);
			float sizeZoom = 6f / size;
			float top = FieldHeight * SonolusStageGeometry.FieldTFactor;
			float width = FieldWidth * FieldWFactor * sizeZoom;
			float bottom = FieldHeight * SonolusStageGeometry.FieldBFactor;
			float height = bottom - top;
			float tilt = Clamp01(camera.StageTilt);
			float zoom = Math.Max(CameraMinZoom, camera.Zoom);
			SonolusVec2 target = ZoomTarget(camera, width, top, bottom, tilt);
			float anchorY = camera.ZoomVerticalAlign == (int)SonolusZoomVerticalAlign.Center ? 0f : bottom;

			return new SonolusLayoutTransform
			{
				T = zoom * (top - target.Y) + anchorY,
				WScale = zoom * width,
				HScale = zoom * height,
				XTranslate = zoom * (-camera.Lane * width - target.X),
				Rotate = camera.Rotate,
				StageTilt = tilt,
				SizeZoom = sizeZoom
			};
		}

		/// <summary>
		/// The stage transform at the given chart time. The value is a stage mapping in Sonolus
		/// screen units, and the elevation goes out for the draw order.
		/// </summary>
		public SonolusStageTransform EvaluateStageTransform(SonolusCameraState cameraState, float time, out float elevation)
		{
			elevation = 0f;
			if (transforms_.Count == 0)
			{
				return SonolusStageTransform.Identity;
			}

			SonolusLayoutTransform camera = BuildCameraLayout(cameraState);
			return EvaluateStageTransform(camera, time, out elevation);
		}

		/// <summary>The stage transform at the given chart time for a built camera layout.</summary>
		public SonolusStageTransform EvaluateStageTransform(SonolusLayoutTransform camera, float time, out float elevation)
		{
			elevation = 0f;
			if (transforms_.Count == 0)
			{
				return SonolusStageTransform.Identity;
			}

			FindPair(transforms_, time, key => key.Time, out SonolusStageTransformKey left, out SonolusStageTransformKey right);
			if (left == null)
			{
				left = transforms_[0];
			}
			if (right == null || right == left)
			{
				right = left;
			}

			float progress = right == left ? 0f : Progress(left.Ease, time, left.Time, right.Time);
			elevation = Lerp(left.Elevation, right.Elevation, progress);
			SonolusStageTransformParams head = ToParameters(left, right.RotationCenter, progress);
			SonolusStageTransformParams tail = ToParameters(right, right.RotationCenter, 0f);
			return Geometry.BlendStageTransformOverElevation(camera, head, tail, progress, progress);
		}

		private void FeedGeometry()
		{
			Geometry.FieldHeight = FieldHeight;
			Geometry.ApproachStart = ApproachStart;
		}

		private SonolusVec2 ZoomTarget(SonolusCameraState camera, float width, float top, float bottom, float tilt)
		{
			float travel = Geometry.ApproachAtTilt(1f - camera.ZoomTargetY, tilt);
			float totalLane = camera.Lane + camera.ZoomTargetLane;
			return new SonolusVec2(
				totalLane * Geometry.WidthFactorAtTilt(travel, tilt) * width - camera.Lane * width,
				travel * (bottom - top) + top);
		}

		private static SonolusStageTransformParams ToParameters(
			SonolusStageTransformKey key,
			SonolusStageRotationCenter nextCenter,
			float rotationCenterProgress)
		{
			return new SonolusStageTransformParams
			{
				StageRotate = key.Rotate,
				XLaneTranslate = key.XLaneTranslate,
				YLaneTranslate = key.YLaneTranslate,
				MaskLane = 0f,
				CenterWeight = key.Anchor == SonolusStageTransformAnchor.Center ? 1f : 0f,
				Elevation = key.Elevation,
				RotationCenter = key.RotationCenter,
				NextRotationCenter = nextCenter,
				RotationCenterProgress = rotationCenterProgress,
				RotationCenterXOffset = key.RotationCenterXOffset,
				RotationCenterYOffset = key.RotationCenterYOffset
			};
		}

		/// <summary>The eased progress between two moves. The engine reads type 0 as a step.</summary>
		private static float Progress(SonolusEaseType ease, float time, float from, float to)
		{
			return SonolusEase.EventProgress(ease, time, from, to, false);
		}

		private static void FindPair<T>(List<T> keys, float time, Func<T, float> timeOf, out T left, out T right) where T : class
		{
			left = null;
			right = null;
			foreach (T key in keys)
			{
				if (key == null)
				{
					continue;
				}
				if (timeOf(key) <= time)
				{
					left = key;
					continue;
				}
				right = key;
				break;
			}
			if (right == null)
			{
				right = left;
			}
		}

		private static float Lerp(float from, float to, float fraction)
		{
			return from + (to - from) * fraction;
		}

		private static float Clamp01(float value)
		{
			if (value < 0f)
			{
				return 0f;
			}
			return value > 1f ? 1f : value;
		}
	}
}

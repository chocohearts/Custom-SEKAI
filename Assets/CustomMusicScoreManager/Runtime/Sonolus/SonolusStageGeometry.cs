using System;

namespace Sekai.CustomMusicScoreManager.Sonolus
{
	/// <summary>
	/// A 2D point in Sonolus screen space, where Y points up and an angle turns
	/// counter-clockwise.
	/// </summary>
	public struct SonolusVec2
	{
		public float X;

		public float Y;

		public SonolusVec2(float x, float y)
		{
			X = x;
			Y = y;
		}

		public static SonolusVec2 Zero => new SonolusVec2(0f, 0f);

		/// <summary>Turns the vector counter-clockwise by the angle in radians.</summary>
		public SonolusVec2 Rotate(float radians)
		{
			float cos = MathF.Cos(radians);
			float sin = MathF.Sin(radians);
			return new SonolusVec2(X * cos - Y * sin, X * sin + Y * cos);
		}

		public static SonolusVec2 operator +(SonolusVec2 left, SonolusVec2 right)
		{
			return new SonolusVec2(left.X + right.X, left.Y + right.Y);
		}

		public static SonolusVec2 operator -(SonolusVec2 left, SonolusVec2 right)
		{
			return new SonolusVec2(left.X - right.X, left.Y - right.Y);
		}

		public static SonolusVec2 operator *(SonolusVec2 value, float scale)
		{
			return new SonolusVec2(value.X * scale, value.Y * scale);
		}

		public static SonolusVec2 Lerp(SonolusVec2 from, SonolusVec2 to, float fraction)
		{
			return new SonolusVec2(
				from.X + (to.X - from.X) * fraction,
				from.Y + (to.Y - from.Y) * fraction);
		}

		public override string ToString()
		{
			return "(" + X.ToString("0.###") + ", " + Y.ToString("0.###") + ")";
		}
	}

	/// <summary>
	/// The stage mapping after camera projection, with the elevation kept for draw order.
	/// The engine blends the transform parts before it composes this mapping.
	/// </summary>
	public struct SonolusStageScreenTransform
	{
		public float A00;

		public float A01;

		public float A02;

		public float A10;

		public float A11;

		public float A12;

		public float Elevation;

		public static SonolusStageScreenTransform Identity
		{
			get
			{
				return new SonolusStageScreenTransform
				{
					A00 = 1f,
					A01 = 0f,
					A02 = 0f,
					A10 = 0f,
					A11 = 1f,
					A12 = 0f,
					Elevation = 0f
				};
			}
		}

		public SonolusVec2 Apply(SonolusVec2 point)
		{
			return new SonolusVec2(
				A00 * point.X + A01 * point.Y + A02,
				A10 * point.X + A11 * point.Y + A12);
		}

		/// <summary>
		/// Undoes the mapping. When the stage has collapsed to a line, it uses a rank-one
		/// pseudoinverse instead of a plain inverse.
		/// </summary>
		public SonolusVec2 ApplyInverse(SonolusVec2 point)
		{
			SonolusVec2 result = SonolusVec2.Zero;
			float det = A00 * A11 - A01 * A10;
			float dx = point.X - A02;
			float dy = point.Y - A12;
			if (MathF.Abs(det) < 1e-8f)
			{
				float norm = A00 * A00 + A01 * A01 + A10 * A10 + A11 * A11;
				if (norm >= 1e-8f)
				{
					result = new SonolusVec2(
						(A00 * dx + A10 * dy) / norm,
						(A01 * dx + A11 * dy) / norm);
				}
			}
			else
			{
				result = new SonolusVec2(
					(A11 * dx - A01 * dy) / det,
					(A00 * dy - A10 * dx) / det);
			}
			return result;
		}
	}

	/// <summary>
	/// The blendable parts of a stage screen transform for one camera state. The mapping
	/// applies the elevation projection, turns by <see cref="Sr"/> about the pivot
	/// (<see cref="Px"/>, <see cref="Py"/>), then moves by (<see cref="Tx"/>,
	/// <see cref="Ty"/>).
	/// </summary>
	public struct SonolusStageTransform
	{
		public float Sr;

		public float Px;

		public float Py;

		public float Tx;

		public float Ty;

		public SonolusStageScreenTransform Projection;

		public static SonolusStageTransform Identity
		{
			get
			{
				return new SonolusStageTransform
				{
					Sr = 0f,
					Px = 0f,
					Py = 0f,
					Tx = 0f,
					Ty = 0f,
					Projection = SonolusStageScreenTransform.Identity
				};
			}
		}

		/// <summary>Composes the parts into the mapping used for drawing and input.</summary>
		public SonolusStageScreenTransform ToScreenTransform()
		{
			float cos = MathF.Cos(Sr);
			float sin = MathF.Sin(Sr);
			SonolusStageScreenTransform p = Projection;
			return new SonolusStageScreenTransform
			{
				A00 = cos * p.A00 + sin * p.A10,
				A01 = cos * p.A01 + sin * p.A11,
				A02 = cos * p.A02 + sin * p.A12 + Px * (1f - cos) - sin * Py + Tx,
				A10 = -sin * p.A00 + cos * p.A10,
				A11 = -sin * p.A01 + cos * p.A11,
				A12 = -sin * p.A02 + cos * p.A12 + Py * (1f - cos) + sin * Px + Ty,
				Elevation = p.Elevation
			};
		}

		public bool IsIdentity()
		{
			return Sr == 0f && Tx == 0f && Ty == 0f && Projection.Elevation == 0f;
		}
	}

	/// <summary>The stage camera terms that the stage and note height projections share.</summary>
	public class SonolusLayoutTransform
	{
		public float T;

		public float WScale;

		public float HScale;

		public float XTranslate;

		public float Rotate;

		public float StageTilt;

		public float SizeZoom;

		public SonolusLayoutTransform Clone()
		{
			return new SonolusLayoutTransform
			{
				T = T,
				WScale = WScale,
				HScale = HScale,
				XTranslate = XTranslate,
				Rotate = Rotate,
				StageTilt = StageTilt,
				SizeZoom = SizeZoom
			};
		}
	}

	/// <summary>The point a stage turns about.</summary>
	public enum SonolusStageRotationCenter
	{
		MaskCenter = 0,
		StageCenter = 1,
		ScreenCenter = 2,
		VanishingPoint = 3
	}

	/// <summary>Which stage point a transform measurement counts from.</summary>
	public enum SonolusStageTransformAnchor
	{
		Default = 0,
		Center = 1
	}

	/// <summary>Stage parameters with the note and stage elevation already combined.</summary>
	public struct SonolusStageTransformParams
	{
		public float StageRotate;

		public float XLaneTranslate;

		public float YLaneTranslate;

		public float MaskLane;

		public float CenterWeight;

		public float Elevation;

		public SonolusStageRotationCenter RotationCenter;

		public SonolusStageRotationCenter NextRotationCenter;

		public float RotationCenterProgress;

		public float RotationCenterXOffset;

		public float RotationCenterYOffset;

		public bool HasTransform()
		{
			return StageRotate != 0f
				|| XLaneTranslate != 0f
				|| YLaneTranslate != 0f
				|| CenterWeight != 0f
				|| Elevation != 0f;
		}
	}

	/// <summary>A rotation center written as <c>maskWeight * projection(mask) + fixed</c>.</summary>
	public struct SonolusRotationCenterTerms
	{
		public float MaskWeight;

		public SonolusVec2 Mask;

		public SonolusVec2 Fixed;

		public SonolusVec2 At(SonolusStageScreenTransform projection)
		{
			if (MaskWeight == 1f)
			{
				return projection.Apply(Mask) + Fixed;
			}
			if (MaskWeight == 0f)
			{
				return Fixed;
			}
			return projection.Apply(Mask) * MaskWeight + Fixed;
		}
	}

	/// <summary>
	/// The stage transform math of the Next SEKAI engine: approach curves, elevation
	/// projection, rotation centers and the blend of two transform states.
	/// </summary>
	public sealed class SonolusStageGeometry
	{
		/// <summary>Approach value at the judge line, where smaller values mean a harsher curve.</summary>
		public const float ApproachScale = 1.06f;

		/// <summary>How far up the field the judge line sits, as a factor of the field height.</summary>
		public const float FieldTFactor = 0.5f + 1.15875f * (47f / 1176f);

		/// <summary>How far down the field the spawn line sits, as a factor of the field height.</summary>
		public const float FieldBFactor = 0.5f - 1.15875f * (803f / 1176f);

		/// <summary>Avoids numerical instability at low tilt in the approach curve.</summary>
		public const float ApproachTiltLerpMin = 0.05f;

		/// <summary>A minimum tilt for the vanishing point, so the stage height stays finite.</summary>
		public const float StageTiltVanishMin = 0.2f;

		private readonly float approachScale_;

		/// <summary>The field height of the level, in Sonolus screen units.</summary>
		public float FieldHeight { get; set; } = 1f;

		/// <summary>The approach start value of the level, between 0 and 0.99.</summary>
		public float ApproachStart { get; set; }

		/// <summary>True when the engine uses the alternative approach curve option.</summary>
		public bool AlternativeApproachCurve { get; set; }

		/// <summary>
		/// True when elevation rises by one lane width at any tilt, which is engine revision 2
		/// and later. False keeps the older tilt-scaled rise.
		/// </summary>
		public bool ApparentElevation { get; set; } = true;

		public SonolusStageGeometry()
		{
			// The engine raises the base to the power of -45, which is a very small value.
			approachScale_ = MathF.Pow(ApproachScale, -45f);
		}

		/// <summary>Stage width at zero tilt.</summary>
		public float StageWidthMid => (approachScale_ + 1f) / 2f;

		/// <summary>The approach value at the given progress along the field, without tilt.</summary>
		public float ApproachCurveBase(float x)
		{
			if (AlternativeApproachCurve)
			{
				float d0 = 1f / approachScale_;
				float d1 = 2.5f;
				float v1 = (d0 - d1) / (d1 * d1);
				float d = x < 1f ? 1f / Lerp(d0, d1, x) : 1f / d1 + v1 * (x - 1f);
				return Remap(1f / d0, 1f / d1, approachScale_, 1f, d);
			}
			return MathF.Pow(approachScale_, 1f - x);
		}

		/// <summary>The field progress that gives the given approach value, without tilt.</summary>
		public float InverseApproachCurveBase(float approachValue)
		{
			if (AlternativeApproachCurve)
			{
				float d0 = 1f / approachScale_;
				float d1 = 2.5f;
				float v1 = (d0 - d1) / (d1 * d1);
				float d = Remap(approachScale_, 1f, 1f / d0, 1f / d1, approachValue);
				if (d <= 1f / d1)
				{
					return (1f / d - d0) / (d1 - d0);
				}
				return 1f + (d - 1f / d1) / v1;
			}
			return 1f - MathF.Log(approachValue) / MathF.Log(approachScale_);
		}

		/// <summary>The progress window that the tilt slices the approach curve to.</summary>
		public void ApproachSliceWindow(float tilt, float spawnDepth, out float start, out float sliceSpawn)
		{
			float wJudge = WidthFactorAtTilt(1f, tilt);
			float spawnFraction = tilt * (1f - spawnDepth) / wJudge;
			sliceSpawn = 1f - spawnFraction;
			start = InverseApproachCurveBase(sliceSpawn);
		}

		/// <summary>The approach value at the given progress, sliced for the tilt.</summary>
		public float ApproachSlice(float progress, float tilt, float spawnDepth)
		{
			ApproachSliceWindow(tilt, spawnDepth, out float start, out float sliceSpawn);
			float travel = ApproachCurveBase(Lerp(start, 1f, progress));
			return Remap(sliceSpawn, 1f, spawnDepth, 1f, travel);
		}

		/// <summary>
		/// The approach value at the given progress for a stage tilt. A tilt of 1 is the
		/// normal perspective; lower values flatten the stage toward the screen.
		/// </summary>
		public float ApproachAtTilt(float progress, float tilt)
		{
			if (tilt >= 1f)
			{
				return ApproachCurveBase(Lerp(ApproachStart, 1f, progress));
			}

			float spawnDepth = ApproachCurveBase(ApproachStart);
			if (tilt <= 0f)
			{
				return Lerp(spawnDepth, 1f, progress);
			}

			if (tilt < ApproachTiltLerpMin)
			{
				float linear = Lerp(spawnDepth, 1f, progress);
				float sliceAtFloor = ApproachSlice(progress, ApproachTiltLerpMin, spawnDepth);
				return Lerp(linear, sliceAtFloor, tilt / ApproachTiltLerpMin);
			}

			return ApproachSlice(progress, tilt, spawnDepth);
		}

		/// <summary>The stage width at the given depth and tilt, in lane units.</summary>
		public float WidthFactorAtTilt(float depth, float tilt)
		{
			return tilt * depth + (1f - tilt) * StageWidthMid;
		}

		/// <summary>
		/// Projects a stage elevation while the perspective vanishing line stays fixed. One
		/// elevation unit raises the stage by one lane width. The rise is limited so the stage
		/// cannot flip.
		/// </summary>
		public SonolusStageScreenTransform ElevationProjection(SonolusLayoutTransform camera, float elevation)
		{
			float tilt = camera.StageTilt;
			float tiltFactor = ApparentElevation ? 1f : tilt;
			float amount = elevation * camera.WScale * tiltFactor;
			if (tilt > 0f)
			{
				amount = MathF.Min(amount, -camera.HScale / tilt);
			}

			float scaleDelta = amount * tilt / camera.HScale;
			float shift = amount * ((1f - tilt) * StageWidthMid - tilt * camera.T / camera.HScale);
			float cos = MathF.Cos(camera.Rotate);
			float sin = MathF.Sin(camera.Rotate);
			return new SonolusStageScreenTransform
			{
				A00 = 1f + scaleDelta * sin * sin,
				A01 = scaleDelta * sin * cos,
				A02 = shift * sin,
				A10 = scaleDelta * sin * cos,
				A11 = 1f + scaleDelta * cos * cos,
				A12 = shift * cos,
				Elevation = tiltFactor > 0f ? amount / camera.WScale / tiltFactor : 0f
			};
		}

		/// <summary>The stage point that a rotation turns about, before projection.</summary>
		public SonolusVec2 StageRotationPivot(SonolusLayoutTransform camera, float judgeDepth)
		{
			float basisDepth = Lerp(judgeDepth, 0f, camera.StageTilt);
			return new SonolusVec2(
				camera.XTranslate,
				basisDepth * camera.HScale + camera.T).Rotate(-camera.Rotate);
		}

		/// <summary>Reads an unknown rotation center as the mask center.</summary>
		public static SonolusStageRotationCenter KnownRotationCenter(SonolusStageRotationCenter center)
		{
			if (center >= SonolusStageRotationCenter.StageCenter && center <= SonolusStageRotationCenter.VanishingPoint)
			{
				return center;
			}
			return SonolusStageRotationCenter.MaskCenter;
		}

		/// <summary>Returns a rotation center on lane 0's axis that ignores elevation.</summary>
		public SonolusVec2 RotationCenterFixedPoint(
			SonolusLayoutTransform camera,
			float travel,
			float centerLift,
			float anchorWeight,
			SonolusStageRotationCenter center)
		{
			float y = travel * camera.HScale + camera.T;
			if (center == SonolusStageRotationCenter.ScreenCenter)
			{
				// Where the center anchor puts the judge line, with the anchor's own shift undone.
				y -= (1f - anchorWeight) * centerLift;
			}
			else if (center == SonolusStageRotationCenter.VanishingPoint)
			{
				// Where the lanes converge, held below the minimum tilt for extending the stage.
				float vanishTilt = MathF.Max(camera.StageTilt, StageTiltVanishMin);
				y = -(1f - vanishTilt) * StageWidthMid / vanishTilt * camera.HScale + camera.T;
			}

			return new SonolusVec2(camera.XTranslate, y).Rotate(-camera.Rotate);
		}

		/// <summary>Blends the rotation centers of two transform events by the transform progress.</summary>
		public SonolusRotationCenterTerms RotationCenterTerms(
			SonolusLayoutTransform camera,
			float travel,
			float width,
			float maskLane,
			SonolusStageRotationCenter start,
			SonolusStageRotationCenter end,
			float progress,
			float xOffset,
			float yOffset,
			float centerLift,
			float anchorWeight)
		{
			start = KnownRotationCenter(start);
			end = KnownRotationCenter(end);
			bool startMask = start == SonolusStageRotationCenter.MaskCenter;
			bool endMask = end == SonolusStageRotationCenter.MaskCenter;
			float maskWeight = 0f;
			SonolusVec2 fixedPoint = SonolusVec2.Zero;
			if (start == end)
			{
				if (startMask)
				{
					maskWeight = 1f;
				}
				else
				{
					fixedPoint = RotationCenterFixedPoint(camera, travel, centerLift, anchorWeight, start);
				}
			}
			else if (startMask)
			{
				maskWeight = 1f - progress;
				fixedPoint = RotationCenterFixedPoint(camera, travel, centerLift, anchorWeight, end) * progress;
			}
			else if (endMask)
			{
				maskWeight = progress;
				fixedPoint = RotationCenterFixedPoint(camera, travel, centerLift, anchorWeight, start) * (1f - progress);
			}
			else
			{
				fixedPoint = SonolusVec2.Lerp(
					RotationCenterFixedPoint(camera, travel, centerLift, anchorWeight, start),
					RotationCenterFixedPoint(camera, travel, centerLift, anchorWeight, end),
					progress);
			}

			if (xOffset != 0f || yOffset != 0f)
			{
				fixedPoint = fixedPoint + new SonolusVec2(xOffset * camera.WScale, yOffset * camera.WScale).Rotate(-camera.Rotate);
			}

			return new SonolusRotationCenterTerms
			{
				MaskWeight = maskWeight,
				Mask = new SonolusVec2(
					maskLane * width * camera.WScale + camera.XTranslate,
					travel * camera.HScale + camera.T).Rotate(-camera.Rotate),
				Fixed = fixedPoint
			};
		}

		/// <summary>Builds the stage transform of one transform event for the given camera.</summary>
		public SonolusStageTransform ComputeStageTransform(
			SonolusLayoutTransform camera,
			float stageRotate,
			float xLaneTranslate,
			float yLaneTranslate,
			float maskLane,
			float centerWeight = 0f,
			float elevation = 0f,
			SonolusStageRotationCenter rotationCenter = SonolusStageRotationCenter.MaskCenter,
			SonolusStageRotationCenter nextRotationCenter = SonolusStageRotationCenter.MaskCenter,
			float rotationCenterProgress = 0f,
			float rotationCenterXOffset = 0f,
			float rotationCenterYOffset = 0f)
		{
			float travel = ApproachAtTilt(1f, camera.StageTilt);
			float width = WidthFactorAtTilt(travel, camera.StageTilt);
			SonolusStageScreenTransform projection = ElevationProjection(camera, elevation);
			float baseT = FieldHeight * FieldTFactor;
			float baseH = FieldHeight * FieldBFactor - baseT;
			float centerJudgeY = camera.HScale * (travel + baseT / baseH);
			SonolusVec2 center = RotationCenterTerms(
				camera,
				travel,
				width,
				maskLane,
				rotationCenter,
				nextRotationCenter,
				rotationCenterProgress,
				rotationCenterXOffset,
				rotationCenterYOffset,
				centerJudgeY,
				centerWeight).At(projection);
			SonolusVec2 offset = new SonolusVec2(
				xLaneTranslate * camera.WScale,
				yLaneTranslate * camera.WScale - centerWeight * centerJudgeY).Rotate(-camera.Rotate);
			SonolusVec2 pivot = projection.Apply(StageRotationPivot(camera, travel));
			float cos = MathF.Cos(stageRotate);
			float sin = MathF.Sin(stageRotate);
			float dx = center.X - pivot.X;
			float dy = center.Y - pivot.Y;
			return new SonolusStageTransform
			{
				Sr = stageRotate,
				Px = pivot.X,
				Py = pivot.Y,
				Tx = offset.X + (1f - cos) * dx - sin * dy,
				Ty = offset.Y + (1f - cos) * dy + sin * dx,
				Projection = projection
			};
		}

		/// <summary>Builds the stage transform of a transform event at the given elevation.</summary>
		public SonolusStageTransform ComputeStageTransformAtElevation(
			SonolusLayoutTransform camera,
			SonolusStageTransformParams parameters,
			float elevation)
		{
			return ComputeStageTransform(
				camera,
				parameters.StageRotate,
				parameters.XLaneTranslate,
				parameters.YLaneTranslate,
				parameters.MaskLane,
				parameters.CenterWeight,
				elevation,
				parameters.RotationCenter,
				parameters.NextRotationCenter,
				parameters.RotationCenterProgress,
				parameters.RotationCenterXOffset,
				parameters.RotationCenterYOffset);
		}

		/// <summary>The projection fraction that keeps both stages from flipping while they blend.</summary>
		public static float StageProjectionBlendFraction(SonolusStageScreenTransform a, SonolusStageScreenTransform b, float fraction)
		{
			if (fraction >= 0f && fraction <= 1f)
			{
				return fraction;
			}

			// Both projections use the same camera axis. Stop at zero height to avoid a flip.
			float traceA = a.A00 + a.A11;
			float traceB = b.A00 + b.A11;
			if (traceA != traceB && Lerp(traceA, traceB, fraction) < 1f)
			{
				return (1f - traceA) / (traceB - traceA);
			}

			return fraction;
		}

		/// <summary>Blends two stage transforms part by part.</summary>
		public static SonolusStageTransform BlendStageTransform(SonolusStageTransform a, SonolusStageTransform b, float fraction)
		{
			float projectionFraction = StageProjectionBlendFraction(a.Projection, b.Projection, fraction);
			return new SonolusStageTransform
			{
				Sr = Lerp(a.Sr, b.Sr, fraction),
				Px = Lerp(a.Px, b.Px, fraction),
				Py = Lerp(a.Py, b.Py, fraction),
				Tx = Lerp(a.Tx, b.Tx, fraction),
				Ty = Lerp(a.Ty, b.Ty, fraction),
				Projection = new SonolusStageScreenTransform
				{
					A00 = Lerp(a.Projection.A00, b.Projection.A00, projectionFraction),
					A01 = Lerp(a.Projection.A01, b.Projection.A01, projectionFraction),
					A02 = Lerp(a.Projection.A02, b.Projection.A02, projectionFraction),
					A10 = Lerp(a.Projection.A10, b.Projection.A10, projectionFraction),
					A11 = Lerp(a.Projection.A11, b.Projection.A11, projectionFraction),
					A12 = Lerp(a.Projection.A12, b.Projection.A12, projectionFraction),
					Elevation = Lerp(a.Projection.Elevation, b.Projection.Elevation, projectionFraction)
				}
			};
		}

		/// <summary>Rebuilds both pivot points at a common elevation before it blends them.</summary>
		public SonolusStageTransform BlendStageTransformAtElevation(
			SonolusLayoutTransform camera,
			SonolusStageTransformParams head,
			SonolusStageTransformParams tail,
			float fraction,
			float elevation)
		{
			return BlendStageTransform(
				ComputeStageTransformAtElevation(camera, head, elevation),
				ComputeStageTransformAtElevation(camera, tail, elevation),
				fraction);
		}

		/// <summary>Interpolates elevation before the projection clamps it.</summary>
		public SonolusStageTransform BlendStageTransformOverElevation(
			SonolusLayoutTransform camera,
			SonolusStageTransformParams head,
			SonolusStageTransformParams tail,
			float fraction,
			float elevationFraction)
		{
			return BlendStageTransformAtElevation(
				camera,
				head,
				tail,
				fraction,
				Lerp(head.Elevation, tail.Elevation, elevationFraction));
		}

		private static float Lerp(float from, float to, float fraction)
		{
			return from + (to - from) * fraction;
		}

		private static float Unlerp(float from, float to, float value)
		{
			return (value - from) / (to - from);
		}

		private static float Remap(float fromA, float fromB, float toA, float toB, float value)
		{
			return Lerp(toA, toB, Unlerp(fromA, fromB, value));
		}
	}
}

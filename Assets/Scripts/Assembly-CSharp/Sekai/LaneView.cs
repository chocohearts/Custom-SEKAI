using Sekai.Live;
using UnityEngine;

namespace Sekai
{
	public class LaneView : MonoBehaviour
	{
		/// <summary>Half of one lane, so a mask band covers its outermost lane fully.</summary>
		private const float HalfLane = 0.42f;

		[SerializeField]
		private SpriteRenderer defaultLaneBase;

		[SerializeField]
		private SpriteRenderer defaultLaneLine;

		[SerializeField]
		private SpriteRenderer defaultJudgeLine;

		private float laneTransparent = 1f;

		private bool stylePrepared;

		private Vector3 laneBasePosition;

		private Vector3 laneBaseScale;

		private Vector3 laneLineScale;

		private Vector3 judgeLinePosition;

		private Vector3 judgeLineScale;

		private Vector3 laneLinePosition;

		private int appliedLaneColor = -1;

		private float appliedLaneAlpha = -1f;

		private float appliedJudgeLineAlpha = -1f;

		private float appliedDivisionLineAlpha = -1f;

		private int appliedJudgeLineColor = -1;

		private bool appliedFullWidth;

		private bool stageVisible = true;

		private float appliedPivotLane = float.NaN;

		private bool appliedMask;

		private float appliedMaskLeft = -1f;

		private float appliedMaskRight = -1f;

		public void Setup(LiveSettingData liveSetting)
		{
			if (liveSetting == null)
			{
				return;
			}
			float alpha = liveSetting.LaneTransparent;
			laneTransparent = alpha;
			if (defaultLaneBase != null)
			{
				defaultLaneBase.color = new Color(1f, 1f, 1f, alpha);
				defaultLaneBase.enabled = alpha > 0f;
			}
			if (defaultLaneLine != null)
			{
				defaultLaneLine.enabled = true;
			}
			if (defaultJudgeLine != null)
			{
				defaultJudgeLine.enabled = true;
			}
			PrepareStageStyle();
		}

		/// <summary>
		/// Applies the Next SEKAI stage style and stage mask. The lane colour tints the lane
		/// background, the alphas hide the lane art, and a mask narrows the stage to its band.
		/// </summary>
		public void ApplyStageStyle(
			int laneColor,
			float laneAlpha,
			float judgeLineAlpha,
			float divisionLineAlpha,
			int judgeLineColor,
			int judgeLineStyle,
			int leftBorderStyle,
			int rightBorderStyle,
			bool fullWidth,
			bool visible,
			bool hasMask,
			float maskLeftLane,
			float maskRightLane)
		{
			PrepareStageStyle();
			if (!stylePrepared)
			{
				return;
			}

			stageVisible = visible;
			appliedFullWidth = fullWidth;

			float alpha = Mathf.Clamp01(laneTransparent) * Mathf.Clamp01(laneAlpha);
			if (laneColor != appliedLaneColor || !Mathf.Approximately(alpha, appliedLaneAlpha))
			{
				appliedLaneColor = laneColor;
				appliedLaneAlpha = alpha;
				ApplyLaneColor(laneColor, alpha);
			}

			float judgeAlpha = Mathf.Clamp01(judgeLineAlpha);
			if (judgeLineColor != appliedJudgeLineColor || !Mathf.Approximately(judgeAlpha, appliedJudgeLineAlpha))
			{
				appliedJudgeLineColor = judgeLineColor;
				appliedJudgeLineAlpha = judgeAlpha;
				if (defaultJudgeLine != null)
				{
					Color color = LiveNoteStyle.GetColor(judgeLineColor + 1);
					color.a = judgeAlpha;
					defaultJudgeLine.color = color;
				}
			}

			float divisionAlpha = Mathf.Clamp01(laneTransparent) * Mathf.Clamp01(laneAlpha) * Mathf.Clamp01(divisionLineAlpha);
			if (!Mathf.Approximately(divisionAlpha, appliedDivisionLineAlpha))
			{
				appliedDivisionLineAlpha = divisionAlpha;
				if (defaultLaneLine != null)
				{
					Color color = defaultLaneLine.color;
					color.a = divisionAlpha;
					defaultLaneLine.color = color;
				}
			}

			if (hasMask != appliedMask
				|| !Mathf.Approximately(maskLeftLane, appliedMaskLeft)
				|| !Mathf.Approximately(maskRightLane, appliedMaskRight))
			{
				appliedMask = hasMask;
				appliedMaskLeft = maskLeftLane;
				appliedMaskRight = maskRightLane;
				ApplyMask(hasMask, maskLeftLane, maskRightLane);
			}

			RefreshVisibleRenderers();
		}

		/// <summary>
		/// Shifts the lane dividers with the stage pivot. The note layer shifts by the same
		/// pivot lane, so a note keeps its lane number about the pivot.
		/// </summary>
		public void ApplyStagePivot(float pivotLane)
		{
			PrepareStageStyle();
			if (!stylePrepared || Mathf.Approximately(pivotLane, appliedPivotLane))
			{
				return;
			}

			appliedPivotLane = pivotLane;
			if (defaultLaneLine != null)
			{
				float laneWidth = LiveUtility.CalcLaneTransformX(1f) - LiveUtility.CalcLaneTransformX(0f);
				defaultLaneLine.transform.localPosition = laneLinePosition + new Vector3(pivotLane * laneWidth, 0f, 0f);
			}
		}

		private void RefreshVisibleRenderers()
		{
			if (defaultLaneBase != null)
			{
				defaultLaneBase.enabled = stageVisible && !appliedFullWidth && appliedLaneAlpha > 0f;
			}
			if (defaultLaneLine != null)
			{
				defaultLaneLine.enabled = stageVisible && !appliedFullWidth && appliedDivisionLineAlpha > 0f;
			}
			if (defaultJudgeLine != null)
			{
				defaultJudgeLine.enabled = stageVisible && appliedJudgeLineAlpha > 0f;
			}
		}

		private void ApplyLaneColor(int laneColor, float alpha)
		{
			Color color = LiveNoteStyle.GetColor(laneColor);
			color.a = alpha;
			if (defaultLaneBase != null)
			{
				defaultLaneBase.color = color;
				defaultLaneBase.enabled = alpha > 0f;
			}
		}

		/// <summary>
		/// Narrows the lane art to the mask band. The lane background covers the full stage, so
		/// its width grows with the number of shown lanes and its centre moves to the band centre.
		/// </summary>
		private void ApplyMask(bool hasMask, float left, float right)
		{
			float stageLeft = LiveUtility.CalcLaneTransformX(0f) - HalfLane;
			float stageRight = LiveUtility.CalcLaneTransformX(LiveStageStyleTimeline.StageLaneCount) - HalfLane;
			float stageWidth = Mathf.Max(0.0001f, stageRight - stageLeft);

			float bandLeft = LiveUtility.CalcLaneTransformX(left) - HalfLane;
			float bandRight = LiveUtility.CalcLaneTransformX(right) - HalfLane;
			float factor = hasMask ? Mathf.Clamp01((bandRight - bandLeft) / stageWidth) : 1f;
			float centre = hasMask ? (bandLeft + bandRight) * 0.5f : 0f;
			if (!hasMask)
			{
				centre = 0f;
			}

			if (defaultLaneBase != null)
			{
				defaultLaneBase.transform.localPosition = laneBasePosition + new Vector3(centre, 0f, 0f);
				defaultLaneBase.transform.localScale = new Vector3(laneBaseScale.x * factor, laneBaseScale.y, laneBaseScale.z);
			}
			if (defaultLaneLine != null)
			{
				defaultLaneLine.transform.localScale = new Vector3(laneLineScale.x * factor, laneLineScale.y, laneLineScale.z);
			}
			if (defaultJudgeLine != null)
			{
				defaultJudgeLine.transform.localPosition = judgeLinePosition + new Vector3(centre, 0f, 0f);
				defaultJudgeLine.transform.localScale = new Vector3(judgeLineScale.x * factor, judgeLineScale.y, judgeLineScale.z);
			}
		}

		private void PrepareStageStyle()
		{
			if (stylePrepared)
			{
				return;
			}
			if (defaultLaneBase == null && defaultLaneLine == null && defaultJudgeLine == null)
			{
				return;
			}

			if (defaultLaneBase != null)
			{
				laneBasePosition = defaultLaneBase.transform.localPosition;
				laneBaseScale = defaultLaneBase.transform.localScale;
			}
			if (defaultLaneLine != null)
			{
				laneLinePosition = defaultLaneLine.transform.localPosition;
				laneLineScale = defaultLaneLine.transform.localScale;
			}
			if (defaultJudgeLine != null)
			{
				judgeLinePosition = defaultJudgeLine.transform.localPosition;
				judgeLineScale = defaultJudgeLine.transform.localScale;
			}
			stylePrepared = true;
		}

		public LaneView()
		{
		}
	}
}

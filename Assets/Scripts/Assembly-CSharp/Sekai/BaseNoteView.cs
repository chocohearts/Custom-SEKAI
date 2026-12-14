using Sekai.Live;
using UnityEngine;

namespace Sekai
{
	public abstract class BaseNoteView : MonoBehaviour
	{
		private static readonly int NoteShowRateId = Shader.PropertyToID("_NoteShowRate");

		private static readonly int NoteStyleColorId = Shader.PropertyToID("_NoteStyleColor");

		private static readonly int NoteStyleBlendId = Shader.PropertyToID("_NoteStyleBlend");

		[SerializeField]
		protected SpriteRenderer spriteRenderer;

		[SerializeField]
		protected Renderer[] noteRenderers;

		protected Vector2 spawnPosition;

		protected Vector2[] judgmentPositions;

		protected INote note;

		protected float posZ;

		// Every visual child hangs under this node, so a raised note can be lifted and scaled
		// without touching the per-frame position the note view calculates.
		protected Transform elevationRoot;

		private MaterialPropertyBlock noteStyleBlock;

		private int appliedNoteStyle = -1;

		// The opacity that the note pool asked for. A fake note is faint; a stage style can
		// fade every note on its stage on top of that.
		private float ghostAlpha = 1f;

		public virtual void Setup(Vector2 spawnPosition, Vector2[] judgmentPositions, float noteShowRate)
		{
			this.spawnPosition = spawnPosition;
			this.judgmentPositions = judgmentPositions;
			if (spriteRenderer == null)
			{
				spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
			}
			if (noteRenderers == null || noteRenderers.Length == 0)
			{
				noteRenderers = GetComponentsInChildren<Renderer>(true);
			}

			EnsureElevationRoot();
			transform.localScale = Vector3.zero;
			ApplyNoteShowRate(noteShowRate);
		}

		public virtual void Move()
		{
			if (note == null)
			{
				return;
			}

			if (note.Progress <= 0f)
			{
				transform.localScale = Vector3.zero;
				return;
			}

			float progress = LiveConfig.GetNoteViewProgress(note.Progress);
			transform.localPosition = CalcNotePosition(ref progress);
			transform.localScale = Vector3.one * progress;
			UpdateSpritePayload(progress);
		}

		public virtual void Spawn(INote note, float posZ)
		{
			this.note = note;
			this.posZ = posZ;
			gameObject.SetActive(true);
			if (spriteRenderer != null)
			{
				spriteRenderer.size = LiveUtility.CalcSpriteRendererSize(note.LaneEnd - note.LaneStart);
			}
			UpdateSpritePayload(0f);
		}

		public virtual void Unspawn()
		{
			note = null;
			appliedNoteStyle = -1;
			transform.localScale = Vector3.zero;
			gameObject.SetActive(false);
		}

		public virtual void Change(Vector2 vector)
		{
		}

		public virtual void SetSprite(Sprite sprite)
		{
			if (spriteRenderer != null)
			{
				spriteRenderer.sprite = sprite;
			}
		}

		/// <summary>Sets the sprite opacity; the note shader keeps the colour channels for its payload.</summary>
		public virtual void SetGhostAlpha(float alpha)
		{
			ghostAlpha = Mathf.Clamp01(alpha);
			if (spriteRenderer == null)
			{
				return;
			}

			Color color = spriteRenderer.color;
			color.a = ghostAlpha * LiveStageStyleTimeline.NoteAlpha;
			spriteRenderer.color = color;
		}

		protected virtual Vector3 CalcNotePosition(ref float progress)
		{
			if (note == null)
			{
				return Vector3.zero;
			}

			Vector2 center = GetLaneCenter(note.LaneStart, note.LaneEnd);
			Vector2 position = Vector2.LerpUnclamped(spawnPosition, center, progress);
			return new Vector3(position.x, position.y, posZ);
		}

		protected BaseNoteView()
		{
		}

		protected Vector2 GetLaneCenter(float laneStart, float laneEnd)
		{
			return (GetLanePosition(laneStart) + GetLanePosition(laneEnd)) * 0.5f;
		}

		protected Vector2 GetLanePosition(float lane)
		{
			if (judgmentPositions == null || judgmentPositions.Length == 0)
			{
				return Vector2.zero;
			}

			float clamped = Mathf.Clamp(lane, 0f, judgmentPositions.Length - 1);
			int leftIndex = Mathf.Clamp(Mathf.FloorToInt(clamped), 0, judgmentPositions.Length - 1);
			int rightIndex = Mathf.Clamp(Mathf.CeilToInt(clamped), 0, judgmentPositions.Length - 1);
			float t = Mathf.Clamp01(clamped - leftIndex);
			return Vector2.LerpUnclamped(judgmentPositions[leftIndex], judgmentPositions[rightIndex], t);
		}

		protected void UpdateSpritePayload(float progress)
		{
			if (spriteRenderer == null || note == null || judgmentPositions == null || judgmentPositions.Length == 0)
			{
				return;
			}

			Color color = spriteRenderer.color;
			color.r = (((float)note.LaneStart + note.LaneEnd) * 0.5f + 0.5f) / judgmentPositions.Length;
			color.g = ((float)(note.LaneEnd - note.LaneStart) + 0.5f) / judgmentPositions.Length;
			color.b = progress;
			color.a = ghostAlpha * LiveStageStyleTimeline.NoteAlpha;
			spriteRenderer.color = color;
			ApplyElevation();
			ApplyNoteStyle();
		}

		/// <summary>
		/// Tints the note with its Next SEKAI style. The note shaders keep the sprite shape and its
		/// shading, so the style colour replaces the skin colour instead of multiplying it.
		/// </summary>
		protected void ApplyNoteStyle()
		{
			if (noteRenderers == null || noteRenderers.Length == 0)
			{
				return;
			}

			int style = note != null ? note.Style : 0;
			if (style == appliedNoteStyle)
			{
				return;
			}

			appliedNoteStyle = style;
			Color color = LiveNoteStyle.GetColor(style);
			float blend = LiveNoteStyle.IsStyled(style) ? 1f : 0f;
			noteStyleBlock ??= new MaterialPropertyBlock();
			foreach (Renderer target in noteRenderers)
			{
				if (target == null)
				{
					continue;
				}

				target.GetPropertyBlock(noteStyleBlock);
				noteStyleBlock.SetColor(NoteStyleColorId, color);
				noteStyleBlock.SetFloat(NoteStyleBlendId, blend);
				target.SetPropertyBlock(noteStyleBlock);
			}
		}

		private void EnsureElevationRoot()
		{
			if (elevationRoot != null)
			{
				return;
			}

			GameObject root = new GameObject("ElevationRoot");
			Transform created = root.transform;
			created.SetParent(transform, false);
			elevationRoot = created;
			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				Transform child = transform.GetChild(i);
				if (child != created)
				{
					child.SetParent(created, false);
				}
			}
		}

		/// <summary>
		/// Lifts a raised note by its Next SEKAI elevation. One elevation unit is one lane width,
		/// and a raised note reads slightly smaller, as it would further up the stage.
		/// </summary>
		protected void ApplyElevation()
		{
			if (elevationRoot == null)
			{
				return;
			}

			float elevation = note != null ? note.Elevation : 0f;
			elevationRoot.localPosition = new Vector3(0f, elevation * LiveConfig.widthX, 0f);
			float scale = Mathf.Clamp(1f - elevation * 0.012f, 0.4f, 2f);
			elevationRoot.localScale = new Vector3(scale, scale, 1f);
		}

		protected void ApplyNoteShowRate(float noteShowRate)
		{
			if (noteRenderers == null)
			{
				return;
			}

			foreach (Renderer renderer in noteRenderers)
			{
				if (renderer == null)
				{
					continue;
				}

				Material material = renderer.material;
				if (material != null)
				{
					material.SetFloat(NoteShowRateId, noteShowRate);
				}
			}
		}
	}
}

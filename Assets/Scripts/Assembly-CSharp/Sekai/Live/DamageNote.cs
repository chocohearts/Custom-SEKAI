using System;

namespace Sekai.Live
{
	/// <summary>
	/// A Next SEKAI / NextRUSH+ damage note. It is a hazard: a run of the chart is safe when no
	/// finger is inside its lanes during the window before its beat, and a hit when one is.
	/// Avoiding it gives a Perfect, score and combo. A hit is a Miss with
	/// <see cref="LifePenalty"/> life loss.
	/// </summary>
	public class DamageNote : NoteBase
	{
		/// <summary>Contact is sampled over the last 1/12 s before the beat, as upstream does.</summary>
		public const float ContactWindow = 1f / 12f;

		/// <summary>Upstream takes 40 of 1000 life for a damage note, not the full Miss damage.</summary>
		public const int LifePenalty = 40;

		private bool isHidden;

		/// <summary>Samples the live input: true when a finger is inside the box of these lanes.</summary>
		public Func<float, float, bool> ContactProbe;

		public bool IsHidden
		{
			get
			{
				return isHidden;
			}
		}

		// A hazard takes no touch candidate; its avoid judgment is handled by Excute.
		public override bool HasJudgment
		{
			get
			{
				return false;
			}
		}

		public DamageNote()
		{
			Category = NoteCategory.Damage;
		}

		public DamageNote(MusicScoreInfo info, int id, int laneStart, int laneEnd, bool hidden = false)
			: base(info, id, laneStart, laneEnd, NoteCategory.Damage, 1f, 0f)
		{
			isHidden = hidden;
		}

		public override void Excute(MusicScoreInfo currentFrameInfo, float offsetTime)
		{
			this.offsetTime = offsetTime;
			if (State == NoteState.Done)
			{
				return;
			}

			float progress = CalcProgress(currentFrameInfo, offsetTime);
			if (progress < 0f && State == NoteState.Wait)
			{
				return;
			}

			if (State == NoteState.Wait)
			{
				State = NoteState.Playing;
			}

			Progress = progress;
			OffsetJudgeTime = currentFrameInfo.time - MusicScoreInfo.time;
			float contactWindow = ContactWindow;
			if (isHidden)
			{
				// A hidden damage tick guards a whole slide segment, not one instant. It samples
				// from the last half beat before its own beat, the grid the engine uses.
				float bpm = MusicScoreInfo.bpm > 0f ? MusicScoreInfo.bpm : 120f;
				contactWindow = Math.Max(contactWindow, 30f / bpm);
			}
			if (MusicScoreInfo.time - currentFrameInfo.time > contactWindow)
			{
				return;
			}

			// Touched: Miss, combo break and life loss. Untouched: the hazard is avoided, which
			// counts as a successful judged note so it adds score and combo.
			JudgeInfo = (IsContact() ? NoteResult.Miss : NoteResult.Perfect, NoteResultDescription.None);
			OffsetJudgeTime = 0f;
			State = NoteState.Done;
		}

		private bool IsContact()
		{
			return ContactProbe != null && ContactProbe(LaneStart, LaneEnd);
		}

		// A hidden damage tick has no view; it only reads input.
		protected override void OnSpawnNote()
		{
			if (isHidden)
			{
				return;
			}

			base.OnSpawnNote();
		}

		public override bool IsJudgment(ref LiveTouch touch, float lane)
		{
			return false;
		}

		public override bool Judgment(ref LiveTouch touch, float lane)
		{
			return false;
		}

		// Auto play never touches the hazard. The avoided hazard still counts for score and combo.
		public override bool AutoJudgment(MusicScoreInfo currentFrameInfo)
		{
			if (State == NoteState.Done || MusicScoreInfo.time > currentFrameInfo.time)
			{
				return false;
			}

			JudgeInfo = (NoteResult.Perfect, NoteResultDescription.None);
			State = NoteState.Done;
			return true;
		}
	}
}

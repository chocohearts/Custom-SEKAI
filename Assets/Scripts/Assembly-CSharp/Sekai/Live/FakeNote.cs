namespace Sekai.Live
{
	/// <summary>
	/// A NextRUSH+ fake note. It is drawn like a note but has no judgment: it never takes input,
	/// never adds combo or score, and never breaks a run. The view draws it as a ghost.
	/// </summary>
	public class FakeNote : NoteBase
	{
		public override bool HasJudgment
		{
			get
			{
				return false;
			}
		}

		public FakeNote()
		{
			Category = NoteCategory.Fake;
		}

		public FakeNote(MusicScoreInfo info, int id, int laneStart, int laneEnd, NoteCategory category, NoteType type,
			float speedRatio, NoteDirection direction = NoteDirection.Default)
			: base(info, id, laneStart, laneEnd, category, speedRatio, 0f, type)
		{
			Direction = direction;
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
			if (currentFrameInfo.time >= MusicScoreInfo.time)
			{
				JudgeInfo = (NoteResult.None, NoteResultDescription.None);
				State = NoteState.Done;
			}
		}

		public override bool IsJudgment(ref LiveTouch touch, float lane)
		{
			return false;
		}

		public override bool Judgment(ref LiveTouch touch, float lane)
		{
			return false;
		}

		public override bool AutoJudgment(MusicScoreInfo currentFrameInfo)
		{
			if (State == NoteState.Done || MusicScoreInfo.time > currentFrameInfo.time)
			{
				return false;
			}

			JudgeInfo = (NoteResult.None, NoteResultDescription.None);
			State = NoteState.Done;
			return true;
		}

		// A decoration only leaves the view; it publishes no judgment, combo, score or damage.
		protected override void OnUnSpawnNote()
		{
			onUnspawn?.Invoke(this);
		}
	}
}

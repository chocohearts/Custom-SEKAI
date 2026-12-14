using System.Collections.Generic;

namespace Sekai.Live
{
	public interface INote
	{
		MusicScoreInfo MusicScoreInfo { get; }

		float OffsetJudgeTime { get; }

		int DefaultLeftLane { get; }

		int DefaultRightLane { get; }

		int LaneStart { get; set; }

		int LaneEnd { get; set; }

		float LaneStartF { get; set; }

		float LaneEndF { get; set; }

		float JudgeLaneStart { get; set; }

		float JudgeLaneEnd { get; set; }

		float Progress { get; }

		NoteState State { get; }

		(NoteResult result, NoteResultDescription description) JudgeInfo { get; }

		NoteResult Result { get; }

		NoteCategory Category { get; }

		NoteType Type { get; }

		NoteDirection Direction { get; }

		NoteLineType LineType { get; }

		INote ParentNote { get; }

		INote ChildNote { get; }

		INote PairNote { get; }

		List<INote> ViewNoteList { get; set; }

		bool IsSkip { get; }

		/// <summary>Next SEKAI note height, in lane widths. 0 is the normal stage height.</summary>
		float Elevation { get; }

		/// <summary>Next SEKAI note colour style. 0 keeps the note skin colour.</summary>
		int Style { get; }

		int Id { get; }
	}
}

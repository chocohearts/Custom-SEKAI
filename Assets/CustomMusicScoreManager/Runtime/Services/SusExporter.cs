using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sekai.Live;
using Sekai.MusicScoreMaker.Ingame.Models;
using Sekai.MusicScoreMaker.Ingame.Utilities;

namespace Sekai.CustomMusicScoreManager
{
	public static class SusExporter
	{
		private const int TicksPerBeat = 480;

		private const long TicksPerBar = 1920L;

		private const int LaneCount = 12;

		private const int LongNoCount = 36;

		private const int BpmIdCount = 1295;

		private const string EmptyPair = "00";

		private const string Base36Lower = "0123456789abcdefghijklmnopqrstuvwxyz";

		private const string Base36Upper = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

		private sealed class TimeSignatureSection
		{
			public long StartTicks;

			public long BarLengthTicks;

			public int StartBar;
		}

		private sealed class ChainInfo
		{
			public bool IsGuide;

			public int LongNo;
		}

		private sealed class LongNoAllocator
		{
			private readonly long[] _releaseTicks = new long[LongNoCount];

			public LongNoAllocator()
			{
				for (int i = 0; i < _releaseTicks.Length; i++)
				{
					_releaseTicks[i] = long.MinValue;
				}
			}

			public int Allocate(long startTicks, long endTicks)
			{
				for (int i = 0; i < LongNoCount; i++)
				{
					if (_releaseTicks[i] <= startTicks)
					{
						_releaseTicks[i] = endTicks + 1L;
						return i;
					}
				}
				int oldest = 0;
				for (int i = 1; i < LongNoCount; i++)
				{
					if (_releaseTicks[i] < _releaseTicks[oldest])
					{
						oldest = i;
					}
				}
				_releaseTicks[oldest] = endTicks + 1L;
				return oldest;
			}
		}

		private sealed class LineEntry
		{
			public long Offset;

			public long BarLength;

			public string Value;
		}

		private sealed class Line
		{
			public int LaneType;

			public int Lane;

			public int LongNo;

			public bool BeforeLane1;

			public long SlotCount = 1L;

			public readonly List<LineEntry> Entries = new List<LineEntry>();

			public readonly Dictionary<int, string> SlotValues = new Dictionary<int, string>();

			public void Add(long offset, long barLength, string value)
			{
				Entries.Add(new LineEntry { Offset = offset, BarLength = barLength, Value = value });
			}

			public void FinalizeSlots()
			{
				SlotCount = 1L;
				foreach (LineEntry entry in Entries)
				{
					long denominator = entry.Offset == 0L ? 1L : entry.BarLength / Gcd(entry.Offset, entry.BarLength);
					SlotCount = Lcm(SlotCount, denominator);
				}
				SlotValues.Clear();
				foreach (LineEntry entry in Entries)
				{
					int slot = SlotCount <= 1L ? 0 : (int)(entry.Offset * SlotCount / entry.BarLength);
					SlotValues[slot] = entry.Value;
				}
			}
		}

		private sealed class BarLines
		{
			public string TimeSignature;

			public Line BpmLine;

			public readonly Dictionary<(int LaneType, int Lane, int LongNo), Line> LineMap = new Dictionary<(int, int, int), Line>();

			public readonly List<Line> NoteLines = new List<Line>();

			public Line GetNoteLine(int laneType, int lane, int longNo)
			{
				(int, int, int) key = (laneType, lane, longNo);
				if (!LineMap.TryGetValue(key, out Line line))
				{
					line = new Line { LaneType = laneType, Lane = lane, LongNo = longNo };
					LineMap[key] = line;
					NoteLines.Add(line);
				}
				return line;
			}
		}

		private sealed class RowSpec
		{
			public int LaneType;

			public char Code;

			public int LongNo;

			public bool BeforeLane1;
		}

		private sealed class PlacedNote
		{
			public int Bar;

			public long Offset;

			public long BarLength;

			public int Lane;

			public char WidthChar;

			public string SpeedSuffix;

			public readonly List<RowSpec> Rows = new List<RowSpec>();
		}

		public static string Export(MusicScoreMakerData data)
		{
			if (data == null)
			{
				return string.Empty;
			}

			List<MusicScoreNoteBase> notes = new List<MusicScoreNoteBase>();
			if (data.NoteList != null)
			{
				foreach (MusicScoreNoteBase note in data.NoteList)
				{
					if (note == null || note.category == NoteCategory.Combo || note.category == NoteCategory.Error || note.noteBaseType == MusicScoreNoteBase.NoteBaseType.LongHoldCombo)
					{
						continue;
					}
					notes.Add(note);
				}
			}
			notes.Sort((left, right) =>
			{
				int compare = left.ticks.CompareTo(right.ticks);
				return compare != 0 ? compare : left.id.CompareTo(right.id);
			});

			SortedDictionary<long, float> bpmEvents = new SortedDictionary<long, float>();
			SortedDictionary<long, float> speedEvents = new SortedDictionary<long, float>();
			SortedDictionary<long, float> volumeEvents = new SortedDictionary<long, float>();
			SortedDictionary<long, (int Numerator, int Denominator)> timeSignatureEvents = new SortedDictionary<long, (int, int)>();
			if (data.MusicScoreEventDataList != null)
			{
				foreach (MusicScoreEventData eventData in data.MusicScoreEventDataList)
				{
					if (eventData == null)
					{
						continue;
					}
					long ticks = Math.Max(0L, eventData.ticks);
					switch (eventData.eventType)
					{
					case MusicScoreEventType.BPM:
						if (TryGetFiniteFloat(eventData.changeValue, out float bpm))
						{
							bpmEvents[ticks] = bpm;
						}
						break;
					case MusicScoreEventType.HighSpeed:
						if (TryGetFiniteFloat(eventData.changeValue, out float speed))
						{
							speedEvents[ticks] = speed;
						}
						break;
					case MusicScoreEventType.SeVolume:
						if (TryGetFiniteFloat(eventData.changeValue, out float volume))
						{
							volumeEvents[ticks] = volume;
						}
						break;
					case MusicScoreEventType.TimeSignature:
					{
						(int numerator, int denominator) = MusicScoreMakerUtility.GetTimeSignatureFromChangeValue(eventData.changeValue);
						if (numerator > 0 && denominator > 0)
						{
							timeSignatureEvents[ticks] = (numerator, denominator);
						}
						break;
					}
					}
				}
			}

			List<TimeSignatureSection> sections = BuildSections(timeSignatureEvents);

			Dictionary<string, string> bpmIdByText = new Dictionary<string, string>(StringComparer.Ordinal);
			List<KeyValuePair<string, string>> bpmDefinitions = new List<KeyValuePair<string, string>>();
			List<KeyValuePair<long, string>> bpmPlacements = new List<KeyValuePair<long, string>>();
			foreach (KeyValuePair<long, float> pair in bpmEvents)
			{
				string text = FormatFloat(pair.Value);
				if (!bpmIdByText.TryGetValue(text, out string id))
				{
					id = FormatBpmId(bpmDefinitions.Count + 1);
					bpmIdByText[text] = id;
					bpmDefinitions.Add(new KeyValuePair<string, string>(id, text));
				}
				bpmPlacements.Add(new KeyValuePair<long, string>(pair.Key, id));
			}

			SortedDictionary<int, BarLines> barLines = new SortedDictionary<int, BarLines>();
			BarLines GetBarLines(int bar)
			{
				if (!barLines.TryGetValue(bar, out BarLines lines))
				{
					lines = new BarLines();
					barLines[bar] = lines;
				}
				return lines;
			}

			foreach (KeyValuePair<long, (int Numerator, int Denominator)> pair in timeSignatureEvents)
			{
				MapTicks(pair.Key, sections, out int bar, out _, out _);
				float beats = pair.Value.Numerator * 4f / pair.Value.Denominator;
				GetBarLines(bar).TimeSignature = FormatFloat(beats);
			}

			foreach (KeyValuePair<long, string> pair in bpmPlacements)
			{
				MapTicks(pair.Key, sections, out int bar, out long offset, out long barLength);
				BarLines lines = GetBarLines(bar);
				lines.BpmLine ??= new Line { LaneType = 8 };
				lines.BpmLine.Add(offset, barLength, pair.Value);
			}

			Dictionary<int, MusicScoreNoteBase> noteById = new Dictionary<int, MusicScoreNoteBase>();
			foreach (MusicScoreNoteBase note in notes)
			{
				if (!noteById.ContainsKey(note.id))
				{
					noteById[note.id] = note;
				}
			}
			Dictionary<int, ChainInfo> chains = BuildChains(notes, noteById);

			List<PlacedNote> placedNotes = new List<PlacedNote>();
			foreach (MusicScoreNoteBase note in notes)
			{
				int lane = Math.Min(Math.Max(note.laneStart, 0), LaneCount - 1);
				int width = note.laneEnd - note.laneStart + 1;
				if (width < 1)
				{
					width = 1;
				}
				if (width > LaneCount - lane)
				{
					width = LaneCount - lane;
				}
				PlacedNote placed = new PlacedNote
				{
					Lane = lane,
					WidthChar = GetWidthChar(width),
					SpeedSuffix = IsDefaultSpeedRatio(note.speedRatio) ? string.Empty : FormatFloat(note.speedRatio)
				};
				chains.TryGetValue(note.id, out ChainInfo chain);
				AppendNoteRows(placed, note, chain);
				if (placed.Rows.Count == 0)
				{
					continue;
				}
				MapTicks(note.ticks, sections, out placed.Bar, out placed.Offset, out placed.BarLength);
				placedNotes.Add(placed);
			}

			foreach (PlacedNote placed in placedNotes)
			{
				BarLines barContent = GetBarLines(placed.Bar);
				foreach (RowSpec row in placed.Rows)
				{
					int longNo = row.LaneType == 3 || row.LaneType == 9 ? row.LongNo : -1;
					Line line = barContent.GetNoteLine(row.LaneType, placed.Lane, longNo);
					if (row.BeforeLane1)
					{
						line.BeforeLane1 = true;
					}
					line.Add(placed.Offset, placed.BarLength, BuildNoteValue(row.Code, placed.WidthChar, placed.SpeedSuffix));
				}
			}

			StringBuilder builder = new StringBuilder();
			builder.Append("#REQUEST \"ticks_per_beat ").Append(TicksPerBeat.ToString(CultureInfo.InvariantCulture)).Append("\"\n");
			foreach (KeyValuePair<string, string> definition in bpmDefinitions)
			{
				builder.Append("#BPM").Append(definition.Key).Append(':').Append(definition.Value).Append('\n');
			}
			AppendPositionedEventLine(builder, "#TIL00:", speedEvents, sections);
			AppendPositionedEventLine(builder, "#VOLUME:", volumeEvents, sections);

			foreach (KeyValuePair<int, BarLines> pair in barLines)
			{
				int bar = pair.Key;
				BarLines content = pair.Value;
				string barText = FormatBar(bar);
				if (!string.IsNullOrEmpty(content.TimeSignature))
				{
					builder.Append('#').Append(barText).Append("02:").Append(content.TimeSignature).Append('\n');
				}
				if (content.BpmLine != null)
				{
					content.BpmLine.FinalizeSlots();
					AppendValueLine(builder, "#" + barText + "08:", content.BpmLine);
				}
				if (content.NoteLines.Count == 0)
				{
					continue;
				}
				content.NoteLines.Sort(CompareLines);
				foreach (Line line in content.NoteLines)
				{
					line.FinalizeSlots();
					StringBuilder prefix = new StringBuilder();
					prefix.Append('#').Append(barText).Append(line.LaneType.ToString(CultureInfo.InvariantCulture));
					prefix.Append(GetLaneChar(line.Lane));
					if (line.LaneType == 3 || line.LaneType == 9)
					{
						prefix.Append(GetLongNoChar(line.LongNo));
					}
					prefix.Append(':');
					AppendValueLine(builder, prefix.ToString(), line);
				}
			}
			return builder.ToString();
		}

		private static void AppendPositionedEventLine(StringBuilder builder, string prefix, SortedDictionary<long, float> events, List<TimeSignatureSection> sections)
		{
			if (events.Count == 0)
			{
				return;
			}
			builder.Append(prefix);
			bool first = true;
			foreach (KeyValuePair<long, float> pair in events)
			{
				MapTicks(pair.Key, sections, out int bar, out long offset, out _);
				if (!first)
				{
					builder.Append(',');
				}
				first = false;
				builder.Append(bar.ToString(CultureInfo.InvariantCulture)).Append('\'').Append(offset.ToString(CultureInfo.InvariantCulture)).Append(':').Append(FormatFloat(pair.Value));
			}
			builder.Append('\n');
		}

		private static void AppendValueLine(StringBuilder builder, string prefix, Line line)
		{
			builder.Append(prefix);
			for (int i = 0; i < line.SlotCount; i++)
			{
				builder.Append(line.SlotValues.TryGetValue(i, out string value) ? value : EmptyPair);
			}
			builder.Append('\n');
		}

		private static int CompareLines(Line left, Line right)
		{
			int leftPriority = GetLinePriority(left);
			int rightPriority = GetLinePriority(right);
			if (leftPriority != rightPriority)
			{
				return leftPriority.CompareTo(rightPriority);
			}
			int compare = left.Lane.CompareTo(right.Lane);
			if (compare != 0)
			{
				return compare;
			}
			compare = left.LaneType.CompareTo(right.LaneType);
			if (compare != 0)
			{
				return compare;
			}
			return left.LongNo.CompareTo(right.LongNo);
		}

		private static int GetLinePriority(Line line)
		{
			if (line.LaneType == 1)
			{
				return 0;
			}
			if (line.LaneType == 3 && line.BeforeLane1)
			{
				return -1;
			}
			if (line.LaneType == 5)
			{
				return 1;
			}
			return 2;
		}

		private static List<TimeSignatureSection> BuildSections(SortedDictionary<long, (int Numerator, int Denominator)> changes)
		{
			List<TimeSignatureSection> sections = new List<TimeSignatureSection>();
			foreach (KeyValuePair<long, (int Numerator, int Denominator)> pair in changes)
			{
				long ticks = pair.Key;
				long barLength = GetBarLengthTicks(pair.Value.Numerator, pair.Value.Denominator);
				if (sections.Count == 0)
				{
					if (ticks <= 0L)
					{
						sections.Add(new TimeSignatureSection { StartTicks = 0L, BarLengthTicks = barLength, StartBar = 0 });
						continue;
					}
					sections.Add(new TimeSignatureSection { StartTicks = 0L, BarLengthTicks = TicksPerBar, StartBar = 0 });
				}
				TimeSignatureSection previous = sections[sections.Count - 1];
				if (ticks <= previous.StartTicks)
				{
					previous.BarLengthTicks = barLength;
					continue;
				}
				int startBar = previous.StartBar + (int)((ticks - previous.StartTicks) / previous.BarLengthTicks);
				sections.Add(new TimeSignatureSection { StartTicks = ticks, BarLengthTicks = barLength, StartBar = startBar });
			}
			if (sections.Count == 0)
			{
				sections.Add(new TimeSignatureSection { StartTicks = 0L, BarLengthTicks = TicksPerBar, StartBar = 0 });
			}
			return sections;
		}

		private static long GetBarLengthTicks(int numerator, int denominator)
		{
			if (numerator <= 0 || denominator <= 0)
			{
				return TicksPerBar;
			}
			long length = (long)Math.Round(TicksPerBar * (numerator / (float)denominator));
			return length < 1L ? 1L : length;
		}

		private static void MapTicks(long ticks, List<TimeSignatureSection> sections, out int bar, out long offset, out long barLength)
		{
			TimeSignatureSection section = sections[0];
			for (int i = 1; i < sections.Count; i++)
			{
				if (sections[i].StartTicks > ticks)
				{
					break;
				}
				section = sections[i];
			}
			long delta = ticks - section.StartTicks;
			long barOffset = delta / section.BarLengthTicks;
			bar = section.StartBar + (int)barOffset;
			offset = delta - barOffset * section.BarLengthTicks;
			barLength = section.BarLengthTicks;
		}

		private static Dictionary<int, ChainInfo> BuildChains(List<MusicScoreNoteBase> notes, Dictionary<int, MusicScoreNoteBase> noteById)
		{
			Dictionary<int, ChainInfo> result = new Dictionary<int, ChainInfo>();
			LongNoAllocator longAllocator = new LongNoAllocator();
			LongNoAllocator guideAllocator = new LongNoAllocator();
			foreach (MusicScoreNoteBase start in notes)
			{
				if (start.previousConnectionId != -1 || start.nextConnectionId == -1)
				{
					continue;
				}
				bool isGuide = start.category == NoteCategory.Guide || start.noteBaseType == MusicScoreNoteBase.NoteBaseType.Guide;
				List<MusicScoreNoteBase> members = new List<MusicScoreNoteBase>();
				HashSet<int> visited = new HashSet<int>();
				long endTicks = start.ticks;
				MusicScoreNoteBase current = start;
				while (current != null && visited.Add(current.id))
				{
					members.Add(current);
					if (current.ticks > endTicks)
					{
						endTicks = current.ticks;
					}
					if (current.nextConnectionId == -1 || !noteById.TryGetValue(current.nextConnectionId, out MusicScoreNoteBase next))
					{
						break;
					}
					current = next;
				}
				int longNo = isGuide ? guideAllocator.Allocate(start.ticks, endTicks) : longAllocator.Allocate(start.ticks, endTicks);
				ChainInfo info = new ChainInfo { IsGuide = isGuide, LongNo = longNo };
				foreach (MusicScoreNoteBase member in members)
				{
					if (!result.ContainsKey(member.id))
					{
						result[member.id] = info;
					}
				}
			}
			return result;
		}

		private static void AppendNoteRows(PlacedNote placed, MusicScoreNoteBase note, ChainInfo chain)
		{
			bool hasPrevious = note.previousConnectionId != -1;
			bool hasNext = note.nextConnectionId != -1;
			if (!hasPrevious && !hasNext)
			{
				AppendSingleRows(placed, note);
				return;
			}
			if (!hasPrevious)
			{
				AppendStartRows(placed, note, chain);
				return;
			}
			if (chain == null)
			{
				AppendSingleRows(placed, note);
				return;
			}
			if (!hasNext)
			{
				AppendEndRows(placed, note, chain);
				return;
			}
			AppendMiddleRows(placed, note, chain);
		}

		private static void AppendSingleRows(PlacedNote placed, MusicScoreNoteBase note)
		{
			bool isCritical = note.type == NoteType.Critical;
			if (note.isSkip || note.category == NoteCategory.Skip || note.category == NoteCategory.Hidden || note.category == NoteCategory.Connection)
			{
				AddRow(placed, 1, '3');
				AddLineTypeRow(placed, note);
				return;
			}
			switch (note.category)
			{
			case NoteCategory.Friction:
				AddRow(placed, 1, isCritical ? '6' : '5');
				AddLineTypeRow(placed, note);
				break;
			case NoteCategory.FrictionHide:
				AddRow(placed, 1, isCritical ? '8' : '7');
				AddLineTypeRow(placed, note);
				break;
			case NoteCategory.Flick:
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddRow(placed, 5, GetFlickCode(note.direction));
				break;
			case NoteCategory.FrictionFlick:
				AddRow(placed, 1, isCritical ? '6' : '5');
				AddRow(placed, 5, GetFlickCode(note.direction));
				break;
			case NoteCategory.Normal:
			default:
				AddRow(placed, 1, isCritical ? '2' : '1');
				AddLineTypeRow(placed, note);
				break;
			}
		}

		private static void AppendStartRows(PlacedNote placed, MusicScoreNoteBase note, ChainInfo chain)
		{
			bool isCritical = note.type == NoteType.Critical;
			int longNo = chain != null ? chain.LongNo : 0;
			if ((chain != null && chain.IsGuide) || note.category == NoteCategory.Guide)
			{
				AddRow(placed, 9, '1', longNo);
				return;
			}
			if (note.category == NoteCategory.FrictionHideLong || note.noteBaseType == MusicScoreNoteBase.NoteBaseType.FrictionHideLong)
			{
				AddRow(placed, 1, isCritical ? '8' : '7');
				AddLineTypeRow(placed, note);
				AddRow(placed, 3, '1', longNo);
				return;
			}
			if (note.category == NoteCategory.FrictionLong || note.noteBaseType == MusicScoreNoteBase.NoteBaseType.FrictionLong)
			{
				AddRow(placed, 1, isCritical ? '6' : '5');
				AddLineTypeRow(placed, note);
				AddRow(placed, 3, '1', longNo);
				return;
			}
			if (isCritical)
			{
				AddRow(placed, 1, '2');
			}
			AddLineTypeRow(placed, note);
			AddRow(placed, 3, '1', longNo);
		}

		private static void AppendMiddleRows(PlacedNote placed, MusicScoreNoteBase note, ChainInfo chain)
		{
			bool isCritical = note.type == NoteType.Critical;
			int longNo = chain.LongNo;
			if (chain.IsGuide)
			{
				AddRow(placed, 9, '3', longNo);
				return;
			}
			if (note.isSkip || note.category == NoteCategory.Skip)
			{
				AddRow(placed, 1, '3');
				AddLineTypeRow(placed, note);
				bool isHiddenConnection = note.category == NoteCategory.Hidden || note.noteBaseType == MusicScoreNoteBase.NoteBaseType.HiddenConnection;
				AddRow(placed, 3, isHiddenConnection ? '5' : '3', longNo);
				return;
			}
			switch (note.category)
			{
			case NoteCategory.Hidden:
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddLineTypeRow(placed, note);
				AddRow(placed, 3, '5', longNo);
				break;
			case NoteCategory.Normal:
				AddRow(placed, 3, '2', longNo);
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddLineTypeRow(placed, note);
				break;
			case NoteCategory.Flick:
				AddRow(placed, 3, '2', longNo);
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddRow(placed, 5, GetFlickCode(note.direction));
				break;
			case NoteCategory.FrictionFlick:
				AddRow(placed, 3, '2', longNo);
				AddRow(placed, 1, isCritical ? '6' : '5');
				AddRow(placed, 5, GetFlickCode(note.direction));
				break;
			case NoteCategory.Friction:
			case NoteCategory.FrictionLong:
			case NoteCategory.FrictionHide:
			case NoteCategory.FrictionHideLong:
			{
				bool isFrictionHide = note.category == NoteCategory.FrictionHide || note.category == NoteCategory.FrictionHideLong || note.noteBaseType == MusicScoreNoteBase.NoteBaseType.FrictionHide || note.noteBaseType == MusicScoreNoteBase.NoteBaseType.FrictionHideLong;
				placed.Rows.Add(new RowSpec { LaneType = 3, Code = '3', LongNo = longNo, BeforeLane1 = true });
				AddRow(placed, 1, GetFrictionCode(isFrictionHide, isCritical));
				AddLineTypeRow(placed, note);
				break;
			}
			case NoteCategory.Connection:
			default:
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddLineTypeRow(placed, note);
				AddRow(placed, 3, '3', longNo);
				break;
			}
		}

		private static void AppendEndRows(PlacedNote placed, MusicScoreNoteBase note, ChainInfo chain)
		{
			bool isCritical = note.type == NoteType.Critical;
			int longNo = chain.LongNo;
			if (chain.IsGuide || note.category == NoteCategory.GuideEnd)
			{
				AddRow(placed, 9, '2', longNo);
				return;
			}
			switch (note.category)
			{
			case NoteCategory.Flick:
				AddRow(placed, 3, '2', longNo);
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddRow(placed, 5, GetFlickCode(note.direction));
				break;
			case NoteCategory.FrictionFlick:
				AddRow(placed, 3, '2', longNo);
				AddRow(placed, 1, isCritical ? '6' : '5');
				AddRow(placed, 5, GetFlickCode(note.direction));
				break;
			case NoteCategory.Friction:
			case NoteCategory.FrictionLong:
				AddRow(placed, 3, '2', longNo);
				AddRow(placed, 1, isCritical ? '6' : '5');
				AddLineTypeRow(placed, note);
				break;
			case NoteCategory.FrictionHide:
			case NoteCategory.FrictionHideLong:
				AddRow(placed, 3, '2', longNo);
				AddRow(placed, 1, isCritical ? '8' : '7');
				AddLineTypeRow(placed, note);
				break;
			case NoteCategory.Long:
			case NoteCategory.Normal:
			default:
				AddRow(placed, 3, '2', longNo);
				if (isCritical)
				{
					AddRow(placed, 1, '2');
				}
				AddLineTypeRow(placed, note);
				break;
			}
		}

		private static void AddRow(PlacedNote placed, int laneType, char code, int longNo = -1)
		{
			placed.Rows.Add(new RowSpec { LaneType = laneType, Code = code, LongNo = longNo });
		}

		private static void AddLineTypeRow(PlacedNote placed, MusicScoreNoteBase note)
		{
			if (note.noteLineType == NoteLineType.EaseIn)
			{
				AddRow(placed, 5, '2');
			}
			else if (note.noteLineType == NoteLineType.EaseOut)
			{
				AddRow(placed, 5, '5');
			}
		}

		private static char GetFrictionCode(bool isFrictionHide, bool isCritical)
		{
			if (isFrictionHide)
			{
				return isCritical ? '8' : '7';
			}
			return isCritical ? '6' : '5';
		}

		private static char GetFlickCode(NoteDirection direction)
		{
			switch (direction)
			{
			case NoteDirection.Left:
				return '3';
			case NoteDirection.Right:
				return '4';
			default:
				return '1';
			}
		}

		private static string BuildNoteValue(char code, char widthChar, string speedSuffix)
		{
			if (string.IsNullOrEmpty(speedSuffix))
			{
				return new string(new[] { code, widthChar });
			}
			return new string(new[] { code, widthChar }) + "," + speedSuffix + " ";
		}

		private static char GetLaneChar(int lane)
		{
			int index = Math.Min(Math.Max(lane, 0), LaneCount - 1) + 2;
			return Base36Lower[index];
		}

		private static char GetWidthChar(int width)
		{
			return Base36Lower[Math.Min(Math.Max(width, 1), 12)];
		}

		private static char GetLongNoChar(int longNo)
		{
			return Base36Lower[Math.Min(Math.Max(longNo, 0), LongNoCount - 1)];
		}

		private static string FormatBar(int bar)
		{
			return Math.Max(bar, 0).ToString("D3", CultureInfo.InvariantCulture);
		}

		private static string FormatBpmId(int index)
		{
			int normalized = ((index - 1) % BpmIdCount + BpmIdCount) % BpmIdCount + 1;
			int high = normalized / 36;
			int low = normalized % 36;
			return new string(new[] { Base36Upper[high], Base36Upper[low] });
		}

		private static string FormatFloat(float value)
		{
			if (float.IsNaN(value) || float.IsInfinity(value))
			{
				return "0";
			}
			return value.ToString("0.######", CultureInfo.InvariantCulture);
		}

		private static bool IsDefaultSpeedRatio(float value)
		{
			return float.IsNaN(value) || float.IsInfinity(value) || Math.Abs(value - 1f) < 0.0001f;
		}

		private static bool TryGetFiniteFloat(object value, out float result)
		{
			result = 0f;
			if (value == null)
			{
				return false;
			}
			if (value is string text)
			{
				if (!float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out result))
				{
					return false;
				}
			}
			else if (value is IConvertible convertible)
			{
				try
				{
					result = convertible.ToSingle(CultureInfo.InvariantCulture);
				}
				catch (Exception)
				{
					return false;
				}
			}
			else if (!float.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out result))
			{
				return false;
			}
			return !float.IsNaN(result) && !float.IsInfinity(result);
		}

		private static long Gcd(long a, long b)
		{
			a = Math.Abs(a);
			b = Math.Abs(b);
			while (b != 0L)
			{
				long remainder = a % b;
				a = b;
				b = remainder;
			}
			return a == 0L ? 1L : a;
		}

		private static long Lcm(long a, long b)
		{
			if (a <= 0L)
			{
				return b <= 0L ? 1L : b;
			}
			if (b <= 0L)
			{
				return a;
			}
			return a / Gcd(a, b) * b;
		}
	}
}

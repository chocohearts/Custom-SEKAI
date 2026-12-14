using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sekai.CustomMusicScoreManager
{
	/// <summary>
	/// Converts a Sonolus Next SEKAI / Next RUSH LevelData chart (the format UntitledCharts stores)
	/// into PJSK SUS text. The SUS text then goes through the normal custom chart import, so the
	/// game builds the score the same way as for an uploaded SUS file.
	/// </summary>
	public static class SonolusLevelDataConverter
	{
		private const int DefaultMeter = 4;

		private const int DefaultBpm = 120;

		private const int DivisionsPerBeat = 480;

		private const int MaxMeter = 16;

		private const double Epsilon = 1e-6;

		public sealed class ConversionResult
		{
			public string SusText;

			public double DurationSeconds;

			public int NoteCount;
		}

		private sealed class LevelData
		{
			[JsonProperty("entities")]
			public List<Entity> Entities;

			[JsonProperty("bgmOffset")]
			public double BgmOffset;

			[JsonProperty("waveoffset")]
			public double WaveOffset;
		}

		private sealed class Entity
		{
			[JsonProperty("name")]
			public string Name;

			[JsonProperty("archetype")]
			public string Archetype;

			[JsonProperty("data")]
			public List<Field> Data;

			private Dictionary<string, Field> _fields;

			public bool IsNote => !string.IsNullOrEmpty(Archetype) && Archetype.EndsWith("Note", StringComparison.Ordinal);

			public Field Find(string key)
			{
				if (Data == null)
				{
					return null;
				}
				if (_fields == null)
				{
					_fields = new Dictionary<string, Field>(StringComparer.Ordinal);
					foreach (Field field in Data)
					{
						if (field != null && !string.IsNullOrEmpty(field.Name))
						{
							_fields[field.Name] = field;
						}
					}
				}
				return _fields.TryGetValue(key, out Field result) ? result : null;
			}

			public double Number(string key, double fallback = 0.0)
			{
				Field field = Find(key);
				if (field?.Value == null)
				{
					return fallback;
				}
				switch (field.Value.Type)
				{
					case JTokenType.Integer:
					case JTokenType.Float:
						return field.Value.Value<double>();
					case JTokenType.Boolean:
						return field.Value.Value<bool>() ? 1.0 : 0.0;
					case JTokenType.String:
						return double.TryParse(field.Value.Value<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : fallback;
					default:
						return fallback;
				}
			}

			public string Reference(string key) => Find(key)?.Reference;
		}

		private sealed class Field
		{
			[JsonProperty("name")]
			public string Name;

			[JsonProperty("value")]
			public JToken Value;

			[JsonProperty("ref")]
			public string Reference;
		}

		private sealed class Bar
		{
			public int Index;

			public double StartBeat;

			public int Meter;
		}

		private sealed class BpmPoint
		{
			public double Beat;

			public double Bpm;

			public int Meter;
		}

		private sealed class NoteLine
		{
			public string[] Slots;
		}

		private enum NotePart
		{
			None,
			Head,
			Tail
		}

		private enum NoteBody
		{
			None,
			Tap,
			Flick,
			Trace,
			TraceFlick,
			Release,
			Tick,
			Damage,
			HiddenTick,
			HiddenDamageTick,
			Anchor
		}

		/// <summary>
		/// One note archetype split into the parts the converter cares about. Next SEKAI and
		/// Next RUSH+ load the same LevelData with different archetype names, so both name sets
		/// are normalised here instead of in every writer.
		/// </summary>
		private sealed class NoteShape
		{
			public bool IsNote;

			public bool IsFake;

			public bool IsCritical;

			public NotePart Part;

			public NoteBody Body;
		}

		private sealed class Builder
		{
			public readonly Dictionary<string, NoteLine> Lines = new Dictionary<string, NoteLine>(StringComparer.Ordinal);

			public readonly Dictionary<int, NoteLine> BpmLines = new Dictionary<int, NoteLine>();

			public readonly Dictionary<string, string> BpmIds = new Dictionary<string, string>(StringComparer.Ordinal);

			public readonly List<string> BpmDefinitions = new List<string>();

			public readonly Dictionary<int, string> TimeSignatures = new Dictionary<int, string>();

			public readonly Dictionary<string, HashSet<int>> Occupied = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);

			public string HighSpeedLine;

			public readonly Dictionary<string, string> NoteExtras = new Dictionary<string, string>(StringComparer.Ordinal);

			public string CameraLine;

			public string StageLine;

			public string StageStyleLine;

			public string StageMaskLine;

			public string StagePivotLine;

			public string StageWindowLine;

			public int LongNoteCounter = 1;

			public int NoteCount;
		}

		/// <summary>
		/// True when the file is a Sonolus LevelData chart: a plain JSON level, or the gzipped
		/// .json.gz form. A custom score.json does not match.
		/// </summary>
		public static bool IsLevelData(string path)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return false;
			}

			try
			{
				return IsLevelData(File.ReadAllBytes(path));
			}
			catch (IOException)
			{
				return false;
			}
		}

		public static bool IsLevelData(byte[] chartBytes)
		{
			if (chartBytes == null || chartBytes.Length == 0)
			{
				return false;
			}

			// A .json.gz chart is gzip-compressed LevelData.
			if (chartBytes.Length >= 2 && chartBytes[0] == 0x1F && chartBytes[1] == 0x8B)
			{
				return true;
			}

			try
			{
				string json = DecodeJson(chartBytes);
				JObject root = JObject.Parse(json);
				return root["entities"] is JArray entities
					&& entities.Count > 0
					&& entities[0] is JObject first
					&& first["archetype"] != null;
			}
			catch (Exception)
			{
				return false;
			}
		}

		public static ConversionResult Convert(byte[] chartBytes, string sourceName = "chart")
		{
			if (chartBytes == null || chartBytes.Length == 0)
			{
				throw new InvalidOperationException("The chart file is empty.");
			}

			string json = DecodeJson(chartBytes);
			LevelData level = JsonConvert.DeserializeObject<LevelData>(json);
			if (level?.Entities == null || level.Entities.Count == 0)
			{
				throw new InvalidOperationException("The chart file has no entities.");
			}

			return Convert(level);
		}

		private static string DecodeJson(byte[] chartBytes)
		{
			if (chartBytes.Length >= 4 && chartBytes[0] == 0x50 && chartBytes[1] == 0x4B)
			{
				throw new InvalidOperationException("Sonolus editor projects (.nxsp) are not supported. Use a published chart.");
			}

			byte[] data = chartBytes;
			if (chartBytes.Length >= 2 && chartBytes[0] == 0x1F && chartBytes[1] == 0x8B)
			{
				using MemoryStream input = new MemoryStream(chartBytes);
				using GZipStream gzip = new GZipStream(input, CompressionMode.Decompress);
				using MemoryStream output = new MemoryStream();
				gzip.CopyTo(output);
				data = output.ToArray();
			}

			int start = 0;
			while (start < data.Length && (data[start] == 0xEF || data[start] == 0xBB || data[start] == 0xBF || data[start] == (byte)' ' || data[start] == (byte)'\n' || data[start] == (byte)'\r' || data[start] == (byte)'\t'))
			{
				start++;
			}
			if (start >= data.Length || data[start] != (byte)'{')
			{
				throw new InvalidOperationException("The chart file is not a Sonolus LevelData JSON.");
			}

			return Encoding.UTF8.GetString(data, start, data.Length - start);
		}

		private static ConversionResult Convert(LevelData level)
		{
			Dictionary<string, Entity> byName = new Dictionary<string, Entity>(StringComparer.Ordinal);
			foreach (Entity entity in level.Entities)
			{
				if (entity != null && !string.IsNullOrEmpty(entity.Name))
				{
					byName[entity.Name] = entity;
				}
			}

			double maxBeat = 0.0;
			foreach (Entity entity in level.Entities)
			{
				if (entity != null)
				{
					maxBeat = Math.Max(maxBeat, entity.Number("#BEAT", 0.0));
				}
			}

			List<BpmPoint> bpmPoints = BuildBpmTimeline(level.Entities);
			List<Bar> bars = BuildBars(bpmPoints, maxBeat + 8.0);
			Builder builder = new Builder();

			WriteBpm(builder, bpmPoints);
			WriteHighSpeeds(builder, bars, level.Entities);
			WriteTimeSignatures(builder, bars);
			WriteEvents(builder, bars, level.Entities);
			WriteCameraTimeline(builder, bars, level.Entities);
			WriteStageTimeline(builder, bars, level.Entities, byName);
			WriteStageStyleTimeline(builder, bars, level.Entities, byName);
			WriteStageMaskTimeline(builder, bars, level.Entities, byName);
			WriteStagePivotTimeline(builder, bars, level.Entities, byName);
			WriteStageWindow(builder, level.Entities);

			HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, List<Entity>> group in GroupSlides(level.Entities, byName))
			{
				WriteSlide(builder, bars, group.Value, used);
			}

			foreach (Entity entity in level.Entities)
			{
				if (entity == null || !entity.IsNote || used.Contains(entity.Name ?? string.Empty) || IsGuideAnchor(entity))
				{
					continue;
				}
				WriteSingleNote(builder, bars, entity);
			}

			WriteGuides(builder, bars, level.Entities, byName);

			return Finish(builder, bars, bpmPoints, maxBeat);
		}

		private static List<BpmPoint> BuildBpmTimeline(List<Entity> entities)
		{
			List<BpmPoint> points = new List<BpmPoint>();
			foreach (Entity entity in entities)
			{
				if (entity == null || !string.Equals(entity.Archetype, "#BPM_CHANGE", StringComparison.Ordinal))
				{
					continue;
				}
				double beat = Math.Max(0.0, entity.Number("#BEAT", 0.0));
				double bpm = entity.Number("#BPM", DefaultBpm);
				if (!(bpm > 0.0) || double.IsNaN(bpm) || double.IsInfinity(bpm))
				{
					bpm = DefaultBpm;
				}
				int meter = (int)Math.Round(entity.Number("meter", DefaultMeter));
				if (meter < 1 || meter > MaxMeter)
				{
					meter = DefaultMeter;
				}
				points.Add(new BpmPoint { Beat = beat, Bpm = bpm, Meter = meter });
			}

			points = points.OrderBy(point => point.Beat).ToList();
			if (points.Count == 0)
			{
				points.Add(new BpmPoint { Beat = 0.0, Bpm = DefaultBpm, Meter = DefaultMeter });
			}
			else if (points[0].Beat > Epsilon)
			{
				points.Insert(0, new BpmPoint { Beat = 0.0, Bpm = points[0].Bpm, Meter = points[0].Meter });
			}
			else
			{
				points[0].Beat = 0.0;
			}
			return points;
		}

		private static List<Bar> BuildBars(List<BpmPoint> bpmPoints, double maxBeat)
		{
			List<Bar> bars = new List<Bar>();
			double beat = 0.0;
			int index = 0;
			while (beat <= maxBeat + Epsilon && bars.Count < 20000)
			{
				int meter = MeterAt(bpmPoints, beat);
				bars.Add(new Bar { Index = index, StartBeat = beat, Meter = meter });
				beat += meter;
				index++;
			}
			if (bars.Count == 0)
			{
				bars.Add(new Bar { Index = 0, StartBeat = 0.0, Meter = DefaultMeter });
			}
			return bars;
		}

		private static int MeterAt(List<BpmPoint> bpmPoints, double beat)
		{
			int meter = DefaultMeter;
			for (int i = 0; i < bpmPoints.Count; i++)
			{
				if (bpmPoints[i].Beat <= beat + Epsilon)
				{
					meter = bpmPoints[i].Meter;
				}
				else
				{
					break;
				}
			}
			return meter;
		}

		private static void Position(List<Bar> bars, double beat, out Bar bar, out int index, out int divisions)
		{
			bar = bars[bars.Count - 1];
			for (int i = bars.Count - 1; i >= 0; i--)
			{
				if (bars[i].StartBeat <= beat + Epsilon)
				{
					bar = bars[i];
					break;
				}
			}

			divisions = bar.Meter * DivisionsPerBeat;
			double offset = Math.Max(0.0, beat - bar.StartBeat);
			index = (int)Math.Round(offset / bar.Meter * divisions, MidpointRounding.AwayFromZero);
			if (index >= divisions)
			{
				int next = bar.Index + 1;
				if (next < bars.Count)
				{
					bar = bars[next];
					index = 0;
					divisions = bar.Meter * DivisionsPerBeat;
				}
				else
				{
					index = divisions - 1;
				}
			}
			index = Math.Max(0, index);
		}

		private static void WriteBpm(Builder builder, List<BpmPoint> bpmPoints)
		{
			foreach (BpmPoint point in bpmPoints)
			{
				string value = point.Bpm.ToString("0.###", CultureInfo.InvariantCulture);
				if (builder.BpmIds.ContainsKey(value))
				{
					continue;
				}
				string id = MakeBpmId(builder.BpmIds.Count + 1);
				builder.BpmIds[value] = id;
				builder.BpmDefinitions.Add("#BPM" + id + ": " + value);
			}
		}

		private static void WriteHighSpeeds(Builder builder, List<Bar> bars, List<Entity> entities)
		{
			// A Next SEKAI timescale change is a PJSK hi-speed change: it changes how fast the notes
			// move, not when they must be hit.
			// PJSK has one hi-speed timeline. Use the group that carries the most notes, which is
			// the main one; other groups are separate gimmicks and cannot share that timeline.
			Dictionary<string, int> groupCounts = new Dictionary<string, int>(StringComparer.Ordinal);
			foreach (Entity note in entities)
			{
				if (note == null || !Describe(note).IsNote)
				{
					continue;
				}
				string group = note.Reference("#TIMESCALE_GROUP") ?? string.Empty;
				groupCounts[group] = groupCounts.TryGetValue(group, out int count) ? count + 1 : 1;
			}

			string firstGroup = null;
			int firstGroupCount = -1;
			foreach (Entity entity in entities)
			{
				if (entity == null || !string.Equals(entity.Archetype, "#TIMESCALE_GROUP", StringComparison.Ordinal))
				{
					continue;
				}
				int groupCount = groupCounts.TryGetValue(entity.Name ?? string.Empty, out int count) ? count : 0;
				if (groupCount > firstGroupCount)
				{
					firstGroup = entity.Name;
					firstGroupCount = groupCount;
				}
			}

			List<BpmPoint> points = new List<BpmPoint>();
			foreach (Entity entity in entities)
			{
				if (entity == null || !string.Equals(entity.Archetype, "#TIMESCALE_CHANGE", StringComparison.Ordinal))
				{
					continue;
				}
				// PJSK has one hi-speed timeline. Use the first timescale group, which is the main
				// one; other groups are separate gimmicks and cannot share that timeline.
				string group = entity.Reference("#TIMESCALE_GROUP");
				if (!string.IsNullOrEmpty(group) && !string.Equals(group, firstGroup, StringComparison.Ordinal))
				{
					continue;
				}
				double speed = entity.Number("#TIMESCALE", 1.0);
				if (double.IsNaN(speed) || double.IsInfinity(speed) || speed < 0.0)
				{
					continue;
				}
				points.Add(new BpmPoint { Beat = Math.Max(0.0, entity.Number("#BEAT", 0.0)), Bpm = speed });
			}

			if (points.Count == 0)
			{
				return;
			}

			points = points.OrderBy(point => point.Beat).ToList();

			StringBuilder text = new StringBuilder();
			double previous = double.NaN;
			foreach (BpmPoint point in points)
			{
				if (!double.IsNaN(previous) && Math.Abs(previous - point.Bpm) < 0.0001)
				{
					continue;
				}
				previous = point.Bpm;
				Position(bars, point.Beat, out Bar bar, out int index, out int divisions);
				if (text.Length > 0)
				{
					text.Append(',');
				}
				text.Append(bar.Index.ToString(CultureInfo.InvariantCulture));
				text.Append('\'');
				text.Append(index.ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(point.Bpm.ToString("0.###", CultureInfo.InvariantCulture));
			}

			if (text.Length == 0)
			{
				return;
			}
			builder.HighSpeedLine = "#TIL00: \"" + text + "\"";
		}

		private static string MakeBpmId(int index)
		{
			const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
			return new string(new[] { chars[index / chars.Length % chars.Length], chars[index % chars.Length] });
		}

		private static void WriteTimeSignatures(Builder builder, List<Bar> bars)
		{
			int previous = -1;
			foreach (Bar bar in bars)
			{
				if (bar.Meter == previous)
				{
					continue;
				}
				previous = bar.Meter;
				builder.TimeSignatures[bar.Index] = bar.Meter.ToString(CultureInfo.InvariantCulture) + ".0";
			}
		}

		private static void WriteEvents(Builder builder, List<Bar> bars, List<Entity> entities)
		{
			foreach (Entity entity in entities)
			{
				if (entity == null)
				{
					continue;
				}
				string archetype = entity.Archetype ?? string.Empty;
				if (archetype == "Skill")
				{
					// SUS needs the skill note on lane 0 with width 1.
					PutLaneEvent(builder, bars, entity.Number("#BEAT", 0.0), 1, 0, "41");
				}
				else if (archetype == "FeverStart")
				{
					PutLaneEvent(builder, bars, entity.Number("#BEAT", 0.0), 1, 13, "21");
				}
				else if (archetype == "FeverChance")
				{
					PutLaneEvent(builder, bars, entity.Number("#BEAT", 0.0), 1, 13, "11");
				}
			}
		}

		/// <summary>
		/// Writes the Next SEKAI camera moves as one header line. The stage view turns zooms, pans,
		/// focus, rotations and tilts into a 2D camera.
		/// </summary>
		private static void WriteCameraTimeline(Builder builder, List<Bar> bars, List<Entity> entities)
		{
			List<Entity> cameras = entities
				.Where(entity => entity != null && string.Equals(entity.Archetype, "CameraChange", StringComparison.Ordinal))
				.OrderBy(entity => entity.Number("#BEAT", 0.0))
				.ToList();
			if (cameras.Count == 0)
			{
				return;
			}

			StringBuilder text = new StringBuilder();
			foreach (Entity camera in cameras)
			{
				double beat = Math.Max(0.0, camera.Number("#BEAT", 0.0));
				Position(bars, beat, out Bar bar, out int index, out int divisions);
				double size = camera.Number("size", 6.0);
				double zoom = camera.Number("zoom", 1.0);
				double tilt = camera.Number("stageTilt", 1.0);
				if (size <= 0.0)
				{
					size = 6.0;
				}
				if (zoom <= 0.0)
				{
					zoom = 1.0;
				}
				if (tilt <= 0.0)
				{
					tilt = 1.0;
				}

				if (text.Length > 0)
				{
					text.Append(',');
				}
				text.Append(bar.Index.ToString(CultureInfo.InvariantCulture));
				text.Append('\'');
				text.Append(index.ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(camera.Number("lane", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(size.ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(zoom.ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(camera.Number("rotate", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(tilt.ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(EaseValue(camera).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(camera.Number("zoomTargetLane", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(camera.Number("zoomTargetY", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(((int)Math.Round(camera.Number("zoomVerticalAlign", 0.0))).ToString(CultureInfo.InvariantCulture));
			}

			builder.CameraLine = "#NSEKAI_CAMERA \"" + text + "\"";
		}

		/// <summary>
		/// Writes the stage transform moves of the dynamic stages as one header line. Each move is
		/// <c>bar'step:rotateDegrees:xLaneTranslate:yLaneTranslate:elevation:anchor:rotationCenter:xOffset:yOffset:ease</c>.
		/// The stage turns, moves, and rises, and the stage tilt of the camera shapes it.
		/// </summary>
		private static void WriteStageTimeline(Builder builder, List<Bar> bars, List<Entity> entities, Dictionary<string, Entity> byName)
		{
			List<Entity> keys = CollectStageTransforms(entities, byName);
			if (keys.Count == 0)
			{
				return;
			}

			StringBuilder text = new StringBuilder();
			foreach (Entity key in keys)
			{
				double beat = Math.Max(0.0, key.Number("#BEAT", 0.0));
				Position(bars, beat, out Bar bar, out int index, out int divisions);
				if (text.Length > 0)
				{
					text.Append(',');
				}
				text.Append(bar.Index.ToString(CultureInfo.InvariantCulture));
				text.Append('\'');
				text.Append(index.ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("rotate", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("xLaneTranslate", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("yLaneTranslate", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("elevation", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(((int)Math.Round(key.Number("anchor", 0.0))).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(((int)Math.Round(key.Number("rotationCenter", 0.0))).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("rotationCenterXOffset", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("rotationCenterYOffset", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(EaseValue(key).ToString(CultureInfo.InvariantCulture));
			}

			builder.StageLine = "#NSEKAI_STAGE \"" + text + "\"";
		}

		/// <summary>
		/// Writes the stage styles of the dynamic stages as one header line. Each style is
		/// <c>bar'step:laneColor:laneAlpha:judgeLineAlpha:divisionLineAlpha:noteAlpha:ease</c>.
		/// </summary>
		private static void WriteStageStyleTimeline(Builder builder, List<Bar> bars, List<Entity> entities, Dictionary<string, Entity> byName)
		{
			List<Entity> keys = CollectStageChanges(entities, byName, "firstStyleChange", "StageStyleChange");
			if (keys.Count == 0)
			{
				return;
			}

			StringBuilder text = new StringBuilder();
			foreach (Entity key in keys)
			{
				double beat = Math.Max(0.0, key.Number("#BEAT", 0.0));
				Position(bars, beat, out Bar bar, out int index, out int divisions);
				// The deprecated alpha multiplies the lane and judge line alphas, the same way the
				// engine applies it.
				double legacyAlpha = key.Number("alpha", 1.0);
				if (text.Length > 0)
				{
					text.Append(',');
				}
				text.Append(bar.Index.ToString(CultureInfo.InvariantCulture));
				text.Append('\'');
				text.Append(index.ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(ClampInt(key.Number("laneColor", 0.0), 0, 8).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(Clamp01(key.Number("laneAlpha", 1.0) * legacyAlpha).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(Clamp01(key.Number("judgeLineAlpha", 1.0) * legacyAlpha).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(Clamp01(key.Number("divisionLineAlpha", 1.0)).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(Clamp01(key.Number("noteAlpha", 1.0)).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(EaseValue(key).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(ClampInt(key.Number("judgeLineColor", 0.0), 0, 7).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(ClampInt(key.Number("judgeLineStyle", 0.0), 0, 1).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(ClampInt(key.Number("leftBorderStyle", 0.0), 0, 3).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(ClampInt(key.Number("rightBorderStyle", 0.0), 0, 3).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("fullWidth", 0.0) != 0.0 ? "1" : "0");
			}

			builder.StageStyleLine = "#NSEKAI_STAGE_STYLE \"" + text + "\"";
		}

		/// <summary>
		/// Writes the stage masks of the dynamic stages as one header line. Each mask is
		/// <c>bar'step:lane:size:maskNotes:ease</c>.
		/// </summary>
		private static void WriteStageMaskTimeline(Builder builder, List<Bar> bars, List<Entity> entities, Dictionary<string, Entity> byName)
		{
			List<Entity> keys = CollectStageChanges(entities, byName, "firstMaskChange", "StageMaskChange");
			if (keys.Count == 0)
			{
				return;
			}

			StringBuilder text = new StringBuilder();
			foreach (Entity key in keys)
			{
				double beat = Math.Max(0.0, key.Number("#BEAT", 0.0));
				Position(bars, beat, out Bar bar, out int index, out int divisions);
				if (text.Length > 0)
				{
					text.Append(',');
				}
				text.Append(bar.Index.ToString(CultureInfo.InvariantCulture));
				text.Append('\'');
				text.Append(index.ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("lane", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(Math.Max(0.0, key.Number("size", 6.0)).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("maskNotes", 0.0) != 0.0 ? "1" : "0");
				text.Append(':');
				text.Append(EaseValue(key).ToString(CultureInfo.InvariantCulture));
			}

			builder.StageMaskLine = "#NSEKAI_STAGE_MASK \"" + text + "\"";
		}

		/// <summary>
		/// Writes the stage pivots of the dynamic stages as one header line. Each pivot is
		/// <c>bar'step:lane:divisionSize:divisionParity:yOffset:ease</c>.
		/// </summary>
		private static void WriteStagePivotTimeline(Builder builder, List<Bar> bars, List<Entity> entities, Dictionary<string, Entity> byName)
		{
			List<Entity> keys = CollectStageChanges(entities, byName, "firstPivotChange", "StagePivotChange");
			if (keys.Count == 0)
			{
				return;
			}

			StringBuilder text = new StringBuilder();
			foreach (Entity key in keys)
			{
				double beat = Math.Max(0.0, key.Number("#BEAT", 0.0));
				Position(bars, beat, out Bar bar, out int index, out int divisions);
				if (text.Length > 0)
				{
					text.Append(',');
				}
				text.Append(bar.Index.ToString(CultureInfo.InvariantCulture));
				text.Append('\'');
				text.Append(index.ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("lane", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(Math.Max(0.01, key.Number("divisionSize", 1.0)).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(ClampInt(key.Number("divisionParity", 0.0), 0, 1).ToString(CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(key.Number("yOffset", 0.0).ToString("0.###", CultureInfo.InvariantCulture));
				text.Append(':');
				text.Append(EaseValue(key).ToString(CultureInfo.InvariantCulture));
			}

			builder.StagePivotLine = "#NSEKAI_STAGE_PIVOT \"" + text + "\"";
		}

		/// <summary>
		/// Writes the draw window of the dynamic stage. A stage without fromStart starts at its
		/// first mask, and a stage without untilEnd ends at its last mask.
		/// </summary>
		private static void WriteStageWindow(Builder builder, List<Entity> entities)
		{
			bool found = false;
			bool fromStart = false;
			bool untilEnd = false;
			foreach (Entity entity in entities)
			{
				if (entity == null || !string.Equals(entity.Archetype, "Stage", StringComparison.Ordinal))
				{
					continue;
				}
				found = true;
				fromStart |= entity.Number("fromStart", 0.0) != 0.0;
				untilEnd |= entity.Number("untilEnd", 0.0) != 0.0;
			}

			if (!found)
			{
				return;
			}

			builder.StageWindowLine = "#NSEKAI_STAGE_WINDOW \"" + (fromStart ? "1" : "0") + ":" + (untilEnd ? "1" : "0") + "\"";
		}

		private static int ClampInt(double value, int min, int max)
		{
			int result = (int)Math.Round(value);
			return result < min ? min : (result > max ? max : result);
		}

		private static double Clamp01(double value)
		{
			return value < 0.0 ? 0.0 : (value > 1.0 ? 1.0 : value);
		}

		/// <summary>
		/// Collects the stage transform moves of every dynamic stage, in chart order. A stage holds
		/// its moves in one chain, so the chain is walked from the first move.
		/// </summary>
				private static List<Entity> CollectStageTransforms(List<Entity> entities, Dictionary<string, Entity> byName)
		{
			return CollectStageChanges(entities, byName, "firstTransformChange", "StageTransformChange");
		}

		/// <summary>
		/// Collects the moves of one stage change chain, in chart order. A stage holds each kind of
		/// move in its own chain, so the chain is walked from its first move.
		/// </summary>
		private static List<Entity> CollectStageChanges(List<Entity> entities, Dictionary<string, Entity> byName, string firstReference, string changeArchetype)
		{
			List<Entity> result = new List<Entity>();
			bool foundStage = false;
			foreach (Entity stage in entities)
			{
				if (stage == null || !string.Equals(stage.Archetype, "Stage", StringComparison.Ordinal))
				{
					continue;
				}
				foundStage = true;
				WalkChangeChain(stage.Reference(firstReference), byName, changeArchetype, result);
			}

			if (!foundStage)
			{
				// A chart can hold the moves without the stage entity, so read them on their own.
				foreach (Entity entity in entities)
				{
					if (entity != null && string.Equals(entity.Archetype, changeArchetype, StringComparison.Ordinal))
					{
						result.Add(entity);
					}
				}
			}

			result.Sort((left, right) => left.Number("#BEAT", 0.0).CompareTo(right.Number("#BEAT", 0.0)));
			return result;
		}

		private static void WalkChangeChain(string firstName, Dictionary<string, Entity> byName, string changeArchetype, List<Entity> result)
		{
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
			Entity current = !string.IsNullOrEmpty(firstName) && byName.TryGetValue(firstName, out Entity first) ? first : null;
			while (current != null && seen.Add(current.Name ?? string.Empty) && result.Count < 4096)
			{
				if (string.Equals(current.Archetype, changeArchetype, StringComparison.Ordinal))
				{
					result.Add(current);
				}
				string next = current.Reference("next");
				current = !string.IsNullOrEmpty(next) && byName.TryGetValue(next, out Entity nextEntity) ? nextEntity : null;
			}
		}

		/// <summary>
		/// The easing index of a move. The engine stores the full curve list, so the index goes out
		/// as it is and the reader picks the curve.
		/// </summary>
		private static int EaseValue(Entity entity)
		{
			int ease = (int)Math.Round(entity.Number("ease", 0.0));
			return ease < 0 || ease > 41 ? 0 : ease;
		}

		private static void PutLaneEvent(Builder builder, List<Bar> bars, double beat, int laneType, int lane, string value)
		{
			Position(bars, beat, out Bar bar, out int index, out int divisions);
			string key = bar.Index.ToString(CultureInfo.InvariantCulture) + ":" + laneType.ToString(CultureInfo.InvariantCulture) + ":" + lane.ToString(CultureInfo.InvariantCulture) + ":-1";
			if (!builder.Lines.TryGetValue(key, out NoteLine line))
			{
				line = new NoteLine { Slots = new string[divisions] };
				builder.Lines[key] = line;
			}
			if (index >= 0 && index < line.Slots.Length)
			{
				line.Slots[index] = value;
			}
		}

		private static void PutBpmEvent(Builder builder, List<Bar> bars, BpmPoint point, string bpmId)
		{
			Position(bars, point.Beat, out Bar bar, out int index, out int divisions);
			if (!builder.BpmLines.TryGetValue(bar.Index, out NoteLine line))
			{
				line = new NoteLine { Slots = new string[divisions] };
				builder.BpmLines[bar.Index] = line;
			}
			if (index >= 0 && index < line.Slots.Length)
			{
				line.Slots[index] = bpmId;
			}
		}

		private static Dictionary<string, List<Entity>> GroupSlides(List<Entity> entities, Dictionary<string, Entity> byName)
		{
			Dictionary<string, List<Entity>> groups = new Dictionary<string, List<Entity>>(StringComparer.Ordinal);
			foreach (Entity head in entities)
		{
				if (head == null || !head.IsNote || string.IsNullOrEmpty(head.Name) || !IsSlideHead(head))
				{
					continue;
				}

				List<Entity> points = new List<Entity>();
				HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
				Entity current = head;
				while (current != null && seen.Add(current.Name ?? string.Empty) && points.Count < 4096)
				{
					if (current.IsNote)
					{
						points.Add(current);
					}
					string next = current.Reference("next");
					current = !string.IsNullOrEmpty(next) && byName.TryGetValue(next, out Entity nextEntity) ? nextEntity : null;
				}

				if (points.Count < 2)
				{
					continue;
				}
				points.Sort((left, right) => left.Number("#BEAT").CompareTo(right.Number("#BEAT")));
				groups[head.Name] = points;
			}
			return groups;
		}

		/// <summary>
		/// Maps the Next RUSH+ and older editor archetype names to the Next SEKAI names.
		/// The fake prefix is removed before this call, so "Fake" + an old name also works.
		/// </summary>
		private static string NextRushArchetype(string name)
		{
			switch (name)
			{
				case "NormalSlideStartNote": return "NormalHeadTapNote";
				case "CriticalSlideStartNote": return "CriticalHeadTapNote";
				case "NormalSlideEndNote": return "NormalTailReleaseNote";
				case "CriticalSlideEndNote": return "CriticalTailReleaseNote";
				case "NormalSlideEndFlickNote": return "NormalTailFlickNote";
				case "CriticalSlideEndFlickNote": return "CriticalTailFlickNote";
				case "NormalSlideTickNote": return "NormalTickNote";
				case "CriticalSlideTickNote": return "CriticalTickNote";
				case "NormalAttachedSlideTickNote": return "NormalTickNote";
				case "CriticalAttachedSlideTickNote": return "CriticalTickNote";
				case "IgnoredSlideTickNote": return "TransientHiddenTickNote";
				case "HiddenSlideTickNote": return "AnchorNote";
				case "HiddenSlideStartNote": return "AnchorNote";
				case "NonDirectionalTraceFlickNote": return "NormalTraceFlickNote";
				case "NormalTraceSlideStartNote": return "NormalHeadTraceNote";
				case "CriticalTraceSlideStartNote": return "CriticalHeadTraceNote";
				case "NormalTraceSlideEndNote": return "NormalTailTraceNote";
				case "CriticalTraceSlideEndNote": return "CriticalTailTraceNote";
				default: return name;
			}
		}

		private static NoteShape Describe(Entity entity)
		{
			NoteShape shape = new NoteShape();
			string name = entity?.Archetype;
			if (string.IsNullOrEmpty(name) || !name.EndsWith("Note", StringComparison.Ordinal))
			{
				return shape;
			}

			shape.IsNote = true;
			if (name.StartsWith("Fake", StringComparison.Ordinal))
			{
				shape.IsFake = true;
				name = name.Substring(4);
			}

			name = NextRushArchetype(name);
			if (name.StartsWith("Critical", StringComparison.Ordinal))
			{
				shape.IsCritical = true;
				name = name.Substring(8);
			}
			else if (name.StartsWith("Normal", StringComparison.Ordinal))
			{
				name = name.Substring(6);
			}

			if (name.StartsWith("Head", StringComparison.Ordinal))
			{
				shape.Part = NotePart.Head;
				name = name.Substring(4);
			}
			else if (name.StartsWith("Tail", StringComparison.Ordinal))
			{
				shape.Part = NotePart.Tail;
				name = name.Substring(4);
			}

			switch (name)
			{
				case "TapNote":
					shape.Body = NoteBody.Tap;
					break;
				case "FlickNote":
					shape.Body = NoteBody.Flick;
					break;
				case "TraceFlickNote":
					shape.Body = NoteBody.TraceFlick;
					break;
				case "TraceNote":
					shape.Body = NoteBody.Trace;
					break;
				case "ReleaseNote":
					shape.Body = NoteBody.Release;
					break;
				case "TickNote":
					shape.Body = NoteBody.Tick;
					break;
				case "DamageNote":
					shape.Body = NoteBody.Damage;
					break;
				case "HiddenTickNote":
				case "TransientHiddenTickNote":
					shape.Body = NoteBody.HiddenTick;
					break;
				case "HiddenDamageTickNote":
				case "TransientHiddenDamageTickNote":
					shape.Body = NoteBody.HiddenDamageTick;
					break;
				case "AnchorNote":
					shape.Body = NoteBody.Anchor;
					break;
				default:
					shape.Body = NoteBody.None;
					break;
			}
			return shape;
		}

		private static bool IsSlideHead(Entity entity)
		{
			NoteShape shape = Describe(entity);
			if (!shape.IsNote)
			{
				return false;
			}
			if (shape.Part == NotePart.Head)
			{
				return true;
			}
			if (shape.Part == NotePart.Tail)
			{
				return false;
			}
			// A plain note can also start a slide through its next reference. A flick can start
			// one too; the game has no long note with a flick head, so the head plays as a hold.
			return shape.Body == NoteBody.Tap
				|| shape.Body == NoteBody.Flick
				|| shape.Body == NoteBody.Trace
				|| shape.Body == NoteBody.TraceFlick
				|| shape.Body == NoteBody.Release;
		}

		private static void WriteSlide(Builder builder, List<Bar> bars, List<Entity> points, HashSet<string> used)
		{
			if (points == null || points.Count == 0)
			{
				return;
			}

			Entity head = points.FirstOrDefault(point => string.IsNullOrEmpty(point.Reference("activeHead"))) ?? points[0];
			foreach (Entity point in points)
			{
				used.Add(point.Name ?? string.Empty);
			}

			NoteShape headShape = Describe(head);
			if (headShape.IsFake)
			{
				// A fake slide is still part of the show, so keep its shape as a guide: visible
				// line, no judgment.
				WriteGuideChain(builder, bars, points);
				return;
			}

			bool critical = headShape.IsCritical;
			// A trace head, a trace flick head and a release head all read as a swipe in this game,
			// so they use a friction note. The slide still keeps its hold.
			bool traceHead = headShape.Body == NoteBody.Trace
				|| headShape.Body == NoteBody.TraceFlick
				|| headShape.Body == NoteBody.Release;
			bool traceSlide = traceHead;

			Entity tail = points.LastOrDefault(point => point != head && Describe(point).Part == NotePart.Tail);
			List<Entity> relays = points.Where(point => point != head && point != tail).OrderBy(point => point.Number("#BEAT")).ToList();
			int longNo = builder.LongNoteCounter++ % 36;

			if (tail == null && relays.Count == 0)
			{
				int singleCode = traceHead ? (critical ? 6 : 5) : (critical ? 2 : 1);
				PutNote(builder, bars, head, 1, -1, singleCode, head);
				return;
			}

			if (traceHead)
			{
				PutNote(builder, bars, head, 1, -1, critical ? 6 : 5, head);
			}
			else if (critical)
			{
				// The critical type of a slide comes from a critical tap on its head.
				PutNote(builder, bars, head, 1, -1, 2, head);
			}
			int headEase = EaseCode(head);
			if (headEase != 0)
			{
				PutNote(builder, bars, head, 5, -1, headEase, head);
			}

			PutNote(builder, bars, head, 3, longNo, 1, head);

			foreach (Entity relay in relays)
			{
				NoteShape relayShape = Describe(relay);
				bool anchorRelay = relayShape.Body == NoteBody.Anchor;
				bool hiddenRelay = relayShape.Body == NoteBody.HiddenTick;
				bool attached = relay.Number("isAttached", 0.0) != 0.0 || hiddenRelay;
				if (relayShape.Body == NoteBody.HiddenDamageTick)
				{
					// A damage tick inside a slide is a hazard on its own, and it must not steer the path.
					if (!relayShape.IsFake)
					{
						PutNote(builder, bars, relay, 6, -1, 2, relay);
					}
					attached = true;
				}
				// Invisible relays do not bend the slide; anchor, hidden and damage ticks do not draw a body.
				bool invisibleRelay = anchorRelay || hiddenRelay || relayShape.Body == NoteBody.HiddenDamageTick;
				PutNote(builder, bars, relay, 3, longNo, invisibleRelay ? 5 : 3, relay);

				int ease = EaseCode(relay);
				if (attached)
				{
					// A skip note tells the game that this tick keeps the path of the slide.
					PutNote(builder, bars, relay, 1, -1, 3, relay);
				}
				else if (critical && ease != 0)
				{
					PutNote(builder, bars, relay, 1, -1, 1, relay);
				}
				if (ease != 0)
				{
					PutNote(builder, bars, relay, 5, -1, ease, relay);
				}
			}

			if (tail != null)
			{
				PutNote(builder, bars, tail, 3, longNo, 2, tail);
				NoteShape tailShape = Describe(tail);
				bool tailCritical = tailShape.IsCritical;
				bool tailTrace = tailShape.Body == NoteBody.Trace || tailShape.Body == NoteBody.TraceFlick;
				// A trace slide carries its release input on a hidden friction note. A normal long
				// note ends on the long itself, so it must not get that hidden friction.
				bool tailHidden = tailShape.Body == NoteBody.HiddenTick
					|| (tailShape.Body == NoteBody.Release && traceSlide);
				int endCode = tailHidden ? 7 : (tailTrace ? 5 : 1);
				if (tailCritical)
				{
					endCode++;
				}
				if (endCode > 1)
				{
					PutNote(builder, bars, tail, 1, -1, endCode, tail);
				}
				if (tailShape.Body == NoteBody.Flick || tailShape.Body == NoteBody.TraceFlick)
				{
					PutNote(builder, bars, tail, 5, -1, FlickCode(tail), tail);
				}
			}
			else if (relays.Count > 0)
			{
				PutNote(builder, bars, relays[relays.Count - 1], 3, longNo, 2, relays[relays.Count - 1]);
			}
			else
			{
				PutNote(builder, bars, head, 3, longNo, 2, head);
			}
		}

		private static void WriteGuides(Builder builder, List<Bar> bars, List<Entity> entities, Dictionary<string, Entity> byName)
		{
			HashSet<string> hasPrevious = new HashSet<string>(StringComparer.Ordinal);
			foreach (Entity entity in entities)
			{
				if (entity == null || !IsGuideAnchor(entity))
				{
					continue;
				}
				string next = entity.Reference("next");
				if (!string.IsNullOrEmpty(next))
				{
					hasPrevious.Add(next);
				}
			}

			foreach (Entity head in entities)
			{
				if (head == null || !IsGuideAnchor(head) || hasPrevious.Contains(head.Name ?? string.Empty))
				{
					continue;
				}

				List<Entity> chain = new List<Entity>();
				Entity current = head;
				int guard = 0;
				while (current != null && guard++ < 4096 && IsGuideAnchor(current))
				{
					chain.Add(current);
					string next = current.Reference("next");
					current = !string.IsNullOrEmpty(next) && byName.TryGetValue(next, out Entity nextEntity) ? nextEntity : null;
				}
				if (chain.Count == 0)
				{
					continue;
				}

				int longNo = builder.LongNoteCounter++ % 36;
				for (int i = 0; i < chain.Count; i++)
				{
					Entity point = chain[i];
					bool guideCritical = (int)Math.Round(point.Number("segmentKind", 0.0)) == 105;
					int ease = EaseCode(point);
					if (i == 0)
					{
						PutNote(builder, bars, point, 9, longNo, 1, point);
						PutNote(builder, bars, point, 1, -1, guideCritical ? 8 : 7, point);
					}
					else if (i == chain.Count - 1)
					{
						PutNote(builder, bars, point, 9, longNo, 2, point);
						if (guideCritical)
						{
							PutNote(builder, bars, point, 1, -1, 8, point);
						}
					}
					else
					{
						// Guide relays are invisible connectors in SUS.
						PutNote(builder, bars, point, 9, longNo, 5, point);
						if (ease != 0)
						{
							PutNote(builder, bars, point, 1, -1, guideCritical ? 8 : 7, point);
						}
					}
					if (ease != 0)
					{
						PutNote(builder, bars, point, 5, -1, ease, point);
					}
				}
			}
		}

		private static bool IsGuideAnchor(Entity entity)
		{
			if (entity == null || !string.Equals(entity.Archetype, "AnchorNote", StringComparison.Ordinal))
			{
				return false;
			}
			int kind = (int)Math.Round(entity.Number("segmentKind", 0.0));
			return kind >= 101 && kind <= 108;
		}

		/// <summary>
		/// Writes a chain of points as a guide: a visible start and end and invisible relays between
		/// them. The note reads as decoration in play, which is what a fake slide is.
		/// </summary>
		private static void WriteGuideChain(Builder builder, List<Bar> bars, List<Entity> points)
		{
			if (points == null || points.Count < 2)
			{
				return;
			}

			int longNo = builder.LongNoteCounter++ % 36;
			for (int i = 0; i < points.Count; i++)
			{
				Entity point = points[i];
				int code = i == 0 ? 1 : (i == points.Count - 1 ? 2 : 5);
				PutNote(builder, bars, point, 9, longNo, code, point);
				int ease = EaseCode(point);
				if (ease != 0)
				{
					PutNote(builder, bars, point, 5, -1, ease, point);
				}
			}
		}

		/// <summary>
		/// Writes a Next SEKAI / NextRUSH+ note the plain SUS dialect cannot express, and returns true
		/// when it did. They go out on lane type 6: 1 damage, 2 hidden damage tick, 3 fake tap,
		/// 4 fake flick left, 5 fake flick right.
		/// </summary>
		private static bool WriteExtendedNote(Builder builder, List<Bar> bars, Entity entity, NoteShape shape)
		{
			if (shape.Body == NoteBody.Damage)
			{
				// A fake damage note is a decoy, so it goes out as a fake tap.
				PutNote(builder, bars, entity, 6, -1, shape.IsFake ? 3 : 1, entity);
				return true;
			}
			if (shape.Body == NoteBody.HiddenDamageTick)
			{
				if (!shape.IsFake)
				{
					PutNote(builder, bars, entity, 6, -1, 2, entity);
				}
				return true;
			}
			if (shape.Body == NoteBody.HiddenTick || shape.Body == NoteBody.Anchor)
			{
				// A hidden tick and an anchor have no view. Attached ticks already ride their
				// hold as relays.
				return true;
			}
			if (shape.Body == NoteBody.Tick)
			{
				// A standalone tick judges on contact, which is the friction note here. A fake
				// tick is invisible decoration.
				if (!shape.IsFake)
				{
					PutNote(builder, bars, entity, 1, -1, shape.IsCritical ? 6 : 5, entity);
				}
				return true;
			}
			if (!shape.IsFake)
			{
				return false;
			}

			if (shape.Body == NoteBody.Flick || shape.Body == NoteBody.TraceFlick)
			{
				int direction = (int)Math.Round(entity.Number("direction", 0.0));
				PutNote(builder, bars, entity, 6, -1, direction == 1 ? 4 : direction == 2 ? 5 : 3, entity);
				return true;
			}
			if (shape.Body == NoteBody.Tap || shape.Body == NoteBody.Release)
			{
				PutNote(builder, bars, entity, 6, -1, 3, entity);
			}
			// Fake slides and other fake decorations are written as guides by the chain pass.
			return true;
		}

		private static void WriteSingleNote(Builder builder, List<Bar> bars, Entity entity)
		{
			NoteShape shape = Describe(entity);
			if (!shape.IsNote || WriteExtendedNote(builder, bars, entity, shape))
			{
				return;
			}

			switch (shape.Body)
			{
				case NoteBody.TraceFlick:
					WriteFrictionFlick(builder, bars, entity, shape.IsCritical);
					break;
				case NoteBody.Flick:
					PutFlick(builder, bars, entity);
					break;
				case NoteBody.Trace:
				case NoteBody.Release:
					// This game has no lift-only note, so a release reads as a swipe over the lane.
					WriteFriction(builder, bars, entity, shape.IsCritical);
					break;
				case NoteBody.Tap:
					PutNote(builder, bars, entity, 1, -1, shape.IsCritical ? 2 : 1, entity);
					break;
			}
		}

		private static void WriteFriction(Builder builder, List<Bar> bars, Entity entity, bool critical)
		{
			PutNote(builder, bars, entity, 1, -1, critical ? 6 : 5, entity);
		}

		private static void WriteFrictionFlick(Builder builder, List<Bar> bars, Entity entity, bool critical)
		{
			// A trace flick is a friction note with a flick direction, the same way a flick is
			// a tap note with a flick direction.
			WriteFriction(builder, bars, entity, critical);
			PutNote(builder, bars, entity, 5, -1, FlickCode(entity), entity);
		}

		private static void PutFlick(Builder builder, List<Bar> bars, Entity entity, bool withBase = true)
		{
			string archetype = entity.Archetype ?? string.Empty;
			bool critical = archetype.StartsWith("Critical", StringComparison.Ordinal);
			if (withBase)
			{
				// A SUS flick is a tap note with a directional note on the same lane.
				PutNote(builder, bars, entity, 1, -1, critical ? 2 : 1, entity);
			}
			PutNote(builder, bars, entity, 5, -1, FlickCode(entity), entity);
		}

		private static int FlickCode(Entity entity)
		{
			int direction = (int)Math.Round(entity.Number("direction", 0.0));
			return direction == 1 ? 3 : direction == 2 ? 4 : 1;
		}

		private static int EaseCode(Entity entity)
		{
			// connectorEase: 1 linear, 2 in, 3 out, 4 in-out, 5 out-in.
			int ease = (int)Math.Round(entity.Number("connectorEase", 1.0));
			return ease <= 1 ? 0 : (ease == 2 ? 2 : 6);
		}

		private static void PutNote(Builder builder, List<Bar> bars, Entity entity, int laneType, int longNo, int code, Entity geometry)
		{
			if (entity == null || geometry == null)
			{
				return;
			}

			Position(bars, entity.Number("#BEAT", 0.0), out Bar bar, out int index, out int divisions);
			int laneStart = LaneStart(geometry);
		int width = Width(geometry);
		width = Math.Max(1, Math.Min(width, 12 - laneStart));

			// PJSK merges notes that share a lane and a tick, so move such a note one tick later.
			// Directional notes (5) are overlays and must stay on the beat of their base note.
			if (laneType == 1 || laneType == 3)
			{
				string occupancyKey = bar.Index.ToString(CultureInfo.InvariantCulture) + ":" + laneStart.ToString(CultureInfo.InvariantCulture) + ":" + laneType.ToString(CultureInfo.InvariantCulture);
				if (!builder.Occupied.TryGetValue(occupancyKey, out HashSet<int> ticks))
				{
					ticks = new HashSet<int>();
					builder.Occupied[occupancyKey] = ticks;
				}
				while (index < divisions - 1 && !ticks.Add(index))
				{
					index++;
				}
			}

			string key = bar.Index.ToString(CultureInfo.InvariantCulture) + ":" + laneType.ToString(CultureInfo.InvariantCulture) + ":" + laneStart.ToString(CultureInfo.InvariantCulture) + ":" + longNo.ToString(CultureInfo.InvariantCulture);
			if (!builder.Lines.TryGetValue(key, out NoteLine line))
			{
				line = new NoteLine { Slots = new string[divisions] };
				builder.Lines[key] = line;
			}
			if (index < 0 || index >= line.Slots.Length)
			{
				return;
			}

			// A raised or styled note keeps its height and colour in the local score, so the
			// live view can lift and tint it. The header is keyed by bar, bar step and lane,
			// the same grid the SUS rows use.
			double elevation = geometry.Number("elevation", 0.0);
			int style = (int)Math.Round(geometry.Number("style", 0.0));
			if (style < 0 || style > 8)
			{
				style = 0;
			}
			if ((Math.Abs(elevation) > 0.0005 || style != 0) && (laneType == 1 || laneType == 3 || laneType == 6))
			{
				string noteKey = bar.Index.ToString(CultureInfo.InvariantCulture)
					+ "'" + index.ToString(CultureInfo.InvariantCulture)
					+ ":" + laneStart.ToString(CultureInfo.InvariantCulture);
				builder.NoteExtras[noteKey] = noteKey
					+ ":" + elevation.ToString("0.###", CultureInfo.InvariantCulture)
					+ ":" + style.ToString(CultureInfo.InvariantCulture);
			}

			line.Slots[index] = CodeChar(code).ToString() + WidthChar(width);
			if (code == 1 || code == 2 || code == 5 || code == 6 || laneType == 5)
			{
				builder.NoteCount++;
			}
		}

		private static int LaneStart(Entity entity)
		{
			// Next SEKAI lane: lane - size + 6, the same formula the official converter uses.
			double lane = entity.Number("lane", 0.0);
			double size = Math.Max(1.0, Math.Min(12.0, entity.Number("size", 1.0)));
			int laneStart = (int)Math.Truncate(lane - size + 6.0);
			return Math.Max(0, Math.Min(11, laneStart));
		}

		private static int Width(Entity entity)
		{
			// SUS widths count half lanes, so a Next SEKAI size of 2 is a width of 4.
			double size = entity.Number("size", 1.0);
			return Math.Max(1, Math.Min(14, (int)Math.Ceiling(size * 2.0)));
		}

		private static char CodeChar(int code)
		{
			return code < 10 ? (char)('0' + code) : (char)('a' + code - 10);
		}

		private static string WidthChar(int width)
		{
			int value = Math.Max(1, Math.Min(14, width));
			return value < 10 ? ((char)('0' + value)).ToString() : ((char)('a' + value - 10)).ToString();
		}

		private static string LaneChar(int lane)
		{
			// PJSK SUS channels 2..d are lanes 0..11; f is the skill / fever channel.
			if (lane == 13)
			{
				return "f";
			}
			int value = Math.Max(2, Math.Min(13, lane + 2));
			return value < 10 ? ((char)('0' + value)).ToString() : ((char)('a' + value - 10)).ToString();
		}

		private static string LongNoChar(int longNo)
		{
			int value = Math.Max(0, longNo % 36);
			return value < 10 ? ((char)('0' + value)).ToString() : ((char)('a' + value - 10)).ToString();
		}

		private static ConversionResult Finish(Builder builder, List<Bar> bars, List<BpmPoint> bpmPoints, double maxBeat)
		{
			foreach (BpmPoint point in bpmPoints)
			{
				string value = point.Bpm.ToString("0.###", CultureInfo.InvariantCulture);
				if (builder.BpmIds.TryGetValue(value, out string id))
				{
					PutBpmEvent(builder, bars, point, id);
				}
			}

			StringBuilder text = new StringBuilder(1 << 16);
			text.Append("#REQUEST \"ticks_per_beat 480\"\n");

			foreach (KeyValuePair<int, string> signature in builder.TimeSignatures.OrderBy(pair => pair.Key))
			{
				text.Append('#').Append(signature.Key.ToString("D3", CultureInfo.InvariantCulture)).Append("02: ").Append(signature.Value).Append('\n');
			}

			foreach (string definition in builder.BpmDefinitions)
			{
				text.Append(definition).Append('\n');
			}

			if (!string.IsNullOrEmpty(builder.HighSpeedLine))
			{
				text.Append(builder.HighSpeedLine).Append('\n');
			}

			if (builder.NoteExtras.Count > 0)
			{
				// Raised and styled notes. This is a Custom SEKAI header, not plain SUS, and the
				// local importer reads it before the note rows.
				text.Append("#NSEKAI_NOTE \"");
				text.Append(string.Join(",", builder.NoteExtras.Values));
				text.Append("\"\n");
			}

			if (!string.IsNullOrEmpty(builder.CameraLine))
			{
				text.Append(builder.CameraLine).Append('\n');
			}

			if (!string.IsNullOrEmpty(builder.StageLine))
			{
				// Dynamic stage moves. This is a Custom SEKAI header, so a chart from another tool
				// simply has no dynamic stage.
				text.Append(builder.StageLine).Append('\n');
			}

			if (!string.IsNullOrEmpty(builder.StageStyleLine))
			{
				// Dynamic stage lane colours and lane visibility.
				text.Append(builder.StageStyleLine).Append('\n');
			}

			if (!string.IsNullOrEmpty(builder.StageMaskLine))
			{
				// Dynamic stage lane band.
				text.Append(builder.StageMaskLine).Append('\n');
			}

			if (!string.IsNullOrEmpty(builder.StagePivotLine))
			{
				// Dynamic stage lane numbering and judge line height.
				text.Append(builder.StagePivotLine).Append('\n');
			}

			if (!string.IsNullOrEmpty(builder.StageWindowLine))
			{
				// Dynamic stage draw window.
				text.Append(builder.StageWindowLine).Append('\n');
			}

			foreach (KeyValuePair<int, NoteLine> pair in builder.BpmLines.OrderBy(pair => pair.Key))
			{
				text.Append('#').Append(pair.Key.ToString("D3", CultureInfo.InvariantCulture)).Append("08: ").Append(FormatSlots(CompressLine(pair.Value.Slots))).Append('\n');
			}

			foreach (KeyValuePair<string, NoteLine> pair in builder.Lines
				.Select(pair => new { Pair = pair, Parts = pair.Key.Split(':') })
				.OrderBy(item => ParseInt(item.Parts[0]))
				.ThenBy(item => ParseInt(item.Parts[1]))
				.ThenBy(item => ParseInt(item.Parts[2]))
				.ThenBy(item => ParseInt(item.Parts[3]))
				.Select(item => item.Pair))
			{
				string[] parts = pair.Key.Split(':');
				int bar = ParseInt(parts[0]);
				int laneType = ParseInt(parts[1]);
				int lane = ParseInt(parts[2]);
				int longNo = ParseInt(parts[3]);

				text.Append('#').Append(bar.ToString("D3", CultureInfo.InvariantCulture));
				text.Append(laneType.ToString(CultureInfo.InvariantCulture));
				text.Append(LaneChar(lane));
				if (longNo >= 0)
				{
					text.Append(LongNoChar(longNo));
				}
				text.Append(": ");
				text.Append(FormatSlots(CompressLine(pair.Value.Slots)));
				text.Append('\n');
			}

			return new ConversionResult
			{
				SusText = text.ToString(),
				DurationSeconds = TimeAtBeat(bpmPoints, maxBeat),
				NoteCount = builder.NoteCount
			};
		}

		private static string[] CompressLine(string[] slots)
		{
			// SUS reads a line as one bar split into slots.Length steps, so the line only needs the
			// common grid of its notes (the official exporter does the same with a gcd).
			if (slots == null || slots.Length == 0)
			{
				return new[] { "00" };
			}

			int divisions = slots.Length;
			int step = divisions;
			for (int i = 0; i < divisions; i++)
			{
				if (!string.IsNullOrEmpty(slots[i]))
				{
					step = Gcd(step, i);
				}
			}
			if (step <= 0)
			{
				step = 1;
			}

			string[] compressed = new string[divisions / step];
			for (int i = 0; i < divisions; i++)
			{
				if (!string.IsNullOrEmpty(slots[i]))
				{
					compressed[i / step] = slots[i];
				}
			}
			return compressed;
		}

		private static int Gcd(int left, int right)
		{
			while (right != 0)
			{
				int remainder = left % right;
				left = right;
				right = remainder;
			}
			return Math.Abs(left);
		}

		private static string FormatSlots(string[] slots)
		{
			if (slots == null || slots.Length == 0)
			{
				return "00";
			}

			StringBuilder builder = new StringBuilder(slots.Length * 2);
			foreach (string value in slots)
			{
				builder.Append(string.IsNullOrEmpty(value) ? "00" : value);
			}
			return builder.ToString();
		}

		private static int ParseInt(string value)
		{
			return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : 0;
		}

		private static double TimeAtBeat(List<BpmPoint> bpmPoints, double beat)
		{
			double time = 0.0;
			double previousBeat = 0.0;
			double previousBpm = bpmPoints.Count > 0 ? bpmPoints[0].Bpm : DefaultBpm;
			foreach (BpmPoint point in bpmPoints)
			{
				if (point.Beat > beat)
				{
					break;
				}
				if (point.Beat > previousBeat)
				{
					time += (point.Beat - previousBeat) * 60.0 / previousBpm;
					previousBeat = point.Beat;
				}
				previousBpm = point.Bpm;
			}
			time += Math.Max(0.0, beat - previousBeat) * 60.0 / previousBpm;
			return time;
		}
	}
}

using Sekai.Live;

namespace Sekai.Core.Live
{
	public class ScoreLogic
	{
		// OpenSekai: score model ported from pjsekai-overlay (team power based scoring).
		public const int DefaultTeamPower = 300000;

		// Note weights, same values as the overlay's WEIGHT_MAP.
		public const float TapWeight = 1f;
		public const float CriticalTapWeight = 2f;
		public const float FlickWeight = 1f;
		public const float CriticalFlickWeight = 3f;
		public const float TickWeight = 0.1f;
		public const float CriticalTickWeight = 0.2f;

		// score += (team power / weighted note count) * 4 * note weight * level * combo * skill
		public const float PowerScoreRate = 4f;
		public const int ComboFactorInterval = 100;
		public const float ComboFactorStep = 0.01f;
		public const float MaxComboFactor = 1.1f;

		private readonly LiveBundleBuildData liveBundleBuildData;

		public LiveScore score;

		public int BaseNoteScore { get; set; }

		public int TeamPower { get; private set; }

		public float WeightedNoteCount { get; private set; }

		public int PlayLevel { get; private set; }

		public float LevelFactor { get; private set; }

		private int scoredNoteCount;

		public bool IsPerfectCombo => score.badCount == 0 && score.missCount == 0 && score.goodCount == 0;

		public bool IsAllPerfectCombo => score.IsAllPerfect;

		public ScoreLogic(LiveBundleBuildData data)
		{
			liveBundleBuildData = data;
			score.life = 1000;
			score.rank = ScoreRank.D;
			TeamPower = DefaultTeamPower;
			LevelFactor = 1f;
			WeightedNoteCount = 1f;
		}

		// Explicit setting wins, then the deck total power, then the default team power.
		public static int ResolveTeamPower(LiveBootDataBase bootData)
		{
			int settingPower = bootData?.LiveSettingData?.TeamPower ?? 0;
			if (settingPower > 0)
			{
				return settingPower;
			}

			int deckPower = bootData?.DeckData?.TotalPowerIncludeBuff ?? 0;
			return deckPower > 0 ? deckPower : DefaultTeamPower;
		}

		public static int ClampPlayLevel(int playLevel)
		{
			return UnityEngine.Mathf.Clamp(playLevel, 5, 40);
		}

		// The overlay adds 0.5% per level above 5.
		public static float GetLevelFactor(int playLevel)
		{
			return (ClampPlayLevel(playLevel) - 5) * 0.005f + 1f;
		}

		// Same rank borders as the overlay: S 1,040,000 / A 840,000 / B 400,000 / C 20,000 at level 5.
		public static void GetRankThresholds(int playLevel, out int rankS, out int rankA, out int rankB, out int rankC)
		{
			int rating = ClampPlayLevel(playLevel);
			rankS = 1040000 + (rating - 5) * 5200;
			rankA = 840000 + (rating - 5) * 4200;
			rankB = 400000 + (rating - 5) * 2000;
			rankC = 20000 + (rating - 5) * 100;
		}

		public static float GetNoteWeight(NoteBase note)
		{
			if (note == null)
			{
				return 0f;
			}

			bool isCritical = note.Type == NoteType.Critical;
			switch (note.Category)
			{
				case NoteCategory.Normal:
				case NoteCategory.Long:
				case NoteCategory.FrictionLong:
					return isCritical ? CriticalTapWeight : TapWeight;
				case NoteCategory.Flick:
				case NoteCategory.FrictionFlick:
					return isCritical ? CriticalFlickWeight : FlickWeight;
				case NoteCategory.Connection:
				case NoteCategory.Combo:
				case NoteCategory.Friction:
					return isCritical ? CriticalTickWeight : TickWeight;
				case NoteCategory.Damage:
					// An avoided damage note is a judged note now, so it adds score like a tap.
					return isCritical ? CriticalTapWeight : TapWeight;
				default:
					return 0f;
			}
		}

		public static float CalculateWeightedNoteCount(MusicScore musicScore)
		{
			if (musicScore?.NoteArray == null)
			{
				return 0f;
			}

			float count = 0f;
			foreach (NoteBase rootNote in musicScore.NoteArray)
			{
				if (rootNote?.NoteList == null)
				{
					continue;
				}

				foreach (NoteBase note in rootNote.NoteList)
				{
					if (note != null && (note.HasJudgment || note is DamageNote))
					{
						count += GetNoteWeight(note);
					}
				}
			}

			return count;
		}

		public static float GetComboFactor(int noteCount)
		{
			int steps = UnityEngine.Mathf.Max(0, noteCount - 1) / ComboFactorInterval;
			return UnityEngine.Mathf.Min(1f + steps * ComboFactorStep, MaxComboFactor);
		}

		public virtual void Setup(LiveBootDataBase bootData, MusicScore musicScore)
		{
			score = default;
			int totalCombo = LiveUtility.CalculateTotalComboCount(musicScore);
			if (totalCombo <= 0)
			{
				totalCombo = bootData?.MusicData?.TotalNoteCount ?? 0;
			}
			score.totalComboCount = totalCombo;
			score.life = liveBundleBuildData != null && liveBundleBuildData.Life > 0 ? liveBundleBuildData.Life : 1000;
			score.rank = ScoreRank.D;
			scoredNoteCount = 0;
			TeamPower = ResolveTeamPower(bootData);
			PlayLevel = bootData?.MusicData?.PlayLevel ?? 0;
			LevelFactor = GetLevelFactor(PlayLevel);
			WeightedNoteCount = UnityEngine.Mathf.Max(1f, CalculateWeightedNoteCount(musicScore));
			// Base score of a note with weight 1, before combo and skill factors.
			BaseNoteScore = UnityEngine.Mathf.RoundToInt(TeamPower / WeightedNoteCount * PowerScoreRate * LevelFactor);
		}

		public virtual void ExcuteEvent(EventBase eventBase)
		{
		}

		public virtual void UpdateCombo(NoteBase note)
		{
			if (note == null || note.Result == NoteResult.None)
			{
				return;
			}

			score.combo = note.Result < NoteResult.Great ? 0 : score.combo + 1;
			if (score.combo > score.maxCombo)
			{
				score.maxCombo = score.combo;
			}
		}

		public virtual void UpdateNoteResult(NoteBase note)
		{
			switch (note?.Result)
			{
				case NoteResult.JustPerfect:
					score.justPerfectCount++;
					score.perfectCount++;
					break;
				case NoteResult.Perfect:
					score.perfectCount++;
					break;
				case NoteResult.Great:
					score.greatCount++;
					break;
				case NoteResult.Good:
					score.goodCount++;
					break;
				case NoteResult.Auto:
					score.autoCount++;
					break;
				case NoteResult.Bad:
					score.badCount++;
					break;
				case NoteResult.Miss:
					score.missCount++;
					break;
			}

			if (note != null && note.Description == NoteResultDescription.Fast)
			{
				score.fastCount++;
			}
			else if (note != null && note.Description == NoteResultDescription.Late)
			{
				score.lateCount++;
			}
			else if (note != null && note.Description == NoteResultDescription.FlickMiss)
			{
				score.flickCount++;
			}
		}

		public virtual int CalculateAddScore(NoteBase note, float factor = 1f)
		{
			if (note == null)
			{
				return 0;
			}

			float weight = GetNoteWeight(note);
			if (weight <= 0f)
			{
				return 0;
			}

			// The overlay counts every weighted note, hit or missed, for the combo factor.
			scoredNoteCount++;
			float judgeRate = note.Result switch
			{
				NoteResult.JustPerfect => 1f,
				NoteResult.Perfect => 0.9f,
				NoteResult.Great => 0.7f,
				NoteResult.Good => 0.5f,
				NoteResult.Auto => 1f,
				_ => 0f
			};
			if (judgeRate <= 0f)
			{
				return 0;
			}

			float comboFactor = GetComboFactor(scoredNoteCount);
			float addScore = TeamPower / WeightedNoteCount * PowerScoreRate * weight * LevelFactor * comboFactor * factor;
			int actualAddScore = UnityEngine.Mathf.RoundToInt(addScore);
			score.totalScore += actualAddScore;
			UpdateScoreRank();
			return actualAddScore;
		}

		public virtual void Damage(NoteBase note)
		{
			if (note == null)
			{
				return;
			}

			// A NextRUSH+ damage note takes its own fixed penalty, not the Miss amount.
			// Only a touched damage note hurts; an avoided one is a successful judgment.
			if (note is DamageNote)
			{
				if (note.Result == NoteResult.Miss)
				{
					score.life = UnityEngine.Mathf.Max(0, score.life - DamageNote.LifePenalty);
				}
				return;
			}

			if (LiveConfig.Damages.TryGetValue(note.Result, out int damage))
			{
				score.life = UnityEngine.Mathf.Max(0, score.life - damage);
			}
		}

		public virtual void UpdateScoreRank()
		{
			// OpenSekai: rank borders come from the play level, same as the overlay.
			GetRankThresholds(PlayLevel, out int rankS, out int rankA, out int rankB, out int rankC);
			score.rank = score.totalScore >= rankS ? ScoreRank.S
				: score.totalScore >= rankA ? ScoreRank.A
				: score.totalScore >= rankB ? ScoreRank.B
				: score.totalScore >= rankC ? ScoreRank.C
				: ScoreRank.D;
		}
	}
}

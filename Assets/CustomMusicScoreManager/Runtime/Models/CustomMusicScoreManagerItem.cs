using System;
using Sekai.MusicScoreMaker.Common;

namespace Sekai.CustomMusicScoreManager
{
	public sealed class CustomMusicScoreManagerItem
	{
		public CustomMusicScoreEntry Entry { get; }

		public DateTime LastWriteTime { get; }

		public bool HasManifest { get; }

		public bool HasScore { get; }

		public bool HasAudio { get; }

		public bool HasJacket { get; }

		public string StatusText
		{
			get
			{
				if (!HasManifest)
				{
					return WordingManager.Get("WORD_CMS_ITEM_MISSING_MANIFEST");
				}
				if (!HasScore)
				{
					return WordingManager.Get("WORD_CMS_ITEM_MISSING_SCORE");
				}
				if (!HasAudio)
				{
					return WordingManager.Get("WORD_CMS_ITEM_MISSING_AUDIO");
				}
				if (!HasJacket)
				{
					return WordingManager.Get("WORD_CMS_ITEM_MISSING_JACKET");
				}
				return WordingManager.Get("WORD_CMS_ITEM_READY");
			}
		}

		public bool IsReadyForEdit => HasManifest;

		public CustomMusicScoreManagerItem(
			CustomMusicScoreEntry entry,
			DateTime lastWriteTime,
			bool hasManifest,
			bool hasScore,
			bool hasAudio,
			bool hasJacket)
		{
			Entry = entry;
			LastWriteTime = lastWriteTime;
			HasManifest = hasManifest;
			HasScore = hasScore;
			HasAudio = hasAudio;
			HasJacket = hasJacket;
		}
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using Sekai.UI;
using UnityEngine;

namespace Sekai
{
	public static class WordingManager
	{
		private const string REPLACE_CODE_COMMMA = "_x_COMMA_x_";

		private const string WORDING_RESOURCE_FORMAT = "wording/wording_{0}";

		private const string MASTER_WORDING_RESOURCE_FORMAT = "wording/master_wording_{0}";

		private const string CUSTOM_WORDING_RESOURCE_FORMAT = "wording/custom_wording_{0}";

		private static Dictionary<string, string> dictionary;

		private static bool dispKeyFlag;

		private static bool initFlag;

		private static bool languageInitialized;

		private static Language currentLanguage;

		public static event Action<Language> LanguageChanged;

		public static bool DispKeyFlag
		{
			get
			{
				return dispKeyFlag;
			}
		}

		public static Language CurrentLanguage
		{
			get
			{
				EnsureLanguageInitialized();
				return currentLanguage;
			}
		}

		public static List<string> ValueList
		{
			get
			{
				Init();
				return dictionary.Values.ToList();
			}
		}

		public static void Init()
		{
			if (initFlag)
			{
				ForceInit();
			}
		}

		public static void ForceInit()
		{
			EnsureLanguageInitialized();
			dictionary.Clear();
			// Japanese is always loaded first so every other language can leave
			// keys out and still show the original text.
			LoadLanguage(Language.Japanese);
			if (currentLanguage != Language.Japanese)
			{
				LoadLanguage(currentLanguage);
			}
			initFlag = false;
		}

		public static void SetLanguage(Language language)
		{
			EnsureLanguageInitialized();
			bool changed = currentLanguage != language;
			currentLanguage = language;
			ApplicationLocalSettings settings = ApplicationLocalSettings.LoadFromStorage();
			settings.Language = language;
			ApplicationLocalSettings.SaveToStorage(settings);
			ForceInit();
			RefreshAllTexts();
			if (changed)
			{
				LanguageChanged?.Invoke(language);
			}
		}

		public static void RefreshAllTexts()
		{
			foreach (CustomText customText in UnityEngine.Object.FindObjectsOfType<CustomText>(true))
			{
				if (customText != null)
				{
					customText.UpdateWordingText();
				}
			}

			foreach (CustomTextMesh customTextMesh in UnityEngine.Object.FindObjectsOfType<CustomTextMesh>(true))
			{
				if (customTextMesh != null)
				{
					customTextMesh.UpdateWordingText();
				}
			}

			foreach (LocalizedTMPText localizedText in UnityEngine.Object.FindObjectsOfType<LocalizedTMPText>(true))
			{
				if (localizedText != null)
				{
					localizedText.Apply();
				}
			}
		}

		public static void AddMasterWording()
		{
			// Original app reads MasterDataManager.Instance.GetWordings() from CachedMaserDataAll.
			// OpenSekai does not load full master data yet, so this temporary restoration path
			// reads the pre-extracted master wording table from a local Resources txt file.
			LoadWordingText(GetMasterWordingResourcePath(CurrentLanguage), overwrite: true, logMissing: false);
		}

		private static void EnsureLanguageInitialized()
		{
			if (languageInitialized)
			{
				return;
			}

			languageInitialized = true;
			currentLanguage = LanguageUtility.ResolveInitialLanguage();
		}

		private static void LoadLanguage(Language language)
		{
			string code = LanguageUtility.GetResourceCode(language);
			LoadWordingText(GetWordingResourcePath(code), overwrite: true, logMissing: language == Language.Japanese);
			LoadWordingText(GetMasterWordingResourcePath(language), overwrite: true, logMissing: false);
			LoadWordingText(string.Format(CUSTOM_WORDING_RESOURCE_FORMAT, code), overwrite: true, logMissing: false);
		}

		private static string GetWordingResourcePath(string code)
		{
			return string.Format(WORDING_RESOURCE_FORMAT, code);
		}

		private static string GetMasterWordingResourcePath(Language language)
		{
			return string.Format(MASTER_WORDING_RESOURCE_FORMAT, LanguageUtility.GetResourceCode(language));
		}

		private static void LoadWordingText(string resourcePath, bool overwrite, bool logMissing)
		{
			TextAsset textAsset = Resources.Load<TextAsset>(resourcePath);
			if (textAsset == null)
			{
				if (logMissing)
				{
					Debug.LogError("wordingファイルの読み込みに失敗しました: " + resourcePath);
				}
				return;
			}

			string[] lines = textAsset.text.Split('\n');
			for (int i = 0; i < lines.Length; i++)
			{
				string line = lines[i].TrimEnd('\r');
				if (string.IsNullOrEmpty(line))
				{
					continue;
				}

				AddWordingLine(line, i + 1, overwrite);
			}
		}

		private static void AddWordingLine(string line, int lineNumber, bool overwrite)
		{
			string[] columns = line.Split(',');
			if (columns.Length != 2)
			{
				Debug.LogError(string.Format("{0}行目のデータ\"{1}\"が想定のcsvと異なります", lineNumber, line));
				return;
			}

			string key = columns[0];
			if (string.IsNullOrEmpty(key))
			{
				Debug.LogError(string.Format("{0}行目のデータ\"{1}\"にキーが入力されていません", lineNumber, line));
				return;
			}

			string value = columns[1]
				.Replace(REPLACE_CODE_COMMMA, ",")
				.Replace("\\n", "\n");

			if (dictionary.ContainsKey(key))
			{
				if (overwrite)
				{
					dictionary[key] = value;
				}
				else
				{
					Debug.LogError(string.Format("{0}行目のデータ\"{1}\"のキーは既に存在しています", lineNumber, line));
				}
				return;
			}

			dictionary.Add(key, value);
		}

		public static void DisplayLog(bool separate)
		{
			if (!separate)
			{
				Debug.Log(string.Join(",", dictionary.Select(pair => pair.Key + "=" + pair.Value)));
				return;
			}

			foreach (var pair in dictionary)
			{
				Debug.Log(pair.Key + "=" + pair.Value);
			}
		}

		public static string[] GetKeyAll()
		{
			Init();
			return dictionary.Keys.ToArray();
		}

		public static string Get(string key)
		{
			if (string.IsNullOrEmpty(key))
			{
				return string.Empty;
			}

			Init();
			if (dispKeyFlag)
			{
				return key;
			}

			return dictionary.TryGetValue(key, out var value) ? value : string.Empty;
		}

		public static string GetFormat(string key, params object[] args)
		{
			var format = Get(key);
			return args != null && args.Length > 0 ? string.Format(format, args) : format;
		}

		public static void SetDispKey(bool flag)
		{
			if (dispKeyFlag == flag)
			{
				return;
			}

			dispKeyFlag = flag;
			RefreshAllTexts();
		}

		static WordingManager()
		{
			dictionary = new Dictionary<string, string>();
			dispKeyFlag = false;
			initFlag = true;
			currentLanguage = Language.Japanese;
			languageInitialized = false;
		}
	}
}

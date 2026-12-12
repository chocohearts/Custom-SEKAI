using UnityEngine;

namespace Sekai
{
	public enum Language
	{
		Japanese = 0,
		English = 1,
		SimplifiedChinese = 2,
		TraditionalChinese = 3,
		Korean = 4,
		Spanish = 5
	}

	public static class LanguageUtility
	{
		public const string JapaneseCode = "ja";

		public const string EnglishCode = "en";

		public const string SimplifiedChineseCode = "zh_hans";

		public const string TraditionalChineseCode = "zh_hant";

		public const string KoreanCode = "ko";

		public const string SpanishCode = "es";

		private static readonly Language[] supportedLanguages =
		{
			Language.Japanese,
			Language.English,
			Language.SimplifiedChinese,
			Language.TraditionalChinese,
			Language.Korean,
			Language.Spanish
		};

		public static Language[] SupportedLanguages => supportedLanguages;

		public static string GetResourceCode(Language language)
		{
			switch (language)
			{
			case Language.Japanese:
				return JapaneseCode;
			case Language.SimplifiedChinese:
				return SimplifiedChineseCode;
			case Language.TraditionalChinese:
				return TraditionalChineseCode;
			case Language.Korean:
				return KoreanCode;
			case Language.Spanish:
				return SpanishCode;
			default:
				return EnglishCode;
			}
		}

		public static Language FromResourceCode(string code)
		{
			switch (code)
			{
			case JapaneseCode:
				return Language.Japanese;
			case SimplifiedChineseCode:
				return Language.SimplifiedChinese;
			case TraditionalChineseCode:
				return Language.TraditionalChinese;
			case KoreanCode:
				return Language.Korean;
			case SpanishCode:
				return Language.Spanish;
			default:
				return Language.English;
			}
		}

		public static string GetNativeName(Language language)
		{
			switch (language)
			{
			case Language.Japanese:
				return "日本語";
			case Language.SimplifiedChinese:
				return "简体中文";
			case Language.TraditionalChinese:
				return "繁體中文";
			case Language.Korean:
				return "한국어";
			case Language.Spanish:
				return "Español";
			default:
				return "English";
			}
		}

		public static Language FromSystemLanguage(SystemLanguage systemLanguage)
		{
			switch (systemLanguage)
			{
			case SystemLanguage.Japanese:
				return Language.Japanese;
			case SystemLanguage.Korean:
				return Language.Korean;
			case SystemLanguage.Spanish:
				return Language.Spanish;
			case SystemLanguage.ChineseSimplified:
				return Language.SimplifiedChinese;
			case SystemLanguage.ChineseTraditional:
			case SystemLanguage.Chinese:
				return Language.TraditionalChinese;
			default:
				return Language.English;
			}
		}

		public static Language ResolveInitialLanguage()
		{
			ApplicationLocalSettings settings = ApplicationLocalSettings.LoadFromStorage();
			if (settings != null && settings.Language.HasValue)
			{
				return settings.Language.Value;
			}

			return FromSystemLanguage(Application.systemLanguage);
		}
	}
}

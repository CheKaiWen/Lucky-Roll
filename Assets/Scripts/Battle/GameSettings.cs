using UnityEngine;

namespace LuckyNumber
{
    // The order matches the columns of LocText.
    public enum Language { English, Chinese, Malay, Japanese, Russian, Arabic, Tamil }

    /// <summary>Choices that outlast a run.</summary>
    public static class GameSettings
    {
        const string LanguageKey = "LuckyRoll.Language";

        public static readonly Language[] AllLanguages =
        {
            Language.English, Language.Chinese, Language.Malay, Language.Japanese,
            Language.Russian, Language.Arabic, Language.Tamil,
        };

        public static Language Language
        {
            get => (Language)PlayerPrefs.GetInt(LanguageKey, (int)Language.English);
            set
            {
                PlayerPrefs.SetInt(LanguageKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Arabic and Tamil need fonts of their own, so they wait until those are in.</summary>
        public static bool CanShow(Language language) => !Greybox.NeedsFont(language) || Greybox.HasFont(language);

        /// <summary>A language's name in the player's own language, so it can always be read.</summary>
        public static string NameInGameLanguage(Language language) => Loc.T("language." + language.ToString().ToLowerInvariant());

        /// <summary>Each language in its own writing, for the settings page.</summary>
        public static string NameOf(Language language)
        {
            switch (language)
            {
                case Language.Chinese: return "中文";
                case Language.Malay: return "Bahasa Melayu";
                case Language.Japanese: return "日本語";
                case Language.Russian: return "Русский";
                case Language.Arabic: return "العربية";
                case Language.Tamil: return "தமிழ்";
                default: return "English";
            }
        }
    }
}

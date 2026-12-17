using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace SoulForest
{
    // Keep the startup selector read-only. Automatic mode must follow future OS language changes.
    [System.Serializable]
    public sealed class GameLocaleSelector : IStartupLocaleSelector
    {
        public Locale GetStartupLocale(ILocalesProvider available) =>
            available.GetLocale(new LocaleIdentifier(L10n.Resolve(L10n.Preference, Application.systemLanguage)));
    }

    public static class L10n
    {
        const string PreferenceKey = "settings.language";
        static StringTable table;
        public static string Preference => PlayerPrefs.GetString(PreferenceKey, "");
        public static string Resolve(string preference, SystemLanguage system) =>
            preference is "tr" or "en" ? preference : system == SystemLanguage.Turkish ? "tr" : "en";

        public static void Select(string preference)
        {
            var code = Resolve(preference, Application.systemLanguage);
            var locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
            if (!locale) return;
            if (preference is "en" or "tr") PlayerPrefs.SetString(PreferenceKey, preference);
            else PlayerPrefs.DeleteKey(PreferenceKey);
            PlayerPrefs.Save();
            LocalizationSettings.SelectedLocale = locale;
        }

        // Source strings double as keys and a safe fallback in edit mode. Both locales use the same font.
        static StringTable Current
        {
            get
            {
                if (!Application.isPlaying) return null;
                var locale = LocalizationSettings.SelectedLocale;
                if (!locale) return null;
                if (!table || table.LocaleIdentifier != locale.Identifier)
                    table = LocalizationSettings.StringDatabase.GetTable("GameText", locale);
                return table;
            }
        }

        public static bool English => Current?.LocaleIdentifier.Code == "en";
        public static string T(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;
            return Current?.GetEntry(source)?.Value ?? source;
        }

        public static string F(string source, params object[] args) => string.Format(T(source), args);
    }
}

using System;
using Cinema.Core;
using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Player-facing text. The table is Resources/loc.csv; the language is remembered in PlayerPrefs.</summary>
    public static class Loc
    {
        public const string LanguagePref = "language";
        public const string Turkish = "tr";
        public const string English = "en";

        private static LocTable table;
        private static string language;

        /// <summary>Raised after the language changed so open screens can redraw their text.</summary>
        public static event Action Changed;

        public static string Language { get { Ensure(); return language; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { table = null; language = null; Changed = null; }

        public static string T(string key)
        {
            Ensure();
            return table.Get(key, language);
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        public static bool Has(string key) { Ensure(); return table.Has(key); }

        public static void SetLanguage(string lang)
        {
            Ensure();
            if (lang != Turkish && lang != English) return;
            PlayerPrefs.SetString(LanguagePref, lang);
            PlayerPrefs.Save();
            if (lang == language) return;
            language = lang;
            Changed?.Invoke();
        }

        /// <summary>Drops the loaded table and the chosen language, so the stored choice or the system language applies again.</summary>
        public static void Reload()
        {
            table = null;
            language = null;
            Ensure();
            Changed?.Invoke();
        }

        private static void Ensure()
        {
            if (table != null) return;
            var asset = Resources.Load<TextAsset>("loc");
            table = LocTable.Parse(asset != null ? asset.text : "");
            string stored = PlayerPrefs.GetString(LanguagePref, "");
            language = stored == Turkish || stored == English ? stored
                : Application.systemLanguage == SystemLanguage.Turkish ? Turkish : English;
        }
    }
}

using UnityEngine;

namespace CleanWaters.Dialogue
{
    /// <summary>
    /// Gives the text for a line ID in the current language.
    /// Usage: Localization.Get("SEB_INTRO_01").
    /// The language is chosen at the start of the game (Phase 6) and saved (Phase 5).
    /// </summary>
    public static class Localization
    {
        static DialogueTable table;
        static DialogueDatabase database;

        public static Language CurrentLanguage { get; private set; } = Language.Italian;
        public static bool IsItalian => CurrentLanguage == Language.Italian;
        public static DialogueDatabase Database => database;
        public static bool IsLoaded => table != null;

        /// <summary>Raised when the language changes, so texts on screen can refresh.</summary>
        public static event System.Action<Language> LanguageChanged;

        /// <summary>Load the lines. Called by whoever owns the database (Narrator for now, GameManager later).</summary>
        public static void Initialize(DialogueDatabase db)
        {
            if (db == null || (db == database && table != null)) return;
            database = db;
            table = db.LoadTable();
            foreach (var problem in table.Problems)
                Debug.LogWarning($"[Localization] {problem}");
        }

        public static void SetLanguage(Language language)
        {
            if (language == CurrentLanguage) return;
            CurrentLanguage = language;
            LanguageChanged?.Invoke(language);
        }

        public static bool TryGetLine(string id, out DialogueLine line)
        {
            if (table != null && table.TryGet(id, out line)) return true;
            line = default;
            return false;
        }

        /// <summary>Text in the current language. Unknown IDs show as "#ID" so they are easy to spot.</summary>
        public static string Get(string id)
        {
            if (TryGetLine(id, out var line)) return line.GetText(CurrentLanguage);
            Debug.LogWarning($"[Localization] Unknown line id '{id}'.");
            return "#" + id;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            table = null;
            database = null;
            CurrentLanguage = Language.Italian;
            LanguageChanged = null;
        }
    }
}

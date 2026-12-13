namespace CleanWaters.Dialogue
{
    public enum Language
    {
        Italian, // default (GDD)
        English,
    }

    /// <summary>One row of the dialogue CSV: id, speaker, it, en.</summary>
    public readonly struct DialogueLine
    {
        public readonly string Id;
        public readonly string Speaker;
        public readonly string Italian;
        public readonly string English;

        public DialogueLine(string id, string speaker, string italian, string english)
        {
            Id = id;
            Speaker = speaker;
            Italian = italian;
            English = english;
        }

        /// <summary>Text in the given language. Falls back to the other language if empty.</summary>
        public string GetText(Language language)
        {
            string text = language == Language.Italian ? Italian : English;
            if (string.IsNullOrEmpty(text))
                text = language == Language.Italian ? English : Italian;
            return text ?? string.Empty;
        }
    }
}

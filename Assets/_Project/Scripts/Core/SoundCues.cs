namespace CleanWaters.Core
{
    /// <summary>
    /// Hearing accessibility (GDD "Hearing: visual flash for important sounds"): whoever plays an important
    /// sound also raises a cue here, with the CSV line id of a short caption ("Wind", "Ferry"...).
    /// <see cref="UI.SoundFlash"/> on the kayak shows it. Raised even when the clip is still missing,
    /// so the flash can be tested before D adds the sounds.
    /// </summary>
    public static class SoundCues
    {
        public const string Wind = "UI_CUE_WIND";
        public const string Gull = "UI_CUE_GULL";
        public const string Ferry = "UI_CUE_FERRY";
        public const string Sparkle = "UI_CUE_SPARKLE";

        public static event System.Action<string> Raised;

        public static void Raise(string captionLineId)
        {
            if (!string.IsNullOrEmpty(captionLineId)) Raised?.Invoke(captionLineId);
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Raised = null;
    }
}

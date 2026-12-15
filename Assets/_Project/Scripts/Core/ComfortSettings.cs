namespace CleanWaters.Core
{
    /// <summary>
    /// Comfort switches read by the lake effects (GDD "Accessibility settings": waves and wakes on/off).
    /// Waves OFF = nothing but the player moves the kayak: ferry wakes, currents and the Colico breeze
    /// still move the floating trash, but never push or turn the kayak.
    /// Saved in the save file; the settings menu (Phase 10) changes it.
    /// </summary>
    public static class ComfortSettings
    {
        public static bool WavesOn
        {
            get => GameSession.Data.settings.wavesOn;
            set
            {
                if (GameSession.Data.settings.wavesOn == value) return;
                GameSession.Data.settings.wavesOn = value;
                GameSession.NotifyChanged();
            }
        }
    }
}

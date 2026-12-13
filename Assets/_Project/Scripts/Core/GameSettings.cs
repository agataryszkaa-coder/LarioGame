namespace CleanWaters.Core
{
    public enum SoundChannel { Voice, Music, Effects }

    /// <summary>
    /// Every player setting (GDD "Accessibility settings" + "Audio"), read and written in one place.
    /// The values live in the save file (<see cref="SettingsData"/>); changing one saves and raises
    /// <see cref="GameSession.Changed"/>, so screens and effects can refresh.
    /// </summary>
    public static class GameSettings
    {
        public const int VolumeSteps = 6;   // the volume bars have 6 segments
        public const int SubtitleSizes = 3; // S, M, L

        static SettingsData S => GameSession.Data.settings;

        /// <summary>Motor, weak: the thumbstick drives the kayak (no paddle).</summary>
        public static bool SimpleMode
        {
            get => S.simpleMode;
            set { if (S.simpleMode != value) { S.simpleMode = value; GameSession.NotifyChanged(); } }
        }

        /// <summary>Motor, tired arms: hold the trigger and the kayak glides toward the nearest trash.</summary>
        public static bool AutoPaddle
        {
            get => S.autoPaddle;
            set { if (S.autoPaddle != value) { S.autoPaddle = value; GameSession.NotifyChanged(); } }
        }

        public static bool HapticsOn
        {
            get => S.hapticsOn;
            set { if (S.hapticsOn != value) { S.hapticsOn = value; GameSession.NotifyChanged(); } }
        }

        /// <summary>Ferry wakes, currents and the breeze push the kayak.</summary>
        public static bool WavesOn
        {
            get => ComfortSettings.WavesOn;
            set => ComfortSettings.WavesOn = value;
        }

        /// <summary>Comfort vignette: the edges of the view darken a little while the kayak moves or turns.</summary>
        public static bool VignetteOn
        {
            get => S.vignetteOn;
            set { if (S.vignetteOn != value) { S.vignetteOn = value; GameSession.NotifyChanged(); } }
        }

        /// <summary>0 = S, 1 = M, 2 = L.</summary>
        public static int SubtitleSize
        {
            get => UnityEngine.Mathf.Clamp(S.subtitleSize, 0, SubtitleSizes - 1);
            set
            {
                value = UnityEngine.Mathf.Clamp(value, 0, SubtitleSizes - 1);
                if (S.subtitleSize != value) { S.subtitleSize = value; GameSession.NotifyChanged(); }
            }
        }

        public static float Volume(SoundChannel channel) => UnityEngine.Mathf.Clamp01(channel switch
        {
            SoundChannel.Voice => S.voiceVolume,
            SoundChannel.Music => S.musicVolume,
            _ => S.effectsVolume,
        });

        public static void SetVolume(SoundChannel channel, float value)
        {
            value = UnityEngine.Mathf.Clamp01(value);
            if (UnityEngine.Mathf.Approximately(Volume(channel), value)) return;
            switch (channel)
            {
                case SoundChannel.Voice: S.voiceVolume = value; break;
                case SoundChannel.Music: S.musicVolume = value; break;
                default: S.effectsVolume = value; break;
            }
            GameSession.NotifyChanged();
        }

        /// <summary>Volume as bar segments, 0..<see cref="VolumeSteps"/>.</summary>
        public static int VolumeStep(SoundChannel channel) =>
            UnityEngine.Mathf.RoundToInt(Volume(channel) * VolumeSteps);

        public static void StepVolume(SoundChannel channel, int delta) =>
            SetVolume(channel, UnityEngine.Mathf.Clamp(VolumeStep(channel) + delta, 0, VolumeSteps) / (float)VolumeSteps);
    }
}

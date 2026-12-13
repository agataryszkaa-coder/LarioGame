using System.Collections.Generic;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// The three volume sliders (voice, music, effects) without an AudioMixer asset:
    /// a sound is played through here and gets its own inspector volume × its channel's slider.
    /// Sounds whose volume changes every frame (wind, ambience) multiply by <see cref="Volume"/> themselves.
    /// </summary>
    public static class SoundMix
    {
        // The volume a source had in the inspector, before the slider was applied.
        static readonly Dictionary<int, float> baseVolumes = new Dictionary<int, float>();

        public static float Volume(SoundChannel channel) => GameSettings.Volume(channel);

        /// <summary>Set the source's volume for its channel (keeps the inspector volume as the maximum), then play.</summary>
        public static void Play(AudioSource source, SoundChannel channel)
        {
            if (source == null) return;
            Apply(source, channel);
            source.Play();
        }

        public static void Apply(AudioSource source, SoundChannel channel)
        {
            if (source == null) return;
            int id = source.GetInstanceID();
            if (!baseVolumes.TryGetValue(id, out float baseVolume))
            {
                baseVolume = source.volume;
                baseVolumes[id] = baseVolume;
            }
            source.volume = baseVolume * Volume(channel);
        }
    }
}

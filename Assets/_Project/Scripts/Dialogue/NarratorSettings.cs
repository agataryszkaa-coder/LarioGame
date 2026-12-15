using UnityEngine;

namespace CleanWaters.Dialogue
{
    /// <summary>Timing numbers for Sebastian and the subtitles.</summary>
    [CreateAssetMenu(fileName = "NarratorSettings", menuName = "Clean Waters/Narrator Settings")]
    public class NarratorSettings : ScriptableObject
    {
        [Header("Repeat (GDD: one instruction at a time, repeat after 20 s)")]
        [Tooltip("Repeat the current instruction after this many seconds with no player activity.")]
        [Min(1f)] public float idleRepeatSeconds = 20f;

        [Header("Subtitle timing")]
        [Tooltip("Subtitle stays this long after the voice ends, s.")]
        [Min(0f)] public float lingerAfterVoice = 0.6f;

        [Tooltip("Pause between two queued lines, s.")]
        [Min(0f)] public float gapBetweenLines = 0.35f;

        [Tooltip("No recording yet: reading time per character, s.")]
        [Min(0f)] public float secondsPerCharacterNoVoice = 0.075f;

        [Tooltip("No recording yet: the subtitle stays at least this long, s.")]
        [Min(0.5f)] public float minSecondsNoVoice = 3f;
    }
}

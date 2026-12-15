using CleanWaters.Dialogue;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// Background music (GDD "Audio": a soft acoustic loop per level, brighter each day). On the kayak.
    /// Follows the music slider, and ducks (gets quieter) while Sebastian or the narrator speaks.
    /// The clip: <see cref="Play"/> from the level (LevelData.music), or the clip set on this component for
    /// scenes without a level (intro, night, Feast). No clip = silence, nothing breaks.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicPlayer : MonoBehaviour
    {
        [Tooltip("Played at start if nothing else asks for a clip (D: set per scene on the kayak instance).")]
        [SerializeField] AudioClip sceneClip;
        [SerializeField, Range(0f, 1f)] float volume = 0.5f;
        [Tooltip("Music volume while someone speaks, as a fraction.")]
        [SerializeField, Range(0f, 1f)] float duckTo = 0.35f;
        [SerializeField, Min(0.05f)] float duckSeconds = 0.4f;

        AudioSource source;
        float duck = 1f;

        /// <summary>1 = full, <see cref="duckTo"/> = while a voice line plays.</summary>
        public float Duck => duck;
        public float TargetVolume => volume * GameSettings.Volume(SoundChannel.Music) * duck;
        public AudioClip Clip => source != null ? source.clip : null;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        void Start()
        {
            if (source.clip == null && sceneClip != null) Play(sceneClip);
        }

        /// <summary>Start a loop (null = keep the current one).</summary>
        public void Play(AudioClip clip)
        {
            if (clip == null) return;
            if (source.clip == clip && source.isPlaying) return;
            source.clip = clip;
            source.volume = TargetVolume;
            source.Play();
        }

        void Update()
        {
            var n = Narrator.Instance;
            bool speaking = n != null && n.IsSpeaking;
            duck = Mathf.MoveTowards(duck, speaking ? duckTo : 1f, Time.unscaledDeltaTime / duckSeconds * (1f - duckTo));
            source.volume = TargetVolume;
        }
    }
}

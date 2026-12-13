using System.Collections;
using CleanWaters.Core;
using CleanWaters.Level;
using UnityEngine;

namespace CleanWaters.World
{
    /// <summary>
    /// Something that appears (or goes away) when the lake gets cleaner (GDD "wildlife returning,
    /// townspeople switching from littering to using bins", "birds, fish splashes and church bells grow
    /// with progress"). Examples: the picnic bag on the shore (shown until Lecco is restored), the new bin,
    /// a grebe, a flock of birds, bird song.
    /// Depends either on one area's best result, or on the whole lake's progress.
    /// </summary>
    public class ProgressFeature : MonoBehaviour
    {
        public enum Source
        {
            Area,
            Lake,
        }

        [SerializeField] Source source = Source.Area;
        [Tooltip("Area mode: the level id (LECCO, VARENNA…).")]
        [SerializeField] string levelId = "LECCO";
        [Tooltip("Area mode: shown from this result on.")]
        [SerializeField] Outcome minAreaState = Outcome.Partial;
        [Tooltip("Lake mode: shown from this progress on (0..1).")]
        [SerializeField, Range(0f, 1f)] float minLakeProgress = 0.25f;
        [Tooltip("Shown BEFORE the condition is met instead (e.g. litter that disappears).")]
        [SerializeField] bool showUntilReached;

        [Header("What")]
        [SerializeField] GameObject[] targets;
        [Tooltip("Optional sound (D): plays at this volume while shown.")]
        [SerializeField] AudioSource sound;
        [SerializeField, Range(0f, 1f)] float soundVolume = 0.5f;
        [Tooltip("When it appears during play, it comes up out of the water (a grebe surfacing).")]
        [SerializeField] bool riseFromWater;
        [SerializeField, Min(0.1f)] float riseDepth = 1f;
        [SerializeField, Min(0.1f)] float riseSeconds = 2f;

        public bool IsShown { get; private set; }

        bool started;

        void OnEnable() => GameSession.Changed += Refresh;

        void OnDisable() => GameSession.Changed -= Refresh;

        void Start()
        {
            Set(ConditionMet(), animate: false);
            started = true;
        }

        void Refresh()
        {
            if (!started) return;
            bool show = ConditionMet();
            if (show != IsShown) Set(show, animate: true);
            else if (sound != null) sound.volume = soundVolume * SoundMix.Volume(SoundChannel.Effects); // slider moved
        }

        public bool ConditionMet()
        {
            bool reached = source == Source.Area
                ? EnvironmentState.AreaState(levelId) >= minAreaState
                : EnvironmentState.LakeProgress() >= minLakeProgress - 0.0001f;
            return showUntilReached ? !reached : reached;
        }

        void Set(bool show, bool animate)
        {
            IsShown = show;
            foreach (var t in targets)
            {
                if (t == null) continue;
                t.SetActive(show);
                if (show && animate && riseFromWater) StartCoroutine(Rise(t.transform));
            }
            if (sound != null)
            {
                sound.volume = soundVolume * SoundMix.Volume(SoundChannel.Effects);
                if (show && sound.clip != null && !sound.isPlaying) sound.Play();
                else if (!show) sound.Stop();
            }
        }

        IEnumerator Rise(Transform t)
        {
            Vector3 end = t.localPosition;
            Vector3 start = end + Vector3.down * riseDepth;
            for (float time = 0f; time < riseSeconds; time += Time.deltaTime)
            {
                t.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, time / riseSeconds));
                yield return null;
            }
            t.localPosition = end;
        }
    }
}

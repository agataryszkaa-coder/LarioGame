using System.Collections;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Intro;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.UI;
using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>
    /// GDD "Interlude: The night before Colico (the legend of the Lario)". About 90 seconds, after Como is won,
    /// before the lake map. Night near Como, Sebastian on the bow tells the legend; the lake answers only with
    /// wind, water, light and vibration (the Lario is never shown). Ends at dawn with the lake map open.
    /// After the first time it can be skipped (hold B) and watched again from the moon on the lake map.
    /// </summary>
    public class NightInterlude : MonoBehaviour
    {
        public enum State { None, Arrive, Legend, Gusts, Dawn, Done }

        public const string SceneName = "Interlude_Night";

        [Header("Kayak (instance in this scene)")]
        [SerializeField] KayakMover kayak;
        [SerializeField] ScreenFader fader;
        [SerializeField] LevelHud hud;
        [SerializeField] GameObject minimap;
        [SerializeField] KayakMenus menus;
        [SerializeField] Transform head;
        [SerializeField] LarioEffect lario;
        [SerializeField] Transform kayakPerch;

        [Header("Scene")]
        [SerializeField] SeagullActor sebastian;
        [SerializeField] SkipHold skip;
        [SerializeField] StoryLight storyLight;
        [SerializeField] MoonPath moonPath;
        [SerializeField] GameObject stars;
        [SerializeField] StoryLook night;
        [SerializeField] StoryLook dawn;

        [Header("Timing")]
        [SerializeField, Min(0f)] float quietSeconds = 2.5f;
        [SerializeField, Min(0.1f)] float flyInSeconds = 3f;
        [SerializeField, Min(0f)] float stillnessSeconds = 1.5f;
        [SerializeField, Min(0.1f)] float dawnSeconds = 6f;

        [Header("The Lario (soft, slow)")]
        [SerializeField, Range(0f, 1f)] float larioStrength = 0.25f;
        [SerializeField, Min(0.5f)] float larioSeconds = 4f;
        [SerializeField, Range(0f, 1f)] float gustStrength = 0.2f;
        [SerializeField, Min(0.5f)] float gustSeconds = 2.5f;
        [SerializeField, Min(0f)] float betweenGusts = 0.8f;

        public State Current { get; private set; } = State.None;
        public bool SeenBefore { get; private set; }
        public SkipHold Skip => skip;
        public int GustCount { get; private set; }

        public event System.Action<State> StateChanged;

        public static string SeenFlag => GameSession.SeenFlag(SceneName);

        Narrator Narrator => Narrator.Instance;

        void OnEnable() => skip.Skipped += OnSkipped;

        void OnDisable() => skip.Skipped -= OnSkipped;

        void Start()
        {
            SeenBefore = GameSession.HasFlag(SeenFlag);
            menus.SetAvailable(false);
            hud.ShowCounter(false);
            hud.gameObject.SetActive(false);
            minimap.SetActive(false);
            sebastian.gameObject.SetActive(false);
            sebastian.SetLookTarget(head);
            kayak.SetFrozen(true); // still water, nothing moves
            storyLight.Apply(night);
            if (stars != null) stars.SetActive(true);
            skip.SetArmed(SeenBefore);
            StartCoroutine(Run());
        }

        void GoTo(State next)
        {
            Current = next;
            StateChanged?.Invoke(next);
        }

        IEnumerator Run()
        {
            GoTo(State.Arrive);
            fader.SetBlack();
            yield return fader.FadeIn();
            yield return new WaitForSeconds(quietSeconds);

            // 2. Sebastian lands on the bow. (His quieter voice is in the recording.)
            sebastian.gameObject.SetActive(true);
            sebastian.Cry();
            yield return sebastian.MoveTo(kayakPerch, flyInSeconds, 4f);
            Narrator?.Say("SEB_NIGHT_01");
            yield return WaitForNarrator();

            // 3. Still air, then the Lario: warm wind, the ring of waves, brighter moonlight, soft vibration.
            GoTo(State.Legend);
            yield return new WaitForSeconds(stillnessSeconds);
            StartCoroutine(moonPath.FadeTo(0.5f, larioSeconds));
            yield return lario.Play(larioStrength, larioSeconds);
            for (int i = 2; i <= 6; i++) Narrator?.Say($"SEB_NIGHT_0{i}");
            yield return WaitForNarrator();

            // 4. Three gusts from the south toward the north (Colico); the moonlight draws the path each time.
            GoTo(State.Gusts);
            for (int i = 0; i < 3; i++)
            {
                GustCount++;
                StartCoroutine(moonPath.Wave(gustSeconds, 0.5f + 0.15f * (i + 1)));
                yield return lario.Play(gustStrength, gustSeconds, sweep: true);
                yield return new WaitForSeconds(betweenGusts);
            }
            Narrator?.Say("SEB_NIGHT_07");
            Narrator?.Say("SEB_NIGHT_08");
            yield return WaitForNarrator();

            // 5. The wind calms, the sky turns to dawn, the lake map opens with Colico unlocked.
            GoTo(State.Dawn);
            StartCoroutine(moonPath.FadeTo(0f, dawnSeconds));
            for (float t = 0f; t < dawnSeconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dawnSeconds);
                storyLight.Apply(StoryLook.Lerp(night, dawn, k));
                if (stars != null && k > 0.5f) stars.SetActive(false);
                yield return null;
            }
            Finish();
        }

        void Finish()
        {
            storyLight.Apply(dawn);
            moonPath.SetBrightness(0f);
            if (stars != null) stars.SetActive(false);
            lario.Stop();
            skip.SetArmed(false);
            GameSession.MarkFlag(SeenFlag);

            // The player can paddle around a little or reopen the map from the bow.
            minimap.SetActive(true);
            menus.SetAvailable(true);
            GoTo(State.Done);
            menus.OpenMap();
        }

        // Hold B (only after the first viewing): straight to dawn and the map.
        void OnSkipped()
        {
            if (Current == State.Done || Current == State.None) return;
            StopAllCoroutines(); // the story and the light/path fades inside it
            Narrator?.StopAll();
            if (!sebastian.gameObject.activeSelf) sebastian.gameObject.SetActive(true);
            sebastian.SitOn(kayakPerch);
            Finish(); // opening the map fades out and in by itself
        }

        IEnumerator WaitForNarrator()
        {
            var n = Narrator;
            while (n != null && (n.IsSpeaking || n.QueuedCount > 0)) yield return null;
        }
    }
}

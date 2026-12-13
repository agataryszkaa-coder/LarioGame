using System.Collections;
using System.Linq;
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
    /// GDD "Scene 4: The Feast of the Lake (finale)". After Colico is won: the kayak pulled up on the sunny
    /// Lecco shore, four stands with the treasures, townspeople, flags. Sebastian lands, the player points at
    /// the stands, Sebastian finally says something kind, the Lario wakes over the whole lake, he flies off,
    /// the logo comes back with "Thanks for playing", short credits, Play again / Quit.
    /// After the first time it can be skipped (hold B) straight to the credits.
    /// </summary>
    public class FeastFinale : MonoBehaviour
    {
        public enum State { None, Arrive, Stands, Kind, Lario, Credits }

        public const string SceneName = "Finale_Feast";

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
        [Tooltip("Where Sebastian flies off to, out over the lake.")]
        [SerializeField] Transform flyAway;
        [SerializeField] SkipHold skip;
        [SerializeField] LogoRiser logo;
        [SerializeField] FeastStand[] stands;
        [SerializeField] FlagFlutter[] flags;
        [SerializeField] FeastWalker[] people;
        [Tooltip("Sparkles on the water during the big Lario (optional).")]
        [SerializeField] ParticleSystem sparkle;

        [Header("Credits")]
        [SerializeField] GameObject creditsPanel;
        [SerializeField] WorldButton playAgainButton;
        [SerializeField] WorldButton quitButton;

        [Header("Timing")]
        [SerializeField, Min(0f)] float quietSeconds = 2f;
        [SerializeField, Min(0.1f)] float flyInSeconds = 3f;
        [Tooltip("The kind lines come after every stand was visited, or after this long (GDD: 30 s).")]
        [SerializeField, Min(0f)] float standsSeconds = 30f;
        [SerializeField, Min(0f)] float creditsAfterSeconds = 3f;

        [Header("The Lario awake (the last and longest, still soft)")]
        [SerializeField, Range(0f, 1f)] float larioStrength = 0.4f;
        [SerializeField, Min(0.5f)] float larioSeconds = 6f;
        [Tooltip("The soft breeze that stays for the rest of the scene.")]
        [SerializeField, Range(0f, 1f)] float afterBreeze = 0.35f;

        public State Current { get; private set; } = State.None;
        public bool SeenBefore { get; private set; }
        public SkipHold Skip => skip;
        public FeastStand[] Stands => stands;
        public WorldButton PlayAgainButton => playAgainButton;
        public WorldButton QuitButton => quitButton;
        public int VisitedCount => stands.Count(s => s.Visited);
        /// <summary>Quit was pressed (the editor and tests do not close).</summary>
        public bool QuitRequested { get; private set; }

        public event System.Action<State> StateChanged;

        public static string SeenFlag => GameSession.SeenFlag(SceneName);

        Narrator Narrator => Narrator.Instance;

        void OnEnable()
        {
            skip.Skipped += OnSkipped;
            playAgainButton.Clicked += PlayAgain;
            quitButton.Clicked += Quit;
        }

        void OnDisable()
        {
            skip.Skipped -= OnSkipped;
            playAgainButton.Clicked -= PlayAgain;
            quitButton.Clicked -= Quit;
        }

        void Start()
        {
            SeenBefore = GameSession.HasFlag(SeenFlag);
            menus.SetAvailable(false);
            hud.ShowCounter(false);
            hud.gameObject.SetActive(false);
            minimap.SetActive(false);
            sebastian.gameObject.SetActive(false);
            sebastian.SetLookTarget(head);
            kayak.SetFrozen(true); // pulled up on the shore
            creditsPanel.SetActive(false);
            foreach (var s in stands) s.Interactable = false;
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

            // 4. Sebastian lands on the bow one last time.
            sebastian.gameObject.SetActive(true);
            sebastian.Cry();
            yield return sebastian.MoveTo(kayakPerch, flyInSeconds, 5f);
            Narrator?.Say("SEB_FEAST_01");
            yield return WaitForNarrator();

            // 5. Point at the stands; one line each.
            GoTo(State.Stands);
            foreach (var s in stands) s.Interactable = true;
            for (float t = 0f; t < standsSeconds && VisitedCount < stands.Length; t += Time.deltaTime)
                yield return null;
            yield return WaitForNarrator();
            foreach (var s in stands) s.Interactable = false;

            // 6. The kind lines, in his own way.
            GoTo(State.Kind);
            for (int i = 6; i <= 9; i++) Narrator?.Say($"SEB_FEAST_{i:00}");
            yield return WaitForNarrator();

            // The lake wakes: warm wind everywhere, flags flutter, people cheer, the treasures shine wet.
            GoTo(State.Lario);
            foreach (var f in flags) f.SetWind(1f);
            foreach (var p in people) p.Cheer(larioSeconds * 0.6f);
            foreach (var s in stands) s.SetShine(true);
            if (sparkle != null) sparkle.Play();
            var wind = StartCoroutine(lario.Play(larioStrength, larioSeconds, sweep: true));
            yield return new WaitForSeconds(larioSeconds * 0.5f);
            for (int i = 10; i <= 12; i++) Narrator?.Say($"SEB_FEAST_{i}");
            yield return wind;
            yield return WaitForNarrator();
            SettleBreeze();

            // 7–8. He flies off, the logo comes back with "Thanks for playing", credits, Play again / Quit.
            yield return ShowCredits(fly: true);
        }

        void SettleBreeze()
        {
            foreach (var f in flags) f.SetWind(afterBreeze);
            foreach (var s in stands) s.SetShine(false);
            if (sparkle != null) sparkle.Stop();
        }

        IEnumerator ShowCredits(bool fly)
        {
            GoTo(State.Credits);
            skip.SetArmed(false);
            GameSession.MarkFlag(SeenFlag);
            foreach (var s in stands) s.Interactable = true; // still fun to point at
            if (fly && sebastian.gameObject.activeSelf) StartCoroutine(FlyOff());
            else sebastian.gameObject.SetActive(false);
            StartCoroutine(logo.Rise(head.position, head.forward));
            if (fly) yield return new WaitForSeconds(creditsAfterSeconds);
            creditsPanel.SetActive(true);
        }

        IEnumerator FlyOff()
        {
            sebastian.Cry();
            yield return sebastian.MoveTo(flyAway, 5f, 10f);
            sebastian.gameObject.SetActive(false);
        }

        // Hold B (only after the first viewing): straight to the credits.
        void OnSkipped()
        {
            if (Current == State.Credits || Current == State.None) return;
            StopAllCoroutines();
            Narrator?.StopAll();
            lario.Stop();
            SettleBreeze();
            sebastian.gameObject.SetActive(false);
            StartCoroutine(fader.FadeIn()); // in case the skip came during the first fade
            StartCoroutine(ShowCredits(fly: false));
        }

        /// <summary>"Play again": back to the lake map, every level open.</summary>
        public void PlayAgain()
        {
            if (Current != State.Credits) return;
            creditsPanel.SetActive(false);
            minimap.SetActive(true);
            menus.SetAvailable(true);
            menus.OpenMap();
        }

        public void Quit()
        {
            if (Current != State.Credits) return;
            QuitRequested = true;
            GameManager.Instance?.SaveNow();
#if UNITY_EDITOR
            Debug.Log("[FeastFinale] Quit (ignored in the editor).");
#else
            Application.Quit();
#endif
        }

        IEnumerator WaitForNarrator()
        {
            var n = Narrator;
            while (n != null && (n.IsSpeaking || n.QueuedCount > 0)) yield return null;
        }
    }
}

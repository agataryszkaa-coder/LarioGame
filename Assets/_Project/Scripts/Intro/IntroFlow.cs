using System.Collections;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.UI;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// The first scene of the game (GDD "Scene 0 and 1" + "Scene 2"):
    ///
    ///   Language → LookAround → Intro (logo, Sebastian lands, mission, Lario hint) → Tutorial → Free
    ///
    /// Free = the practice area: paddle, collect (no coins after the first 5 items), open the
    /// Characters screen or the Lake map. Returning players (tutorial done) go from Language straight to Free.
    /// Intro and tutorial can be skipped by holding B.
    /// </summary>
    public class IntroFlow : MonoBehaviour
    {
        public enum State
        {
            None,
            Language,
            LookAround,
            Intro,
            Tutorial,
            Free,
        }

        public const string TutorialDoneFlag = "TUTORIAL_DONE";

        [Header("Kayak (instance in this scene)")]
        [SerializeField] KayakMover kayak;
        [SerializeField] ScreenFader fader;
        [SerializeField] LevelHud hud;
        [SerializeField] GameObject minimap;
        [SerializeField] KayakMenus menus;
        [SerializeField] Transform head;
        [SerializeField] LarioEffect lario;
        [Tooltip("Where Sebastian lands on the kayak.")]
        [SerializeField] Transform kayakPerch;

        [Header("Scene")]
        [SerializeField] LanguagePanel languagePanel;
        [SerializeField] LogoRiser logo;
        [SerializeField] SeagullActor sebastian;
        [Tooltip("The San Nicolò statue in the water beside the kayak.")]
        [SerializeField] Transform statuePerch;
        [SerializeField] Tutorial tutorial;
        [SerializeField] PracticeArea practice;
        [SerializeField] SkipHold skip;
        [Tooltip("A few pieces of trash far away (mood only, not pickable). Hidden when the tutorial starts.")]
        [SerializeField] GameObject farTrash;

        [Header("Look around first (Scene 1, point 1)")]
        [SerializeField, Min(0f)] float lookAroundSeconds = 5f;
        [Tooltip("How far the head must turn in total (degrees) to count as 'looked around'.")]
        [SerializeField, Min(0f)] float lookAroundDegrees = 60f;
        [Tooltip("Go on anyway after this long, for players who keep still.")]
        [SerializeField, Min(0f)] float lookAroundMaxSeconds = 12f;

        [Header("Timing")]
        [SerializeField, Min(0f)] float gullAfterLogoSeconds = 3f;
        [SerializeField, Min(0.1f)] float flyInSeconds = 3f;
        [SerializeField, Min(0.1f)] float hopSeconds = 1f;
        [Tooltip("Silence before the Lario wind (the air goes completely still).")]
        [SerializeField, Min(0f)] float stillnessSeconds = 1.5f;

        [Header("Lario hint (first time: soft and short)")]
        [SerializeField, Range(0f, 1f)] float larioStrength = 0.2f;
        [SerializeField, Min(0.5f)] float larioSeconds = 2.5f;

        [Header("Practice")]
        [SerializeField, Min(0)] int practiceItems = 4;

        Coroutine routine;
        Coroutine logoRoutine;

        public State Current { get; private set; } = State.None;
        public bool ReturningPlayer { get; private set; }
        public Tutorial Tutorial => tutorial;
        public LanguagePanel LanguagePanel => languagePanel;
        public SkipHold Skip => skip;

        public event System.Action<State> StateChanged;

        Narrator Narrator => Narrator.Instance;

        void OnEnable()
        {
            languagePanel.Chosen += OnLanguageChosen;
            skip.Skipped += OnSkipped;
        }

        void OnDisable()
        {
            languagePanel.Chosen -= OnLanguageChosen;
            skip.Skipped -= OnSkipped;
        }

        void Start()
        {
            ReturningPlayer = GameSession.HasFlag(TutorialDoneFlag);
            menus.SetAvailable(false);
            hud.ShowCounter(false);
            hud.gameObject.SetActive(false);
            minimap.SetActive(false);
            sebastian.gameObject.SetActive(false);
            sebastian.SetLookTarget(head);
            kayak.SetFrozen(true); // the lake is still, the player just sits and looks
            GoTo(State.Language);
        }

        // ------------------------------------------------------------------ state machine

        void GoTo(State next)
        {
            if (routine != null) StopCoroutine(routine);
            Current = next;
            StateChanged?.Invoke(next);
            routine = StartCoroutine(RoutineFor(next));
        }

        IEnumerator RoutineFor(State state) => state switch
        {
            State.Language => ChooseLanguage(),
            State.LookAround => LookAround(),
            State.Intro => Intro(),
            State.Tutorial => RunTutorial(),
            State.Free => OpenPractice(),
            _ => null,
        };

        // Scene 0: fade in, two big language buttons, the narrator says both languages.
        IEnumerator ChooseLanguage()
        {
            fader.SetBlack();
            yield return fader.FadeIn();
            languagePanel.Show();
            Narrator?.Say("NAR_LANG_01");
            // OnLanguageChosen moves on.
        }

        void OnLanguageChosen(Language _)
        {
            if (Current != State.Language) return;
            Narrator?.StopAll();
            GoTo(ReturningPlayer ? State.Free : State.LookAround);
        }

        // Scene 1, point 1: nothing happens until the player has looked around for about 5 seconds.
        IEnumerator LookAround()
        {
            skip.SetArmed(true);
            float elapsed = 0f;
            float turned = 0f;
            float lastYaw = head.eulerAngles.y;
            while (elapsed < lookAroundMaxSeconds && (elapsed < lookAroundSeconds || turned < lookAroundDegrees))
            {
                yield return null;
                elapsed += Time.deltaTime;
                float yaw = head.eulerAngles.y;
                turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw));
                lastYaw = yaw;
            }
            GoTo(State.Intro);
        }

        // Scene 1, points 2–5: logo, gull cry, Sebastian lands, mission, the Lario hint, the statue.
        IEnumerator Intro()
        {
            logoRoutine = StartCoroutine(logo.Rise(head.position, head.forward));
            yield return new WaitForSeconds(gullAfterLogoSeconds);

            sebastian.Cry();
            yield return sebastian.MoveTo(kayakPerch, flyInSeconds, 6f);

            for (int i = 1; i <= 5; i++) Narrator?.Say($"SEB_INTRO_0{i}");
            yield return WaitForNarrator();

            // The Lario hint: the air goes still, then the lake breathes once.
            yield return new WaitForSeconds(stillnessSeconds);
            yield return lario.Play(larioStrength, larioSeconds);
            yield return sebastian.Ruffle();

            Narrator?.Say("SEB_INTRO_06");
            Narrator?.Say("SEB_INTRO_07");
            yield return WaitForNarrator();

            yield return sebastian.MoveTo(statuePerch, hopSeconds, 1.5f);
            GoTo(State.Tutorial);
        }

        // Scene 2: the 7 steps.
        IEnumerator RunTutorial()
        {
            if (farTrash != null) farTrash.SetActive(false);
            kayak.SetFrozen(false);
            yield return tutorial.Run();
            GoTo(State.Free);
        }

        // Free practice + menus. Also where skipping and returning players land.
        IEnumerator OpenPractice()
        {
            skip.SetArmed(false);
            GameSession.MarkFlag(TutorialDoneFlag);
            if (farTrash != null) farTrash.SetActive(false);
            if (logoRoutine != null) StopCoroutine(logoRoutine);
            logo.ShowRisen(head.position, head.forward);
            if (sebastian.Perch != statuePerch) sebastian.SitOn(statuePerch);

            kayak.SetFrozen(false);
            hud.gameObject.SetActive(true);
            minimap.SetActive(true);
            menus.SetAvailable(true);

            // Top up the practice trash (returning players, or a skip before step 6).
            for (int i = Trash.TrashItem.Floating.Count; i < practiceItems; i++)
                practice.SpawnAround(practice.RandomType(), -70f + 140f * i / Mathf.Max(1, practiceItems - 1));
            practice.SetRespawn(true);

            if (tutorial.IsDone) yield break; // step 7 already said where to go
            if (!FirstLevelFinished()) Narrator?.Say("SEB_TUT_08");
        }

        // Hold B: jump to the end of the tutorial.
        void OnSkipped()
        {
            if (Current != State.LookAround && Current != State.Intro && Current != State.Tutorial) return;
            Narrator?.StopAll();
            Narrator?.ClearInstruction();
            tutorial.Abort();
            GoTo(State.Free); // stops the running coroutine (and the effect or flight inside it)
            lario.Stop();
        }

        static bool FirstLevelFinished()
        {
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            return config != null && config.levels.Length > 0 && config.levels[0] != null
                   && GameSession.IsFinished(config.levels[0].id);
        }

        IEnumerator WaitForNarrator()
        {
            var n = Narrator;
            while (n != null && (n.IsSpeaking || n.QueuedCount > 0)) yield return null;
        }
    }
}

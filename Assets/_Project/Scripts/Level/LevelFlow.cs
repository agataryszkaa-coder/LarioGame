using System.Collections;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.Sorting;
using CleanWaters.Trash;
using CleanWaters.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanWaters.Level
{
    /// <summary>
    /// The spine of a level (GDD "How every level runs"). One state at a time:
    ///
    ///   Arrival → Collect → GoToDock → Sorting → Outcome → Treasure (if won) → Recap → (Retry / Continue)
    ///
    /// Each state is one coroutine that reads top to bottom like the GDD text ("cutscenes driven by code").
    /// Entering a state = starting its coroutine. Leaving = <see cref="ExitState"/> cleans up.
    /// </summary>
    public class LevelFlow : MonoBehaviour
    {
        public enum State
        {
            None,
            Arrival,
            Collect,
            GoToDock,
            Sorting,
            Outcome,
            Treasure,
            Recap,
            Done,
        }

        [SerializeField] LevelData level;

        [Header("Kayak (instance in this scene)")]
        [SerializeField] KayakMover kayak;
        [SerializeField] PaddleController paddle;
        [SerializeField] KayakCargo cargo;
        [SerializeField] LevelHud hud;
        [SerializeField] RecapBoard recap;
        [SerializeField] ScreenFader fader;
        [Tooltip("Characters + Lake map buttons: hidden while the level runs, shown at the end.")]
        [SerializeField] KayakMenus menus;
        [Tooltip("The lake breathes: ripple ring + wind + soft vibration (on the kayak).")]
        [SerializeField] LarioEffect lario;

        [Header("Level scene")]
        [SerializeField] SortingStation station;
        [SerializeField] TreasureRiser treasure;

        public State Current { get; private set; } = State.None;
        public LevelData Level => level;
        public int Total { get; private set; }
        public int Target { get; private set; }
        public int Collected { get; private set; }
        public float TimeLeft { get; private set; }
        public LevelResult Result { get; private set; }

        public event System.Action<State> StateChanged;
        /// <summary>The result is known (Phase 7 changes the lake's look from this).</summary>
        public event System.Action<LevelResult> OutcomeDecided;

        Coroutine routine;
        int coinsAtStart;
        int summaryYears;
        bool summaryYearsIsMinimum;
        bool midSaid;
        bool minuteSaid;
        bool finishRequested;
        bool treasureFoundBefore;

        Narrator Narrator => Narrator.Instance;

        void OnEnable()
        {
            TrashEvents.OnTrashCollected += OnTrashCollected;
            hud.DoneButton.Clicked += FinishCollecting;
            recap.RetryButton.Clicked += Retry;
            recap.ContinueButton.Clicked += Continue;
        }

        void OnDisable()
        {
            TrashEvents.OnTrashCollected -= OnTrashCollected;
            hud.DoneButton.Clicked -= FinishCollecting;
            recap.RetryButton.Clicked -= Retry;
            recap.ContinueButton.Clicked -= Continue;
        }

        void Start()
        {
            Total = TrashItem.Floating.Count;
            Target = GameSession.GetRetryTarget(level.id, Total);
            coinsAtStart = GameSession.Coins;
            treasureFoundBefore = GameSession.HasTreasure(level.id);
            TimeLeft = level.timeLimit;
            var music = kayak.GetComponentInChildren<MusicPlayer>();
            if (music != null) music.Play(level.music); // a soft loop per level (D adds the clips)
            hud.SetTotal(Total);
            if (menus != null && !menus.UsableDuringLevels) menus.SetAvailable(false);
            GoTo(State.Arrival);
        }

        // ------------------------------------------------------------------ public actions

        /// <summary>"Done" button: the player wants to stop collecting early.</summary>
        public void FinishCollecting()
        {
            if (Current == State.Collect) finishRequested = true;
        }

        /// <summary>Try the level again. Coins already earned are kept (GDD).</summary>
        public void Retry()
        {
            if (Current != State.Recap && Current != State.Done) return;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>"Continue" (won) or "Map" (not won): both open the lake map, where the next level waits.</summary>
        public void Continue()
        {
            if (Current != State.Recap && Current != State.Done) return;
            if (StorySceneAfterWin() is string story)
            {
                StartCoroutine(LoadStory(story));
                return;
            }
            if (menus != null) menus.OpenMap();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>The interlude / feast to play now, or null (not won, none, or already seen when "once").</summary>
        public string StorySceneAfterWin()
        {
            if (!Result.Won || string.IsNullOrEmpty(level.afterWinScene)) return null;
            if (level.afterWinOnce && GameSession.HasFlag(GameSession.SeenFlag(level.afterWinScene))) return null;
            return level.afterWinScene;
        }

        IEnumerator LoadStory(string sceneName)
        {
            Narrator?.StopAll();
            yield return fader.FadeOut();
            if (GameManager.Instance != null) GameManager.Instance.LoadScene(sceneName);
        }

        // ------------------------------------------------------------------ state machine

        void GoTo(State next)
        {
            if (routine != null) StopCoroutine(routine);
            ExitState(Current);
            Current = next;
            StateChanged?.Invoke(next);
            routine = StartCoroutine(RoutineFor(next));
        }

        IEnumerator RoutineFor(State state) => state switch
        {
            State.Arrival => Arrival(),
            State.Collect => Collect(),
            State.GoToDock => GoToDock(),
            State.Sorting => Sorting(),
            State.Outcome => DecideOutcome(),
            State.Treasure => ShowTreasure(),
            State.Recap => ShowRecap(),
            State.Done => BetweenLevels(),
            _ => Nothing(),
        };

        void ExitState(State state)
        {
            switch (state)
            {
                case State.Collect:
                    hud.ShowDoneButton(false);
                    break;
                case State.Sorting:
                    Narrator?.ClearInstruction();
                    break;
            }
        }

        // 1. Arrival: fade in, Sebastian introduces the place and the goal.
        IEnumerator Arrival()
        {
            fader.SetBlack();
            yield return fader.FadeIn();
            hud.SetTime(TimeLeft, level.timeLimit);
            hud.ShowTime(true);

            foreach (var id in level.startLines) Say(id);
            if (Target < Total) Narrator?.Say("SEB_FAIL_TARGET_01", Target);
            yield return WaitForNarrator();

            GoTo(State.Collect);
        }

        // 2. Collect: timer runs; ends when time is up, everything is collected, or "Done" is pressed.
        IEnumerator Collect()
        {
            hud.ShowDoneButton(true);
            finishRequested = false;

            while (true)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                hud.SetTime(TimeLeft, level.timeLimit);

                if (!minuteSaid && TimeLeft <= 60f && TimeLeft > 0f)
                {
                    minuteSaid = true;
                    Say(level.oneMinuteLine);
                }

                if (Collected >= Total)
                {
                    int bonus = Mathf.FloorToInt(TimeLeft / 30f) * level.timeBonusCoinsPer30s;
                    GameSession.AddCoins(bonus);
                    Narrator?.Say("SEB_ALLDONE_01");
                    break;
                }
                if (TimeLeft <= 0f)
                {
                    Narrator?.Say("SEB_TIMEUP_01");
                    break;
                }
                if (finishRequested)
                {
                    Narrator?.Say("SEB_GOTODOCK_01");
                    break;
                }
                yield return null;
            }

            hud.ShowDoneButton(false);
            yield return WaitForNarrator();
            GoTo(State.GoToDock);
        }

        // 3. Fade to black, move the kayak to the dock, fade in. Never move the view in sight.
        IEnumerator GoToDock()
        {
            paddle.enabled = false; // grips are for grabbing at the dock
            SetTrashPicking(false); // collecting is over
            yield return fader.FadeOut();
            kayak.SetFrozen(true);
            kayak.TeleportTo(station.Berth.position, station.Berth.rotation);
            yield return null; // let the hands/camera catch up while black
            yield return fader.FadeIn();
            GoTo(State.Sorting);
        }

        // 4. Sorting: one item at a time until the kayak is empty.
        IEnumerator Sorting()
        {
            RememberSummaryYears();
            if (cargo.Count > 0)
            {
                Narrator?.SayInstruction("SEB_SORT_INTRO_01", "SEB_SORT_INTRO_01_REPEAT");
                station.Begin(cargo);
                while (!station.IsFinished) yield return null;
                Narrator?.ClearInstruction();
                yield return WaitForNarrator();
            }
            GoTo(State.Outcome);
        }

        // 5. Outcome: the rule from OutcomeCalculator.
        IEnumerator DecideOutcome()
        {
            int firstTry = station.FirstTryCorrect;
            var outcome = OutcomeCalculator.Evaluate(Collected, Target, firstTry);
            Result = new LevelResult(Collected, Total, Target, firstTry,
                OutcomeCalculator.CollectScore(Collected, Target), OutcomeCalculator.SortScore(Collected, firstTry),
                outcome, GameSession.Coins - coinsAtStart, summaryYears, summaryYearsIsMinimum);

            if (Result.Won) GameSession.ResetRetryTarget(level.id);
            else GameSession.SetRetryTarget(level.id, OutcomeCalculator.LowerTarget(Target, Total));
            GameSession.RecordResult(level.id, Result); // finished, treasure, best score (saved)

            OutcomeDecided?.Invoke(Result);
            yield return null;
            GoTo(Result.Won ? State.Treasure : State.Recap);
        }

        // 6. Treasure (won only): the lake gives something back, then a small Lario moment.
        IEnumerator ShowTreasure()
        {
            // Replays: the treasure already floats there, so no second "look what the lake gives back".
            if (!treasureFoundBefore)
            {
                var lines = level.treasureLines;
                if (lines.Length > 0) Say(lines[0]);
                yield return WaitForNarrator();

                if (treasure != null) yield return treasure.Rise();

                for (int i = 1; i < lines.Length; i++) Say(lines[i]);
                yield return WaitForNarrator();
            }

            // Lario echo: the same effect as in the intro, a little stronger each level.
            if (lario != null) yield return lario.Play(level.larioHapticStrength, level.larioSeconds, level.larioSweep);
            Say(level.larioLine);
            Say(level.larioFollowUpLine);
            yield return WaitForNarrator();

            GoTo(State.Recap);
        }

        // 7. Recap: board + Sebastian's comment, then wait for a button.
        IEnumerator ShowRecap()
        {
            recap.Show(Result);

            if (Result.SummaryYears > 0)
                Narrator?.Say("SEB_SUMMARY_01", RecapBoard.FormatYears(Result.SummaryYears, Result.SummaryYearsIsMinimum));

            if (Result.Won)
            {
                foreach (var id in level.successLines) Say(id);
            }
            else
            {
                Narrator?.Say("SEB_FAIL_01");
                Say(level.failHintLine);
                Narrator?.Say("SEB_FAIL_TARGET_01", GameSession.GetRetryTarget(level.id, Total));
            }

            yield return WaitForNarrator();
            GoTo(State.Done); // buttons stay active until pressed
        }

        // 8. Between levels: recap stays, Characters + Lake map buttons appear on the bow.
        IEnumerator BetweenLevels()
        {
            if (menus != null) menus.SetAvailable(true);
            yield break;
        }

        IEnumerator Nothing()
        {
            yield break;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Say a level line if the level has one (not every level has every line).</summary>
        void Say(string lineId)
        {
            if (!string.IsNullOrEmpty(lineId)) Narrator?.Say(lineId);
        }

        void SetTrashPicking(bool allowed)
        {
            foreach (var pointer in kayak.GetComponentsInChildren<HandPointer>(true))
                pointer.AllowTrash = allowed;
        }

        void OnTrashCollected(TrashItem item)
        {
            if (Current != State.Collect && Current != State.Arrival) return;
            Collected++;
            if (!midSaid && Collected * 2 >= Total && Collected < Total)
            {
                midSaid = true;
                Say(level.midLine);
            }
        }

        /// <summary>The board shows the LONGEST break-down time among collected items, never a sum (GDD).</summary>
        void RememberSummaryYears()
        {
            summaryYears = 0;
            summaryYearsIsMinimum = false;
            foreach (var item in cargo.Items)
            {
                var t = item.Type;
                if (t == null || !t.countsForSummary || t.yearsForSummary <= summaryYears) continue;
                summaryYears = t.yearsForSummary;
                summaryYearsIsMinimum = t.yearsIsMinimum;
            }
        }

        IEnumerator WaitForNarrator()
        {
            var n = Narrator;
            if (n == null) yield break;
            while (n != null && (n.IsSpeaking || n.QueuedCount > 0)) yield return null;
        }
    }
}

using System.Collections;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.Trash;
using CleanWaters.UI;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// GDD Scene 2: the tutorial teaches paddling and pickup in 7 short steps.
    /// Each step = show the goal, say one line, wait for the condition, next.
    /// Nothing is ever failed: if the player does nothing for 20 s, the narrator repeats the
    /// instruction (shorter when there is a short form). The flow can stop it at any time (skip).
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        [Header("Kayak (instance in this scene)")]
        [SerializeField] KayakMover kayak;
        [SerializeField] LevelHud hud;
        [Tooltip("The round mini-map on the bow: appears in step 6.")]
        [SerializeField] GameObject minimap;
        [SerializeField] KayakMenus menus;
        [SerializeField] ControllerHints hints;
        [Tooltip("Optional: dimmed hint screens with button animations (after the first line, and before the first trash).")]
        [SerializeField] TutorialHintScreen hintScreen;

        [Header("Tutorial things")]
        [SerializeField] WaterCircle circle;
        [SerializeField] PracticeArea practice;
        [Tooltip("Step 4: the first piece of trash (a plastic bottle).")]
        [SerializeField] TrashType firstTrash;
        [Tooltip("Step 6: four more items (2 bottles, 2 bags).")]
        [SerializeField] TrashType[] moreTrash;

        [Header("Circle path")]
        [Tooltip("Steps 1-3: where each circle appears on the water. Move these points in the Scene view. An empty slot uses the distance and angle below, measured from the kayak.")]
        [SerializeField] Transform[] circleSpots;

        [Header("Distances (m) and angles")]
        [SerializeField, Min(3f)] float forwardCircleDistance = 10f;
        [SerializeField, Min(3f)] float turnCircleDistance = 9f;
        [SerializeField, Range(20f, 90f)] float turnAngle = 55f;
        [Tooltip("Step 4: the bottle floats this far ahead (autofocus starts at about 4 m).")]
        [SerializeField, Min(1f)] float firstTrashDistance = 5f;
        [SerializeField, Min(2f)] float moreTrashDistance = 9f;

        [Header("Hand-placed trash (used when set)")]
        [Tooltip("Step 4: a trash item you placed in the scene (e.g. a Trash_PlasticBottle prefab). Hidden until step 4, then it appears where you put it.")]
        [SerializeField] TrashItem placedFirstTrash;
        [Tooltip("Step 6: an empty object holding the trash items you placed for this step. Hidden until step 6, then they all appear where you put them.")]
        [SerializeField] GameObject placedMoreTrash;

        [Header("Trash spots (world positions) - only when nothing is placed by hand")]
        [Tooltip("On: steps 4 and 6 put the trash at the spots below instead of around the kayak (keeps it off the mountains). Select Tutorial to see the spots as yellow balls in the Scene view.")]
        [SerializeField] bool useTrashSpots = true;
        [Tooltip("Step 4: the first bottle. Y is ignored (it floats on the water).")]
        [SerializeField] Vector3 firstTrashSpot = new Vector3(-44.3f, 0f, -28.4f);
        [Tooltip("Step 6: one spot per item in More Trash, in the same order. Missing spots fall back to around the kayak.")]
        [SerializeField] Vector3[] moreTrashSpots =
        {
            new Vector3(-46.5f, 0f, -32.6f),
            new Vector3(-51.6f, 0f, -29.7f),
            new Vector3(-52.0f, 0f, -35.1f),
            new Vector3(-56.6f, 0f, -33.2f),
        };

        delegate IEnumerator StepRoutine();

        struct Step
        {
            public string name;
            public StepRoutine run;
        }

        Step[] steps;
        TrashItem bottle;

        public const int StepCount = 7;
        /// <summary>0-based index of the running step, -1 before the start.</summary>
        public int StepIndex { get; private set; } = -1;
        public string StepName => StepIndex >= 0 && StepIndex < steps.Length ? steps[StepIndex].name : "";
        public bool IsRunning { get; private set; }
        public bool IsDone { get; private set; }
        public WaterCircle Circle => circle;
        public TrashItem FirstBottle => bottle;

        public event System.Action<int> StepStarted;

        Narrator Narrator => Narrator.Instance;

        void Awake()
        {
            steps = new[]
            {
                new Step { name = "Paddle forward", run = PaddleForward },
                new Step { name = "Turn right", run = TurnRight },
                new Step { name = "Turn left", run = TurnLeft },
                new Step { name = "First trash", run = FirstTrash },
                new Step { name = "Card and first coins", run = FirstCoins },
                new Step { name = "More trash and the mini-map", run = MoreTrashAndMap },
                new Step { name = "Menu buttons", run = MenuButtons },
            };
            circle.Hide();
            // Hand-placed trash stays hidden (and is not counted as floating) until its step.
            if (placedFirstTrash != null) placedFirstTrash.gameObject.SetActive(false);
            if (placedMoreTrash != null) placedMoreTrash.SetActive(false);
        }

        /// <summary>Show hand-placed trash where it was put, and remember those spots for practice respawns.</summary>
        void Reveal(GameObject go)
        {
            go.SetActive(true);
            foreach (var item in go.GetComponentsInChildren<TrashItem>())
                practice.AddRespawnSpot(item.transform.position);
        }

        /// <summary>Run all steps in order.</summary>
        public IEnumerator Run()
        {
            IsRunning = true;
            for (int i = 0; i < steps.Length; i++)
            {
                StepIndex = i;
                StepStarted?.Invoke(i);
                yield return steps[i].run();
            }
            IsRunning = false;
            IsDone = true;
        }

        /// <summary>Stop where it is and tidy up (skip). The caller stops the coroutine.</summary>
        public void Abort()
        {
            IsRunning = false;
            circle.Hide();
            hints.Show(ControllerHints.Button.None);
            Narrator?.ClearInstruction();
            if (hintScreen != null) hintScreen.Close();
        }

        // ------------------------------------------------------------------ steps

        // Step 1: a glowing circle 10 m ahead. Hold grip on both hands and paddle.
        IEnumerator PaddleForward()
        {
            hints.Show(ControllerHints.Button.Grip);
            yield return ReachCircle(0, 0f, forwardCircleDistance, "SEB_TUT_01", "SEB_TUT_01_REPEAT", showPaddleHints: true);
            hints.Show(ControllerHints.Button.None);
        }

        // Step 2 and 3: a circle to the right, then one to the left.
        IEnumerator TurnRight() => ReachCircle(1, turnAngle, turnCircleDistance, "SEB_TUT_02", null);

        IEnumerator TurnLeft() => ReachCircle(2, -turnAngle, turnCircleDistance, "SEB_TUT_03", null);

        // Step 4: a bottle floats near the kayak. Let go of the grip, point, trigger.
        IEnumerator FirstTrash()
        {
            hud.gameObject.SetActive(true); // coins appear with the first trash
            if (placedFirstTrash != null)
            {
                Reveal(placedFirstTrash.gameObject);
                bottle = placedFirstTrash;
            }
            else
                bottle = useTrashSpots
                    ? practice.SpawnAt(firstTrash, firstTrashSpot)
                    : practice.SpawnAround(firstTrash, 0f, firstTrashDistance);
            if (bottle != null) bottle.StillOnWater = true; // the big tutorial bottle: no bobbing
            Narrator?.Say("SEB_TUT_04");
            Narrator?.SayInstruction("SEB_TUT_05");
            hints.Show(ControllerHints.Button.Trigger);
            if (hintScreen != null)
            {
                yield return WaitForNarrator(); // Sebastian finishes, then the trigger hint
                if (bottle != null && bottle.CurrentState == TrashItem.State.Floating)
                    yield return hintScreen.PlayPickup();
            }
            while (bottle != null && bottle.CurrentState == TrashItem.State.Floating) yield return null;
            hints.Show(ControllerHints.Button.None);
            Narrator?.ClearInstruction();
        }

        // Step 5: the trash card is read aloud (TrashCardPresenter), +50 coins fly to the counter.
        IEnumerator FirstCoins()
        {
            yield return null; // the card queues its line in the same frame the item lands: Sebastian talks after it
            if (practice.LastCoins == Core.GameSession.PracticeFirstItemCoins)
                Narrator?.Say("SEB_TUT_06");
            yield return WaitForNarrator();
        }

        // Step 6: four more items appear around the kayak, and the round mini-map on the bow.
        IEnumerator MoreTrashAndMap()
        {
            float[] angles = { -70f, -25f, 25f, 70f };
            if (placedMoreTrash != null) Reveal(placedMoreTrash);
            else for (int i = 0; i < moreTrash.Length; i++)
            {
                if (useTrashSpots && moreTrashSpots != null && i < moreTrashSpots.Length)
                    practice.SpawnAt(moreTrash[i], moreTrashSpots[i]);
                else
                    practice.SpawnAround(moreTrash[i], angles[i % angles.Length], moreTrashDistance + i % 2 * 3f);
            }
            minimap.SetActive(true);
            Narrator?.Say("SEB_TUT_07");
            yield return WaitForNarrator();
            // GDD: collecting them is optional, the player can go straight to the menu.
        }

        // Step 7: Characters + Lake map buttons appear next to the mini-map.
        IEnumerator MenuButtons()
        {
            menus.SetAvailable(true);
            Narrator?.Say("SEB_TUT_08");
            yield return WaitForNarrator();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// Show the circle at its spot and wait until the kayak is inside. Without a spot it appears
        /// at an angle from the kayak's nose.
        /// </summary>
        IEnumerator ReachCircle(int spot, float angleFromBow, float distance, string lineId, string repeatId, bool showPaddleHints = false)
        {
            var dir = Quaternion.Euler(0f, kayak.transform.eulerAngles.y + angleFromBow, 0f) * Vector3.forward;
            bool hasSpot = circleSpots != null && spot < circleSpots.Length && circleSpots[spot] != null;
            circle.ShowAt(hasSpot ? circleSpots[spot].position : kayak.transform.position + dir * distance);
            Narrator?.SayInstruction(lineId, repeatId);
            if (showPaddleHints && hintScreen != null)
            {
                yield return WaitForNarrator(); // Sebastian finishes the line, then the hint screens
                yield return hintScreen.PlayPaddle();
            }
            while (!circle.Contains(kayak.transform.position)) yield return null;
            circle.Hide();
            Narrator?.ClearInstruction();
        }

        // Scene view only: the kayak's route through the circles.
        void OnDrawGizmos()
        {
            if (circleSpots == null || circle == null || kayak == null) return;
            Gizmos.color = Color.cyan;
            Vector3 from = kayak.transform.position;
            foreach (var spot in circleSpots)
            {
                if (spot == null) continue;
                Gizmos.DrawLine(from, spot.position);
                Gizmos.DrawWireSphere(spot.position, circle.Radius);
                from = spot.position;
            }
        }

        // Scene view, Tutorial selected: the trash spots (big ball = first bottle).
        void OnDrawGizmosSelected()
        {
            if (!useTrashSpots || placedFirstTrash != null || placedMoreTrash != null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(new Vector3(firstTrashSpot.x, 0.3f, firstTrashSpot.z), 0.8f);
            if (moreTrashSpots == null) return;
            foreach (var p in moreTrashSpots)
                Gizmos.DrawSphere(new Vector3(p.x, 0.3f, p.z), 0.5f);
        }

        IEnumerator WaitForNarrator()
        {
            var n = Narrator;
            while (n != null && (n.IsSpeaking || n.QueuedCount > 0)) yield return null;
        }
    }
}

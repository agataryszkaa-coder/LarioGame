using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanWaters.Intro
{
    /// <summary>
    /// "Skippable with the B button" (GDD Scene 2). A short press of B already repeats Sebastian's
    /// instruction (GDD design rule), so skipping needs a HOLD: keep B pressed for
    /// <see cref="holdSeconds"/>. A small bar on the deck fills while you hold.
    /// Desk test: hold F7.
    /// </summary>
    public class SkipHold : MonoBehaviour
    {
        [SerializeField] InputAction skipButton = new InputAction("Skip", InputActionType.Button);
        [SerializeField, Min(0.2f)] float holdSeconds = 1.5f;

        [Header("Hint on the deck")]
        [SerializeField] GameObject hint;
        [Tooltip("Fill bar: anchor max X = progress.")]
        [SerializeField] RectTransform fill;

        static readonly string[] DefaultBindings =
        {
            "<XRController>{RightHand}/secondaryButton", // B
            "<Keyboard>/f7",
        };

        float heldFor;

        /// <summary>Skipping is possible right now (intro and tutorial only).</summary>
        public bool Armed { get; private set; }
        public float Progress => Mathf.Clamp01(heldFor / holdSeconds);

        public event System.Action Skipped;

        void Awake()
        {
            if (skipButton.bindings.Count == 0)
                foreach (var path in DefaultBindings)
                    skipButton.AddBinding(path);
            SetArmed(false);
        }

        void OnEnable() => skipButton.Enable();

        void OnDisable() => skipButton.Disable();

        public void SetArmed(bool armed)
        {
            Armed = armed;
            heldFor = 0f;
            if (hint != null) hint.SetActive(armed);
            SetFill(0f);
        }

        void Update()
        {
            if (!Armed) return;
            if (skipButton.IsPressed() && !Core.GamePause.IsPaused)
            {
                heldFor += Time.unscaledDeltaTime;
                if (heldFor >= holdSeconds) Skip();
            }
            else
            {
                heldFor = 0f;
            }
            SetFill(Progress);
        }

        /// <summary>Skip now (also used by tests).</summary>
        public void Skip()
        {
            if (!Armed) return;
            SetArmed(false);
            Skipped?.Invoke();
        }

        void SetFill(float value)
        {
            if (fill != null) fill.anchorMax = new Vector2(value, fill.anchorMax.y);
        }
    }
}

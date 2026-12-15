using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// "A hand icon on the controller shows which button to hold" (GDD Step 1 and 4).
    /// Small glowing markers on both controllers, on the grip or on the trigger. They pulse.
    /// Greybox markers for now: D replaces them with real icons.
    /// </summary>
    public class ControllerHints : MonoBehaviour
    {
        public enum Button
        {
            None,
            Grip,
            Trigger,
        }

        [SerializeField] GameObject[] gripMarkers;
        [SerializeField] GameObject[] triggerMarkers;
        [SerializeField] float pulseSpeed = 5f;

        public Button Showing { get; private set; } = Button.None;

        void Awake() => Show(Button.None);

        void Update()
        {
            if (Showing == Button.None) return;
            float s = 1f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
            foreach (var m in Showing == Button.Grip ? gripMarkers : triggerMarkers)
                if (m != null) m.transform.localScale = Vector3.one * (0.025f * s);
        }

        public void Show(Button button)
        {
            Showing = button;
            SetAll(gripMarkers, button == Button.Grip);
            SetAll(triggerMarkers, button == Button.Trigger);
        }

        static void SetAll(GameObject[] markers, bool on)
        {
            if (markers == null) return;
            foreach (var m in markers)
                if (m != null) m.SetActive(on);
        }
    }
}

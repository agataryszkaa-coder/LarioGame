using CleanWaters.Core;
using CleanWaters.Dialogue;
using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>
    /// One stand of the open-air museum at the Feast (GDD Scene 4, point 5): point at it and press the trigger,
    /// Sebastian tells its story in one line and the stand lights up. The collider sits on this object (Pointable layer).
    /// </summary>
    public class FeastStand : MonoBehaviour, IPointerTarget
    {
        [SerializeField] string lineId = "SEB_FEAST_02";
        [Tooltip("Shown while pointed at.")]
        [SerializeField] GameObject hoverGlow;
        [Tooltip("Shown once visited (the stand 'lights up').")]
        [SerializeField] GameObject litGlow;
        [Tooltip("Shiny wet look during the big Lario wave.")]
        [SerializeField] GameObject shine;

        public bool Interactable { get; set; }
        public bool Visited { get; private set; }
        public string LineId => lineId;
        public bool IsPointable => Interactable && isActiveAndEnabled;

        public event System.Action<FeastStand> VisitedNow;

        void Awake()
        {
            if (hoverGlow != null) hoverGlow.SetActive(false);
            if (litGlow != null) litGlow.SetActive(false);
            if (shine != null) shine.SetActive(false);
        }

        public void OnPointerEnter(Hand hand)
        {
            if (hoverGlow != null && IsPointable) hoverGlow.SetActive(true);
        }

        public void OnPointerExit(Hand hand)
        {
            if (hoverGlow != null) hoverGlow.SetActive(false);
        }

        public void OnPointerClick(Hand hand) => Tell();

        /// <summary>Sebastian tells this stand's story (not over another line) and the stand lights up.</summary>
        public void Tell()
        {
            if (!IsPointable) return;
            var n = Narrator.Instance;
            if (n != null && (n.IsSpeaking || n.QueuedCount > 0)) return;
            n?.Say(lineId);
            if (litGlow != null) litGlow.SetActive(true);
            bool first = !Visited;
            Visited = true;
            if (first) VisitedNow?.Invoke(this);
        }

        public void SetShine(bool on)
        {
            if (shine != null) shine.SetActive(on);
        }
    }
}

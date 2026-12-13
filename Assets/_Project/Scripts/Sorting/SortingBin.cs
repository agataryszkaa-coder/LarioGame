using CleanWaters.Core;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Sorting
{
    /// <summary>
    /// One sorting station (Multileggero, Vetro, Indifferenziato, RAEE): colour + icon + word,
    /// never colour alone (GDD accessibility). Items are dropped in by hand, or by pointing
    /// at the bin and clicking the trigger.
    /// </summary>
    public class SortingBin : MonoBehaviour, IPointerTarget
    {
        [SerializeField] BinType binType;
        [SerializeField] SortingStation station;

        [Tooltip("Where items disappear into the bin (top opening).")]
        [SerializeField] Transform mouth;

        [Header("Feedback")]
        [Tooltip("Lid that flaps open on a right answer (pivot at the hinge).")]
        [SerializeField] Transform lid;
        [SerializeField] float lidOpenAngle = -70f;
        [SerializeField, Min(0.1f)] float lidFlapSeconds = 0.7f;
        [Tooltip("Turned on to glow when this is the right bin after 2 wrong tries, or when pointed at.")]
        [SerializeField] GameObject glow;
        [SerializeField] AudioSource rightSound;
        [SerializeField] AudioSource wrongSound;

        float lidTime = -1f;
        Quaternion lidClosed;
        bool hintOn;
        int pointedBy;

        public BinType Type => binType;
        public Transform Mouth => mouth;
        public bool IsHinting => hintOn;

        public bool IsPointable => station != null && station.CanDrop;

        void Awake()
        {
            if (lid != null) lidClosed = lid.localRotation;
            RefreshGlow();
        }

        void Update()
        {
            if (lidTime < 0f || lid == null) return;
            lidTime += Time.deltaTime;
            float k = Mathf.Clamp01(lidTime / lidFlapSeconds);
            float angle = Mathf.Sin(k * Mathf.PI) * lidOpenAngle; // open then close
            lid.localRotation = lidClosed * Quaternion.Euler(angle, 0f, 0f);
            if (k >= 1f) lidTime = -1f;
        }

        public void PlayRight()
        {
            lidTime = 0f;
            SoundMix.Play(rightSound, SoundChannel.Effects);
        }

        public void PlayWrong()
        {
            SoundMix.Play(wrongSound, SoundChannel.Effects); // soft, never a buzzer (GDD)
        }

        public void SetHint(bool on)
        {
            hintOn = on;
            RefreshGlow();
        }

        public void OnPointerEnter(Hand hand)
        {
            pointedBy++;
            RefreshGlow();
        }

        public void OnPointerExit(Hand hand)
        {
            pointedBy = Mathf.Max(0, pointedBy - 1);
            RefreshGlow();
        }

        public void OnPointerClick(Hand hand) => station.DropCurrentInto(this);

        void RefreshGlow()
        {
            if (glow != null) glow.SetActive(hintOn || pointedBy > 0);
        }
    }
}

using CleanWaters.Core;
using CleanWaters.Trash;
using TMPro;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// HUD on the kayak deck (GDD "HUD"): trash counter on the left, calm time bar and coins on the right,
    /// a "Done" button in the middle. A World Space canvas on the kayak, never glued to the face.
    /// The counter and coins update by themselves from events; the level sets the time.
    /// </summary>
    public class LevelHud : MonoBehaviour
    {
        [Header("Counter (left)")]
        [SerializeField] TMP_Text counterText;

        [Header("Time (right)")]
        [SerializeField] GameObject timeGroup;
        [SerializeField] TMP_Text timeText;
        [Tooltip("Bar fill: its width shrinks as time runs out (anchor max X = fraction left).")]
        [SerializeField] RectTransform timeFill;
        [Tooltip("On: \"4:30/5:00\" (time left / level time). Off: just \"4:30\".")]
        [SerializeField] bool timeShowsTotal = true;

        [Header("Coins (right)")]
        [SerializeField] TMP_Text coinsText;
        [SerializeField] TMP_Text coinsGainText;
        [SerializeField, Min(0.1f)] float coinsGainSeconds = 1.5f;

        [Header("Done button (middle)")]
        [SerializeField] WorldButton doneButton;

        int collected;
        int total;
        int lastSecondsShown = -1;
        int pendingGain;
        float gainHideAt;
        int shownCoins;

        public WorldButton DoneButton => doneButton;
        public string CounterText => counterText.text;
        public int Collected => collected;

        void OnEnable()
        {
            TrashEvents.OnTrashCollected += OnCollected;
            GameSession.CoinsChanged += OnCoinsChanged;
        }

        void OnDisable()
        {
            TrashEvents.OnTrashCollected -= OnCollected;
            GameSession.CoinsChanged -= OnCoinsChanged;
        }

        void Awake()
        {
            ShowTime(false);
            ShowDoneButton(false);
            coinsGainText.gameObject.SetActive(false);
        }

        void Start()
        {
            // Everything floating at the start is the level total (a LevelFlow may set it again).
            if (total == 0) SetTotal(TrashItem.Floating.Count);
            shownCoins = GameSession.Coins;
            coinsText.SetText("{0}", shownCoins);
        }

        void Update()
        {
            if (coinsGainText.gameObject.activeSelf && Time.time >= gainHideAt)
            {
                coinsGainText.gameObject.SetActive(false);
                pendingGain = 0;
            }
        }

        public void SetTotal(int value)
        {
            total = value;
            RefreshCounter();
        }

        public void ShowTime(bool show) => timeGroup.SetActive(show);

        /// <summary>The "3 / 10" counter (hidden in the practice area, where there is no total).</summary>
        public void ShowCounter(bool show) => counterText.transform.parent.gameObject.SetActive(show);

        public void ShowDoneButton(bool show) => doneButton.gameObject.SetActive(show);

        /// <summary>Update the calm time bar. Text only changes once per second (no garbage every frame).</summary>
        public void SetTime(float secondsLeft, float secondsTotal)
        {
            float fraction = secondsTotal > 0f ? Mathf.Clamp01(secondsLeft / secondsTotal) : 0f;
            timeFill.anchorMax = new Vector2(fraction, timeFill.anchorMax.y);

            int whole = Mathf.CeilToInt(Mathf.Max(0f, secondsLeft));
            if (whole == lastSecondsShown) return;
            lastSecondsShown = whole;
            if (timeShowsTotal && secondsTotal > 0f)
            {
                int all = Mathf.CeilToInt(secondsTotal);
                timeText.SetText("{0}:{1:00}/{2}:{3:00}", whole / 60, whole % 60, all / 60, all % 60);
            }
            else
                timeText.SetText("{0}:{1:00}", whole / 60, whole % 60);
        }

        void OnCollected(TrashItem item)
        {
            collected++;
            RefreshCounter();
        }

        void OnCoinsChanged(int coins)
        {
            int gain = coins - shownCoins;
            shownCoins = coins;
            coinsText.SetText("{0}", coins);
            if (gain <= 0) return;
            pendingGain += gain;
            coinsGainText.SetText("+{0}", pendingGain);
            coinsGainText.gameObject.SetActive(true);
            gainHideAt = Time.time + coinsGainSeconds;
        }

        void RefreshCounter() => counterText.SetText("{0} / {1}", collected, total);
    }
}

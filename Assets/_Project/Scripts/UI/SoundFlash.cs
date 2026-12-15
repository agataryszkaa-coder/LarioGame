using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// Hearing accessibility (GDD "visual flash for important sounds"): a small tag on the kayak, just above
    /// the deck HUD, that flashes in with an icon and a one-word caption ("Wind", "Ferry"...) when an
    /// important sound plays (<see cref="SoundCues"/>), then fades out. Always on: it is quiet and
    /// also helps the person watching the TV cast.
    /// </summary>
    public class SoundFlash : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] LocalizedText caption;
        [SerializeField, Min(0.05f)] float fadeInSeconds = 0.15f;
        [SerializeField, Min(0.1f)] float holdSeconds = 1.6f;
        [SerializeField, Min(0.05f)] float fadeOutSeconds = 0.6f;

        float shownFor = float.MaxValue;

        public bool IsShowing => group != null && group.alpha > 0.01f;
        public string CurrentCue => caption != null ? caption.LineId : null;

        void Awake() => SetAlpha(0f);

        void OnEnable() => SoundCues.Raised += Show;

        void OnDisable() => SoundCues.Raised -= Show;

        public void Show(string captionLineId)
        {
            if (caption != null) caption.LineId = captionLineId;
            shownFor = 0f;
        }

        void Update()
        {
            if (shownFor == float.MaxValue) return;
            shownFor += Time.unscaledDeltaTime;
            float alpha;
            if (shownFor < fadeInSeconds) alpha = shownFor / fadeInSeconds;
            else if (shownFor < fadeInSeconds + holdSeconds) alpha = 1f;
            else alpha = 1f - (shownFor - fadeInSeconds - holdSeconds) / fadeOutSeconds;
            if (alpha <= 0f)
            {
                alpha = 0f;
                shownFor = float.MaxValue;
            }
            SetAlpha(alpha);
        }

        void SetAlpha(float alpha)
        {
            if (group == null) return;
            group.alpha = alpha;
            group.gameObject.SetActive(alpha > 0f);
        }
    }
}

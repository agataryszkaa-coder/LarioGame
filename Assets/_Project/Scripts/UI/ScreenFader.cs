using System.Collections;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// Fades the view to black and back. Used to move the player (to the dock, between scenes)
    /// without them seeing the movement (PLAN Phase 4: never move the view smoothly without paddling).
    /// Lives on a small World Space canvas just in front of the head camera.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField, Min(0.05f)] float defaultDuration = 0.6f;

        public bool IsBlack => group.alpha >= 0.999f;

        void Awake() => SetAlpha(0f);

        public void SetBlack() => SetAlpha(1f);

        public IEnumerator FadeOut(float duration = -1f) => FadeTo(1f, duration);

        public IEnumerator FadeIn(float duration = -1f) => FadeTo(0f, duration);

        IEnumerator FadeTo(float target, float duration)
        {
            if (duration < 0f) duration = defaultDuration;
            group.gameObject.SetActive(true);
            float start = group.alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, t / duration));
                yield return null;
            }
            SetAlpha(target);
        }

        void SetAlpha(float a)
        {
            group.alpha = a;
            // Off when clear, so it costs nothing to draw.
            group.gameObject.SetActive(a > 0.001f);
        }
    }
}

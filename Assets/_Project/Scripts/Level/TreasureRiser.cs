using System.Collections;
using UnityEngine;

namespace CleanWaters.Level
{
    /// <summary>
    /// The level's secret (GDD "The secret"): hidden on the lake bottom, it rises slowly
    /// after a won level and stays up on later visits (the lake keeps what it gave back). Story prop only.
    /// </summary>
    public class TreasureRiser : MonoBehaviour
    {
        [Tooltip("The treasure model. Starts hidden under the water.")]
        [SerializeField] Transform treasure;
        [SerializeField] float hiddenDepth = -3f;
        [SerializeField] float shownHeight = 0.15f;
        [SerializeField, Min(0.5f)] float riseSeconds = 4f;
        [Tooltip("Level id: once its treasure was found, it already floats on later visits.")]
        [SerializeField] string levelId;
        [Tooltip("Sparkle when it reaches the surface (D). Also flashes on the kayak (hearing).")]
        [SerializeField] AudioSource sparkle;

        public bool HasRisen { get; private set; }

        void Awake()
        {
            bool found = !string.IsNullOrEmpty(levelId) && Core.GameSession.HasTreasure(levelId);
            SetHeight(found ? shownHeight : hiddenDepth);
            HasRisen = found;
        }

        public IEnumerator Rise()
        {
            if (HasRisen) yield break; // found on an earlier visit: it is already up
            for (float t = 0f; t < riseSeconds; t += Time.deltaTime)
            {
                float k = t / riseSeconds;
                SetHeight(Mathf.Lerp(hiddenDepth, shownHeight, k * k * (3f - 2f * k)));
                yield return null;
            }
            SetHeight(shownHeight);
            HasRisen = true;
            Core.SoundCues.Raise(Core.SoundCues.Sparkle);
            if (sparkle != null && sparkle.clip != null) Core.SoundMix.Play(sparkle, Core.SoundChannel.Effects);
        }

        void SetHeight(float y)
        {
            Vector3 p = treasure.position;
            treasure.position = new Vector3(p.x, y, p.z);
        }
    }
}

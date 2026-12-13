using System.Collections;
using UnityEngine;

namespace CleanWaters.Level
{
    /// <summary>
    /// The level's secret (GDD "The secret"): hidden on the lake bottom, it rises slowly
    /// after a won level. Story prop only.
    /// </summary>
    public class TreasureRiser : MonoBehaviour
    {
        [Tooltip("The treasure model. Starts hidden under the water.")]
        [SerializeField] Transform treasure;
        [SerializeField] float hiddenDepth = -3f;
        [SerializeField] float shownHeight = 0.15f;
        [SerializeField, Min(0.5f)] float riseSeconds = 4f;

        public bool HasRisen { get; private set; }

        void Awake() => SetHeight(hiddenDepth);

        public IEnumerator Rise()
        {
            for (float t = 0f; t < riseSeconds; t += Time.deltaTime)
            {
                float k = t / riseSeconds;
                SetHeight(Mathf.Lerp(hiddenDepth, shownHeight, k * k * (3f - 2f * k)));
                yield return null;
            }
            SetHeight(shownHeight);
            HasRisen = true;
        }

        void SetHeight(float y)
        {
            Vector3 p = treasure.position;
            treasure.position = new Vector3(p.x, y, p.z);
        }
    }
}

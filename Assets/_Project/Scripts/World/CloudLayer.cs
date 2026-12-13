using UnityEngine;

namespace CleanWaters.World
{
    /// <summary>
    /// Clouds over the lake: they drift slowly, and fewer are shown as the lake gets cleaner
    /// ("clouds open a little"). Each child is one cloud; the first ones stay the longest.
    /// </summary>
    public class CloudLayer : MonoBehaviour
    {
        [Tooltip("Degrees per second the whole layer turns (slow drift).")]
        [SerializeField] float driftSpeed = 0.4f;

        public int ShownCount { get; private set; } = -1;
        public int Count => transform.childCount;

        void Update() => transform.Rotate(0f, driftSpeed * Time.deltaTime, 0f, Space.World);

        /// <summary>Show this share (0..1) of the clouds.</summary>
        public void SetCover(float cover)
        {
            int shown = Mathf.RoundToInt(Mathf.Clamp01(cover) * Count);
            if (shown == ShownCount) return;
            ShownCount = shown;
            for (int i = 0; i < Count; i++)
                transform.GetChild(i).gameObject.SetActive(i < shown);
        }
    }
}

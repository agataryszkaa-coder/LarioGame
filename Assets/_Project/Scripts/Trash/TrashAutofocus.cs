using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>
    /// Outlines floating trash near the kayak (GDD: within about 4 m).
    /// Runs a few times per second, not every frame.
    /// </summary>
    public class TrashAutofocus : MonoBehaviour
    {
        [SerializeField] TrashSettings settings;
        [Tooltip("Centre of the check. Usually the kayak.")]
        [SerializeField] Transform center;

        float nextCheck;

        void Awake()
        {
            if (center == null) center = transform;
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + settings.focusCheckInterval;

            Vector3 c = center.position;
            float r2 = settings.focusRadius * settings.focusRadius;
            var items = TrashItem.Floating;
            for (int i = 0; i < items.Count; i++)
            {
                Vector3 d = items[i].transform.position - c;
                d.y = 0f;
                items[i].SetFocused(d.sqrMagnitude <= r2 && !items[i].IsSubmerged); // too deep: no outline
            }
        }
    }
}

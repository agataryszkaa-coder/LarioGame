using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// Lake map: hold grip and move the hand left / right to turn the floating island (around its upright axis).
    /// Sits on the map root, so it only works while the map is open.
    /// </summary>
    public class MapSpinner : MonoBehaviour
    {
        [SerializeField] Transform pivot;
        [Tooltip("Degrees turned per metre the hand moves sideways.")]
        [SerializeField] float degreesPerMetre = 300f;

        HandPointer[] hands;
        HandPointer active;
        Vector3 last;

        void OnEnable()
        {
            hands = FindObjectsByType<HandPointer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            active = null;
        }

        void Update()
        {
            if (pivot == null || hands == null) return;
            if (active != null && (!active.isActiveAndEnabled || !active.GripHeld)) active = null;
            if (active == null)
            {
                foreach (var h in hands)
                    if (h != null && h.isActiveAndEnabled && h.Origin != null && h.GripHeld) { active = h; last = h.Origin.position; break; }
                if (active == null) return;
            }

            Vector3 now = active.Origin.position;
            var head = Camera.main != null ? Camera.main.transform : null;
            Vector3 right = head != null ? Vector3.ProjectOnPlane(head.right, Vector3.up).normalized : Vector3.right;
            float sideways = Vector3.Dot(now - last, right);
            // Like grabbing the near edge: hand to the right turns the near side to the right.
            pivot.Rotate(Vector3.up, -sideways * degreesPerMetre, Space.World);
            last = now;
        }
    }
}

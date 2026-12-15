using UnityEngine;

namespace CleanWaters.Level
{
    /// <summary>
    /// Top-down camera for the round mini-map on the bow (GDD "HUD").
    /// It only sees the "MinimapIcons" layer (dots for trash, an arrow for the kayak) and draws
    /// into a small texture. The map turns with the kayak, so "up" on the map is always "ahead".
    /// How much of the lake it shows will come from the character's Overview stat (Phase 5).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        [SerializeField] Transform kayak;
        [Tooltip("Half the width of the area shown, m. Rune 2/6, Ada 5/6 (Phase 5 sets this).")]
        [SerializeField, Min(5f)] float viewRadius = 25f;
        [SerializeField, Min(5f)] float height = 60f;

        Camera cam;

        public float ViewRadius
        {
            get => viewRadius;
            set
            {
                viewRadius = Mathf.Max(5f, value);
                if (cam != null) cam.orthographicSize = viewRadius;
            }
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = viewRadius;
        }

        // LateUpdate: after the kayak's interpolated move this frame.
        void LateUpdate()
        {
            Vector3 p = kayak.position;
            transform.SetPositionAndRotation(
                new Vector3(p.x, p.y + height, p.z),
                Quaternion.Euler(90f, kayak.eulerAngles.y, 0f));
        }
    }
}

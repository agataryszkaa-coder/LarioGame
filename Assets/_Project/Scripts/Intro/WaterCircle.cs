using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// Tutorial goal (GDD Step 1–3): a glowing circle on the water. The step is done when the
    /// kayak's centre is inside it. The ring gently pulses so it is easy to spot.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class WaterCircle : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] float radius = 2.5f;
        [SerializeField, Min(0.01f)] float width = 0.25f;
        [SerializeField] float pulseSpeed = 3f;
        [Tooltip("Optional dot on the mini-map.")]
        [SerializeField] GameObject minimapIcon;

        const int Points = 48;

        LineRenderer line;

        public float Radius => radius;
        public bool IsShowing => gameObject.activeSelf;

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float a = i / (float)Points * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0.05f, Mathf.Sin(a) * radius));
            }
        }

        void Update() => line.widthMultiplier = width * (1f + 0.35f * Mathf.Sin(Time.time * pulseSpeed));

        public void ShowAt(Vector3 position)
        {
            position.y = Core.Lake.WaterHeight;
            transform.position = position;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>True when a point (the kayak) is inside the circle, ignoring height.</summary>
        public bool Contains(Vector3 point)
        {
            var d = point - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }
    }
}

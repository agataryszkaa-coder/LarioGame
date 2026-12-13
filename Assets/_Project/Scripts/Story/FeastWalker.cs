using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>
    /// A townsperson at the Feast: walks back and forth along the shore past the stands,
    /// and jumps with arms up when the warm wind comes ("the townspeople cheer the sudden wind").
    /// </summary>
    public class FeastWalker : MonoBehaviour
    {
        [SerializeField] Vector3 from;
        [SerializeField] Vector3 to;
        [SerializeField, Min(0.1f)] float speed = 0.9f;
        [SerializeField, Range(0f, 1f)] float startAt;
        [SerializeField] GameObject arms;

        float t;
        int direction = 1;
        float cheerUntil = -1f;
        float baseY;

        public bool IsCheering => Time.time < cheerUntil;

        void Awake()
        {
            t = startAt;
            baseY = from.y;
            if (arms != null) arms.SetActive(false);
        }

        public void Cheer(float seconds = 3f)
        {
            cheerUntil = Time.time + seconds;
            if (arms != null) arms.SetActive(true);
        }

        void Update()
        {
            float length = Mathf.Max(0.01f, Vector3.Distance(from, to));
            if (IsCheering)
            {
                // Stop and hop.
                var p = transform.position;
                p.y = baseY + Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.25f;
                transform.position = p;
                return;
            }
            if (arms != null && arms.activeSelf) arms.SetActive(false);

            t += direction * speed * Time.deltaTime / length;
            if (t >= 1f) { t = 1f; direction = -1; }
            else if (t <= 0f) { t = 0f; direction = 1; }
            var pos = Vector3.Lerp(from, to, t);
            pos.y = baseY + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.04f; // a little bounce in the step
            transform.position = pos;
            var dir = (to - from) * direction;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}

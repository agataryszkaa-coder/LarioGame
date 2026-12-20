using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Varenna's ferry (GDD Level 2): crosses the lake about once a minute. Its wake pushes nearby
    /// floating trash a few metres away from it (the mini-map always shows where it went).
    /// With waves on, the kayak gets only a light push; with waves off, only the trash moves.
    /// Sebastian says his ferry line the first time it comes close.
    /// </summary>
    public class Ferry : MonoBehaviour
    {
        [Tooltip("Where the route begins (Varenna). The ferry starts here.")]
        [SerializeField] Transform start;
        [Tooltip("Where the route ends (Lecco).")]
        [SerializeField] Transform end;
        [Tooltip("Points the ferry passes between Start and End, in order: it follows a smooth curve through them. " +
                 "Empty = it uses the children of the route object called \"Point ...\" (sorted by name), or a straight line.")]
        [SerializeField] Transform[] waypoints;
        [SerializeField, Min(0.5f)] float speed = 6f;
        [Tooltip("How fast the ferry turns to follow the curve, degrees per second.")]
        [SerializeField, Min(5f)] float turnSpeed = 25f;
        [Tooltip("Wait at each end before crossing back.")]
        [SerializeField, Min(0f)] float pauseSeconds = 25f;

        [Header("Wake")]
        [SerializeField, Min(1f)] float wakeRadius = 14f;
        [Tooltip("How fast trash right next to the ferry is pushed away, m/s (less further out).")]
        [SerializeField, Min(0f)] float trashPushSpeed = 1.2f;
        [SerializeField] KayakMover kayak;
        [Tooltip("Speed of the wake water under the kayak right next to the ferry, m/s (light: top speed is 3).")]
        [SerializeField, Min(0f)] float kayakWakeSpeed = 0.8f;

        [Header("Sound")]
        [Tooltip("Horn when the ferry sets off (D). Also flashes \"Ferry\" on the kayak (hearing).")]
        [SerializeField] AudioSource horn;

        [Header("Sebastian")]
        [SerializeField] string firstPassLine = "SEB_L2_FERRY_01";
        [SerializeField, Min(1f)] float announceDistance = 45f;

        public const string FirstPassFlag = "FERRY_LINE_SAID";

        float progress;   // 0 = at start, 1 = at end (along the curve's length)
        int direction = 1;
        float pauseLeft;

        // The route sampled into short straight pieces (world space, flat).
        const int SamplesPerSegment = 24;
        readonly System.Collections.Generic.List<Vector3> path = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<float> pathDist = new System.Collections.Generic.List<float>();
        float pathLength = 1f;

        public bool IsMoving => pauseLeft <= 0f;
        public Vector3 Forward => transform.forward;
        public float WakeRadius => wakeRadius;

        /// <summary>Starting a crossing: horn + the visual cue on the kayak.</summary>
        void SetOff()
        {
            SoundCues.Raise(SoundCues.Ferry);
            if (horn != null && horn.clip != null) SoundMix.Play(horn, SoundChannel.Effects);
        }

        void Start()
        {
            pauseLeft = pauseSeconds * 0.3f; // first crossing comes soon
            BuildPath();
            Place(snapRotation: true);
        }

        void Update()
        {
            if (pauseLeft > 0f)
            {
                pauseLeft -= Time.deltaTime;
                if (pauseLeft <= 0f) SetOff();
                Place(snapRotation: false); // turns round at the pier while it waits
                return;
            }
            progress += direction * speed * Time.deltaTime / Mathf.Max(1f, pathLength);
            if (progress >= 1f || progress <= 0f)
            {
                progress = Mathf.Clamp01(progress);
                direction = -direction;
                pauseLeft = pauseSeconds;
            }
            Place(snapRotation: false);
            PushTrash(Time.deltaTime);
            Announce();
        }

        void FixedUpdate()
        {
            if (!IsMoving || kayak == null || !ComfortSettings.WavesOn) return;
            if (TryPushAt(kayak.transform.position, out var away, out float k))
                kayak.AddWaterFlow(away * (kayakWakeSpeed * k));
        }

        /// <summary>Move to the current point of the curve and turn (smoothly) to face along it.</summary>
        void Place(bool snapRotation)
        {
            if (path.Count < 2) BuildPath();
            float d = progress * pathLength;
            transform.position = PointAt(d);

            // Look a few metres ahead along the travel direction, so it turns into the bends.
            Vector3 ahead = PointAt(Mathf.Clamp(d + direction * 4f, 0f, pathLength));
            Vector3 fwd = ahead - transform.position;
            if (fwd.sqrMagnitude < 1e-4f) fwd = PointAt(Mathf.Clamp(d + direction * 0.5f, 0f, pathLength)) - PointAt(Mathf.Clamp(d - direction * 0.5f, 0f, pathLength));
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) return;
            var want = Quaternion.LookRotation(fwd);
            transform.rotation = snapRotation
                ? want
                : Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
        }

        /// <summary>Start → waypoints → End as a smooth curve (Catmull-Rom), stored as short pieces.</summary>
        void BuildPath()
        {
            var pts = ControlPoints();
            path.Clear();
            pathDist.Clear();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                for (int s = 0; s < SamplesPerSegment; s++)
                    path.Add(CatmullRom(p0, p1, p2, p3, s / (float)SamplesPerSegment));
            }
            path.Add(pts[pts.Count - 1]);

            float total = 0f;
            pathDist.Add(0f);
            for (int i = 1; i < path.Count; i++)
            {
                total += Vector3.Distance(path[i - 1], path[i]);
                pathDist.Add(total);
            }
            pathLength = Mathf.Max(1f, total);
        }

        System.Collections.Generic.List<Vector3> ControlPoints()
        {
            var pts = new System.Collections.Generic.List<Vector3> { Flat(start.position) };
            if (waypoints != null && waypoints.Length > 0)
            {
                foreach (var w in waypoints) if (w != null) pts.Add(Flat(w.position));
            }
            else if (start.parent != null)
            {
                var named = new System.Collections.Generic.List<Transform>();
                foreach (Transform c in start.parent)
                    if (c.name.StartsWith("Point")) named.Add(c);
                named.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                foreach (var w in named) pts.Add(Flat(w.position));
            }
            pts.Add(Flat(end.position));
            return pts;
        }

        Vector3 Flat(Vector3 p) => new Vector3(p.x, start.position.y, p.z);

        Vector3 PointAt(float distance)
        {
            if (path.Count == 0) return start.position;
            if (distance <= 0f) return path[0];
            if (distance >= pathDist[pathDist.Count - 1]) return path[path.Count - 1];
            int lo = 0, hi = pathDist.Count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (pathDist[mid] <= distance) lo = mid; else hi = mid;
            }
            float seg = pathDist[hi] - pathDist[lo];
            return Vector3.Lerp(path[lo], path[hi], seg > 1e-5f ? (distance - pathDist[lo]) / seg : 0f);
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        // Scene view: the route the ferry will follow (yellow).
        void OnDrawGizmos()
        {
            if (start == null || end == null) return;
            BuildPath();
            Gizmos.color = new Color(1f, 0.8f, 0.1f);
            for (int i = 1; i < path.Count; i++) Gizmos.DrawLine(path[i - 1] + Vector3.up * 0.5f, path[i] + Vector3.up * 0.5f);
            foreach (var p in ControlPoints()) Gizmos.DrawWireSphere(p + Vector3.up * 0.5f, 2f);
        }

        void PushTrash(float dt)
        {
            var items = TrashItem.Floating;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (TryPushAt(item.FloatingPosition, out var away, out float k))
                    item.PlaceOnWater(LakeBounds.Clamp(item.FloatingPosition + away * (trashPushSpeed * k * dt)));
            }
        }

        /// <summary>Direction away from the ferry (flat) and strength 0..1 for a point, if it is in the wake.</summary>
        public bool TryPushAt(Vector3 point, out Vector3 away, out float strength)
        {
            away = point - transform.position;
            away.y = 0f;
            float d = away.magnitude;
            strength = 0f;
            if (d >= wakeRadius) return false;
            away = d > 0.01f ? away / d : transform.right;
            strength = 1f - d / wakeRadius;
            return true;
        }

        void Announce()
        {
            if (kayak == null || string.IsNullOrEmpty(firstPassLine) || GameSession.HasFlag(FirstPassFlag)) return;
            if (Vector3.Distance(kayak.transform.position, transform.position) > announceDistance) return;
            GameSession.MarkFlag(FirstPassFlag);
            Narrator.Instance?.Say(firstPassLine);
        }

        /// <summary>Put the ferry at a point of its crossing and keep it moving (tests).</summary>
        public void SetProgress(float value)
        {
            progress = Mathf.Clamp01(value);
            pauseLeft = 0f;
            Place(snapRotation: true);
        }
    }
}

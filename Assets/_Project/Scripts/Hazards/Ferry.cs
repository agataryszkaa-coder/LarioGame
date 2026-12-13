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
        [SerializeField] Transform start;
        [SerializeField] Transform end;
        [SerializeField, Min(0.5f)] float speed = 6f;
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

        float progress;   // 0 = at start, 1 = at end
        int direction = 1;
        float pauseLeft;

        public bool IsMoving => pauseLeft <= 0f;
        public Vector3 Forward => (end.position - start.position).normalized * direction;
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
            Place();
        }

        void Update()
        {
            if (pauseLeft > 0f)
            {
                pauseLeft -= Time.deltaTime;
                if (pauseLeft <= 0f) SetOff();
                return;
            }
            float length = Vector3.Distance(start.position, end.position);
            progress += direction * speed * Time.deltaTime / Mathf.Max(1f, length);
            if (progress >= 1f || progress <= 0f)
            {
                progress = Mathf.Clamp01(progress);
                direction = -direction;
                pauseLeft = pauseSeconds;
            }
            Place();
            PushTrash(Time.deltaTime);
            Announce();
        }

        void FixedUpdate()
        {
            if (!IsMoving || kayak == null || !ComfortSettings.WavesOn) return;
            if (TryPushAt(kayak.transform.position, out var away, out float k))
                kayak.AddWaterFlow(away * (kayakWakeSpeed * k));
        }

        void Place()
        {
            transform.position = Vector3.Lerp(start.position, end.position, progress);
            var fwd = (end.position - start.position) * direction;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(fwd);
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
            Place();
        }
    }
}

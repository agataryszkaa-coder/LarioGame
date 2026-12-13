using CleanWaters.Core;
using CleanWaters.Kayak;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Como's soft current (GDD Level 3): a rectangle of water that slowly carries the kayak and
    /// floating items along its forward (blue Z) direction. Shown as moving arrows on the water and on
    /// the mini-map. Weak enough that Rune can always paddle against it. Waves off = the kayak is not pushed.
    /// </summary>
    public class CurrentZone : MonoBehaviour
    {
        [Tooltip("Half width (x) and half length (y) of the zone, m.")]
        [SerializeField] Vector2 halfSize = new Vector2(6f, 20f);
        [SerializeField, Min(0f)] float trashSpeed = 0.5f;
        [SerializeField] KayakMover kayak;
        [Tooltip("Speed of the water carrying the kayak, m/s (the kayak's top speed is 3).")]
        [SerializeField, Min(0f)] float kayakFlowSpeed = 0.4f;

        [Header("Arrows")]
        [SerializeField] Transform[] arrows;
        [SerializeField, Min(0f)] float arrowSpeed = 1.5f;

        public Vector3 Direction
        {
            get
            {
                var f = transform.forward;
                f.y = 0f;
                return f.normalized;
            }
        }

        public bool Contains(Vector3 point)
        {
            var local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= halfSize.x && Mathf.Abs(local.z) <= halfSize.y;
        }

        void Update()
        {
            var step = Direction * (trashSpeed * Time.deltaTime);
            var items = TrashItem.Floating;
            for (int i = 0; i < items.Count; i++)
                if (Contains(items[i].FloatingPosition))
                    items[i].PlaceOnWater(LakeBounds.Clamp(items[i].FloatingPosition + step));

            MoveArrows(Time.deltaTime);
        }

        void FixedUpdate()
        {
            if (kayak != null && ComfortSettings.WavesOn && Contains(kayak.transform.position))
                kayak.AddWaterFlow(Direction * kayakFlowSpeed);
        }

        void MoveArrows(float dt)
        {
            if (arrows == null) return;
            float length = halfSize.y * 2f;
            foreach (var arrow in arrows)
            {
                if (arrow == null) continue;
                var p = arrow.localPosition;
                p.z += arrowSpeed * dt;
                if (p.z > halfSize.y) p.z -= length; // loop back to the upstream end
                arrow.localPosition = p;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.5f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(halfSize.x * 2f, 0.2f, halfSize.y * 2f));
        }
    }
}

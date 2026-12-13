using CleanWaters.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace CleanWaters.Trash
{
    /// <summary>
    /// One per hand. When that hand's grip is released, an aim line appears.
    /// Point at an outlined item and click the trigger once: the item flies into the kayak
    /// (GDD "Recommended pickup: option 2").
    /// The picker only hands the item to <see cref="KayakCargo"/>; it knows nothing about
    /// counters or coins.
    /// </summary>
    public class TrashPicker : MonoBehaviour
    {
        [SerializeField] Hand hand;
        [SerializeField] TrashSettings settings;
        [SerializeField] KayakCargo cargo;

        [Tooltip("Where the aim line starts and which way it points (the controller).")]
        [SerializeField] Transform rayOrigin;

        [Header("Input")]
        [Tooltip("XRI <Hand> Interaction/Select Value (grip)")]
        [SerializeField] InputActionProperty grip;
        [Tooltip("XRI <Hand> Interaction/Activate (trigger)")]
        [SerializeField] InputActionProperty trigger;
        [Range(0.05f, 0.95f)]
        [SerializeField] float gripReleasedBelow = 0.3f;

        [Header("Aim line")]
        [SerializeField] LineRenderer line;
        [SerializeField] LayerMask trashLayers = ~0;
        [SerializeField] Color idleColor = new Color(1f, 1f, 1f, 0.5f);
        [SerializeField] Color targetColor = new Color(1f, 0.85f, 0.1f, 1f);
        [SerializeField] float idleWidth = 0.006f;
        [SerializeField] float targetWidth = 0.012f;

        public TrashItem Target { get; private set; }

        /// <summary>Raised when this hand sends an item flying (before it lands).</summary>
        public event System.Action<TrashItem> Picked;

        void OnEnable()
        {
            grip.EnableDirectAction();
            trigger.EnableDirectAction();
        }

        void OnDisable()
        {
            grip.DisableDirectAction();
            trigger.DisableDirectAction();
            if (line != null) line.enabled = false;
            Target = null;
        }

        void Update()
        {
            bool aiming = grip.action == null || grip.action.ReadValue<float>() < gripReleasedBelow;
            if (line != null) line.enabled = aiming;
            if (!aiming)
            {
                Target = null;
                return;
            }

            Vector3 start = rayOrigin.position;
            Vector3 dir = rayOrigin.forward;
            Vector3 end = start + dir * settings.maxPointDistance;
            Target = null;

            if (Physics.SphereCast(start, settings.pointRadius, dir, out RaycastHit hit,
                    settings.maxPointDistance, trashLayers, QueryTriggerInteraction.Collide))
            {
                var item = hit.collider.GetComponentInParent<TrashItem>();
                if (item != null && item.CanBePicked && (item.IsFocused || !settings.requireFocusToPick))
                {
                    Target = item;
                    end = item.transform.position;
                }
                else
                {
                    end = start + dir * hit.distance;
                }
            }

            DrawLine(start, end, Target != null);

            if (Target != null && trigger.action != null && trigger.action.WasPressedThisFrame())
                Pick(Target);
        }

        void Pick(TrashItem item)
        {
            if (!cargo.TryCollect(item)) return;
            Haptics.Pulse(hand, settings.pickHapticAmplitude, settings.pickHapticDuration);
            PlayerActivity.Report();
            Picked?.Invoke(item);
            Target = null;
        }

        void DrawLine(Vector3 start, Vector3 end, bool hasTarget)
        {
            if (line == null) return;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            Color c = hasTarget ? targetColor : idleColor;
            line.startColor = c;
            line.endColor = c;
            float w = hasTarget ? targetWidth : idleWidth;
            line.startWidth = w;
            line.endWidth = w;
        }
    }
}

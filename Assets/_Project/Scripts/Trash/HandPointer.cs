using CleanWaters.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace CleanWaters.Trash
{
    /// <summary>
    /// One per hand. When that hand's grip is released, an aim line appears (GDD pickup option 2).
    /// One trigger click on what the line points at:
    ///  - an outlined floating trash item → it flies into the kayak (via <see cref="KayakCargo"/>)
    ///  - anything with an <see cref="IPointerTarget"/> (world buttons, sorting bins) → it is clicked.
    /// The pointer knows nothing about counters, coins or menus.
    /// </summary>
    public class HandPointer : MonoBehaviour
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
        [Tooltip("Layers the line can hit: Trash and Pointable.")]
        [SerializeField] LayerMask pointLayers = ~0;
        [SerializeField] Color idleColor = new Color(1f, 1f, 1f, 0.5f);
        [SerializeField] Color targetColor = new Color(1f, 0.85f, 0.1f, 1f);
        [SerializeField] float idleWidth = 0.006f;
        [SerializeField] float targetWidth = 0.012f;

        public Hand Hand => hand;
        /// <summary>The grip is held (no aim line then).</summary>
        public bool GripHeld => grip.action != null && grip.action.ReadValue<float>() >= gripReleasedBelow;
        /// <summary>The controller (start of the aim line).</summary>
        public Transform Origin => rayOrigin;

        /// <summary>Off = trash cannot be picked (after collecting ends, while the lake map is open). Buttons still work.</summary>
        public bool AllowTrash { get; set; } = true;
        public TrashItem TrashTarget { get; private set; }
        public IPointerTarget UiTarget { get; private set; }
        bool HasTarget => TrashTarget != null || UiTarget != null;
        /// <summary>The trigger is held down (auto-paddle).</summary>
        public bool TriggerHeld => trigger.action != null && trigger.action.IsPressed();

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
            TrashTarget = null;
            SetUiTarget(null);
        }

        void Update()
        {
            bool aiming = grip.action == null || grip.action.ReadValue<float>() < gripReleasedBelow;
            if (line != null) line.enabled = aiming;
            if (!aiming)
            {
                TrashTarget = null;
                SetUiTarget(null);
                return;
            }

            Vector3 start = rayOrigin.position;
            Vector3 dir = rayOrigin.forward;
            Vector3 end = FindTarget(start, dir);

            DrawLine(start, end, HasTarget);

            if (HasTarget && trigger.action != null && trigger.action.WasPressedThisFrame())
                Click();
        }

        Vector3 FindTarget(Vector3 start, Vector3 dir)
        {
            TrashItem trash = null;
            IPointerTarget ui = null;
            Vector3 end = start + dir * settings.maxPointDistance;

            if (Physics.SphereCast(start, settings.pointRadius, dir, out RaycastHit hit,
                    settings.maxPointDistance, pointLayers, QueryTriggerInteraction.Collide))
            {
                end = start + dir * hit.distance;

                var item = hit.collider.GetComponentInParent<TrashItem>();
                if (item != null && AllowTrash && !GamePause.IsPaused && item.CanBePicked && (item.IsFocused || !settings.requireFocusToPick))
                {
                    trash = item;
                    end = item.transform.position;
                }
                else if (item == null)
                {
                    var target = hit.collider.GetComponentInParent<IPointerTarget>();
                    if (target != null && target.IsPointable)
                        ui = target;
                }
            }

            TrashTarget = trash;
            SetUiTarget(ui);
            return end;
        }

        void SetUiTarget(IPointerTarget target)
        {
            if (ReferenceEquals(target, UiTarget)) return;
            if (UiTarget != null && !(UiTarget is Object o && o == null))
                UiTarget.OnPointerExit(hand);
            UiTarget = target;
            UiTarget?.OnPointerEnter(hand);
        }

        void Click()
        {
            PlayerActivity.Report();

            if (TrashTarget != null)
            {
                var item = TrashTarget;
                if (!cargo.TryCollect(item)) return;
                Haptics.Pulse(hand, settings.pickHapticAmplitude, settings.pickHapticDuration);
                Picked?.Invoke(item);
                TrashTarget = null;
                return;
            }

            Haptics.Pulse(hand, settings.pickHapticAmplitude * 0.6f, settings.pickHapticDuration);
            UiTarget.OnPointerClick(hand);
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

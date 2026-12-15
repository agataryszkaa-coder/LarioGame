using CleanWaters.Core;
using CleanWaters.Trash;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// The two "no paddle" ways to move (GDD "Accessibility settings"), both feeding the same
    /// <see cref="KayakMover"/> as the paddle, so there is one boat brain with the same caps:
    ///  - Simple mode (Motor, weak): the left thumbstick drives. Forward = target speed, left/right = turn.
    ///  - Auto-paddle (Motor, tired arms): while a trigger is held, the kayak glides toward the nearest trash
    ///    and slows down in front of it, so one trigger click then picks it.
    /// Desk test: hold F11 for the auto-paddle trigger.
    /// </summary>
    public class KayakSimpleInput : MonoBehaviour
    {
        [SerializeField] KayakMover kayak;

        [Tooltip("XRI Default Input Actions → XRI Left Locomotion/Move")]
        [SerializeField] InputActionProperty moveStick;

        [Header("Auto-paddle")]
        [Tooltip("Both hand pointers: their trigger starts the glide.")]
        [SerializeField] HandPointer[] pointers;
        [SerializeField] InputAction deskTrigger = new InputAction("Auto-paddle (desk)", InputActionType.Button, "<Keyboard>/f11");
        [Tooltip("The trigger must be held this long (a click picks trash, it does not paddle).")]
        [SerializeField, Min(0f)] float holdSeconds = 0.3f;
        [Tooltip("Fraction of the top speed.")]
        [SerializeField, Range(0.1f, 1f)] float glideSpeed = 0.6f;
        [Tooltip("Stops this far from the item (pointer reach is 10 m).")]
        [SerializeField, Min(0.5f)] float stopDistance = 3f;
        [SerializeField, Min(1f)] float slowDownDistance = 4f;

        float heldFor;

        /// <summary>The item the auto-paddle is heading to (null when not gliding).</summary>
        public TrashItem AutoTarget { get; private set; }
        public bool IsAutoPaddling => AutoTarget != null;
        /// <summary>Acts as a held trigger (tests).</summary>
        public bool ForceTrigger { get; set; }

        bool SimpleMode => GameSettings.SimpleMode || kayak.Settings.simpleMode;

        void OnEnable()
        {
            moveStick.EnableDirectAction();
            deskTrigger.Enable();
        }

        void OnDisable()
        {
            moveStick.DisableDirectAction();
            deskTrigger.Disable();
            if (kayak != null) kayak.ClearSimpleDrive();
            AutoTarget = null;
        }

        void Update()
        {
            heldFor = TriggerHeld() ? heldFor + Time.unscaledDeltaTime : 0f;

            if (GameSettings.AutoPaddle && heldFor >= holdSeconds && !kayak.IsFrozen && !GamePause.IsPaused && TryAutoDrive(out var auto))
            {
                kayak.SetSimpleDrive(auto);
                PlayerActivity.Report();
                return;
            }
            AutoTarget = null;

            if (!SimpleMode)
            {
                kayak.ClearSimpleDrive();
                return;
            }

            var settings = kayak.Settings;
            Vector2 stick = moveStick.action != null ? moveStick.action.ReadValue<Vector2>() : Vector2.zero;
            var drive = new Vector2(
                ApplyDeadZone(stick.x, settings.stickDeadZone),
                ApplyDeadZone(stick.y, settings.stickDeadZone));
            kayak.SetSimpleDrive(drive);
            if (drive != Vector2.zero)
                PlayerActivity.Report();
        }

        bool TriggerHeld()
        {
            if (ForceTrigger || deskTrigger.IsPressed()) return true;
            if (pointers == null) return false;
            foreach (var p in pointers)
                if (p != null && p.TriggerHeld) return true;
            return false;
        }

        /// <summary>Turn toward the nearest pickable item and glide, slowing down when close. False = no trash left.</summary>
        public bool TryAutoDrive(out Vector2 drive)
        {
            drive = Vector2.zero;
            var position = kayak.transform.position;
            TrashItem best = null;
            float bestDistance = float.MaxValue;
            foreach (var item in TrashItem.Floating)
            {
                if (item == null || !item.CanBePicked) continue;
                var d = item.FloatingPosition - position;
                d.y = 0f;
                float distance = d.magnitude;
                if (distance < bestDistance) { bestDistance = distance; best = item; }
            }
            AutoTarget = best;
            if (best == null) return false;

            var to = best.FloatingPosition - position;
            to.y = 0f;
            var forward = kayak.transform.forward;
            forward.y = 0f;
            float angle = Vector3.SignedAngle(forward, to, Vector3.up);
            float turn = Mathf.Clamp(angle / 45f, -1f, 1f);
            float facing = Mathf.Clamp01(1f - Mathf.Abs(angle) / 90f);           // turn first, then go
            float near = Mathf.Clamp01((bestDistance - stopDistance) / slowDownDistance); // slow down in front of it
            drive = new Vector2(turn, glideSpeed * facing * near);
            return true;
        }

        static float ApplyDeadZone(float value, float deadZone)
        {
            float magnitude = Mathf.Abs(value);
            if (magnitude <= deadZone) return 0f;
            // Re-scale so the output still starts at 0 just past the dead zone.
            return Mathf.Sign(value) * (magnitude - deadZone) / (1f - deadZone);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// Simple mode (GDD: Motor, weak): the left thumbstick drives the kayak.
    /// Forward = target speed, left/right = turn. Feeds the same <see cref="KayakMover"/>
    /// as the paddle, so there is only one boat brain with the same caps.
    /// </summary>
    public class KayakSimpleInput : MonoBehaviour
    {
        [SerializeField] KayakMover kayak;

        [Tooltip("XRI Default Input Actions → XRI Left Locomotion/Move")]
        [SerializeField] InputActionProperty moveStick;

        void OnEnable() => moveStick.EnableDirectAction();

        void OnDisable()
        {
            moveStick.DisableDirectAction();
            if (kayak != null) kayak.ClearSimpleDrive();
        }

        void Update()
        {
            var settings = kayak.Settings;
            if (!settings.simpleMode)
            {
                kayak.ClearSimpleDrive();
                return;
            }

            Vector2 stick = moveStick.action != null ? moveStick.action.ReadValue<Vector2>() : Vector2.zero;
            var drive = new Vector2(
                ApplyDeadZone(stick.x, settings.stickDeadZone),
                ApplyDeadZone(stick.y, settings.stickDeadZone));
            kayak.SetSimpleDrive(drive);
            if (drive != Vector2.zero)
                Core.PlayerActivity.Report();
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

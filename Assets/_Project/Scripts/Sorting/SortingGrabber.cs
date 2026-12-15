using CleanWaters.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace CleanWaters.Sorting
{
    /// <summary>
    /// One per hand. At the sorting dock: close the grip near the item on the table to pick it up,
    /// open it over a bin to drop it in (GDD: "Grab item from kayak (grip), drop over bin").
    /// Kept simple on purpose (no physics grab): the item just follows the hand.
    /// </summary>
    public class SortingGrabber : MonoBehaviour
    {
        [SerializeField] Hand hand;
        [SerializeField] SortingStation station;
        [Tooltip("The controller transform the item sticks to.")]
        [SerializeField] Transform handTransform;
        [Tooltip("XRI <Hand> Interaction/Select Value (grip)")]
        [SerializeField] InputActionProperty grip;
        [Range(0.05f, 0.95f)]
        [SerializeField] float pressedAbove = 0.5f;
        [Tooltip("How close the hand must be to the item to grab it, m. Generous for accessibility.")]
        [SerializeField, Min(0.05f)] float grabRadius = 0.3f;

        bool wasPressed;
        bool holding;

        public bool IsHolding => holding;

        void OnEnable() => grip.EnableDirectAction();

        void OnDisable()
        {
            grip.DisableDirectAction();
            if (holding) station.Release();
            holding = false;
        }

        void Update()
        {
            bool pressed = grip.action != null && grip.action.ReadValue<float>() >= pressedAbove;
            bool pressedNow = pressed && !wasPressed;
            wasPressed = pressed;

            if (!station.IsRunning)
            {
                holding = false;
                return;
            }

            // Item was dropped some other way (pointing): forget it.
            if (holding && (station.Current == null || station.Current.CurrentState != Trash.TrashItem.State.Held))
                holding = false;

            if (!holding && pressedNow && station.Current != null &&
                Vector3.Distance(handTransform.position, station.Current.transform.position) <= grabRadius)
            {
                holding = station.Grab(handTransform);
                if (holding)
                {
                    Haptics.Pulse(hand, 0.25f, 0.05f);
                    PlayerActivity.Report();
                }
            }
            else if (holding && !pressed)
            {
                holding = false;
                station.Release();
                PlayerActivity.Report();
            }
        }
    }
}

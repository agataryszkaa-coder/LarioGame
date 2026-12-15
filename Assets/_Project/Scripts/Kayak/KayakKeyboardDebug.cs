using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// Desk test without a headset (PLAN Step 1.3 check). Fakes paddle strokes with function keys
    /// (the XR Interaction Simulator already uses most letter keys):
    ///   F1 = stroke on the LEFT  (boat goes forward and turns right)
    ///   F2 = stroke on the RIGHT (boat goes forward and turns left)
    ///   F3 = both sides          (straight forward)
    ///   F4 = back stroke on the left (slows / turns left)
    ///   F5 = toggle simple mode (thumbstick)
    /// Only works in the Editor and development builds.
    /// </summary>
    public class KayakKeyboardDebug : MonoBehaviour
    {
        [SerializeField] KayakMover kayak;
        [Tooltip("Push strength of a fake stroke, N.")]
        [SerializeField] float strokeForce = 120f;
        [Tooltip("Distance of the fake blade from the kayak centre line, m.")]
        [SerializeField] float sideOffset = 1.1f;

        bool left, right, both, back;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            left = kb.f1Key.isPressed;
            right = kb.f2Key.isPressed;
            both = kb.f3Key.isPressed;
            back = kb.f4Key.isPressed;

            if (kb.f5Key.wasPressedThisFrame)
            {
                Core.GameSettings.SimpleMode = !Core.GameSettings.SimpleMode;
                Debug.Log($"[KayakKeyboardDebug] Simple mode: {Core.GameSettings.SimpleMode}");
            }
        }

        void FixedUpdate()
        {
            Transform t = kayak.transform;
            Vector3 forwardPush = t.forward * strokeForce;
            Vector3 leftPoint = t.position - t.right * sideOffset;
            Vector3 rightPoint = t.position + t.right * sideOffset;

            if (left || both) kayak.AddPaddleForce(leftPoint, forwardPush);
            if (right || both) kayak.AddPaddleForce(rightPoint, forwardPush);
            if (back) kayak.AddPaddleForce(leftPoint, -forwardPush);
        }
#endif
    }
}

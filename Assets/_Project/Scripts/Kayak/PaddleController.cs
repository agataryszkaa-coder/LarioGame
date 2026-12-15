using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// Holds the paddle between the two hands while both grips are pressed (GDD "Paddle: how it works", point 1).
    /// No physics grab: the paddle Transform is simply set every frame.
    /// When a grip is released the paddle rests across the kayak.
    ///
    /// Paddle model layout expected: <see cref="shaft"/> is a mesh 1 m long along its local X axis,
    /// centred on its pivot. The blades are separate children placed at each end.
    /// </summary>
    public class PaddleController : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] KayakMover kayak;
        [SerializeField] Transform leftHand;
        [SerializeField] Transform rightHand;

        [Header("Input (XRI Default Input Actions → Select Value)")]
        [SerializeField] InputActionProperty leftGrip;
        [SerializeField] InputActionProperty rightGrip;
        [Range(0.05f, 0.95f)]
        [SerializeField] float gripPressedThreshold = 0.5f;

        [Header("Paddle parts")]
        [Tooltip("Root of the paddle. Moved every frame while held.")]
        [SerializeField] Transform paddleRoot;
        [Tooltip("Shaft mesh, 1 m long along local X. Stretched to reach both blades.")]
        [SerializeField] Transform shaft;
        [SerializeField] PaddleBlade leftBlade;
        [SerializeField] PaddleBlade rightBlade;

        [Tooltip("Where the paddle lies when it is not held (child of the kayak).")]
        [SerializeField] Transform restPose;
        [Tooltip("Shaft length while resting, m.")]
        [SerializeField, Min(0.5f)] float restLength = 2.2f;

        public bool IsHeld { get; private set; }

        /// <summary>Raised when the paddle is picked up (true) or put down (false).</summary>
        public event System.Action<bool> HeldChanged;

        public PaddleBlade LeftBlade => leftBlade;
        public PaddleBlade RightBlade => rightBlade;

        KayakSettings Settings => kayak.Settings;

        void Awake()
        {
            leftBlade.Init(kayak);
            rightBlade.Init(kayak);
        }

        void OnEnable()
        {
            leftGrip.EnableDirectAction();
            rightGrip.EnableDirectAction();
        }

        void OnDisable()
        {
            leftGrip.DisableDirectAction();
            rightGrip.DisableDirectAction();
            SetHeld(false);
        }

        /// <summary>True if this hand's grip is pressed. Other scripts (trash picker) use this too.</summary>
        public bool IsGripPressed(Core.Hand hand)
        {
            var action = hand == Core.Hand.Left ? leftGrip.action : rightGrip.action;
            return action != null && action.ReadValue<float>() >= gripPressedThreshold;
        }

        // LateUpdate: hands have their tracked pose for this frame and the kayak has its
        // interpolated pose, so the paddle sits exactly between the hands with no lag or shake.
        void LateUpdate()
        {
            bool wantHeld = !(Settings.simpleMode || Core.GameSettings.SimpleMode) && IsGripPressed(Core.Hand.Left) && IsGripPressed(Core.Hand.Right);
            SetHeld(wantHeld);

            if (IsHeld)
            {
                PlaceBetweenHands();
                leftBlade.Sample(Time.deltaTime);
                rightBlade.Sample(Time.deltaTime);
            }
            else
            {
                PlaceAtRest();
            }
        }

        void SetHeld(bool held)
        {
            if (held == IsHeld) return;
            IsHeld = held;
            leftBlade.SetActive(held);
            rightBlade.SetActive(held);
            HeldChanged?.Invoke(held);
        }

        void PlaceBetweenHands()
        {
            Vector3 l = leftHand.position;
            Vector3 r = rightHand.position;
            Vector3 across = r - l;
            float handGap = across.magnitude;
            if (handGap < 0.01f)
                return; // hands on top of each other: keep last pose

            Vector3 dir = across / handGap;

            // "Up" of the paddle follows the wrists, so twisting the hands feathers the blades.
            Vector3 up = Vector3.ProjectOnPlane(leftHand.up + rightHand.up, dir);
            if (up.sqrMagnitude < 1e-4f)
                up = Vector3.ProjectOnPlane(Vector3.up, dir);

            // Local X = left→right, local Y = up.
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(dir, up.normalized), up.normalized);
            paddleRoot.SetPositionAndRotation((l + r) * 0.5f, rotation);

            float halfLength = handGap * 0.5f + Settings.bladeReachPastHand;
            Layout(halfLength);
        }

        void PlaceAtRest()
        {
            if (restPose == null) return;
            paddleRoot.SetPositionAndRotation(restPose.position, restPose.rotation);
            Layout(restLength * 0.5f);
        }

        void Layout(float halfLength)
        {
            shaft.localScale = new Vector3(halfLength * 2f, shaft.localScale.y, shaft.localScale.z);
            leftBlade.transform.localPosition = new Vector3(-halfLength, 0f, 0f);
            rightBlade.transform.localPosition = new Vector3(halfLength, 0f, 0f);
        }
    }
}

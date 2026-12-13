using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// One blade of the paddle. Measures how the blade tip moves relative to the kayak and,
    /// while the tip is under the water line, pushes the kayak the opposite way at the tip.
    ///
    /// Motion is measured in the kayak's local space, once per rendered frame, right after
    /// <see cref="PaddleController"/> places the paddle. That gives "blade speed minus the kayak's
    /// own speed at that point" (GDD point 3) directly, and avoids zero/huge spikes when several
    /// physics steps run between two frames.
    /// </summary>
    public class PaddleBlade : MonoBehaviour
    {
        [Tooltip("Empty child at the very tip of the blade.")]
        [SerializeField] Transform tip;

        [Tooltip("Which hand is closest to this blade: used for the vibration.")]
        [SerializeField] Hand hand;

        [Tooltip("Optional splash sound played when the blade enters the water.")]
        [SerializeField] AudioSource splashSound;

        KayakMover mover;
        KayakSettings settings;
        Transform kayak;

        Vector3 lastLocalTip;
        bool hasLastSample;
        Vector3 smoothedLocalVelocity;
        bool active;

        public bool InWater { get; private set; }
        public Hand Hand => hand;
        public Transform Tip => tip;

        /// <summary>Blade velocity relative to the kayak, in world directions, flat (no Y).</summary>
        public Vector3 RelativeVelocity { get; private set; }

        /// <summary>Raised when the tip dips below the water line. Useful for the tutorial and sounds.</summary>
        public event System.Action<PaddleBlade> EnteredWater;

        public void Init(KayakMover kayakMover)
        {
            mover = kayakMover;
            settings = kayakMover.Settings;
            kayak = kayakMover.transform;
            if (tip == null) tip = transform;
        }

        /// <summary>Turn force generation on (paddle held) or off (paddle resting).</summary>
        public void SetActive(bool value)
        {
            if (active == value) return;
            active = value;
            ResetMotion();
        }

        /// <summary>Called by PaddleController every frame after the paddle has been placed.</summary>
        public void Sample(float deltaTime)
        {
            if (!active || mover == null || deltaTime <= 0f)
                return;

            Vector3 localTip = kayak.InverseTransformPoint(tip.position);
            if (hasLastSample)
            {
                Vector3 raw = (localTip - lastLocalTip) / deltaTime;
                smoothedLocalVelocity = Vector3.Lerp(raw, smoothedLocalVelocity, settings.bladeSpeedSmoothing);
            }
            lastLocalTip = localTip;
            hasLastSample = true;

            Vector3 world = kayak.TransformDirection(smoothedLocalVelocity);
            world.y = 0f;
            RelativeVelocity = world;

            bool inWater = tip.position.y < Lake.WaterHeight;
            if (inWater && !InWater)
                OnEnterWater();
            InWater = inWater;
        }

        void FixedUpdate()
        {
            if (!active || !InWater || mover == null)
                return;

            Vector3 v = RelativeVelocity;
            float speed = v.magnitude;
            if (speed < settings.minBladeSpeed)
                return; // ignore a shaking hand

            // Weak but real strokes still give a minimum push (accessibility, GDD point 6).
            float force = Mathf.Clamp(speed * settings.forcePerBladeSpeed, settings.minPushForce, settings.maxPushForce);
            mover.AddPaddleForce(tip.position, -v / speed * force);
        }

        void OnEnterWater()
        {
            Haptics.Pulse(hand, settings.splashHapticAmplitude, settings.splashHapticDuration);
            PlayerActivity.Report();
            if (splashSound != null)
                Core.SoundMix.Play(splashSound, Core.SoundChannel.Effects);
            EnteredWater?.Invoke(this);
        }

        void ResetMotion()
        {
            hasLastSample = false;
            smoothedLocalVelocity = Vector3.zero;
            RelativeVelocity = Vector3.zero;
            InWater = false;
        }
    }
}

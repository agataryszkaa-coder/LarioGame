using UnityEngine;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// All tuning numbers for the kayak and paddle in one asset.
    /// Changes made to this asset while playing are KEPT after pressing stop,
    /// so the tester can tune in the headset and commit the asset (PLAN Part B, rule 4).
    /// </summary>
    [CreateAssetMenu(fileName = "KayakSettings", menuName = "Clean Waters/Kayak Settings")]
    public class KayakSettings : ScriptableObject
    {
        [Header("Boat body")]
        [Tooltip("Mass of boat + paddler, kg. Changes how strong every push feels.")]
        [Min(1f)] public float mass = 100f;

        [Tooltip("Slows the boat down when nobody paddles (Unity 6 'Linear Damping').")]
        [Min(0f)] public float linearDamping = 0.35f;

        [Tooltip("Slows turning down when nobody paddles (Unity 6 'Angular Damping').")]
        [Min(0f)] public float angularDamping = 1.5f;

        [Tooltip("How fast sideways sliding is removed, per second. Higher = boat 'grips' the water more.")]
        [Min(0f)] public float sidewaysGrip = 6f;

        [Header("Comfort caps (GDD)")]
        [Tooltip("Top speed, m/s, before the character speed multiplier.")]
        [Min(0.1f)] public float maxSpeed = 3f;

        [Tooltip("Top turn speed in degrees per second. GDD comfort rule: about 30.")]
        [Min(1f)] public float maxTurnSpeed = 30f;

        [Header("Paddle")]
        [Tooltip("Push strength (N) for each m/s of blade speed through the water.")]
        [Min(0f)] public float forcePerBladeSpeed = 70f;

        [Tooltip("Blade moves slower than this (m/s)? Ignored, so a shaking hand does not move the boat.")]
        [Min(0f)] public float minBladeSpeed = 0.15f;

        [Tooltip("Any stroke faster than the threshold pushes at least this hard (N). Accessibility: weak strokes still count.")]
        [Min(0f)] public float minPushForce = 30f;

        [Tooltip("No single blade pushes harder than this (N).")]
        [Min(0f)] public float maxPushForce = 260f;

        [Tooltip("How far the centre of each blade sits past the hand, m. The tip is a little further out.")]
        [Min(0f)] public float bladeReachPastHand = 0.6f;

        [Tooltip("Smoothing of measured blade speed. 0 = raw, closer to 1 = smoother but laggier.")]
        [Range(0f, 0.95f)] public float bladeSpeedSmoothing = 0.4f;

        [Header("Stroke feedback")]
        [Range(0f, 1f)] public float splashHapticAmplitude = 0.35f;
        [Min(0f)] public float splashHapticDuration = 0.08f;

        [Header("Simple mode (thumbstick)")]
        [Tooltip("Temporary checkbox until the settings menu exists (Phase 10).")]
        public bool simpleMode;

        [Tooltip("How quickly the boat reaches the stick's target speed, m/s².")]
        [Min(0f)] public float simpleAcceleration = 1.2f;

        [Tooltip("How quickly the boat reaches the stick's target turn speed, deg/s².")]
        [Min(0f)] public float simpleTurnAcceleration = 60f;

        [Tooltip("Stick values smaller than this are treated as zero.")]
        [Range(0f, 0.5f)] public float stickDeadZone = 0.15f;

        [Header("Comfort vignette")]
        [Tooltip("Vignette starts when turning faster than this, deg/s.")]
        [Min(0f)] public float vignetteTurnThreshold = 10f;

        [Tooltip("Vignette starts when moving faster than this, m/s. Set high to only react to turning.")]
        [Min(0f)] public float vignetteSpeedThreshold = 2.5f;
    }
}

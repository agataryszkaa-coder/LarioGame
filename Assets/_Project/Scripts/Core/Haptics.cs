using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace CleanWaters.Core
{
    public enum Hand
    {
        Left,
        Right,
    }

    /// <summary>
    /// One place for all controller vibration, so the "haptics off" accessibility
    /// setting (Phase 10) only has to be checked here.
    /// </summary>
    public static class Haptics
    {
        /// <summary>The "vibration" setting (saved). False = no vibration at all.</summary>
        public static bool Enabled
        {
            get => GameSettings.HapticsOn;
            set => GameSettings.HapticsOn = value;
        }

        public static void Pulse(Hand hand, float amplitude, float duration)
        {
            if (!Enabled || amplitude <= 0f || duration <= 0f)
                return;

            var controller = hand == Hand.Left ? HapticsUtility.Controller.Left : HapticsUtility.Controller.Right;
            HapticsUtility.SendHapticImpulse(amplitude, duration, controller);
        }

        public static void PulseBoth(float amplitude, float duration)
        {
            Pulse(Hand.Left, amplitude, duration);
            Pulse(Hand.Right, amplitude, duration);
        }
    }
}

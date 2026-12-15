using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// "The player did something" signal (a paddle stroke, a pick, a stick push, a button).
    /// Sebastian repeats his instruction only after 20 s with no activity (GDD design rule).
    /// Senders don't know who listens.
    /// </summary>
    public static class PlayerActivity
    {
        public static event System.Action Reported;

        public static float LastActivityTime { get; private set; }

        public static void Report()
        {
            LastActivityTime = Time.time;
            Reported?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Reported = null;
            LastActivityTime = 0f;
        }
    }
}

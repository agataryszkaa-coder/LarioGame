namespace CleanWaters.Core
{
    /// <summary>
    /// "Pause = Menu button" (GDD controls). Set by the settings screen. While paused, Time.timeScale is 0,
    /// and input that would change the game (picking trash, skipping, repeat button) is ignored;
    /// pointing at menu buttons still works.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        public static event System.Action<bool> Changed;

        public static void Set(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Changed?.Invoke(paused);
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsPaused = false;
            Changed = null;
        }
    }
}

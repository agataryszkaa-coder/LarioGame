using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// Phase 10 speed check helper: in development builds on the headset (not in the editor), writes one
    /// line to the log every few seconds: average frame rate, slowest frame, and how many frames missed
    /// the 72 Hz budget (13.9 ms). Read it with MQDH / <c>adb logcat -s Unity</c> while playing,
    /// next to the Unity Profiler. Starts by itself; release builds never create it.
    /// </summary>
    public class PerfMonitor : MonoBehaviour
    {
        const float TargetFps = 72f;
        const float ReportEverySeconds = 10f;

        float budget;
        float elapsed;
        float slowest;
        int frames;
        int late;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (Application.isEditor || !Debug.isDebugBuild) return;
            var go = new GameObject("Perf Monitor");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfMonitor>();
        }

        void Awake() => budget = 1f / TargetFps * 1.05f; // a little slack for timer jitter

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            frames++;
            if (dt > budget) late++;
            if (dt > slowest) slowest = dt;
            if (elapsed < ReportEverySeconds) return;

            Debug.Log($"[Perf] {frames / elapsed:0.0} fps, slowest {slowest * 1000f:0.0} ms, " +
                      $"{late * 100f / frames:0.0}% frames over budget, scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            elapsed = slowest = 0f;
            frames = late = 0;
        }
    }
}

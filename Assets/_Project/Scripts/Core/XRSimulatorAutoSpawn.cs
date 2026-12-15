using UnityEngine;
using UnityEngine.XR.Management;

namespace CleanWaters.Core
{
    /// <summary>
    /// Spawns the XR Interaction Simulator only when no real headset is running.
    /// Linux (no headset): you get fake hands on mouse + keyboard.
    /// Windows with Quest Link: nothing happens, the real headset is used.
    /// Never spawns in a real build on the Quest.
    /// </summary>
    public class XRSimulatorAutoSpawn : MonoBehaviour
    {
        [Tooltip("XR Interaction Simulator prefab from the XRI samples.")]
        [SerializeField] GameObject simulatorPrefab;

        void Awake()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Batch mode (automated tests): no keyboard/mouse, and the simulator UI crashes without a display.
            if (simulatorPrefab == null || Application.isBatchMode || IsHeadsetRunning())
                return;
            Instantiate(simulatorPrefab);
            Debug.Log("[XRSimulatorAutoSpawn] No headset found: using the XR Interaction Simulator.");
#endif
        }

        static bool IsHeadsetRunning()
        {
            var general = XRGeneralSettings.Instance;
            return general != null && general.Manager != null && general.Manager.activeLoader != null;
        }
    }
}

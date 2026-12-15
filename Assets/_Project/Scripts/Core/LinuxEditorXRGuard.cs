#if UNITY_EDITOR_LINUX
using UnityEngine;
using UnityEngine.XR.Management;

namespace CleanWaters.Core
{
    /// <summary>
    /// Linux editor only. OpenXR has no runtime for the Linux editor, so pressing Play would
    /// try to start it and print a red "DllNotFoundException: UnityOpenXR" every time
    /// (breaking the "no red errors before push" rule).
    /// This skips XR start-up for the Play session; the XR Interaction Simulator is used instead.
    /// Windows (Quest Link) and Quest builds are not affected: this file is not even compiled there.
    /// The editor side (CleanWaters.EditorTools.LinuxEditorXRRestore) puts the settings back after Play.
    /// </summary>
    static class LinuxEditorXRGuard
    {
        // SubsystemRegistration runs before XR Management's own AfterAssembliesLoaded start-up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void SkipXRStartup()
        {
            if (XRGeneralSettings.Instance == null) return;
            XRGeneralSettings.Instance = null;
            Debug.Log("[LinuxEditorXRGuard] Linux editor: XR start-up skipped (no OpenXR runtime). Using the simulator.");
        }
    }
}
#endif

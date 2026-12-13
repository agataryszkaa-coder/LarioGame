#if UNITY_EDITOR_LINUX
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEngine.XR.Management;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Partner of CleanWaters.Core.LinuxEditorXRGuard: after Play mode ends on Linux,
    /// point XR Management back at the real Standalone settings so the editor UI keeps working.
    /// </summary>
    [InitializeOnLoad]
    static class LinuxEditorXRRestore
    {
        static LinuxEditorXRRestore()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode && XRGeneralSettings.Instance == null)
                    XRGeneralSettings.Instance = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            };
        }
    }
}
#endif

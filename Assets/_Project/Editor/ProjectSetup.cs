using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// One-click (or batch-mode) project setup for Phase 0, Step 0.3 / 0.4.
    /// Menu: Clean Waters → Setup → Apply Project Settings.
    /// Batch:  Unity -batchmode -quit -projectPath . -executeMethod CleanWaters.EditorTools.ProjectSetup.ApplyAll
    /// Safe to run more than once.
    /// </summary>
    public static class ProjectSetup
    {
        const string CompanyName = "CleanWatersTeam";
        const string ProductName = "Clean Waters";
        const string AndroidPackage = "com.cleanwatersteam.cleanwaters";

        [MenuItem("Clean Waters/Setup/Apply Project Settings")]
        public static void ApplyAll()
        {
            ApplyPlayerSettings();
            EnableOpenXRFeatures(BuildTargetGroup.Android, enableQuest: true);
            EnableOpenXRFeatures(BuildTargetGroup.Standalone, enableQuest: false);
            AssetDatabase.SaveAssets();

            // Project Validation → Fix All, a few rounds (some fixes unlock new rules).
            for (int i = 0; i < 3; i++)
            {
                FixAllValidationIssues(BuildTargetGroup.Android);
                FixAllValidationIssues(BuildTargetGroup.Standalone);
            }
            AssetDatabase.SaveAssets();

            LogRemainingIssues(BuildTargetGroup.Android);
            LogRemainingIssues(BuildTargetGroup.Standalone);
            Debug.Log("[ProjectSetup] Done.");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AndroidPackage);

            // Quest: ASTC textures, ARM64, IL2CPP.
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Physics at the Quest's 72 Hz, so the kayak moves in step with the screen.
            var timeManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            // Unity 6 stores it as a rational number: m_Count ticks at m_Rate ticks per second.
            var count = timeManager.FindProperty("Fixed Timestep.m_Count");
            var numerator = timeManager.FindProperty("Fixed Timestep.m_Rate.m_Numerator");
            var denominator = timeManager.FindProperty("Fixed Timestep.m_Rate.m_Denominator");
            if (count != null && numerator != null && denominator != null)
            {
                count.intValue = 1;
                numerator.intValue = 72;
                denominator.intValue = 1;
                timeManager.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[ProjectSetup] Could not set Fixed Timestep: set it to 0.0138889 in Project Settings → Time.");
            }

            // Team rules (Step 0.4): text assets, visible meta files.
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
        }

        static void EnableOpenXRFeatures(BuildTargetGroup group, bool enableQuest)
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (settings == null)
            {
                Debug.LogWarning($"[ProjectSetup] No OpenXR settings for {group}. Is OpenXR ticked in XR Plug-in Management?");
                return;
            }

            SetFeature<OculusTouchControllerProfile>(settings, true, group);
            if (enableQuest)
                SetFeature<MetaQuestFeature>(settings, true, group);

            EditorUtility.SetDirty(settings);
        }

        static void SetFeature<T>(OpenXRSettings settings, bool enabled, BuildTargetGroup group) where T : OpenXRFeature
        {
            var feature = settings.GetFeature<T>();
            if (feature == null)
            {
                Debug.LogWarning($"[ProjectSetup] Feature {typeof(T).Name} not found for {group}.");
                return;
            }
            feature.enabled = enabled;
            EditorUtility.SetDirty(feature);
        }

        // BuildValidator.PlatformRules is internal, so we read it with reflection.
        static IList GetRules(BuildTargetGroup group)
        {
            var validatorType = System.Type.GetType("Unity.XR.CoreUtils.Editor.BuildValidator, Unity.XR.CoreUtils.Editor");
            var prop = validatorType?.GetProperty("PlatformRules", BindingFlags.Static | BindingFlags.NonPublic);
            if (prop?.GetValue(null) is not IDictionary all || !all.Contains(group))
                return new List<object>();
            return (IList)all[group];
        }

        static bool IsFailing(object rule, out bool isError, out string message)
        {
            var t = rule.GetType();
            var enabled = (System.Func<bool>)t.GetProperty("IsRuleEnabled").GetValue(rule);
            var check = (System.Func<bool>)t.GetProperty("CheckPredicate").GetValue(rule);
            isError = (bool)t.GetProperty("Error").GetValue(rule);
            message = $"{t.GetProperty("Category").GetValue(rule)}: {t.GetProperty("Message").GetValue(rule)}";
            return enabled() && (check == null || !check());
        }

        static void FixAllValidationIssues(BuildTargetGroup group)
        {
            foreach (var rule in GetRules(group))
            {
                if (!IsFailing(rule, out _, out var msg)) continue;
                var t = rule.GetType();
                var fixIt = (System.Action)t.GetProperty("FixIt").GetValue(rule);
                var fixAuto = (bool)t.GetProperty("FixItAutomatic").GetValue(rule);
                if (fixIt == null || !fixAuto) continue;
                try { fixIt(); Debug.Log($"[ProjectSetup] Fixed ({group}) {msg}"); }
                catch (System.Exception e) { Debug.LogWarning($"[ProjectSetup] Fix failed ({group}) {msg}: {e.Message}"); }
            }
        }

        static void LogRemainingIssues(BuildTargetGroup group)
        {
            var rules = GetRules(group);
            int failing = 0;
            foreach (var rule in rules)
            {
                if (!IsFailing(rule, out var isError, out var msg)) continue;
                var line = $"[ProjectSetup] Remaining ({group}) {(isError ? "ERROR" : "warning")}: {msg}";
                if (isError) Debug.LogWarning(line); else Debug.Log(line);
                failing++;
            }
            Debug.Log($"[ProjectSetup] {group}: {rules.Count} validation rules checked, {failing} still failing.");
        }
    }
}

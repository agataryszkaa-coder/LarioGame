using System.Collections.Generic;
using CleanWaters.Level;
using CleanWaters.Sorting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// 1. Save As Prefab: puts the "dock" model inside the Sorting Dock and saves the whole thing
    ///    (dock + bins + table + berth) as Prefabs/Sorting Dock.prefab.
    /// 2. Replace In This Scene: swaps a scene's own Sorting Dock for that prefab, in the same place,
    ///    and reconnects it to the scene (Level Flow, the kayak's hands). Undo with Ctrl+Z.
    /// </summary>
    public static class SortingDockPrefabMenu
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Sorting Dock.prefab";

        [MenuItem("Clean Waters/Sorting Dock/1. Save As Prefab (from this scene)")]
        static void SaveAsPrefab()
        {
            var station = Object.FindFirstObjectByType<SortingStation>(FindObjectsInactive.Include);
            if (station == null) { Say("No Sorting Dock in this scene."); return; }
            var root = station.gameObject;
            if (PrefabUtility.IsPartOfPrefabInstance(root) && PrefabUtility.GetOutermostPrefabInstanceRoot(root) == root)
            {
                Say("This Sorting Dock is already a prefab. To update it, change it and use Overrides → Apply All in the Inspector.");
                return;
            }

            // The dock model goes inside, keeping its place in the world.
            var dock = GameObject.Find("dock");
            if (dock != null && !dock.transform.IsChildOf(root.transform))
                Undo.SetTransformParent(dock.transform, root.transform, "Put dock in Sorting Dock");

            System.IO.Directory.CreateDirectory("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction, out bool ok);
            if (!ok || prefab == null) { Say("Could not save the prefab (see the Console)."); return; }

            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorGUIUtility.PingObject(prefab);
            Say($"Saved {PrefabPath}.\nSave this scene too (Ctrl+S). Then open another level and use\nClean Waters → Sorting Dock → 2. Replace In This Scene With Prefab.");
        }

        [MenuItem("Clean Waters/Sorting Dock/2. Replace In This Scene With Prefab")]
        static void ReplaceInScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Say("Make the prefab first: open Level1_Lecco and use '1. Save As Prefab'."); return; }

            var old = Object.FindFirstObjectByType<SortingStation>(FindObjectsInactive.Include);
            if (old != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(old.gameObject) == prefab)
            {
                Say("This scene already uses the Sorting Dock prefab.");
                return;
            }

            // Remember what the scene connects to the old dock.
            var hands = new Dictionary<int, Object>(); // Hand enum value → hand transform
            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;
            Transform parent = null;
            if (old != null)
            {
                pos = old.transform.position;
                rot = old.transform.rotation;
                parent = old.transform.parent;
                foreach (var g in old.GetComponentsInChildren<SortingGrabber>(true))
                {
                    var so = new SerializedObject(g);
                    hands[so.FindProperty("hand").intValue] = so.FindProperty("handTransform").objectReferenceValue;
                }
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManagerActive());
            Undo.RegisterCreatedObjectUndo(inst, "Add Sorting Dock prefab");
            if (parent != null) inst.transform.SetParent(parent, false);
            inst.transform.SetPositionAndRotation(pos, rot);
            var station = inst.GetComponent<SortingStation>();

            // The kayak's hands for grabbing.
            foreach (var g in inst.GetComponentsInChildren<SortingGrabber>(true))
            {
                var so = new SerializedObject(g);
                if (hands.TryGetValue(so.FindProperty("hand").intValue, out var t) && t != null)
                {
                    so.FindProperty("handTransform").objectReferenceValue = t;
                    so.ApplyModifiedProperties();
                }
            }

            // Level Flow (and anything else) pointing at the old station → the new one.
            int rewired = 0;
            foreach (var flow in Object.FindObjectsByType<LevelFlow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(flow);
                var p = so.FindProperty("station");
                if (p == null) continue;
                p.objectReferenceValue = station;
                so.ApplyModifiedProperties();
                rewired++;
            }

            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            EditorSceneManager.MarkSceneDirty(inst.scene);
            Selection.activeGameObject = inst;
            Say($"Sorting Dock prefab placed where the old dock was. Level Flow reconnected: {rewired}. " +
                (hands.Count == 0 ? "\n⚠ No old dock here: drag the kayak's hand controllers into Hand Transform on both Sorting Grabbers." : "") +
                "\nMove it to the right spot on the water, then Ctrl+S.");
        }

        static UnityEngine.SceneManagement.Scene SceneManagerActive() => UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        static void Say(string msg)
        {
            Debug.Log("[Sorting Dock] " + msg);
            EditorUtility.DisplayDialog("Sorting Dock", msg, "OK");
        }
    }
}

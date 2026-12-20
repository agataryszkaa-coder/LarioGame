using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>Adds bend points to the ferry route ("Point 1", "Point 2"...) evenly between Start and End.</summary>
    public static class FerryRouteMenu
    {
        [MenuItem("Clean Waters/Ferry/Add 2 Route Points")]
        static void AddTwo() => Add(2);

        static void Add(int count)
        {
            var route = GameObject.Find("Ferry Route");
            var start = route != null ? route.transform.Find("Start") : null;
            var end = route != null ? route.transform.Find("End") : null;
            if (start == null || end == null)
            {
                EditorUtility.DisplayDialog("Ferry", "Open the Varenna scene: no \"Ferry Route\" with Start and End found.", "OK");
                return;
            }

            // Old points go first, so the new ones are numbered after them... but here we rebuild a clean set.
            for (int i = route.transform.childCount - 1; i >= 0; i--)
            {
                var c = route.transform.GetChild(i);
                if (c.name.StartsWith("Point")) Undo.DestroyObjectImmediate(c.gameObject);
            }

            GameObject last = null;
            for (int i = 1; i <= count; i++)
            {
                var p = new GameObject($"Point {i}");
                Undo.RegisterCreatedObjectUndo(p, "Add ferry route point");
                p.transform.SetParent(route.transform, false);
                p.transform.position = Vector3.Lerp(start.position, end.position, i / (float)(count + 1));
                p.transform.SetSiblingIndex(start.GetSiblingIndex() + i);
                last = p;
            }

            EditorSceneManager.MarkSceneDirty(route.scene);
            Selection.activeGameObject = last;
            Debug.Log($"[Ferry] Added {count} route points between Start and End. Drag them to shape the curve, then save.");
        }
    }
}

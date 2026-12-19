using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Builds invisible vertical walls along the shore of the selected land objects (e.g. mountains-lecco).
    /// Why: the kayak's height is frozen, so on a gentle mountain slope the collision pushes it "up"
    /// (which it can't move) and it slides into the hill. Upright walls push it back sideways.
    /// Select the land object(s) with colliders, then run the menu. Running it again replaces the old walls.
    /// </summary>
    public static class ShoreWallBuilder
    {
        const string RootName = "Shore Walls (generated)";
        const float Cell = 2f;          // m, grid step
        const float LandAbove = 0.15f;  // m above water = land
        const float WallBottom = -1f, WallTop = 3f;

        [MenuItem("Clean Waters/Shore Walls/Build From Selected Land")]
        static void Build()
        {
            var colliders = new List<Collider>();
            foreach (var go in Selection.gameObjects)
                foreach (var c in go.GetComponentsInChildren<Collider>())
                    if (!c.isTrigger && c.enabled) colliders.Add(c);
            if (colliders.Count == 0)
            {
                EditorUtility.DisplayDialog("Shore Walls", "Select the land object(s) first (e.g. mountains-lecco). They need a collider (Generate Colliders on the model).", "OK");
                return;
            }

            // Area to scan: the water surface, or else the land bounds.
            Bounds area = colliders[0].bounds;
            foreach (var c in colliders) area.Encapsulate(c.bounds);
            var water = GameObject.Find("Water");
            if (water != null && water.TryGetComponent<Renderer>(out var wr))
            {
                area.min = new Vector3(Mathf.Max(area.min.x, wr.bounds.min.x), area.min.y, Mathf.Max(area.min.z, wr.bounds.min.z));
                area.max = new Vector3(Mathf.Min(area.max.x, wr.bounds.max.x), area.max.y, Mathf.Min(area.max.z, wr.bounds.max.z));
            }

            int nx = Mathf.CeilToInt(area.size.x / Cell), nz = Mathf.CeilToInt(area.size.z / Cell);
            if (nx <= 0 || nz <= 0 || (long)nx * nz > 400000)
            {
                EditorUtility.DisplayDialog("Shore Walls", $"Area too big or empty ({nx} x {nz} cells).", "OK");
                return;
            }

            Physics.SyncTransforms();
            float top = area.max.y + 10f;
            var land = new bool[nx, nz];
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    var p = new Vector3(area.min.x + (x + 0.5f) * Cell, top, area.min.z + (z + 0.5f) * Cell);
                    var ray = new Ray(p, Vector3.down);
                    float best = float.NegativeInfinity;
                    foreach (var c in colliders)
                        if (c.Raycast(ray, out var hit, top + 50f) && hit.point.y > best) best = hit.point.y;
                    land[x, z] = best > LandAbove;
                }

            var old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Shore Walls");

            int walls = 0;
            float h = WallTop - WallBottom;
            for (int z = 0; z < nz; z++)
            {
                int start = -1;
                for (int x = 0; x <= nx; x++)
                {
                    bool edge = x < nx && land[x, z] && TouchesWater(land, x, z, nx, nz);
                    if (edge && start < 0) start = x;
                    if (!edge && start >= 0)
                    {
                        int len = x - start;
                        var col = root.AddComponent<BoxCollider>();
                        col.center = new Vector3(area.min.x + (start + len * 0.5f) * Cell, WallBottom + h * 0.5f, area.min.z + (z + 0.5f) * Cell);
                        col.size = new Vector3(len * Cell, h, Cell);
                        walls++;
                        start = -1;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log($"[Shore Walls] {walls} invisible wall boxes along the shore ({nx} x {nz} cells of {Cell} m). Save the scene (Ctrl+S). Ctrl+Z undoes it.", root);
        }

        static bool TouchesWater(bool[,] land, int x, int z, int nx, int nz)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    int a = x + dx, b = z + dz;
                    if (a < 0 || b < 0 || a >= nx || b >= nz) continue;
                    if (!land[a, b]) return true;
                }
            return false;
        }
    }

}

using System.Collections.Generic;
using CleanWaters.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>Lake map fixes in Prefabs/Kayak (run from the Clean Waters → Kayak menu).</summary>
    static class LakeMapFixMenu
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Kayak.prefab";
        const string OutlineDir = "Assets/_Project/Models/map_level/Outlines";
        const string OutlineMatPath = "Assets/_Project/Materials/MapIslandOutline.mat";
        const int PointableLayer = 7;
        const float OutlineWidth = 0.008f; // metres
        const float OutlineLift = 0.002f;  // metres above the island, so it is not hidden inside it

        /// <summary>
        /// The floating-island model sat next to "Map" (the part the lake map hides and shows), so it was visible all
        /// the time. Moves it inside "Map" and puts it on the Overlay layer (the only one drawn while the map is open).
        /// </summary>
        [MenuItem("Clean Waters/Kayak/Put Island Model Inside Lake Map")]
        static void Fix()
        {
            Edit((lakeMap, map, overlay) =>
            {
                int moved = 0;
                for (int i = lakeMap.childCount - 1; i >= 0; i--)
                {
                    var child = lakeMap.GetChild(i);
                    if (child == map || child.GetComponentInChildren<Renderer>(true) == null) continue;
                    child.SetParent(map, true);
                    child.SetAsFirstSibling();
                    moved++;
                }
                foreach (var r in map.GetComponentsInChildren<Renderer>(true))
                    if (r.GetComponentInParent<Canvas>(true) == null) r.gameObject.layer = overlay;
                Debug.Log("[Lake Map] Moved " + moved + " model(s) inside Lake Map/Map.");
            });
        }

        /// <summary>
        /// Each area uses its island piece (Island_Lecco…): pointing works on the piece's real shape and a white outline
        /// of the piece shows on hover (the old circles are hidden). The "Lake map" title goes. Grip turns the island.
        /// </summary>
        [MenuItem("Clean Waters/Kayak/Build Island Map (outlines + turning)")]
        static void BuildIslandMap()
        {
            Edit((lakeMap, map, overlay) =>
            {
                var island = map.Find("floating-island");
                if (island == null) island = map.Find("Spin/floating-island"); // built before
                if (island == null) { Debug.LogError("[Lake Map] Lake Map/Map/floating-island not found. Run 'Put Island Model Inside Lake Map' first."); return; }

                // 1. No "Lake map" title.
                foreach (var t in map.GetComponentsInChildren<TMP_Text>(true))
                {
                    string s = t.text.Trim().ToLowerInvariant();
                    if (s == "lake map" || s == "mappa del lago" || s == "mappa")
                    {
                        t.gameObject.SetActive(false);
                        Debug.Log("[Lake Map] Hid title '" + t.name + "'.");
                    }
                }

                foreach (var lt in map.GetComponentsInChildren<CleanWaters.UI.LocalizedText>(true))
                    if (new SerializedObject(lt).FindProperty("lineId").stringValue == "UI_LAKE_MAP")
                    {
                        lt.gameObject.SetActive(false);
                        Debug.Log("[Lake Map] Hid title '" + lt.name + "'.");
                    }

                // 2. Pivot in the island's middle; island + areas + markers turn together.
                var spin = map.Find("Spin");
                if (spin == null)
                {
                    spin = new GameObject("Spin").transform;
                    spin.SetParent(map, false);
                    var rs = island.GetComponentsInChildren<Renderer>(true);
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    spin.position = new Vector3(b.center.x, island.position.y, b.center.z);
                    spin.rotation = Quaternion.identity;
                    spin.gameObject.layer = overlay;
                    spin.SetSiblingIndex(island.GetSiblingIndex());
                }
                var toSpin = new List<Transform> { island };
                foreach (Transform child in map)
                    if (child != spin && (child.GetComponent<MapArea>() != null || child.GetComponent<MapStoryMarker>() != null))
                        toSpin.Add(child);
                foreach (var t in toSpin) t.SetParent(spin, true);

                var spinner = Get<MapSpinner>(map.gameObject);
                var sso = new SerializedObject(spinner);
                sso.FindProperty("pivot").objectReferenceValue = spin;
                sso.ApplyModifiedPropertiesWithoutUndo();

                // 3. Areas → island pieces.
                var mat = OutlineMaterial();
                if (!AssetDatabase.IsValidFolder(OutlineDir)) AssetDatabase.CreateFolder("Assets/_Project/Models/map_level", "Outlines");
                foreach (var area in spin.GetComponentsInChildren<MapArea>(true))
                {
                    string city = area.name.Replace("Area", "").Trim();
                    var piece = FindPiece(island, city);
                    if (piece == null) { Debug.LogWarning("[Lake Map] No Island_" + city + " piece for " + area.name + ": left as it was."); continue; }
                    var mesh = piece.GetComponent<MeshFilter>().sharedMesh;

                    var aso = new SerializedObject(area);
                    foreach (var field in new[] { "area", "outline" })
                    {
                        var p = aso.FindProperty(field);
                        var obj = p.objectReferenceValue;
                        var go = obj is Component c ? c.gameObject : obj as GameObject;
                        if (go != null) go.SetActive(false); // the old double circle
                        p.objectReferenceValue = null;
                    }
                    foreach (var col in area.GetComponents<Collider>()) col.enabled = false;

                    var hit = Child(area.transform, "Island Hit", piece, PointableLayer);
                    var mc = Get<MeshCollider>(hit.gameObject);
                    mc.sharedMesh = mesh;

                    var outline = Child(area.transform, "Island Outline", piece, overlay);
                    var mf = Get<MeshFilter>(outline.gameObject);
                    var mr = Get<MeshRenderer>(outline.gameObject);
                    var om = OutlineMesh(mesh, piece, city);
                    mf.sharedMesh = om != null ? om : mesh;
                    mr.sharedMaterial = om != null ? mat : HullMaterial();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    outline.gameObject.SetActive(false);

                    aso.FindProperty("hoverOutline").objectReferenceValue = outline.gameObject;
                    aso.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[Lake Map] " + area.name + " → " + piece.name);
                }
            });
        }

        /// <summary>Close button with the teal polygon picture; locked city names and cards turn grey.</summary>
        [MenuItem("Clean Waters/Kayak/Style Lake Map (button + grey locked)")]
        static void StyleMap()
        {
            Edit((lakeMap, map, overlay) =>
            {
                var lm = lakeMap.GetComponent<LakeMap>();
                var lso = new SerializedObject(lm);

                // Close button → teal picture (same as the characters' Buy button).
                var close = lso.FindProperty("closeButton").objectReferenceValue as CleanWaters.UI.WorldButton;
                if (close != null)
                {
                    var normal = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/btn_bg_hover 1.png");
                    var hover = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/btn_bg_hover_hover.png");
                    var img = close.GetComponent<UnityEngine.UI.Image>();
                    var rt = (RectTransform)close.transform;
                    if (img != null && normal != null)
                    {
                        img.sprite = normal;
                        img.type = UnityEngine.UI.Image.Type.Simple;
                        img.color = Color.white;
                        var size = rt.sizeDelta;
                        rt.sizeDelta = new Vector2(size.y * normal.rect.width / normal.rect.height, size.y); // picture's shape, same height
                        var bso = new SerializedObject(close);
                        bso.FindProperty("normalColor").colorValue = Color.white;
                        bso.FindProperty("hoverColor").colorValue = Color.white;
                        bso.FindProperty("hoverSprite").objectReferenceValue = hover;
                        bso.ApplyModifiedPropertiesWithoutUndo();
                        var box = close.GetComponent<BoxCollider>();
                        if (box != null) box.size = new Vector3(rt.sizeDelta.x, rt.sizeDelta.y, box.size.z);
                        foreach (var t in close.GetComponentsInChildren<TMP_Text>(true)) { t.color = Color.white; t.fontStyle = FontStyles.Bold; }
                        Debug.Log("[Lake Map] Close button: teal picture, " + rt.sizeDelta);
                    }
                }

                // Preview card background turns grey for locked areas.
                var card = lso.FindProperty("previewCard").objectReferenceValue as Transform;
                if (card != null)
                {
                    UnityEngine.UI.Graphic bg = null;
                    var panel = card.Find("Panel");
                    if (panel != null) bg = panel.GetComponent<UnityEngine.UI.Graphic>();
                    if (bg == null) bg = card.GetComponentInChildren<UnityEngine.UI.Image>(true);
                    lso.FindProperty("previewBackground").objectReferenceValue = bg;
                    if (bg != null)
                    {
                        var r = (RectTransform)bg.transform;
                        var canvas = bg.GetComponentInParent<Canvas>(true);
                        Debug.Log("[Lake Map] Preview card background '" + bg.name + "': " + r.rect.size + " units, world " +
                                  (r.rect.size.x * r.lossyScale.x).ToString("0.000") + " × " + (r.rect.size.y * r.lossyScale.y).ToString("0.000") + " m, canvas " + (canvas != null ? canvas.name : "-"));
                    }
                    lso.ApplyModifiedPropertiesWithoutUndo();
                }

                // City name backgrounds turn grey for locked areas.
                foreach (var area in map.GetComponentsInChildren<MapArea>(true))
                {
                    var nameBg = area.transform.Find("Name/Background");
                    if (nameBg == null) continue;
                    var aso = new SerializedObject(area);
                    aso.FindProperty("nameBackground").objectReferenceValue = nameBg.GetComponent<UnityEngine.UI.Graphic>();
                    aso.ApplyModifiedPropertiesWithoutUndo();
                }
            });
        }

        static void Edit(System.Action<Transform, Transform, int> change)
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var lakeMap = root.transform.Find("Lake Map");
                var map = lakeMap != null ? lakeMap.Find("Map") : null;
                if (map == null) { Debug.LogError("[Lake Map] 'Lake Map/Map' not found in the Kayak prefab."); return; }
                int overlay = 9;
                var lm = lakeMap.GetComponent<LakeMap>();
                if (lm != null) overlay = new SerializedObject(lm).FindProperty("overlayLayer").intValue;
                change(lakeMap, map, overlay);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static T Get<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

        static Transform FindPiece(Transform island, string city)
        {
            foreach (var t in island.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Island_" + city, System.StringComparison.OrdinalIgnoreCase) && t.GetComponent<MeshFilter>() != null)
                    return t;
            return null;
        }

        /// <summary>A child placed exactly over the island piece (same position, turn and size).</summary>
        static Transform Child(Transform parent, string name, Transform match, int layer)
        {
            var t = parent.Find(name);
            if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
            t.position = match.position;
            t.rotation = match.rotation;
            var ps = parent.lossyScale;
            var ms = match.lossyScale;
            t.localScale = new Vector3(ms.x / ps.x, ms.y / ps.y, ms.z / ps.z);
            t.gameObject.layer = layer;
            return t;
        }

        /// <summary>
        /// A thin white band along the piece's open edge (its shoreline), made once and saved as an asset.
        /// A closed piece (no open edge) gets an "inverted hull" instead (same mesh, drawn bigger behind).
        /// </summary>
        static Mesh OutlineMesh(Mesh source, Transform piece, string city)
        {
            string path = OutlineDir + "/Island_" + city + "_outline.asset";
            var verts = source.vertices;
            var tris = source.triangles;

            // Open edges = edges used by one triangle only (vertices welded by position).
            var weld = new Dictionary<Vector3, int>();
            var ids = new int[verts.Length];
            var pos = new List<Vector3>();
            for (int i = 0; i < verts.Length; i++)
            {
                var key = new Vector3(Mathf.Round(verts[i].x * 1e4f), Mathf.Round(verts[i].y * 1e4f), Mathf.Round(verts[i].z * 1e4f));
                if (!weld.TryGetValue(key, out int id)) { id = pos.Count; weld[key] = id; pos.Add(verts[i]); }
                ids[i] = id;
            }
            var edges = new Dictionary<(int, int), (int count, int third)>();
            for (int i = 0; i < tris.Length; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = ids[tris[i + k]], b = ids[tris[i + (k + 1) % 3]], c = ids[tris[i + (k + 2) % 3]];
                    var e = a < b ? (a, b) : (b, a);
                    edges[e] = edges.TryGetValue(e, out var v) ? (v.count + 1, v.third) : (1, c);
                }

            float scale = Mathf.Max(0.0001f, piece.lossyScale.x);
            float w = OutlineWidth / scale, lift = OutlineLift / scale;
            Vector3 up = piece.InverseTransformDirection(Vector3.up).normalized;

            var mv = new List<Vector3>();
            var mt = new List<int>();
            foreach (var kv in edges)
            {
                if (kv.Value.count != 1) continue;
                Vector3 a = pos[kv.Key.Item1], b = pos[kv.Key.Item2], c = pos[kv.Value.third];
                Vector3 dir = Vector3.ProjectOnPlane(b - a, up);
                if (dir.sqrMagnitude < 1e-12f) continue;
                dir.Normalize();
                Vector3 outDir = Vector3.Cross(dir, up).normalized;
                if (Vector3.Dot(outDir, Vector3.ProjectOnPlane(c - a, up)) > 0f) outDir = -outDir;
                // A little past both ends so neighbouring pieces overlap at the corners.
                Vector3 a0 = a - dir * w * 0.5f + up * lift, b0 = b + dir * w * 0.5f + up * lift;
                int s = mv.Count;
                mv.Add(a0 - outDir * w * 0.3f); mv.Add(b0 - outDir * w * 0.3f);
                mv.Add(a0 + outDir * w); mv.Add(b0 + outDir * w);
                mt.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 });
            }

            if (mv.Count == 0)
            {
                Debug.Log("[Lake Map] Island_" + city + " is closed: using an inverted-hull outline.");
                return null;
            }
            var mesh = new Mesh();
            mesh.indexFormat = mv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(mv);
            mesh.SetTriangles(mt, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.name = "Island_" + city + "_outline";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Material HullMaterial()
        {
            const string p = "Assets/_Project/Materials/MapIslandOutlineHull.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m != null) return m;
            m = new Material(Shader.Find("CleanWaters/BinOutline"));
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Width", OutlineWidth);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        static Material OutlineMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Cull", 0f); // both sides
            AssetDatabase.CreateAsset(mat, OutlineMatPath);
            return mat;
        }
    }
}

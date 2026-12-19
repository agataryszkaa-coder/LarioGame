using System.Collections.Generic;
using System.Text;
using CleanWaters.Sorting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Moves the working Sorting Dock (scripts: SortingStation, SortingBin) onto the new dock and bin models
    /// placed by hand in the scene (dock, glass, indifferent, multileggero, raee).
    ///  - Each bin's pointer collider, Mouth and Glow are fitted to its new bin model; the old box Body/Lid are hidden.
    ///  - The station root (Berth + Table) goes into the water facing the row of bins, on the open-water side.
    ///  - The old greybox pontoons, flag pole and table leg are hidden (not deleted).
    /// Works on the open scene with Undo (Ctrl+Z), then save the scene.
    /// </summary>
    public static class SortingDockFitter
    {
        const float BerthGap = 2.2f;      // m of water between the dock edge and the player's seat
        const float CheckRadius = 2.5f;   // m, how much free water the berth needs around it

        static readonly Dictionary<string, string> ModelForBin = new Dictionary<string, string>
        {
            { "Multileggero", "multileggero" },
            { "Vetro", "glass" },
            { "Indifferenziato", "indifferent" },
            { "RAEE", "raee" },
        };

        static readonly string[] OldDockParts = { "Pontoon Left", "Pontoon Right", "Pontoon Front", "Flag Pole", "Table Leg" };

        [MenuItem("Clean Waters/Sorting Dock/Fit To New Models")]
        static void FitAuto() => Fit(0);

        [MenuItem("Clean Waters/Sorting Dock/Fit To New Models (berth on the other side)")]
        static void FitOtherSide() => Fit(-1);

        static void Fit(int sideChoice)
        {
            var station = Object.FindFirstObjectByType<SortingStation>(FindObjectsInactive.Include);
            if (station == null) { Fail("No SortingStation (Sorting Dock) in the open scene."); return; }

            var dockModel = FindByName("dock");
            if (dockModel == null) { Fail("No object called 'dock' (the new dock model) in the open scene."); return; }

            var stationSo = new SerializedObject(station);
            var binsProp = stationSo.FindProperty("bins");
            var bins = new List<SortingBin>();
            for (int i = 0; i < binsProp.arraySize; i++)
                if (binsProp.GetArrayElementAtIndex(i).objectReferenceValue is SortingBin b) bins.Add(b);
            if (bins.Count == 0) { Fail("The Sorting Dock has no bins in its Bins list."); return; }

            var models = new Dictionary<SortingBin, Transform>();
            foreach (var bin in bins)
            {
                string key = bin.Type.ToString();
                if (!ModelForBin.TryGetValue(key, out var modelName)) { Fail($"Don't know which model goes with bin type {key}."); return; }
                var model = FindByName(modelName);
                if (model == null) { Fail($"No object called '{modelName}' (new {key} bin model) in the open scene."); return; }
                models[bin] = model;
            }

            Undo.SetCurrentGroupName("Fit Sorting Dock To New Models");
            int group = Undo.GetCurrentGroup();
            var log = new StringBuilder("Sorting Dock fitted to the new models:\n");

            // 1. Where is the row of bins, and which side of it is open water?
            Vector3 centroid = Vector3.zero;
            foreach (var m in models.Values) centroid += WorldBounds(m).center;
            centroid /= models.Count;
            centroid.y = 0f;

            Vector3 rowDir = RowDirection(new List<Transform>(models.Values), dockModel);
            Vector3 perp = Vector3.Cross(Vector3.up, rowDir).normalized;

            var ignore = new HashSet<Transform> { station.transform, dockModel };
            foreach (var m in models.Values) ignore.Add(m);
            var kayak = GameObject.Find("Kayak");
            if (kayak != null) ignore.Add(kayak.transform);

            Physics.SyncTransforms();
            Vector3 bestSide = perp, otherSide = -perp;
            float scoreA = SideScore(centroid, perp, dockModel, models.Values, ignore, out var berthA);
            float scoreB = SideScore(centroid, -perp, dockModel, models.Values, ignore, out var berthB);
            Vector3 berthPos = berthA;
            if (scoreB < scoreA) { bestSide = -perp; otherSide = perp; berthPos = berthB; }
            if (sideChoice < 0)
            {
                bestSide = otherSide;
                berthPos = bestSide == perp ? berthA : berthB;
            }
            log.AppendLine($"  Berth side scores (lower = more open water): {scoreA:0.#} / {scoreB:0.#}" +
                           (sideChoice < 0 ? " → forced the other side" : ""));

            // 2. Station root (Berth at local 0, Table in front) into the water, facing the bins.
            var root = station.transform;
            Undo.RecordObject(root, "Move Sorting Dock");
            root.position = new Vector3(berthPos.x, 0f, berthPos.z);
            root.rotation = Quaternion.LookRotation(-bestSide, Vector3.up);
            log.AppendLine($"  Berth (kayak) at {root.position}, facing the bins.");

            // 3. Hide the old greybox dock pieces.
            foreach (var partName in OldDockParts)
            {
                var part = FindChild(root, partName);
                if (part == null) continue;
                Undo.RecordObject(part.gameObject, "Hide old dock part");
                part.gameObject.SetActive(false);
            }

            // 4. Each bin onto its new model. Bins are fitted after the root moved (they are its children).
            foreach (var bin in bins)
            {
                var model = models[bin];
                Quaternion frame = YawOf(model);
                var local = LocalBounds(model, frame);              // bounds in the model's yaw frame
                Vector3 bottom = frame * new Vector3(local.center.x, local.min.y, local.center.z);
                Vector3 top = frame * new Vector3(local.center.x, local.max.y, local.center.z);

                var bt = bin.transform;
                Undo.RecordObject(bt, "Move bin");
                bt.SetPositionAndRotation(bottom, frame);
                bt.localScale = Vector3.one;
                Vector3 centerLocal = new Vector3(0f, local.size.y * 0.5f, 0f);

                var col = bin.GetComponent<BoxCollider>();
                if (col != null)
                {
                    Undo.RecordObject(col, "Fit bin collider");
                    col.center = centerLocal;
                    col.size = local.size * 1.05f;
                }

                var binSo = new SerializedObject(bin);
                var mouth = binSo.FindProperty("mouth").objectReferenceValue as Transform;
                if (mouth != null)
                {
                    Undo.RecordObject(mouth, "Move mouth");
                    mouth.position = top + Vector3.up * 0.05f;
                }

                var glow = binSo.FindProperty("glow").objectReferenceValue as GameObject;
                if (glow != null)
                {
                    Undo.RecordObject(glow.transform, "Fit glow");
                    glow.transform.localPosition = centerLocal;
                    glow.transform.localRotation = Quaternion.identity;
                    glow.transform.localScale = local.size * 1.08f;
                }

                // Old box body and lid: hidden. A lid in the new model (child named "*lid*") flaps instead, if there is one.
                var body = FindChild(bt, "Body");
                if (body != null) { Undo.RecordObject(body.gameObject, "Hide old body"); body.gameObject.SetActive(false); }
                var lidProp = binSo.FindProperty("lid");
                var oldLid = lidProp.objectReferenceValue as Transform;
                if (oldLid != null && oldLid.IsChildOf(bt)) { Undo.RecordObject(oldLid.gameObject, "Hide old lid"); oldLid.gameObject.SetActive(false); }
                var newLid = FindChildContaining(model, "lid");
                lidProp.objectReferenceValue = newLid;
                binSo.ApplyModifiedProperties();

                log.AppendLine($"  {bin.name} → {model.name}: size {local.size.x:0.00} x {local.size.y:0.00} x {local.size.z:0.00} m, " +
                               $"mouth at {top.y + 0.05f:0.00} m high, lid: {(newLid != null ? newLid.name : "none (no flap)")}");
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(station.gameObject.scene);
            Selection.activeGameObject = station.gameObject;
            log.AppendLine("Check it in the Scene view, then save the scene (Ctrl+S). Ctrl+Z undoes all of it.");
            Debug.Log(log.ToString(), station);
        }

        // ---------- helpers ----------

        static void Fail(string msg)
        {
            Debug.LogWarning("[Sorting Dock] " + msg);
            EditorUtility.DisplayDialog("Fit Sorting Dock", msg, "OK");
        }

        /// <summary>The new models live under "lecco-layout"; look there first, then anywhere in the scene.</summary>
        static Transform FindByName(string name)
        {
            var layout = GameObject.Find("lecco-layout");
            if (layout != null)
                foreach (var t in layout.GetComponentsInChildren<Transform>())
                    if (t.name == name && t.GetComponentInChildren<Renderer>() != null) return t;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (t.name == name && t.GetComponentInChildren<Renderer>() != null) return t;
            return null;
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static Transform FindChildContaining(Transform root, string part)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.ToLowerInvariant().Contains(part)) return t;
            return null;
        }

        /// <summary>Yaw-only rotation of a model (its tilt is ignored, so bins stand upright).</summary>
        static Quaternion YawOf(Transform t)
        {
            Vector3 f = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            if (f.sqrMagnitude < 0.01f) f = Vector3.ProjectOnPlane(t.up, Vector3.up);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            return Quaternion.LookRotation(f.normalized, Vector3.up);
        }

        /// <summary>All mesh-bounds corners of a model, in world space.</summary>
        static List<Vector3> Corners(Transform model)
        {
            var pts = new List<Vector3>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                Bounds b;
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) b = smr.sharedMesh.bounds;
                else
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    b = mf.sharedMesh.bounds;
                }
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    pts.Add(r.transform.TransformPoint(c));
                }
            }
            if (pts.Count == 0) pts.Add(model.position);
            return pts;
        }

        static Bounds WorldBounds(Transform model)
        {
            var pts = Corners(model);
            var b = new Bounds(pts[0], Vector3.zero);
            foreach (var p in pts) b.Encapsulate(p);
            return b;
        }

        /// <summary>Bounds of a model measured in a rotated frame (size along the frame's axes, center in world-rotated offsets).</summary>
        static Bounds LocalBounds(Transform model, Quaternion frame)
        {
            var inv = Quaternion.Inverse(frame);
            var pts = Corners(model);
            var b = new Bounds(inv * pts[0], Vector3.zero);
            foreach (var p in pts) b.Encapsulate(inv * p);
            return b;
        }

        /// <summary>Horizontal direction along the row of bins (or along the dock's long side if the bins don't make a row).</summary>
        static Vector3 RowDirection(List<Transform> binModels, Transform dock)
        {
            float best = 0f;
            Vector3 dir = Vector3.zero;
            for (int i = 0; i < binModels.Count; i++)
                for (int j = i + 1; j < binModels.Count; j++)
                {
                    Vector3 d = binModels[j].position - binModels[i].position;
                    d.y = 0f;
                    if (d.sqrMagnitude > best) { best = d.sqrMagnitude; dir = d; }
                }
            if (best > 0.25f) return dir.normalized;

            var db = LocalBounds(dock, YawOf(dock));
            Vector3 f = YawOf(dock) * Vector3.forward, r = YawOf(dock) * Vector3.right;
            return db.size.z >= db.size.x ? f : r;
        }

        /// <summary>Puts a berth on one side of the dock and scores it: land or objects around it score high.</summary>
        static float SideScore(Vector3 centroid, Vector3 side, Transform dock, IEnumerable<Transform> binModels,
                               HashSet<Transform> ignore, out Vector3 berth)
        {
            float edge = 0f;
            foreach (var p in Corners(dock)) edge = Mathf.Max(edge, Vector3.Dot(p - centroid, side));
            foreach (var m in binModels)
                foreach (var p in Corners(m)) edge = Mathf.Max(edge, Vector3.Dot(p - centroid, side));
            berth = centroid + side * (edge + BerthGap);
            berth.y = 0f;

            float score = 0f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = berth + side * (k * CheckRadius);
                if (Physics.Raycast(p + Vector3.up * 80f, Vector3.down, out var hit, 100f, ~0, QueryTriggerInteraction.Ignore)
                    && !Ignored(hit.collider, ignore) && hit.point.y > 0.3f)
                    score += 10f;
                foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.5f, CheckRadius, ~0, QueryTriggerInteraction.Ignore))
                    if (!Ignored(c, ignore) && c.bounds.max.y > 0.3f) score += k == 0 ? 3f : 1f;
            }
            return score;
        }

        static bool Ignored(Collider c, HashSet<Transform> ignore)
        {
            for (var t = c.transform; t != null; t = t.parent)
                if (ignore.Contains(t)) return true;
            return false;
        }
    }
}

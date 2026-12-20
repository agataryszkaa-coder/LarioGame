using System.Collections.Generic;
using CleanWaters.Core;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Sorting
{
    /// <summary>
    /// One sorting station (Multileggero, Vetro, Indifferenziato, RAEE): colour + icon + word,
    /// never colour alone (GDD accessibility). Items are dropped in by hand, or by pointing
    /// at the bin and clicking the trigger.
    /// </summary>
    public class SortingBin : MonoBehaviour, IPointerTarget
    {
        [SerializeField] BinType binType;
        [SerializeField] SortingStation station;

        [Tooltip("Where items disappear into the bin (top opening).")]
        [SerializeField] Transform mouth;

        [Header("Feedback")]
        [Tooltip("Lid that flaps open on a right answer (pivot at the hinge).")]
        [SerializeField] Transform lid;
        [SerializeField] float lidOpenAngle = -70f;
        [SerializeField, Min(0.1f)] float lidFlapSeconds = 0.7f;
        [Tooltip("Turned on to glow when this is the right bin after 2 wrong tries, or when pointed at.")]
        [SerializeField] GameObject glow;
        [SerializeField] AudioSource rightSound;
        [SerializeField] AudioSource wrongSound;

        [Header("Outline (on the bin model)")]
        [Tooltip("Renderers of the bin's model to outline when pointed at. Empty = found automatically: the model around the Mouth.")]
        [SerializeField] Renderer[] outlineRenderers;
        [SerializeField] Color hoverColor = Color.white;
        [Tooltip("Outline colour when this is the right bin after 2 wrong tries.")]
        [SerializeField] Color hintColor = new Color(1f, 0.95f, 0.2f);
        [SerializeField, Min(0f)] float outlineWidth = 0.025f;

        [Header("Model")]
        [Tooltip("On: the area you point at is the bin model's own shape (its mesh), not a box.")]
        [SerializeField] bool colliderFromModel = true;
        [Tooltip("The old floating name tag (child called \"Label\").")]
        [SerializeField] bool showLabel = false;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int WidthId = Shader.PropertyToID("_Width");
        static readonly Dictionary<Mesh, Mesh> smoothed = new Dictionary<Mesh, Mesh>();

        readonly List<Renderer> outlines = new List<Renderer>();
        MaterialPropertyBlock block;
        float lidTime = -1f;
        Quaternion lidClosed;
        bool hintOn;
        int pointedBy;

        public BinType Type => binType;
        public Transform Mouth => mouth;
        public bool IsHinting => hintOn;

        public bool IsPointable => station != null && station.CanDrop;

        void Awake()
        {
            if (lid != null) lidClosed = lid.localRotation;
            if (!showLabel)
            {
                var label = transform.Find("Label");
                if (label != null) label.gameObject.SetActive(false);
            }
            var model = ModelRenderers();
            BuildOutline(model);
            if (colliderFromModel) BuildColliders(model);
            RefreshGlow();
        }

        void Update()
        {
            if (lidTime < 0f || lid == null) return;
            lidTime += Time.deltaTime;
            float k = Mathf.Clamp01(lidTime / lidFlapSeconds);
            float angle = Mathf.Sin(k * Mathf.PI) * lidOpenAngle; // open then close
            lid.localRotation = lidClosed * Quaternion.Euler(angle, 0f, 0f);
            if (k >= 1f) lidTime = -1f;
        }

        public void PlayRight()
        {
            lidTime = 0f;
            SoundMix.Play(rightSound, SoundChannel.Effects);
        }

        public void PlayWrong()
        {
            SoundMix.Play(wrongSound, SoundChannel.Effects); // soft, never a buzzer (GDD)
        }

        public void SetHint(bool on)
        {
            hintOn = on;
            RefreshGlow();
        }

        public void OnPointerEnter(Hand hand)
        {
            pointedBy++;
            RefreshGlow();
        }

        public void OnPointerExit(Hand hand)
        {
            pointedBy = Mathf.Max(0, pointedBy - 1);
            RefreshGlow();
        }

        public void OnPointerClick(Hand hand) => station.DropCurrentInto(this);

        void RefreshGlow()
        {
            bool on = hintOn || pointedBy > 0;
            if (outlines.Count == 0)
            {
                if (glow != null) glow.SetActive(on); // old box bins: the glow box
                return;
            }

            if (glow != null) glow.SetActive(false);
            block ??= new MaterialPropertyBlock();
            block.SetColor(ColorId, pointedBy > 0 ? hoverColor : hintColor);
            block.SetFloat(WidthId, outlineWidth);
            foreach (var r in outlines)
            {
                if (r == null) continue;
                r.SetPropertyBlock(block);
                r.enabled = on;
            }
        }

        // ---------- outline ----------

        /// <summary>
        /// The bin's model: the Outline Renderers list if filled, else a model placed inside this bin
        /// (any mesh except the old Body/Lid/Glow/Label pieces), else the model in the scene around the Mouth.
        /// </summary>
        Renderer[] ModelRenderers()
        {
            if (outlineRenderers != null && outlineRenderers.Length > 0) return outlineRenderers;
            var own = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                if (!IsOldPart(r.transform)) own.Add(r);
            return own.Count > 0 ? own.ToArray() : FindModelRenderers();
        }

        bool IsOldPart(Transform t)
        {
            for (; t != null && t != transform; t = t.parent)
            {
                if (t.name == "Body" || t.name == "Lid Pivot" || t.name == "Lid" || t.name == "Label" || t.name.StartsWith("Outline")) return true;
                if (glow != null && t == glow.transform) return true;
                if (lid != null && t == lid) return true;
            }
            return false;
        }

        /// <summary>Pointing area = the model's shape. Replaces the bin's box collider.</summary>
        void BuildColliders(Renderer[] model)
        {
            int made = 0;
            foreach (var r in model)
            {
                if (r == null || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                GameObject holder;
                if (r.transform.IsChildOf(transform)) holder = r.gameObject;
                else
                {
                    // Model sits elsewhere in the scene: a copy of its shape inside the bin, so pointing finds this bin.
                    holder = new GameObject("Collider (runtime)");
                    holder.transform.SetParent(transform, false);
                    holder.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    var ls = transform.lossyScale;
                    var rs = r.transform.lossyScale;
                    holder.transform.localScale = new Vector3(rs.x / ls.x, rs.y / ls.y, rs.z / ls.z);
                }
                holder.layer = gameObject.layer;
                var mc = holder.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = true;      // needed for a trigger; a bin is close to its convex shape anyway
                mc.isTrigger = true;   // only for pointing, nothing bumps into it
                made++;
            }
            if (made > 0)
                foreach (var box in GetComponents<BoxCollider>()) box.enabled = false;
        }

        void BuildOutline(Renderer[] sources)
        {
            var material = Resources.Load<Material>("BinOutline");
            if (material == null) return;
            foreach (var src in sources)
            {
                if (src == null || !src.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var mesh = SmoothNormals(mf.sharedMesh);
                var go = new GameObject("Outline (runtime)");
                go.layer = src.gameObject.layer;
                go.transform.SetParent(src.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mats = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.enabled = false;
                outlines.Add(mr);
            }
        }

        /// <summary>The bin model in the scene: the small mesh renderers around the Mouth (not part of the dock or trash).</summary>
        Renderer[] FindModelRenderers()
        {
            var found = new List<Renderer>();
            if (mouth == null) return found.ToArray();
            Vector3 p = mouth.position + Vector3.down * 0.15f;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.transform.IsChildOf(transform)) continue;
                if (station != null && r.transform.IsChildOf(station.transform)) continue;
                if (r.GetComponentInParent<TrashItem>() != null) continue;
                var b = r.bounds;
                if (b.size.magnitude > 4f) continue; // the dock, the land
                b.Expand(0.1f);
                if (b.Contains(p)) found.Add(r);
            }
            return found.ToArray();
        }

        /// <summary>Copy of the mesh with averaged normals, so the outline has no gaps at the hard low-poly edges.</summary>
        static Mesh SmoothNormals(Mesh src)
        {
            if (!src.isReadable) return src;
            if (smoothed.TryGetValue(src, out var done)) return done;
            var mesh = Instantiate(src);
            var v = mesh.vertices;
            var n = mesh.normals;
            if (n == null || n.Length != v.Length) { smoothed[src] = src; return src; }
            var sum = new Dictionary<Vector3Int, Vector3>();
            var keys = new Vector3Int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                keys[i] = new Vector3Int(Mathf.RoundToInt(v[i].x * 10000f), Mathf.RoundToInt(v[i].y * 10000f), Mathf.RoundToInt(v[i].z * 10000f));
                sum.TryGetValue(keys[i], out var s);
                sum[keys[i]] = s + n[i];
            }
            for (int i = 0; i < v.Length; i++) n[i] = sum[keys[i]].normalized;
            mesh.normals = n;
            smoothed[src] = mesh;
            return mesh;
        }
    }
}

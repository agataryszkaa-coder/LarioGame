using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// Comfort vignette (GDD "Comfort ... comfort vignette when moving"): the edges of the view darken a
    /// little while the kayak moves or turns, which helps against motion sickness. The centre always stays clear.
    /// A ring mesh just in front of the head camera; built at start. Off in the settings = never shown.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ComfortVignette : MonoBehaviour
    {
        [SerializeField] KayakMover kayak;
        [Tooltip("How dark the edges get at most (0..1).")]
        [SerializeField, Range(0f, 1f)] float maxStrength = 0.65f;
        [Tooltip("Full strength from this speed (m/s).")]
        [SerializeField, Min(0.1f)] float fullAtSpeed = 1.6f;
        [Tooltip("Full strength from this turn speed (degrees/s).")]
        [SerializeField, Min(1f)] float fullAtTurn = 30f;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.4f;
        [Header("Shape (metres, at the mesh's distance)")]
        [SerializeField] float clearRadius = 0.16f;
        [SerializeField] float darkRadius = 0.34f;
        [SerializeField] float outerRadius = 1.2f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;

        /// <summary>0 = invisible, 1 = maxStrength.</summary>
        public float Strength { get; private set; }

        void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            GetComponent<MeshFilter>().sharedMesh = BuildRing();
            Paint();
        }

        void OnDestroy()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
        }

        void LateUpdate()
        {
            float target = 0f;
            if (GameSettings.VignetteOn && kayak != null && !kayak.IsFrozen)
            {
                var v = kayak.Body.linearVelocity;
                v.y = 0f;
                float move = v.magnitude / fullAtSpeed;
                float turn = Mathf.Abs(kayak.TurnSpeed) / fullAtTurn;
                target = Mathf.Clamp01(Mathf.Max(move, turn));
            }
            Strength = Mathf.MoveTowards(Strength, target, Time.unscaledDeltaTime / fadeSeconds);
            Paint();
        }

        void Paint()
        {
            bool visible = Strength > 0.01f;
            meshRenderer.enabled = visible;
            if (!visible) return;
            block.SetColor(BaseColor, new Color(0f, 0f, 0f, Strength * maxStrength));
            meshRenderer.SetPropertyBlock(block);
        }

        /// <summary>Three rings of vertices: clear centre edge (alpha 0), dark (alpha 1), far edge (alpha 1).</summary>
        Mesh BuildRing()
        {
            const int segments = 48;
            float[] radii = { clearRadius, darkRadius, outerRadius };
            float[] alphas = { 0f, 1f, 1f };
            var vertices = new Vector3[segments * 3];
            var colors = new Color[segments * 3];
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < segments; i++)
                {
                    float a = i / (float)segments * Mathf.PI * 2f;
                    vertices[ring * segments + i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radii[ring];
                    colors[ring * segments + i] = new Color(1f, 1f, 1f, alphas[ring]);
                }
            var triangles = new int[segments * 2 * 6];
            int t = 0;
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < segments; i++)
                {
                    int a = ring * segments + i;
                    int b = ring * segments + (i + 1) % segments;
                    int c = a + segments;
                    int d = b + segments;
                    // Seen from the camera (looking along +Z): clockwise.
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                    triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
                }
            var mesh = new Mesh { name = "Comfort Vignette (runtime)" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * outerRadius * 2f);
            return mesh;
        }
    }
}

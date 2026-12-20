using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>Stars: many small quads on a big dome, built into one mesh at start (one draw call).</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class StarField : MonoBehaviour
    {
        [SerializeField, Min(1)] int count = 500;
        [SerializeField, Min(10f)] float radius = 180f;
        [SerializeField, Min(0.01f)] float size = 0.7f;
        [Tooltip("No stars below this height above the horizon (degrees): the mountains hide them anyway.")]
        [SerializeField, Range(0f, 45f)] float minElevation = 8f;
        [SerializeField] int seed = 3;

        public int StarCount { get; private set; }

        void Awake()
        {
            var rng = new System.Random(seed);
            var vertices = new Vector3[count * 4];
            var triangles = new int[count * 6];
            var uvs = new Vector2[count * 4];
            var colors = new Color[count * 4];
            float minSin = Mathf.Sin(minElevation * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                // Uniform over the dome above minElevation.
                float y = Mathf.Lerp(minSin, 1f, (float)rng.NextDouble());
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt(1f - y * y);
                var dir = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var center = dir * radius;
                var right = Vector3.Cross(Vector3.up, dir).normalized;
                if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                var up = Vector3.Cross(dir, right);
                float s = size * (0.5f + (float)rng.NextDouble());
                vertices[i * 4 + 0] = center + (-right - up) * s;
                vertices[i * 4 + 1] = center + (right - up) * s;
                vertices[i * 4 + 2] = center + (right + up) * s;
                vertices[i * 4 + 3] = center + (-right + up) * s;
                uvs[i * 4 + 0] = new Vector2(0, 0);
                uvs[i * 4 + 1] = new Vector2(1, 0);
                uvs[i * 4 + 2] = new Vector2(1, 1);
                uvs[i * 4 + 3] = new Vector2(0, 1);
                for (int k = 0; k < 4; k++) colors[i * 4 + k] = Color.white;
                // Facing the centre (where the player is).
                triangles[i * 6 + 0] = i * 4 + 0;
                triangles[i * 6 + 1] = i * 4 + 2;
                triangles[i * 6 + 2] = i * 4 + 1;
                triangles[i * 6 + 3] = i * 4 + 0;
                triangles[i * 6 + 4] = i * 4 + 3;
                triangles[i * 6 + 5] = i * 4 + 2;
            }
            var mesh = new Mesh { name = "Stars (runtime)" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * radius * 2.2f);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            StarCount = count;
        }

        void OnDestroy()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
        }
    }
}

using UnityEngine;

namespace CleanWaters.World
{
    /// <summary>
    /// The colours of the lake in its 3 states (D and E tune these; GDD "Mood").
    /// Polluted: grey sky, dull green water. Clean: sunny sky, clear blue water.
    /// The game blends between them with the lake's progress (0 = polluted, 0.5 = partial, 1 = clean).
    /// </summary>
    [CreateAssetMenu(fileName = "EnvironmentPalette", menuName = "Clean Waters/Environment Palette")]
    public class EnvironmentPalette : ScriptableObject
    {
        [System.Serializable]
        public struct Look
        {
            [Header("Sky (procedural skybox)")]
            public Color skyTint;
            public Color groundColor;
            [Range(0f, 5f)] public float atmosphereThickness;
            [Range(0f, 8f)] public float exposure;

            [Header("Water")]
            public Color waterColor;
            [Range(0f, 1f)] public float waterSmoothness;

            [Header("Fog")]
            public Color fogColor;
            public float fogStart;
            public float fogEnd;

            [Header("Light")]
            public Color sunColor;
            public float sunIntensity;
            public Color ambientColor;

            [Header("Clouds")]
            [Tooltip("Share of the cloud layer that is shown, 0..1.")]
            [Range(0f, 1f)] public float cloudCover;

            public static Look Lerp(Look a, Look b, float t) => new Look
            {
                skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
                groundColor = Color.Lerp(a.groundColor, b.groundColor, t),
                atmosphereThickness = Mathf.Lerp(a.atmosphereThickness, b.atmosphereThickness, t),
                exposure = Mathf.Lerp(a.exposure, b.exposure, t),
                waterColor = Color.Lerp(a.waterColor, b.waterColor, t),
                waterSmoothness = Mathf.Lerp(a.waterSmoothness, b.waterSmoothness, t),
                fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
                fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
                fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
                sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t),
                cloudCover = Mathf.Lerp(a.cloudCover, b.cloudCover, t),
            };
        }

        public Look polluted;
        public Look partial;
        public Look clean;

        /// <summary>Blend for a progress 0..1 (0 = polluted, 0.5 = partial, 1 = clean).</summary>
        public Look Evaluate(float progress)
        {
            progress = Mathf.Clamp01(progress);
            return progress < 0.5f
                ? Look.Lerp(polluted, partial, progress * 2f)
                : Look.Lerp(partial, clean, (progress - 0.5f) * 2f);
        }
    }
}

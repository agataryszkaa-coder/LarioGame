using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>
    /// The light of a story scene, blended between two looks (night → dawn): sky, one directional light
    /// (moon or sun), ambient colour. Story scenes do not use EnvironmentController, which paints by lake progress.
    /// </summary>
    [System.Serializable]
    public struct StoryLook
    {
        public Color skyTint;
        public Color groundColor;
        [Range(0f, 8f)] public float exposure;
        public Color lightColor;
        [Min(0f)] public float lightIntensity;
        public Color ambient;

        public static StoryLook Lerp(StoryLook a, StoryLook b, float t) => new StoryLook
        {
            skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
            groundColor = Color.Lerp(a.groundColor, b.groundColor, t),
            exposure = Mathf.Lerp(a.exposure, b.exposure, t),
            lightColor = Color.Lerp(a.lightColor, b.lightColor, t),
            lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t),
            ambient = Color.Lerp(a.ambient, b.ambient, t),
        };
    }

    public class StoryLight : MonoBehaviour
    {
        [SerializeField] Light mainLight;

        static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
        static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
        static readonly int Exposure = Shader.PropertyToID("_Exposure");

        Material sky;

        public StoryLook Current { get; private set; }

        void Awake()
        {
            // A copy, so playing never changes the sky material asset.
            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox) { name = RenderSettings.skybox.name + " (runtime)" };
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        }

        void OnDestroy()
        {
            if (sky != null) Destroy(sky);
        }

        public void Apply(StoryLook look)
        {
            Current = look;
            if (sky != null)
            {
                sky.SetColor(SkyTint, look.skyTint);
                sky.SetColor(GroundColor, look.groundColor);
                sky.SetFloat(Exposure, look.exposure);
            }
            if (mainLight != null)
            {
                mainLight.color = look.lightColor;
                mainLight.intensity = look.lightIntensity;
            }
            RenderSettings.ambientLight = look.ambient;
        }
    }
}

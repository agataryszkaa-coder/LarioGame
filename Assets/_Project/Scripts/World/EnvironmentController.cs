using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.World
{
    /// <summary>
    /// Paints the lake for its progress (GDD "The world brightens cumulatively"): sky, water colour,
    /// fog, sunlight, ambient light, cloud cover. One per scene.
    /// At start it shows the saved state at once. When a level result raises the progress, it blends
    /// slowly to the new look ("clouds open a little, the water turns a shade bluer").
    /// </summary>
    public class EnvironmentController : MonoBehaviour
    {
        [SerializeField] EnvironmentPalette palette;
        [SerializeField] Renderer water;
        [SerializeField] Light sun;
        [SerializeField] CloudLayer clouds;
        [Tooltip("Seconds for a full change from polluted to clean (smaller steps take less).")]
        [SerializeField, Min(0.1f)] float fullChangeSeconds = 12f;
        [Tooltip("-1 = follow the save. 0..1 = always show this look (the Feast: 1, the lake is clean).")]
        [SerializeField, Range(-1f, 1f)] float forceProgress = -1f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
        static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
        static readonly int Atmosphere = Shader.PropertyToID("_AtmosphereThickness");
        static readonly int Exposure = Shader.PropertyToID("_Exposure");

        MaterialPropertyBlock block;
        Material sky;

        /// <summary>Where the lake is going (from the save), 0..1.</summary>
        public float TargetProgress { get; private set; }
        /// <summary>What is on screen now; moves toward <see cref="TargetProgress"/>.</summary>
        public float ShownProgress { get; private set; }
        public bool IsChanging => !Mathf.Approximately(ShownProgress, TargetProgress);
        public EnvironmentPalette.Look CurrentLook { get; private set; }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            // A copy, so playing never changes the sky material asset.
            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox) { name = RenderSettings.skybox.name + " (runtime)" };
                RenderSettings.skybox = sky;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        }

        void OnEnable() => GameSession.Changed += Retarget;

        void OnDisable() => GameSession.Changed -= Retarget;

        void OnDestroy()
        {
            if (sky != null) Destroy(sky);
        }

        void Start()
        {
            Retarget();
            ShownProgress = TargetProgress;
            Apply(ShownProgress);
        }

        void Update()
        {
            if (!IsChanging) return;
            ShownProgress = Mathf.MoveTowards(ShownProgress, TargetProgress, Time.deltaTime / fullChangeSeconds);
            Apply(ShownProgress);
        }

        void Retarget() => TargetProgress = forceProgress >= 0f ? forceProgress : EnvironmentState.LakeProgress();

        /// <summary>Jump straight to the target (scene start, tests).</summary>
        public void ShowNow()
        {
            Retarget();
            ShownProgress = TargetProgress;
            Apply(ShownProgress);
        }

        void Apply(float progress)
        {
            if (palette == null) return;
            var look = palette.Evaluate(progress);
            CurrentLook = look;

            if (sky != null)
            {
                sky.SetColor(SkyTint, look.skyTint);
                sky.SetColor(GroundColor, look.groundColor);
                sky.SetFloat(Atmosphere, look.atmosphereThickness);
                sky.SetFloat(Exposure, look.exposure);
            }
            if (water != null)
            {
                water.GetPropertyBlock(block);
                block.SetColor(BaseColor, look.waterColor);
                block.SetFloat(Smoothness, look.waterSmoothness);
                water.SetPropertyBlock(block);
            }
            RenderSettings.fogColor = look.fogColor;
            RenderSettings.fogStartDistance = look.fogStart;
            RenderSettings.fogEndDistance = look.fogEnd;
            RenderSettings.ambientLight = look.ambientColor;
            if (sun != null)
            {
                sun.color = look.sunColor;
                sun.intensity = look.sunIntensity;
            }
            if (clouds != null) clouds.SetCover(look.cloudCover);
        }
    }
}

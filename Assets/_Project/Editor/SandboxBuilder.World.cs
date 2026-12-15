using CleanWaters.Level;
using CleanWaters.Meta;
using CleanWaters.World;
using UnityEditor;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Phase 7: the lake gets cleaner. The colour palette (3 states), the environment controller,
    /// clouds, and greybox life on the Lecco side that comes back with progress
    /// (litter → bin, a grebe, birds, a heron, bird song, church bells).
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string EnvironmentPalettePath = DataDir + "/EnvironmentPalette.asset";

        /// <summary>The area the features being built belong to (set by <see cref="AddLakeLife"/>).</summary>
        static string currentLifeLevelId = "LECCO";

        // ---------------------------------------------------------------- palette (D tunes it)

        /// <summary>Only created when missing, so D's colours are never overwritten.</summary>
        static void EnsureEnvironmentPalette()
        {
            if (AssetDatabase.LoadAssetAtPath<EnvironmentPalette>(EnvironmentPalettePath) != null) return;
            var palette = ScriptableObject.CreateInstance<EnvironmentPalette>();

            // GDD Lecco "Mood": grey sky, dull green water.
            palette.polluted = new EnvironmentPalette.Look
            {
                skyTint = new Color(0.45f, 0.47f, 0.5f), groundColor = new Color(0.3f, 0.32f, 0.33f),
                atmosphereThickness = 0.55f, exposure = 0.85f,
                waterColor = new Color(0.22f, 0.32f, 0.33f), waterSmoothness = 0.5f,
                fogColor = new Color(0.55f, 0.57f, 0.6f), fogStart = 40f, fogEnd = 220f,
                sunColor = new Color(0.85f, 0.86f, 0.88f), sunIntensity = 0.8f, ambientColor = new Color(0.45f, 0.46f, 0.48f),
                cloudCover = 1f,
            };
            palette.partial = new EnvironmentPalette.Look
            {
                skyTint = new Color(0.5f, 0.55f, 0.62f), groundColor = new Color(0.35f, 0.37f, 0.38f),
                atmosphereThickness = 0.8f, exposure = 1.1f,
                waterColor = new Color(0.2f, 0.4f, 0.5f), waterSmoothness = 0.7f,
                fogColor = new Color(0.68f, 0.72f, 0.78f), fogStart = 70f, fogEnd = 320f,
                sunColor = new Color(1f, 0.96f, 0.88f), sunIntensity = 1f, ambientColor = new Color(0.55f, 0.58f, 0.62f),
                cloudCover = 0.55f,
            };
            // GDD finale: "the whole lake is sunny and blue".
            palette.clean = new EnvironmentPalette.Look
            {
                skyTint = new Color(0.45f, 0.6f, 0.85f), groundColor = new Color(0.37f, 0.37f, 0.35f),
                atmosphereThickness = 1f, exposure = 1.3f,
                waterColor = new Color(0.12f, 0.45f, 0.7f), waterSmoothness = 0.85f,
                fogColor = new Color(0.75f, 0.85f, 0.95f), fogStart = 120f, fogEnd = 500f,
                sunColor = new Color(1f, 0.95f, 0.82f), sunIntensity = 1.25f, ambientColor = new Color(0.62f, 0.66f, 0.72f),
                cloudCover = 0.1f,
            };
            AssetDatabase.CreateAsset(palette, EnvironmentPalettePath);
        }

        // ---------------------------------------------------------------- in a scene

        /// <summary>Sky, water, fog, light and clouds that follow the lake's progress.</summary>
        static EnvironmentController AddEnvironment(Materials mats, Light sun)
        {
            var water = GameObject.Find("Water").GetComponent<Renderer>();
            water.sharedMaterial = mats.waterDull; // the controller tints it at runtime
            RenderSettings.skybox = mats.skyGrey;   // copied at runtime, then tinted
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            var clouds = new GameObject("Clouds").AddComponent<CloudLayer>();
            var rng = new System.Random(21);
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 30f + (float)rng.NextDouble() * 80f;
                var cloud = Visual(PrimitiveType.Sphere, $"Cloud {i + 1}", clouds.transform,
                    new Vector3(Mathf.Sin(a) * d, 62f + (float)rng.NextDouble() * 14f, Mathf.Cos(a) * d),
                    new Vector3(16f + (float)rng.NextDouble() * 14f, 3f, 9f + (float)rng.NextDouble() * 8f), mats.cloud);
                cloud.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var controller = new GameObject("Environment").AddComponent<EnvironmentController>();
            SetField(controller, "palette", AssetDatabase.LoadAssetAtPath<EnvironmentPalette>(EnvironmentPalettePath));
            SetField(controller, "water", water);
            SetField(controller, "sun", sun);
            SetField(controller, "clouds", clouds);
            return controller;
        }

        /// <summary>
        /// Life on the Lecco side (GDD Lecco cutscene: "The picnic family puts their bag in a new, empty bin.
        /// A grebe surfaces near the kayak."), plus lake-wide birds, a heron and sounds that grow with progress.
        /// </summary>
        static void AddLeccoLife(Materials mats, Vector3 kayakStart) =>
            AddLakeLife(mats, "LECCO", "Grebe", parent =>
            {
                // "A grebe surfaces near the kayak."
                var g = new GameObject("Grebe (E)").transform;
                g.SetParent(parent, false);
                g.position = kayakStart + new Vector3(3f, 0f, 6f);
                Visual(PrimitiveType.Sphere, "Body", g, new Vector3(0f, 0.08f, 0f), new Vector3(0.22f, 0.14f, 0.36f), mats.bird);
                Visual(PrimitiveType.Sphere, "Head", g, new Vector3(0f, 0.25f, 0.14f), Vector3.one * 0.1f, mats.bird);
                Visual(PrimitiveType.Cube, "Beak", g, new Vector3(0f, 0.25f, 0.21f), new Vector3(0.02f, 0.02f, 0.07f), mats.beak);
            }, riseFromWater: true);

        /// <summary>
        /// Life on one town's shore: litter until the area is partly restored, then a family at a new bin;
        /// the town's own animal when the area is clean; lake-wide birds, a heron and church bells.
        /// </summary>
        static void AddLakeLife(Materials mats, string levelId, string animalName, System.Action<Transform> buildAnimal, bool riseFromWater)
        {
            currentLifeLevelId = levelId;
            var root = new GameObject("Lake Life (progress)").transform;

            // Litter on the shore: there until Lecco is at least partly restored.
            var litter = Feature(root, "Picnic Litter", ProgressFeature.Source.Area, Outcome.Partial, 0f, showUntil: true);
            Visual(PrimitiveType.Cube, "Bag On Shore", litter.holder, new Vector3(-14f, 0.85f, 55f), new Vector3(0.6f, 0.3f, 0.5f), mats.bag);
            Visual(PrimitiveType.Cylinder, "Bottle On Shore", litter.holder, new Vector3(-13.2f, 0.8f, 55.4f), new Vector3(0.15f, 0.12f, 0.15f), mats.plastic);
            litter.Done();

            // The new bin with the picnic family using it.
            var family = Feature(root, "Bin And Family", ProgressFeature.Source.Area, Outcome.Partial, 0f);
            Visual(PrimitiveType.Cylinder, "Bin (E)", family.holder, new Vector3(-12f, 1.1f, 55f), new Vector3(0.6f, 0.4f, 0.6f), mats.binGreen);
            var colors = new[] { mats.person1, mats.person2, mats.person3 };
            for (int i = 0; i < 3; i++)
            {
                float h = 1.2f + i % 2 * 0.4f;
                Visual(PrimitiveType.Capsule, $"Townsperson {i + 1} (E)", family.holder,
                    new Vector3(-13.6f - i * 1.1f, 0.7f + h * 0.5f, 56f + i * 0.3f), new Vector3(0.45f, h * 0.5f, 0.45f), colors[i]);
            }
            family.Done();

            // The town's animal once its area is clean.
            var animal = Feature(root, animalName, ProgressFeature.Source.Area, Outcome.Clean, 0f, rise: riseFromWater);
            buildAnimal(animal.holder);
            animal.Done();

            // Birds come back with the whole lake: one flock from a quarter, a second one from 60 %.
            Flock(root, mats, "Birds (flock 1)", 0.25f, new Vector3(-6f, 24f, 32f), 5, withSound: true);
            Flock(root, mats, "Birds (flock 2)", 0.6f, new Vector3(22f, 30f, 12f), 7, withSound: false);

            // A heron on the shore from half the lake.
            var heron = Feature(root, "Heron", ProgressFeature.Source.Lake, Outcome.Clean, 0.5f);
            var h2 = new GameObject("Heron (E)").transform;
            h2.SetParent(heron.holder, false);
            h2.position = new Vector3(14f, 0.7f, 54.5f);
            Visual(PrimitiveType.Cylinder, "Legs", h2, new Vector3(0f, 0.35f, 0f), new Vector3(0.05f, 0.35f, 0.05f), mats.beak);
            Visual(PrimitiveType.Capsule, "Body", h2, new Vector3(0f, 0.95f, 0f), new Vector3(0.3f, 0.3f, 0.45f), mats.gullGrey);
            Visual(PrimitiveType.Cylinder, "Neck", h2, new Vector3(0f, 1.35f, 0.12f), new Vector3(0.06f, 0.25f, 0.06f), mats.gullGrey);
            heron.Done();

            // Church bells (Basilica di San Nicolò) from half the lake. D adds the clip.
            var bells = Feature(root, "Church Bells", ProgressFeature.Source.Lake, Outcome.Clean, 0.5f);
            bells.holder.position = new Vector3(6f, 25f, 64f);
            bells.SetSound(spatial: true, volume: 0.5f);
            bells.Done();
        }

        static void Flock(Transform root, Materials mats, string name, float minLake, Vector3 center, int count, bool withSound)
        {
            var flock = Feature(root, name, ProgressFeature.Source.Lake, Outcome.Clean, minLake);
            var circle = new GameObject("Circling").transform;
            circle.SetParent(flock.holder, false);
            circle.position = center;
            var spinner = circle.gameObject.AddComponent<Spinner>();
            var so = new SerializedObject(spinner);
            so.FindProperty("degreesPerSecond").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                var bird = new GameObject($"Bird {i + 1} (E)").transform;
                bird.SetParent(circle, false);
                bird.localPosition = new Vector3(Mathf.Cos(a) * 9f, (i % 3) * 1.5f, Mathf.Sin(a) * 9f);
                bird.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)));
                Visual(PrimitiveType.Cube, "Wing L", bird, new Vector3(-0.35f, 0f, 0f), new Vector3(0.7f, 0.04f, 0.22f), mats.bird).transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
                Visual(PrimitiveType.Cube, "Wing R", bird, new Vector3(0.35f, 0f, 0f), new Vector3(0.7f, 0.04f, 0.22f), mats.bird).transform.localRotation = Quaternion.Euler(0f, 0f, -15f);
            }
            if (withSound) flock.SetSound(spatial: false, volume: 0.35f); // bird song (D)
            flock.Done();
        }

        /// <summary>Small helper to build one <see cref="ProgressFeature"/>: holder (with the component) + one target child.</summary>
        sealed class FeatureBuilder
        {
            public Transform holder;
            ProgressFeature feature;
            GameObject target;

            public FeatureBuilder(Transform root, string name, ProgressFeature.Source source, Outcome minArea, float minLake, bool showUntil, bool rise)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                feature = go.AddComponent<ProgressFeature>();
                var so = new SerializedObject(feature);
                so.FindProperty("source").enumValueIndex = (int)source;
                so.FindProperty("levelId").stringValue = currentLifeLevelId;
                so.FindProperty("minAreaState").enumValueIndex = (int)minArea;
                so.FindProperty("minLakeProgress").floatValue = minLake;
                so.FindProperty("showUntilReached").boolValue = showUntil;
                so.FindProperty("riseFromWater").boolValue = rise;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Everything that switches on/off sits under one child, so the component itself stays active.
                target = new GameObject("Shown");
                target.transform.SetParent(go.transform, false);
                holder = target.transform;
            }

            public void SetSound(bool spatial, float volume)
            {
                var source = holder.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = spatial ? 1f : 0f;
                source.maxDistance = 200f;
                SetField(feature, "sound", source);
                var so = new SerializedObject(feature);
                so.FindProperty("soundVolume").floatValue = volume;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            public void Done() => SetArray(feature, "targets", new Object[] { target });
        }

        static FeatureBuilder Feature(Transform root, string name, ProgressFeature.Source source, Outcome minArea, float minLake,
            bool showUntil = false, bool rise = false) =>
            new FeatureBuilder(root, name, source, minArea, minLake, showUntil, rise);

        // ---------------------------------------------------------------- Lario gust on the kayak

        static ParticleSystem BuildLarioGust(Transform kayak, Materials mats)
        {
            // Light streaks blowing across the kayak from the left (+X), from a box 5 m to the side.
            var go = new GameObject("Lario Gust");
            go.transform.SetParent(kayak, false);
            go.transform.localPosition = new Vector3(-5f, 1f, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 1.6f;
            main.startSpeed = 7f;
            main.startSize = 0.04f;
            main.startColor = new Color(1f, 0.97f, 0.85f, 0.55f);
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 50f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8f, 2f, 0.5f);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 4f;
            renderer.sharedMaterial = mats.larioRing;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }
    }
}

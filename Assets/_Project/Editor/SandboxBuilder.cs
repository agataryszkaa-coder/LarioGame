using System.IO;
using System.Linq;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Trash;
using CleanWaters.UI;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Builds the greybox content for Phases 0–2 from code, so it can be re-created at any time
    /// and reviewed as text:
    ///   - materials, KayakSettings and TrashSettings assets
    ///   - the 8 TrashType assets from the GDD Trash catalogue, with placeholder prefabs
    ///   - the Kayak prefab (boat + XR Origin + paddle + pickers + cargo + debug counter)
    ///   - scenes Sandbox_Szymon (hello cube) and Sandbox_Kayak (lake + 10 trash items)
    ///
    /// Menu: Clean Waters → Setup → Build Sandbox Content.
    /// Batch: -executeMethod CleanWaters.EditorTools.SandboxBuilder.BuildAll
    ///
    /// Settings and TrashType assets are only created when missing, so tuning is never lost.
    /// Prefabs and scenes ARE overwritten: edit them by hand only after you stop using this builder.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string Root = "Assets/_Project";
        const string DataDir = Root + "/Data";
        const string TrashDataDir = DataDir + "/Trash";
        const string LevelsDataDir = DataDir + "/Levels";
        const string CharactersDataDir = DataDir + "/Characters";
        const string ResourcesDir = Root + "/Resources";
        const string MaterialsDir = Root + "/Materials";
        const string PrefabsDir = Root + "/Prefabs";
        const string TrashPrefabsDir = PrefabsDir + "/Trash";
        const string CharacterPrefabsDir = PrefabsDir + "/Characters";
        const string ScenesDir = Root + "/Scenes";
        const string LocalizationDir = Root + "/Localization";
        const string VoiceItDir = Root + "/Audio/Voice/IT";
        const string VoiceEnDir = Root + "/Audio/Voice/EN";

        const string XriSamples = "Assets/Samples/XR Interaction Toolkit/3.5.1";
        const string XrOriginPrefabPath = XriSamples + "/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string VignettePrefabPath = XriSamples + "/Starter Assets/TunnelingVignette/TunnelingVignette.prefab";
        const string InputActionsPath = XriSamples + "/Starter Assets/XRI Default Input Actions.inputactions";
        const string SimulatorPrefabPath = XriSamples + "/XR Interaction Simulator/XR Interaction Simulator.prefab";

        public const string TrashLayerName = "Trash";
        const int TrashLayerIndex = 6;
        const int PointableLayerIndex = 7;   // world buttons, sorting bins
        const int MinimapLayerIndex = 8;     // icons only the mini-map camera sees
        const int OverlayLayerIndex = 9;     // the only layer drawn while the lake map is open

        [MenuItem("Clean Waters/Setup/Build Greybox Content")]
        public static void BuildAll()
        {
            EnsureFolders();
            EnsureLayer(TrashLayerIndex, TrashLayerName);
            EnsureLayer(PointableLayerIndex, "Pointable");
            EnsureLayer(MinimapLayerIndex, "MinimapIcons");
            EnsureLayer(OverlayLayerIndex, "Overlay");

            // 1. Assets that must exist before anything references them.
            {
                var mats = new Materials();
                var trashSettings = LoadOrCreate<TrashSettings>(DataDir + "/TrashSettings.asset");
                LoadOrCreate<KayakSettings>(DataDir + "/KayakSettings.asset");
                LoadOrCreate<NarratorSettings>(DataDir + "/NarratorSettings.asset");
                EnsureDialogueDatabase();
                BuildTrashTypes(mats, trashSettings);
                EnsureLevelData();
                EnsureMinimapTexture();
                EnsureCharacters(mats);
                EnsureGameConfig();
                EnsureEnvironmentPalette();
                AssetDatabase.SaveAssets();
            }

            BuildHelloCubeScene();

            // 2. NewScene unloads assets that only C# variables point to, so everything is
            //    (re)loaded from disk AFTER switching scene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            {
                var mats = new Materials();
                var kayakSettings = LoadOrCreate<KayakSettings>(DataDir + "/KayakSettings.asset");
                var trashSettings = LoadOrCreate<TrashSettings>(DataDir + "/TrashSettings.asset");
                var trashTypes = AssetDatabase.FindAssets("t:TrashType", new[] { TrashDataDir })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<TrashType>(AssetDatabase.GUIDToAssetPath(guid)))
                    .ToArray();

                // The kayak prefab is built inside the kayak scene, saved, then placed as an instance.
                var dialogue = new DialogueAssets
                {
                    database = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(VoiceLibraryUpdater.DatabasePath),
                    settings = AssetDatabase.LoadAssetAtPath<NarratorSettings>(DataDir + "/NarratorSettings.asset"),
                };
                var kayakPrefab = BuildKayakPrefab(mats, kayakSettings, trashSettings, dialogue);
                BuildKayakScene(scene, mats, kayakPrefab, trashTypes);
            }

            // 3. Level 1 (Phase 4), again after a scene switch.
            {
                var levelScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var mats = new Materials();
                var trashTypes = AssetDatabase.FindAssets("t:TrashType", new[] { TrashDataDir })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<TrashType>(AssetDatabase.GUIDToAssetPath(guid)))
                    .ToArray();
                var kayakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Kayak.prefab");
                BuildLeccoScene(levelScene, mats, kayakPrefab, trashTypes);
            }

            // 4. Start + tutorial (Phase 6): the first scene of the game.
            {
                var introScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var mats = new Materials();
                var trashTypes = AssetDatabase.FindAssets("t:TrashType", new[] { TrashDataDir })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<TrashType>(AssetDatabase.GUIDToAssetPath(guid)))
                    .ToArray();
                var kayakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Kayak.prefab");
                BuildIntroScene(introScene, mats, kayakPrefab, trashTypes);
            }

            // 5. Levels 2–4 (Phase 8).
            BuildLevels234();

            // 6. The night interlude and the Feast (Phase 9).
            BuildStoryScenes();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(IntroScenePath, true), // first = what the headset starts with
                new EditorBuildSettingsScene(ScenesDir + "/Level1_Lecco.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Level2_Varenna.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Level3_Como.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Level4_Colico.unity", true),
                new EditorBuildSettingsScene(InterludeScenePath, true),
                new EditorBuildSettingsScene(FeastScenePath, true),
                new EditorBuildSettingsScene(ScenesDir + "/Sandbox_Kayak.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/Sandbox_Szymon.unity", true),
            };

            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxBuilder] Done.");
        }

        // ---------------------------------------------------------------- folders & layers

        static void EnsureFolders()
        {
            foreach (var dir in new[] { DataDir, TrashDataDir, LevelsDataDir, CharactersDataDir, ResourcesDir, MaterialsDir, PrefabsDir, TrashPrefabsDir, CharacterPrefabsDir, ScenesDir,
                         LocalizationDir, Root + "/Audio", Root + "/Audio/Voice", VoiceItDir, VoiceEnDir })
            {
                if (AssetDatabase.IsValidFolder(dir)) continue;
                var parent = Path.GetDirectoryName(dir)!.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(dir));
            }
        }

        static void EnsureLayer(int index, string name)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            var slot = layers.GetArrayElementAtIndex(index);
            if (slot.stringValue == name) return;
            if (!string.IsNullOrEmpty(slot.stringValue))
            {
                Debug.LogError($"[SandboxBuilder] Layer {index} is already '{slot.stringValue}', wanted '{name}'.");
                return;
            }
            slot.stringValue = name;
            tagManager.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------- materials

        class Materials
        {
            public readonly Material water, mountain, hull, bowMarker, seat, paddleShaft, paddleBlade, buoy, focus, aimLine, cube, ground;
            public readonly Material plastic, bag, sunglasses, glass, jar, ceramic, phone, hairdryer;
            public readonly Material binMultileggero, binVetro, binIndifferenziato, binRaee, dock, building, roof, treasure, tray;
            public readonly Material minimapDot, minimapKayak;
            public readonly Material mapGround, mapWater, mapMountain, mapArea, mapOutline, cloud, padlock, rune, bob, ada;
            public readonly Material gullWhite, gullGrey, beak, statue, waterDull, skyGrey, larioRing, tutorialCircle;
            public readonly Material bird, binGreen, person1, person2, person3;
            public readonly Material trashWarning, fogPatch, currentArrow, marble, brass, copper, bronze, lamp, sand, reed, sail, houseColors1, houseColors2, houseColors3;
            public readonly Material nightSky, star, moonPath, moonDisk, flagGreen, stand;
            public readonly Material vignette;

            public Materials()
            {
                water = Lit("Water", new Color(0.18f, 0.42f, 0.62f), smoothness: 0.8f);
                mountain = Lit("Mountain", new Color(0.45f, 0.47f, 0.5f));
                ground = Lit("Ground", new Color(0.35f, 0.4f, 0.32f));
                hull = Lit("KayakHull", new Color(0.95f, 0.55f, 0.15f));
                bowMarker = Lit("KayakBow", new Color(0.85f, 0.15f, 0.15f));
                seat = Lit("KayakSeat", new Color(0.2f, 0.2f, 0.22f));
                paddleShaft = Lit("PaddleShaft", new Color(0.15f, 0.15f, 0.15f));
                paddleBlade = Lit("PaddleBlade", new Color(1f, 0.85f, 0.2f));
                buoy = Lit("Buoy", new Color(1f, 0.4f, 0.1f));
                cube = Lit("HelloCube", new Color(0.6f, 0.6f, 0.6f));
                focus = Unlit("TrashFocus", new Color(1f, 0.95f, 0.2f));
                aimLine = Line("AimLine");

                plastic = Lit("Trash_PlasticBottle", new Color(0.55f, 0.8f, 0.95f), smoothness: 0.7f);
                bag = Lit("Trash_PlasticBag", new Color(0.92f, 0.92f, 0.95f));
                sunglasses = Lit("Trash_Sunglasses", new Color(0.08f, 0.08f, 0.1f), smoothness: 0.8f);
                glass = Lit("Trash_GlassBottle", new Color(0.15f, 0.5f, 0.25f), smoothness: 0.9f);
                jar = Lit("Trash_GlassJar", new Color(0.75f, 0.85f, 0.8f), smoothness: 0.9f);
                ceramic = Lit("Trash_CeramicMug", new Color(0.95f, 0.93f, 0.85f));
                phone = Lit("Trash_OldPhone", new Color(0.25f, 0.25f, 0.3f));
                hairdryer = Lit("Trash_Hairdryer", new Color(0.85f, 0.35f, 0.55f));

                // Bin colours follow the Lecco system (GDD "Sorting station"); words + icons make them colour-blind safe.
                binMultileggero = Lit("Bin_Multileggero", new Color(0.55f, 0.4f, 0.7f));
                binVetro = Lit("Bin_Vetro", new Color(0.15f, 0.4f, 0.85f));
                binIndifferenziato = Lit("Bin_Indifferenziato", new Color(0.8f, 0.15f, 0.15f));
                binRaee = Lit("Bin_RAEE", new Color(0.35f, 0.4f, 0.35f));
                dock = Lit("Dock", new Color(0.5f, 0.36f, 0.22f));
                building = Lit("Building", new Color(0.9f, 0.8f, 0.6f));
                roof = Lit("Roof", new Color(0.7f, 0.3f, 0.2f));
                treasure = Lit("Treasure_Boat", new Color(0.45f, 0.3f, 0.15f));
                tray = Unlit("SortingTray", new Color(1f, 1f, 0.8f));
                minimapDot = Unlit("Minimap_Dot", new Color(1f, 0.85f, 0.1f));
                minimapKayak = Unlit("Minimap_Kayak", Color.white);

                mapGround = Lit("Map_Ground", new Color(0.42f, 0.6f, 0.35f));
                mapWater = Lit("Map_Water", new Color(0.2f, 0.5f, 0.8f), smoothness: 0.85f);
                mapMountain = Lit("Map_Mountain", new Color(0.55f, 0.55f, 0.52f));
                mapArea = Unlit("Map_Area", new Color(0.35f, 0.7f, 0.95f)); // colour set per area at runtime
                mapOutline = Unlit("Map_Outline", Color.white);
                cloud = Lit("Map_Cloud", new Color(0.95f, 0.96f, 1f));
                padlock = Lit("Padlock", new Color(0.2f, 0.2f, 0.22f), smoothness: 0.6f);
                rune = Lit("Character_Rune", new Color(0.95f, 0.55f, 0.2f));
                bob = Lit("Character_Bob", new Color(0.45f, 0.32f, 0.2f));
                ada = Lit("Character_Ada", new Color(0.62f, 0.66f, 0.7f));

                // Phase 6: start + tutorial.
                gullWhite = Lit("Gull_White", new Color(0.96f, 0.96f, 0.95f));
                gullGrey = Lit("Gull_Grey", new Color(0.55f, 0.58f, 0.62f));
                beak = Lit("Gull_Beak", new Color(1f, 0.7f, 0.1f));
                statue = Lit("Statue_Stone", new Color(0.62f, 0.6f, 0.55f));
                waterDull = Lit("Water_Dull", new Color(0.22f, 0.32f, 0.33f), smoothness: 0.5f); // GDD: "the water dull"
                skyGrey = GreySky("Sky_Grey");
                larioRing = FadingLine("Lario_Ring");
                tutorialCircle = FadingLine("Tutorial_Circle");

                // Phase 7: life that comes back.
                bird = Lit("Bird", new Color(0.18f, 0.18f, 0.2f));
                binGreen = Lit("Bin_Public", new Color(0.2f, 0.5f, 0.3f));
                person1 = Lit("Person_1", new Color(0.85f, 0.35f, 0.3f));
                person2 = Lit("Person_2", new Color(0.3f, 0.5f, 0.85f));
                person3 = Lit("Person_3", new Color(0.95f, 0.8f, 0.3f));

                // Phase 8: levels 2–4.
                // The focus outline draws after transparent things, so it glows through Colico's fog patches.
                focus.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 100;
                trashWarning = Unlit("TrashWarning", new Color(1f, 0.5f, 0.05f));   // sinking glass: orange
                trashWarning.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 100;
                fogPatch = FogPatchMaterial("Fog_Patch");
                currentArrow = Unlit("Current_Arrow", new Color(0.75f, 0.92f, 1f));
                marble = Lit("Treasure_Marble", new Color(0.95f, 0.94f, 0.9f), smoothness: 0.6f);
                brass = Lit("Treasure_Brass", new Color(0.8f, 0.65f, 0.3f), smoothness: 0.7f);
                copper = Lit("Treasure_Copper", new Color(0.75f, 0.42f, 0.25f), smoothness: 0.7f);
                bronze = Lit("Treasure_Bronze", new Color(0.45f, 0.35f, 0.2f), smoothness: 0.5f);
                lamp = Unlit("Lamp_On", new Color(1f, 0.9f, 0.55f));
                sand = Lit("Sand", new Color(0.85f, 0.78f, 0.6f));
                reed = Lit("Reed", new Color(0.45f, 0.55f, 0.25f));
                sail = Lit("Sail", new Color(0.95f, 0.35f, 0.3f));
                houseColors1 = Lit("House_Ochre", new Color(0.92f, 0.65f, 0.3f));
                houseColors2 = Lit("House_Pink", new Color(0.92f, 0.6f, 0.62f));
                houseColors3 = Lit("House_Blue", new Color(0.55f, 0.7f, 0.85f));

                // Phase 9: the night interlude and the Feast.
                nightSky = NightSky("Sky_Night");
                star = Unlit("Star", new Color(0.95f, 0.95f, 1f));
                moonPath = FadingUnlit("Moon_Path");
                moonDisk = Unlit("Moon", new Color(0.95f, 0.95f, 0.85f));
                flagGreen = Lit("Flag_Green", new Color(0.2f, 0.6f, 0.3f));
                stand = Lit("Feast_Stand", new Color(0.92f, 0.88f, 0.8f));

                // Phase 10: comfort vignette (vertex alpha ring, both sides, drawn last).
                vignette = FadingLine("Comfort_Vignette");
                vignette.SetColor("_BaseColor", Color.black);
                vignette.SetFloat("_Cull", 0f);
                vignette.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay;
            }

            static Material Lit(string name, Color color, float smoothness = 0.2f)
            {
                var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Lit");
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                return m;
            }

            static Material Unlit(string name, Color color)
            {
                var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Unlit");
                m.SetColor("_BaseColor", color);
                return m;
            }

            static Material Line(string name)
            {
                // Particles/Unlit uses vertex colours, so LineRenderer start/end colours work.
                var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Particles/Unlit");
                m.SetColor("_BaseColor", Color.white);
                return m;
            }

            /// <summary>Cloudy grey sky for the polluted start (GDD Scene 1: "the sky is grey").</summary>
            static Material GreySky(string name)
            {
                var m = LoadOrCreateMaterial(name, "Skybox/Procedural");
                m.SetColor("_SkyTint", new Color(0.45f, 0.47f, 0.5f));
                m.SetColor("_GroundColor", new Color(0.3f, 0.32f, 0.33f));
                m.SetFloat("_AtmosphereThickness", 0.55f);
                m.SetFloat("_Exposure", 0.85f);
                m.SetFloat("_SunSize", 0.02f);
                return m;
            }

            /// <summary>Dark blue night sky; its "sun" disk is the moon (the moonlight is the scene's directional light).</summary>
            static Material NightSky(string name)
            {
                var m = LoadOrCreateMaterial(name, "Skybox/Procedural");
                m.SetColor("_SkyTint", new Color(0.12f, 0.16f, 0.3f));
                m.SetColor("_GroundColor", new Color(0.03f, 0.04f, 0.07f));
                m.SetFloat("_AtmosphereThickness", 0.4f);
                m.SetFloat("_Exposure", 0.25f);
                m.SetFloat("_SunSize", 0.05f);
                return m;
            }

            /// <summary>Unlit, transparent, colour (and alpha) set per renderer at runtime.</summary>
            static Material FadingUnlit(string name)
            {
                var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Unlit");
                m.SetColor("_BaseColor", new Color(0.85f, 0.9f, 1f, 0.3f));
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return m;
            }

            /// <summary>Soft see-through fog (both sides drawn, so it shows from inside too).</summary>
            static Material FogPatchMaterial(string name)
            {
                var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Unlit");
                m.SetColor("_BaseColor", new Color(0.88f, 0.9f, 0.92f, 0.45f));
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_Cull", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return m;
            }

            /// <summary>Line material that can fade (transparent, vertex colours).</summary>
            static Material FadingLine(string name)
            {
                var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Particles/Unlit");
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Surface", 1f); // transparent
                m.SetFloat("_Blend", 0f);   // alpha
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return m;
            }

            static Material LoadOrCreateMaterial(string name, string shaderName)
            {
                string path = $"{MaterialsDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    var shader = Shader.Find(shaderName);
                    if (shader == null)
                    {
                        Debug.LogError($"[SandboxBuilder] Shader '{shaderName}' not found.");
                        shader = Shader.Find("Standard");
                    }
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, path);
                }
                EditorUtility.SetDirty(m);
                return m;
            }
        }

        // ---------------------------------------------------------------- data

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            if (File.Exists(path))
                throw new System.InvalidOperationException(
                    $"[SandboxBuilder] {path} exists but is not a {typeof(T).Name}. Let Unity finish compiling, then run again.");
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        struct TrashDef
        {
            public string id, file, nameIt, nameEn, cardIt, cardEn;
            public BinType bin;
            public int coins, years;
            public bool counts, yearsIsMin, sinks;
            public PrimitiveType shape;
            public Vector3 scale;
            public Material material;
        }

        /// <summary>The GDD Trash catalogue (texts, bins, coins, years).</summary>
        static void BuildTrashTypes(Materials mats, TrashSettings trashSettings)
        {
            var defs = new[]
            {
                new TrashDef { id = "PLASTIC_BOTTLE", file = "PlasticBottle", nameIt = "Bottiglia di plastica", nameEn = "Plastic bottle",
                    bin = BinType.Multileggero, coins = 10, years = 450, counts = true,
                    cardIt = "Si rompe in microplastiche che possono entrare nella catena alimentare.",
                    cardEn = "Breaks down into microplastics that can enter the food chain.",
                    shape = PrimitiveType.Capsule, scale = new Vector3(0.09f, 0.13f, 0.09f), material = mats.plastic },
                new TrashDef { id = "PLASTIC_BAG", file = "PlasticBag", nameIt = "Sacchetto di plastica", nameEn = "Plastic bag",
                    bin = BinType.Multileggero, coins = 10, years = 20, counts = true,
                    cardIt = "Pesci e uccelli lo scambiano per cibo.",
                    cardEn = "Fish and birds mistake it for food.",
                    shape = PrimitiveType.Sphere, scale = new Vector3(0.32f, 0.06f, 0.26f), material = mats.bag },
                new TrashDef { id = "GLASS_BOTTLE", file = "GlassBottle", nameIt = "Bottiglia di vetro", nameEn = "Glass bottle",
                    bin = BinType.Vetro, coins = 20, years = 1000, counts = true, yearsIsMin = true, sinks = true,
                    cardIt = "Non si rovina quasi mai, ma si ricicla benissimo.",
                    cardEn = "It almost never breaks down, but it recycles very well.",
                    shape = PrimitiveType.Cylinder, scale = new Vector3(0.08f, 0.14f, 0.08f), material = mats.glass },
                new TrashDef { id = "GLASS_JAR", file = "GlassJar", nameIt = "Barattolo di vetro", nameEn = "Glass jar",
                    bin = BinType.Vetro, coins = 20, years = 1000, counts = true, yearsIsMin = true, sinks = true,
                    cardIt = "Si ricicla all'infinito, ma solo senza coperchio.",
                    cardEn = "It can be recycled forever, but only without its lid.",
                    shape = PrimitiveType.Cylinder, scale = new Vector3(0.11f, 0.07f, 0.11f), material = mats.jar },
                new TrashDef { id = "SUNGLASSES", file = "Sunglasses", nameIt = "Occhiali da sole", nameEn = "Sunglasses",
                    bin = BinType.Indifferenziato, coins = 20, years = 450, counts = true,
                    cardIt = "Plastica e lenti insieme: non si possono riciclare.",
                    cardEn = "Plastic and lenses together: they can't be recycled.",
                    shape = PrimitiveType.Cube, scale = new Vector3(0.16f, 0.03f, 0.06f), material = mats.sunglasses },
                new TrashDef { id = "CERAMIC_MUG", file = "CeramicMug", nameIt = "Tazza di ceramica", nameEn = "Ceramic mug",
                    bin = BinType.Indifferenziato, coins = 20, years = 1000, counts = true, yearsIsMin = true,
                    cardIt = "Non va nel vetro! Rovina il vetro riciclato.",
                    cardEn = "It doesn't go in glass! It spoils recycled glass.",
                    shape = PrimitiveType.Cylinder, scale = new Vector3(0.1f, 0.06f, 0.1f), material = mats.ceramic },
                new TrashDef { id = "OLD_PHONE", file = "OldPhone", nameIt = "Vecchio telefono con cuffie", nameEn = "Old phone with headphones",
                    bin = BinType.RAEE, coins = 30, counts = false,
                    cardIt = "Contiene metalli preziosi e sostanze nocive. Va portato al centro di raccolta.",
                    cardEn = "It contains precious metals and harmful substances. It goes to the collection centre.",
                    shape = PrimitiveType.Cube, scale = new Vector3(0.08f, 0.02f, 0.15f), material = mats.phone },
                new TrashDef { id = "OLD_HAIRDRYER", file = "OldHairdryer", nameIt = "Vecchio asciugacapelli", nameEn = "Old hairdryer",
                    bin = BinType.RAEE, coins = 30, counts = false,
                    cardIt = "Anche rotto, è pieno di metalli e fili che si possono recuperare. Va al centro di raccolta.",
                    cardEn = "Even broken, it's full of metal and wires that can be recovered. It goes to the collection centre.",
                    shape = PrimitiveType.Capsule, scale = new Vector3(0.09f, 0.12f, 0.09f), material = mats.hairdryer },
            };

            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string assetPath = $"{TrashDataDir}/Trash_{d.file}.asset";
                bool existed = AssetDatabase.LoadAssetAtPath<TrashType>(assetPath) != null;
                var type = LoadOrCreate<TrashType>(assetPath);
                if (!existed)
                {
                    type.id = d.id;
                    type.nameIt = d.nameIt;
                    type.nameEn = d.nameEn;
                    type.bin = d.bin;
                    type.cardLineId = "CARD_" + d.id;
                    type.cardTextIt = d.cardIt;
                    type.cardTextEn = d.cardEn;
                    type.coins = d.coins;
                    type.countsForSummary = d.counts;
                    type.yearsForSummary = d.years;
                    type.yearsIsMinimum = d.yearsIsMin;
                    type.sinks = d.sinks;
                }
                type.prefab = BuildTrashPrefab(d, type, mats, trashSettings);
                EditorUtility.SetDirty(type);
            }
        }

        static GameObject BuildTrashPrefab(TrashDef d, TrashType type, Materials mats, TrashSettings trashSettings)
        {
            var root = new GameObject("Trash_" + d.file);

            var model = GameObject.CreatePrimitive(d.shape);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = d.scale;
            // Lie bottles/cans on their side: they float flat.
            if (d.shape == PrimitiveType.Capsule || (d.shape == PrimitiveType.Cylinder && d.scale.y > d.scale.x))
                model.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            model.GetComponent<Renderer>().sharedMaterial = d.material;
            Object.DestroyImmediate(model.GetComponent<Collider>());

            // One generous trigger sphere for pointing: small items stay easy to hit.
            var pickCollider = root.AddComponent<SphereCollider>();
            pickCollider.isTrigger = true;
            pickCollider.radius = 0.3f;

            var item = root.AddComponent<TrashItem>();
            SetField(item, "type", type);
            SetField(item, "settings", trashSettings);
            SetField(item, "focusMaterial", mats.focus);
            SetField(item, "warningMaterial", mats.trashWarning);

            SetLayerRecursive(root, TrashLayerIndex);

            // Mini-map dot: only the mini-map camera sees this layer.
            var icon = Visual(PrimitiveType.Sphere, "Minimap Dot", root.transform, new Vector3(0f, 2f, 0f), new Vector3(1.6f, 0.1f, 1.6f), mats.minimapDot);
            icon.layer = MinimapLayerIndex;
            SetField(item, "minimapIcon", icon);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{TrashPrefabsDir}/Trash_{d.file}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------- Phase 0 scene

        static void BuildHelloCubeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddSun();
            AddSimulatorSpawner();

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2f, 1f, 2f);
            floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Ground.mat");

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath));
            rig.transform.position = Vector3.zero;

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Hello Cube";
            cube.transform.position = new Vector3(0f, 1.3f, 2f);
            cube.transform.localScale = Vector3.one * 0.4f;
            cube.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/HelloCube.mat");

            EditorSceneManager.SaveScene(scene, ScenesDir + "/Sandbox_Szymon.unity");
        }

        // ---------------------------------------------------------------- Kayak prefab

        static GameObject BuildKayakPrefab(Materials mats, KayakSettings kayakSettings, TrashSettings trashSettings, DialogueAssets dialogue)
        {
            var kayak = new GameObject("Kayak");
            var body = kayak.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.mass = kayakSettings.mass;
            body.linearDamping = kayakSettings.linearDamping;
            body.angularDamping = kayakSettings.angularDamping;

            var hullCollider = kayak.AddComponent<BoxCollider>();
            hullCollider.center = new Vector3(0f, 0.05f, 0f);
            hullCollider.size = new Vector3(0.6f, 0.3f, 4f);

            // --- visuals (E's model replaces these later)
            var hull = Visual(PrimitiveType.Cube, "Hull", kayak.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.3f, 4f), mats.hull);
            Visual(PrimitiveType.Cube, "Bow Marker", hull.transform.parent, new Vector3(0f, 0.22f, 1.75f), new Vector3(0.12f, 0.06f, 0.4f), mats.bowMarker);
            Visual(PrimitiveType.Cube, "Seat", kayak.transform, new Vector3(0f, 0.22f, -0.1f), new Vector3(0.45f, 0.05f, 0.5f), mats.seat);

            // --- player
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath));
            rig.transform.SetParent(kayak.transform, false);
            rig.transform.localPosition = new Vector3(0f, 0.25f, -0.1f);
            ConfigureRigForKayak(rig);

            Transform camera = rig.transform.Find("Camera Offset/Main Camera");
            Transform leftController = rig.transform.Find("Camera Offset/Left Controller");
            Transform rightController = rig.transform.Find("Camera Offset/Right Controller");

            // --- movement
            var mover = kayak.AddComponent<KayakMover>();
            SetField(mover, "settings", kayakSettings);

            var simple = kayak.AddComponent<KayakSimpleInput>();
            SetField(simple, "kayak", mover);
            SetAction(simple, "moveStick", "XRI Left Locomotion/Move");

            var keyboard = kayak.AddComponent<KayakKeyboardDebug>();
            SetField(keyboard, "kayak", mover);

            // --- paddle
            var paddle = BuildPaddle(kayak.transform, mats, out var shaft, out var leftBlade, out var rightBlade);
            var rest = new GameObject("Paddle Rest").transform;
            rest.SetParent(kayak.transform, false);
            rest.localPosition = new Vector3(0f, 0.24f, 0.55f);

            var paddleController = paddle.AddComponent<PaddleController>();
            SetField(paddleController, "kayak", mover);
            SetField(paddleController, "leftHand", leftController);
            SetField(paddleController, "rightHand", rightController);
            SetAction(paddleController, "leftGrip", "XRI Left Interaction/Select Value");
            SetAction(paddleController, "rightGrip", "XRI Right Interaction/Select Value");
            SetField(paddleController, "paddleRoot", paddle.transform);
            SetField(paddleController, "shaft", shaft);
            SetField(paddleController, "leftBlade", leftBlade);
            SetField(paddleController, "rightBlade", rightBlade);
            SetField(paddleController, "restPose", rest);

            // --- comfort vignette (child of the head camera)
            var vignettePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VignettePrefabPath);
            var vignetteGo = (GameObject)PrefabUtility.InstantiatePrefab(vignettePrefab, camera);
            var vignetteController = vignetteGo.GetComponent<TunnelingVignetteController>();
            var comfort = kayak.AddComponent<KayakComfortVignette>();
            SetField(comfort, "kayak", mover);
            SetField(comfort, "vignette", vignetteController);

            // --- trash: cargo, autofocus, pickers
            var cargo = kayak.AddComponent<KayakCargo>();
            SetArray(cargo, "slots", BuildCargoSlots(kayak.transform));

            var focus = kayak.AddComponent<TrashAutofocus>();
            SetField(focus, "settings", trashSettings);
            SetField(focus, "center", kayak.transform);

            BuildPointer(kayak.transform, "Pointer Left", Hand.Left, leftController, "XRI Left Interaction", cargo, trashSettings, mats);
            BuildPointer(kayak.transform, "Pointer Right", Hand.Right, rightController, "XRI Right Interaction", cargo, trashSettings, mats);
            kayak.AddComponent<TrashRewards>();

            // --- Phase 4: HUD, trash cards, recap board, fade, mini-map
            var ui = BuildKayakUi(kayak.transform, camera.GetComponent<Camera>(), mats);

            // --- Sebastian: subtitles on the kayak + the narrator
            BuildNarrator(kayak.transform, dialogue);

            // --- Phase 6: Lario effect, controller hints, Sebastian's perch (before the Overlay layers are set)
            BuildKayakIntroParts(kayak.transform, leftController, rightController, mats);

            // --- Phase 5: lake map, characters screen, bow buttons, character stats
            BuildKayakMeta(kayak.transform, camera.GetComponent<Camera>(), mover, ui, mats);

            var prefab = PrefabUtility.SaveAsPrefabAsset(kayak, PrefabsDir + "/Kayak.prefab");
            Object.DestroyImmediate(kayak);
            return prefab;
        }

        static void ConfigureRigForKayak(GameObject rig)
        {
            var origin = rig.GetComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device; // seated play
            origin.CameraYOffset = 0.7f;                                            // eyes ~0.7 m above the seat

            // The boat moves the player. Starter-rig locomotion (stick move, snap turn,
            // teleport, gravity) would move the player inside the boat, so it is switched off.
            var locomotion = rig.transform.Find("Locomotion");
            if (locomotion != null) locomotion.gameObject.SetActive(false);

            // The character capsule would become part of the kayak's collider.
            var capsule = rig.GetComponent<CharacterController>();
            if (capsule != null) capsule.enabled = false;

            // Our own aim lines replace the XRI rays for now (Phase 4 turns them back on for menus).
            foreach (var path in new[]
                     {
                         "Camera Offset/Left Controller/Near-Far Interactor",
                         "Camera Offset/Left Controller/Teleport Interactor",
                         "Camera Offset/Right Controller/Near-Far Interactor",
                         "Camera Offset/Right Controller/Teleport Interactor",
                     })
            {
                var t = rig.transform.Find(path);
                if (t != null) t.gameObject.SetActive(false);
                else Debug.LogWarning($"[SandboxBuilder] Rig child not found: {path}");
            }
        }

        static GameObject BuildPaddle(Transform kayak, Materials mats, out Transform shaft, out PaddleBlade leftBlade, out PaddleBlade rightBlade)
        {
            var paddle = new GameObject("Paddle");
            paddle.transform.SetParent(kayak, false);

            // Shaft: an empty, 1 m along local X, stretched by PaddleController.
            shaft = new GameObject("Shaft").transform;
            shaft.SetParent(paddle.transform, false);
            var shaftMesh = Visual(PrimitiveType.Cylinder, "Shaft Mesh", shaft, Vector3.zero, new Vector3(0.035f, 0.5f, 0.035f), mats.paddleShaft);
            shaftMesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // cylinder Y axis → X

            leftBlade = BuildBlade(paddle.transform, "Blade Left", Hand.Left, -1f, mats);
            rightBlade = BuildBlade(paddle.transform, "Blade Right", Hand.Right, 1f, mats);
            return paddle;
        }

        static PaddleBlade BuildBlade(Transform paddle, string name, Hand hand, float side, Materials mats)
        {
            var blade = new GameObject(name);
            blade.transform.SetParent(paddle, false);
            blade.transform.localPosition = new Vector3(side * 1.1f, 0f, 0f);

            // Flat plate: long along X, wide along Y, thin along Z (its face pushes the water).
            Visual(PrimitiveType.Cube, "Blade Mesh", blade.transform, new Vector3(side * 0.05f, 0f, 0f), new Vector3(0.42f, 0.17f, 0.012f), mats.paddleBlade);

            var tip = new GameObject("Tip").transform;
            tip.SetParent(blade.transform, false);
            tip.localPosition = new Vector3(side * 0.26f, 0f, 0f);

            var splash = blade.AddComponent<AudioSource>();
            splash.playOnAwake = false;
            splash.spatialBlend = 1f;

            var component = blade.AddComponent<PaddleBlade>();
            SetField(component, "tip", tip);
            SetEnum(component, "hand", (int)hand);
            SetField(component, "splashSound", splash);
            return component;
        }

        static Transform[] BuildCargoSlots(Transform kayak)
        {
            var parent = new GameObject("Cargo Slots").transform;
            parent.SetParent(kayak, false);
            parent.localPosition = new Vector3(0f, 0.25f, -0.65f);

            // 2 columns × 8 rows behind the seat: room for Colico's 16 items.
            var slots = new Transform[16];
            for (int i = 0; i < slots.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var slot = new GameObject($"Slot {i + 1:00}").transform;
                slot.SetParent(parent, false);
                slot.localPosition = new Vector3(col == 0 ? -0.13f : 0.13f, 0f, -row * 0.16f);
                slots[i] = slot;
            }
            return slots;
        }

        static void BuildPointer(Transform kayak, string name, Hand hand, Transform controller, string interactionMap,
            KayakCargo cargo, TrashSettings trashSettings, Materials mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(kayak, false);

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sharedMaterial = mats.aimLine;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 2;
            line.enabled = false;

            var picker = go.AddComponent<HandPointer>();
            SetEnum(picker, "hand", (int)hand);
            SetField(picker, "settings", trashSettings);
            SetField(picker, "cargo", cargo);
            SetField(picker, "rayOrigin", controller);
            SetAction(picker, "grip", interactionMap + "/Select Value");
            SetAction(picker, "trigger", interactionMap + "/Activate");
            SetField(picker, "line", line);
            var so = new SerializedObject(picker);
            so.FindProperty("pointLayers").intValue = (1 << TrashLayerIndex) | (1 << PointableLayerIndex);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- dialogue (Phase 3)

        struct DialogueAssets
        {
            public DialogueDatabase database;
            public NarratorSettings settings;
        }

        static void EnsureDialogueDatabase()
        {
            if (AssetDatabase.LoadAssetAtPath<DialogueDatabase>(VoiceLibraryUpdater.DatabasePath) != null) return;

            var db = LoadOrCreate<DialogueDatabase>(VoiceLibraryUpdater.DatabasePath);
            db.csv = AssetDatabase.LoadAssetAtPath<TextAsset>(LocalizationDir + "/Dialogue.csv");
            if (db.csv == null) Debug.LogError("[SandboxBuilder] Localization/Dialogue.csv not found.");
            db.speakers.Add(new DialogueDatabase.SpeakerStyle { speaker = "Sebastian", displayName = "Sebastian", color = new Color(1f, 0.82f, 0.25f) });
            db.speakers.Add(new DialogueDatabase.SpeakerStyle { speaker = "Narrator", displayName = "", color = Color.white });
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            VoiceLibraryUpdater.Refresh(log: false);
        }

        static void BuildNarrator(Transform kayak, DialogueAssets dialogue)
        {
            // World Space canvas in front of the player, a bit below eye height, tilted toward the eyes.
            var canvasGo = new GameObject("Subtitles", typeof(RectTransform));
            canvasGo.transform.SetParent(kayak, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = (RectTransform)canvasGo.transform;
            canvasRect.sizeDelta = new Vector2(1100f, 220f);  // 1.1 m × 0.22 m at the scale below
            canvasRect.localScale = Vector3.one * 0.001f;
            canvasRect.localPosition = new Vector3(0f, 0.7f, 1.4f);
            canvasRect.localRotation = Quaternion.Euler(10f, 0f, 0f);

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)panel.transform);
            var background = panel.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.7f);
            background.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(panel.transform, false);
            var textRect = (RectTransform)textGo.transform;
            Stretch(textRect);
            textRect.offsetMin = new Vector2(30f, 15f);
            textRect.offsetMax = new Vector2(-30f, -15f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.fontSize = 46f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;

            var view = canvasGo.AddComponent<SubtitleView>();
            SetField(view, "panel", panel);
            SetField(view, "label", text);
            SetField(view, "panelRect", canvasRect); // grows with the subtitle size (Phase 10)

            var narratorGo = new GameObject("Narrator");
            narratorGo.transform.SetParent(kayak, false);
            narratorGo.transform.localPosition = new Vector3(0f, 0.6f, 1.2f); // roughly where Sebastian will sit
            var voice = narratorGo.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f; // always clear and easy to hear

            var narrator = narratorGo.AddComponent<Narrator>();
            SetField(narrator, "database", dialogue.database);
            SetField(narrator, "settings", dialogue.settings);
            SetField(narrator, "voice", voice);
            SetField(narrator, "subtitles", view);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // ---------------------------------------------------------------- Kayak scene

        static void BuildKayakScene(Scene scene, Materials mats, GameObject kayakPrefab, TrashType[] types)
        {
            AddSun();
            AddSimulatorSpawner();

            AddLakeAndMountains(mats);

            // Phase 1 check: "paddle to a cube 30 m away and back".
            Visual(PrimitiveType.Cylinder, "Buoy 30m", null, new Vector3(0f, 0.3f, 30f), new Vector3(0.8f, 0.6f, 0.8f), mats.buoy);

            var kayak = (GameObject)PrefabUtility.InstantiatePrefab(kayakPrefab, scene);
            kayak.transform.position = Vector3.zero;

            // Phase 2 check: Lecco's 10 items (4 bottles, 4 bags, 2 sunglasses) in 3 clusters.
            TrashType Find(string id) => types.First(t => t.id == id);
            var bottle = Find("PLASTIC_BOTTLE");
            var bag = Find("PLASTIC_BAG");
            var glasses = Find("SUNGLASSES");
            var trash = new GameObject("Trash").transform;
            PlaceCluster(trash, new Vector3(-4f, 0f, 9f), bottle, bag, bottle);
            PlaceCluster(trash, new Vector3(6f, 0f, 14f), bag, glasses, bottle, bag);
            PlaceCluster(trash, new Vector3(-2f, 0f, 22f), bottle, bag, glasses);

            // Phase 3 check: Sebastian's intro + first instruction.
            var demo = new GameObject("Narrator Demo (sandbox only)").AddComponent<NarratorDemo>();
            SetField(demo, "narrator", kayak.GetComponentInChildren<Narrator>());

            EditorSceneManager.SaveScene(scene, ScenesDir + "/Sandbox_Kayak.unity");
        }

        static void PlaceCluster(Transform parent, Vector3 center, params TrashType[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                float a = i / (float)items.Length * Mathf.PI * 2f;
                var pos = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.2f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(items[i].prefab, parent);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, a * 97f % 360f, 0f));
            }
        }

        /// <summary>200 × 200 m flat water at the water height, ringed by grey "mountains".</summary>
        static void AddLakeAndMountains(Materials mats)
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.layer = LayerMask.NameToLayer("Water");
            water.transform.position = new Vector3(0f, Lake.WaterHeight, 0f);
            water.transform.localScale = new Vector3(20f, 1f, 20f); // 200 × 200 m
            water.GetComponent<Renderer>().sharedMaterial = mats.water;
            Object.DestroyImmediate(water.GetComponent<Collider>());

            // "Mountains" far away so you can see that you move.
            var mountains = new GameObject("Mountains").transform;
            var rng = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                float angle = i / 14f * Mathf.PI * 2f;
                float dist = 85f + (float)rng.NextDouble() * 15f;
                float h = 20f + (float)rng.NextDouble() * 35f;
                float w = 18f + (float)rng.NextDouble() * 20f;
                var m = Visual(PrimitiveType.Cube, $"Mountain {i + 1}", mountains,
                    new Vector3(Mathf.Sin(angle) * dist, h * 0.5f - 2f, Mathf.Cos(angle) * dist), new Vector3(w, h, w), mats.mountain);
                m.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 45f, 0f);
            }
        }

        // ---------------------------------------------------------------- shared helpers

        static Light AddSun()
        {
            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            return light;
        }

        static void AddSimulatorSpawner()
        {
            var go = new GameObject("XR Simulator (auto, no headset only)");
            var spawner = go.AddComponent<XRSimulatorAutoSpawn>();
            SetField(spawner, "simulatorPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefabPath));
        }

        static GameObject Visual(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[SandboxBuilder] {target.GetType().Name}.{field} not found."); return; }
            if (value == null) Debug.LogError($"[SandboxBuilder] {target.GetType().Name}.{field} is being set to null.");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Point an InputActionProperty field at an action in the XRI Default Input Actions asset.</summary>
        static void SetAction(Object target, string field, string actionPath)
        {
            var reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && $"{r.action.actionMap.name}/{r.action.name}" == actionPath);
            if (reference == null)
            {
                Debug.LogError($"[SandboxBuilder] Input action '{actionPath}' not found.");
                return;
            }

            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.FindPropertyRelative("m_UseReference").boolValue = true;
            prop.FindPropertyRelative("m_Reference").objectReferenceValue = reference;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

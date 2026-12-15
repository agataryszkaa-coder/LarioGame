using CleanWaters.Core;
using CleanWaters.Intro;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.Story;
using CleanWaters.UI;
using CleanWaters.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Phase 9: the night interlude after Como (GDD "Interlude: The night before Colico") and the Feast
    /// finale after Colico (GDD "Scene 4"). Both are scenes of their own, loaded from LevelFlow.Continue().
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string InterludeScenePath = ScenesDir + "/" + NightInterlude.SceneName + ".unity";
        const string FeastScenePath = ScenesDir + "/" + FeastFinale.SceneName + ".unity";

        // Como lakefront is at +Z; the kayak sits off it facing north (-Z), toward Colico and the moon.
        static readonly Vector3 NightKayakPosition = new Vector3(0f, 0f, 36f);
        const float MoonElevation = 35f; // above the mountains

        // The Lecco shore's top is at y 0.7 from z 54; the kayak waits at the edge, facing the stands.
        static readonly Vector3 FeastKayakPosition = new Vector3(0f, 0f, 51f);
        const float PromenadeHeight = 0.7f;

        static void BuildStoryScenes()
        {
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var mats = new Materials();
                var kayakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Kayak.prefab");
                BuildInterludeScene(scene, mats, kayakPrefab);
            }
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var mats = new Materials();
                var kayakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Kayak.prefab");
                BuildFeastScene(scene, mats, kayakPrefab);
            }
        }

        /// <summary>The kayak instance + the fields every story script shares.</summary>
        static GameObject PlaceStoryKayak(Scene scene, GameObject kayakPrefab, Vector3 position, float yaw, Object story)
        {
            var kayakGo = (GameObject)PrefabUtility.InstantiatePrefab(kayakPrefab, scene);
            kayakGo.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var kayak = kayakGo.transform;
            SetField(story, "kayak", kayakGo.GetComponent<KayakMover>());
            SetField(story, "fader", kayakGo.GetComponentInChildren<ScreenFader>(true));
            SetField(story, "hud", kayakGo.GetComponentInChildren<LevelHud>(true));
            SetField(story, "minimap", kayak.Find("Minimap").gameObject);
            SetField(story, "menus", kayakGo.GetComponent<KayakMenus>());
            SetField(story, "head", kayak.Find("XR Origin (XR Rig)/Camera Offset/Main Camera"));
            SetField(story, "lario", kayakGo.GetComponent<LarioEffect>());
            SetField(story, "kayakPerch", kayak.Find("Sebastian Perch"));
            return kayakGo;
        }

        // ================================================================ the night interlude

        static void BuildInterludeScene(Scene scene, Materials mats, GameObject kayakPrefab)
        {
            // The moon is the scene's only directional light; the night sky draws its disk where the light comes from.
            var moonLight = AddSun();
            moonLight.name = "Moonlight";
            moonLight.transform.rotation = Quaternion.Euler(MoonElevation, 0f, 0f); // from the north (-Z) sky
            moonLight.color = new Color(0.6f, 0.7f, 1f);
            moonLight.intensity = 0.35f;
            AddSimulatorSpawner();
            AddLakeAndMountains(mats);
            AddComoShore(mats);
            AddLakefrontLamps(mats);

            RenderSettings.skybox = mats.nightSky;
            RenderSettings.sun = moonLight;
            RenderSettings.fog = false; // the stars and the moon are far away
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.08f, 0.14f);

            var moonDir = -moonLight.transform.forward;
            var moon = Visual(PrimitiveType.Sphere, "Moon", null, NightKayakPosition + moonDir * 170f, Vector3.one * 9f, mats.moonDisk);
            moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var stars = new GameObject("Stars");
            stars.transform.position = NightKayakPosition;
            stars.AddComponent<MeshFilter>();
            var starRenderer = stars.AddComponent<MeshRenderer>();
            starRenderer.sharedMaterial = mats.star;
            starRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            starRenderer.receiveShadows = false;
            stars.AddComponent<StarField>();

            var path = BuildMoonPath(mats);

            var sebastian = BuildSebastian(mats);
            sebastian.transform.position = new Vector3(-25f, 16f, 10f);

            var flowGo = new GameObject("Night Interlude");
            var light = flowGo.AddComponent<StoryLight>();
            SetField(light, "mainLight", moonLight);
            var flow = flowGo.AddComponent<NightInterlude>();
            var kayakGo = PlaceStoryKayak(scene, kayakPrefab, NightKayakPosition, 180f, flow);
            var skip = BuildSkipHold(flowGo, kayakGo.transform);
            SetField(flow, "sebastian", sebastian);
            SetField(flow, "skip", skip);
            SetField(flow, "storyLight", light);
            SetField(flow, "moonPath", path);
            SetField(flow, "stars", stars);
            var so = new SerializedObject(flow);
            SetLook(so, "night", new StoryLook
            {
                skyTint = new Color(0.12f, 0.16f, 0.3f), groundColor = new Color(0.03f, 0.04f, 0.07f), exposure = 0.25f,
                lightColor = new Color(0.6f, 0.7f, 1f), lightIntensity = 0.35f, ambient = new Color(0.06f, 0.08f, 0.14f),
            });
            SetLook(so, "dawn", new StoryLook
            {
                skyTint = new Color(0.95f, 0.62f, 0.48f), groundColor = new Color(0.35f, 0.3f, 0.3f), exposure = 0.9f,
                lightColor = new Color(1f, 0.76f, 0.55f), lightIntensity = 0.9f, ambient = new Color(0.45f, 0.4f, 0.42f),
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, InterludeScenePath);
        }

        static void SetLook(SerializedObject so, string field, StoryLook look)
        {
            so.FindProperty(field + ".skyTint").colorValue = look.skyTint;
            so.FindProperty(field + ".groundColor").colorValue = look.groundColor;
            so.FindProperty(field + ".exposure").floatValue = look.exposure;
            so.FindProperty(field + ".lightColor").colorValue = look.lightColor;
            so.FindProperty(field + ".lightIntensity").floatValue = look.lightIntensity;
            so.FindProperty(field + ".ambient").colorValue = look.ambient;
        }

        /// <summary>"The lakefront lights from the Volta machine still on": lamps along Como's lakefront, a few lit windows.</summary>
        static void AddLakefrontLamps(Materials mats)
        {
            var lamps = new GameObject("Lakefront Lamps").transform;
            for (int i = 0; i < 12; i++)
            {
                float x = -44f + i * 8f;
                var post = new GameObject($"Lamp {i + 1}").transform;
                post.SetParent(lamps, false);
                post.position = new Vector3(x, 0.9f, 54f);
                Visual(PrimitiveType.Cylinder, "Post", post, new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 1.6f, 0.12f), mats.paddleShaft);
                Visual(PrimitiveType.Sphere, "Bulb", post, new Vector3(0f, 3.3f, 0f), Vector3.one * 0.45f, mats.lamp)
                    .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (i % 3 != 1) continue; // only a few real lights (Quest)
                var glow = new GameObject("Light").AddComponent<Light>();
                glow.transform.SetParent(post, false);
                glow.transform.localPosition = new Vector3(0f, 3f, -1f);
                glow.type = LightType.Point;
                glow.range = 16f;
                glow.intensity = 2.5f;
                glow.color = new Color(1f, 0.85f, 0.55f);
                glow.shadows = LightShadows.None;
            }
            var rng = new System.Random(31);
            for (int i = 0; i < 26; i++)
            {
                var window = Visual(PrimitiveType.Quad, $"Window {i + 1}", lamps,
                    new Vector3(-44f + (float)rng.NextDouble() * 88f, 3f + (float)rng.NextDouble() * 8f, 60.9f),
                    new Vector3(0.9f, 1.2f, 1f), mats.lamp);
                window.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Strips of moonlight on the water, from the kayak to the north (toward Colico).</summary>
        static MoonPath BuildMoonPath(Materials mats)
        {
            var root = new GameObject("Moon Path");
            const int count = 12;
            var segments = new Object[count];
            for (int i = 0; i < count; i++)
            {
                float length = 3f;
                float z = NightKayakPosition.z - 2.5f - length * (i + 0.5f);
                float width = Mathf.Lerp(1.2f, 4f, i / (float)(count - 1));
                var strip = Visual(PrimitiveType.Quad, $"Segment {i + 1}", root.transform,
                    new Vector3(NightKayakPosition.x, Lake.WaterHeight + 0.03f, z), new Vector3(width, length, 1f), mats.moonPath);
                strip.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lying on the water, facing up
                var r = strip.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                segments[i] = r;
            }
            var path = root.AddComponent<MoonPath>();
            SetArray(path, "segments", segments);
            return path;
        }

        // ================================================================ the Feast

        struct StandDef
        {
            public string name, line, sign;
            public System.Action<Transform, Materials> model;
            public float scale;
        }

        static readonly StandDef[] FeastStands =
        {
            new StandDef { name = "Boat", line = "SEB_FEAST_02", sign = "UI_STAND_BOAT", model = TreasureBoatModel, scale = 0.45f },
            new StandDef { name = "Statue", line = "SEB_FEAST_03", sign = "UI_STAND_STATUE", model = MarbleStatueModel, scale = 0.6f },
            new StandDef { name = "Machine", line = "SEB_FEAST_04", sign = "UI_STAND_MACHINE", model = ElectricMachineModel, scale = 0.5f },
            new StandDef { name = "Cannon", line = "SEB_FEAST_05", sign = "UI_STAND_CANNON", model = CannonModel, scale = 0.7f },
        };

        static void BuildFeastScene(Scene scene, Materials mats, GameObject kayakPrefab)
        {
            var sun = AddSun();
            AddSimulatorSpawner();
            AddLakeAndMountains(mats);
            AddLeccoShore(mats);
            // "The lake is blue and clear": always the clean look, whatever the save says.
            var environment = AddEnvironment(mats, sun);
            var envSo = new SerializedObject(environment);
            envSo.FindProperty("forceProgress").floatValue = 1f;
            envSo.ApplyModifiedPropertiesWithoutUndo();
            AddLeccoLife(mats, FeastKayakPosition);

            var flowGo = new GameObject("Feast Finale");
            var flow = flowGo.AddComponent<FeastFinale>();
            var kayakGo = PlaceStoryKayak(scene, kayakPrefab, FeastKayakPosition, 0f, flow);
            var kayak = kayakGo.transform;

            // Four stands along the promenade, facing the kayak, all within pointer reach (10 m).
            var stands = new Object[FeastStands.Length];
            var flags = new System.Collections.Generic.List<Object>();
            var standsRoot = new GameObject("Stands").transform;
            for (int i = 0; i < FeastStands.Length; i++)
            {
                float x = -6.3f + i * 4.2f;
                stands[i] = BuildStand(standsRoot, FeastStands[i], new Vector3(x, PromenadeHeight, 55.4f), mats, flags);
            }
            // Bunting poles between the stands.
            for (int i = 0; i < 5; i++)
                flags.Add(BuildFlag(standsRoot, new Vector3(-8.4f + i * 4.2f, PromenadeHeight, 56.6f), FlagMaterial(mats, i + 1), 3.6f, mats.paddleShaft));

            var people = new Object[4];
            var crowdColors = new[] { mats.person1, mats.person2, mats.person3, mats.houseColors2 };
            for (int i = 0; i < people.Length; i++)
                people[i] = BuildWalker(crowdColors[i], i, mats);

            var sebastian = BuildSebastian(mats);
            sebastian.transform.position = new Vector3(25f, 18f, 80f);
            var flyAway = new GameObject("Sebastian Fly Away").transform;
            flyAway.position = new Vector3(-40f, 28f, -70f);

            var skip = BuildSkipHold(flowGo, kayak);
            var logo = BuildLogo();

            var credits = BuildCredits(kayak, out var playAgain, out var quit);

            SetField(flow, "sebastian", sebastian);
            SetField(flow, "flyAway", flyAway);
            SetField(flow, "skip", skip);
            SetField(flow, "logo", logo);
            SetArray(flow, "stands", stands);
            SetArray(flow, "flags", flags.ToArray());
            SetArray(flow, "people", people);
            SetField(flow, "creditsPanel", credits);
            SetField(flow, "playAgainButton", playAgain);
            SetField(flow, "quitButton", quit);

            EditorSceneManager.SaveScene(scene, FeastScenePath);
        }

        static Material FlagMaterial(Materials mats, int i) =>
            (i % 4) switch { 0 => mats.sail, 1 => mats.flagGreen, 2 => mats.houseColors3, _ => mats.houseColors1 };

        static FeastStand BuildStand(Transform parent, StandDef def, Vector3 position, Materials mats, System.Collections.Generic.List<Object> flags)
        {
            var go = new GameObject($"Stand {def.name}");
            var t = go.transform;
            t.SetParent(parent, false);
            t.position = position;
            var toKayak = FeastKayakPosition - position;
            toKayak.y = 0f;
            t.rotation = Quaternion.LookRotation(toKayak); // the front (sign) faces the kayak
            go.layer = PointableLayerIndex;
            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.1f, 0f);
            collider.size = new Vector3(2.4f, 2.2f, 1.6f);
            collider.isTrigger = true;

            Visual(PrimitiveType.Cube, "Table", t, new Vector3(0f, 0.45f, 0f), new Vector3(2f, 0.9f, 1.2f), mats.stand);
            var treasure = new GameObject("Treasure").transform;
            treasure.SetParent(t, false);
            treasure.localPosition = new Vector3(0f, 0.9f, 0f);
            treasure.localScale = Vector3.one * def.scale;
            def.model(treasure, mats);

            // Small sign at the front of the table.
            var sign = UiCanvas(t, "Sign", new Vector2(900f, 220f), new Vector3(0f, 0.5f, 0.61f), new Vector3(0f, 180f, 0f));
            UiPanel(sign, "Background", Vector2.zero, new Vector2(900f, 220f), PanelColor);
            var text = UiText(sign, "Text", Vector2.zero, new Vector2(860f, 200f), 72f, def.sign);
            text.fontStyle = FontStyles.Bold;
            AddLocalized(text, def.sign);

            var hover = Visual(PrimitiveType.Cylinder, "Hover Glow (D)", t, new Vector3(0f, 0.02f, 0f), new Vector3(2.8f, 0.01f, 2f), mats.mapOutline);
            var lit = Visual(PrimitiveType.Cylinder, "Lit Glow (D)", t, new Vector3(0f, 0.04f, 0f), new Vector3(2.6f, 0.012f, 1.8f), mats.lamp);
            var shine = new GameObject("Wet Shine (D)").transform;
            shine.SetParent(t, false);
            var rng = new System.Random(def.name.Length * 7);
            for (int i = 0; i < 8; i++)
                Visual(PrimitiveType.Sphere, $"Glint {i + 1}", shine,
                    new Vector3(((float)rng.NextDouble() - 0.5f) * 1.6f, 1f + (float)rng.NextDouble() * 0.8f, ((float)rng.NextDouble() - 0.5f) * 0.9f),
                    Vector3.one * 0.07f, mats.star);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = r.name.Contains("(D)") || r.transform.parent == shine ? UnityEngine.Rendering.ShadowCastingMode.Off : r.shadowCastingMode;

            // A flag on each stand.
            flags.Add(BuildFlag(t, t.position + t.right * 1.1f + t.forward * -0.5f, FlagMaterial(mats, def.name.Length), 2.6f, mats.paddleShaft));

            var stand = go.AddComponent<FeastStand>();
            var so = new SerializedObject(stand);
            so.FindProperty("lineId").stringValue = def.line;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetField(stand, "hoverGlow", hover);
            SetField(stand, "litGlow", lit);
            SetField(stand, "shine", shine.gameObject);
            return stand;
        }

        /// <summary>A pole with a flag that turns around the pole (FlagFlutter on the pivot at the top).</summary>
        static FlagFlutter BuildFlag(Transform parent, Vector3 basePosition, Material color, float height, Material poleMaterial)
        {
            var pole = new GameObject("Flag Pole").transform;
            pole.SetParent(parent, true);
            pole.position = basePosition;
            pole.rotation = Quaternion.identity;
            Visual(PrimitiveType.Cylinder, "Pole", pole, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.06f, height * 0.5f, 0.06f), poleMaterial);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(pole, false);
            pivot.localPosition = new Vector3(0f, height - 0.3f, 0f);
            Visual(PrimitiveType.Cube, "Flag", pivot, new Vector3(0.4f, 0f, 0f), new Vector3(0.8f, 0.5f, 0.02f), color);
            return pivot.gameObject.AddComponent<FlagFlutter>();
        }

        static FeastWalker BuildWalker(Material color, int index, Materials mats)
        {
            var person = new GameObject($"Townsperson {index + 1}").transform;
            float h = 1.5f + (index % 2) * 0.25f;
            var body = Visual(PrimitiveType.Capsule, "Body", person, new Vector3(0f, h * 0.4f, 0f), new Vector3(0.45f, h * 0.4f, 0.4f), color);
            Visual(PrimitiveType.Sphere, "Head", person, new Vector3(0f, h * 0.88f, 0f), Vector3.one * 0.3f, mats.ceramic);
            var arms = new GameObject("Arms Up").transform;
            arms.SetParent(person, false);
            Visual(PrimitiveType.Cube, "Arm L", arms, new Vector3(-0.28f, h * 0.85f, 0f), new Vector3(0.1f, 0.55f, 0.1f), color)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            Visual(PrimitiveType.Cube, "Arm R", arms, new Vector3(0.28f, h * 0.85f, 0f), new Vector3(0.1f, 0.55f, 0.1f), color)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 20f);

            float z = 56.9f + (index % 2) * 0.5f;
            var from = new Vector3(-15f, PromenadeHeight, z);
            var to = new Vector3(15f, PromenadeHeight, z);
            person.position = Vector3.Lerp(from, to, index / 4f);
            var walker = person.gameObject.AddComponent<FeastWalker>();
            var so = new SerializedObject(walker);
            so.FindProperty("from").vector3Value = from;
            so.FindProperty("to").vector3Value = to;
            so.FindProperty("startAt").floatValue = index / 4f + 0.1f;
            so.FindProperty("speed").floatValue = 0.8f + index * 0.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetField(walker, "arms", arms.gameObject);
            return walker;
        }

        static GameObject BuildCredits(Transform kayak, out WorldButton playAgain, out WorldButton quit)
        {
            var canvas = UiCanvas(kayak, "Credits", new Vector2(1200f, 900f), new Vector3(0f, 1.2f, 2.2f), Vector3.zero);
            var panel = UiPanel(canvas, "Panel", Vector2.zero, new Vector2(1200f, 900f), PanelColor);
            var thanks = UiText(panel, "Thanks", new Vector2(0f, 340f), new Vector2(1100f, 120f), 76f, "UI_THANKS");
            thanks.fontStyle = FontStyles.Bold;
            AddLocalized(thanks, "UI_THANKS");
            var title = UiText(panel, "Credits Title", new Vector2(0f, 230f), new Vector2(1100f, 70f), 48f, "UI_CREDITS_TITLE");
            title.color = CoinColor;
            AddLocalized(title, "UI_CREDITS_TITLE");
            var names = UiText(panel, "Team", new Vector2(0f, 40f), new Vector2(1100f, 300f), 46f, "UI_CREDITS");
            AddLocalized(names, "UI_CREDITS");
            playAgain = UiButton(panel, "Play Again Button", new Vector2(-260f, -330f), new Vector2(440f, 150f), "UI_PLAY_AGAIN", 60f);
            quit = UiButton(panel, "Quit Button", new Vector2(260f, -330f), new Vector2(440f, 150f), "UI_QUIT", 60f);
            return canvas.gameObject;
        }

        // ================================================================ the moon on the lake map

        /// <summary>Replays the night interlude once it was seen (GDD: "it can be watched again from the lake map").</summary>
        static MapStoryMarker BuildStoryMarker(Transform mapRoot, LakeMap map, Vector2 pos, Materials mats)
        {
            var go = new GameObject("Night Interlude Marker");
            var t = go.transform;
            t.SetParent(mapRoot, false);
            t.localPosition = new Vector3(pos.x, 0.02f, pos.y);
            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.08f, 0f);
            collider.size = new Vector3(0.3f, 0.2f, 0.3f);
            collider.isTrigger = true;

            var visual = new GameObject("Moon (D)").transform;
            visual.SetParent(t, false);
            Visual(PrimitiveType.Cylinder, "Disk", visual, new Vector3(0f, 0.1f, 0f), new Vector3(0.18f, 0.01f, 0.18f), mats.moonDisk)
                .transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            Visual(PrimitiveType.Cylinder, "Shadow", visual, new Vector3(0.05f, 0.105f, 0.02f), new Vector3(0.15f, 0.01f, 0.15f), mats.mapGround)
                .transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            var label = UiCanvas(visual, "Label", new Vector2(420f, 80f), new Vector3(0f, 0.01f, -0.17f), new Vector3(60f, 0f, 0f));
            UiPanel(label, "Background", Vector2.zero, new Vector2(420f, 80f), new Color(0f, 0f, 0f, 0.55f));
            var text = UiText(label, "Text", Vector2.zero, new Vector2(400f, 70f), 44f, "UI_NIGHT_REPLAY");
            AddLocalized(text, "UI_NIGHT_REPLAY");
            var glow = Visual(PrimitiveType.Cylinder, "Hover Glow", t, new Vector3(0f, 0.003f, 0f), new Vector3(0.3f, 0.004f, 0.3f), mats.mapOutline);

            var marker = go.AddComponent<MapStoryMarker>();
            SetField(marker, "map", map);
            SetField(marker, "visual", visual.gameObject);
            SetField(marker, "hoverGlow", glow);
            var so = new SerializedObject(marker);
            so.FindProperty("sceneName").stringValue = NightInterlude.SceneName;
            so.ApplyModifiedPropertiesWithoutUndo();
            return marker;
        }
    }
}

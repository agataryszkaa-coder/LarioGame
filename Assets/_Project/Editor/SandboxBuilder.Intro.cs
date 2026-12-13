using System.Linq;
using CleanWaters.Core;
using CleanWaters.Intro;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.Trash;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Phase 6: the first scene of the game (GDD Scene 0, 1 and 2).
    /// Language panel, grey lake on the Lecco side, rising logo, Sebastian (greybox gull),
    /// the San Nicolò statue, the tutorial circle and the practice area.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string IntroScenePath = ScenesDir + "/Intro.unity";

        static readonly Vector3 StatuePosition = new Vector3(-3.5f, 0f, 2f);

        // ---------------------------------------------------------------- on the kayak prefab

        static void BuildKayakIntroParts(Transform kayak, Transform leftController, Transform rightController, Materials mats)
        {
            // The Lario moment: ripple ring + wind + soft vibration. Levels use it too.
            var windGo = new GameObject("Lario Wind (D)");
            windGo.transform.SetParent(kayak, false);
            var wind = windGo.AddComponent<AudioSource>();
            wind.playOnAwake = false;
            wind.loop = true;
            wind.spatialBlend = 0f;
            var lario = kayak.gameObject.AddComponent<LarioEffect>();
            SetField(lario, "center", kayak);
            SetField(lario, "ringMaterial", mats.larioRing);
            SetField(lario, "wind", wind);

            // Glowing markers on the controllers: grip (side) and trigger (front, under the index finger).
            var grips = new GameObject[2];
            var triggers = new GameObject[2];
            int i = 0;
            foreach (var (controller, inward) in new[] { (leftController, 1f), (rightController, -1f) })
            {
                grips[i] = Visual(PrimitiveType.Sphere, "Hint Grip (D)", controller, new Vector3(inward * 0.02f, -0.03f, -0.03f), Vector3.one * 0.025f, mats.focus);
                triggers[i] = Visual(PrimitiveType.Sphere, "Hint Trigger (D)", controller, new Vector3(0f, -0.025f, 0.035f), Vector3.one * 0.025f, mats.focus);
                i++;
            }
            var hints = kayak.gameObject.AddComponent<ControllerHints>();
            SetArray(hints, "gripMarkers", grips);
            SetArray(hints, "triggerMarkers", triggers);

            // Where Sebastian lands: on the bow, in front of the mini-map.
            var perch = new GameObject("Sebastian Perch");
            perch.transform.SetParent(kayak, false);
            perch.transform.localPosition = new Vector3(0f, 0.2f, 1.6f);
        }

        // ---------------------------------------------------------------- the scene

        static void BuildIntroScene(Scene scene, Materials mats, GameObject kayakPrefab, TrashType[] types)
        {
            AddSun();
            AddSimulatorSpawner();
            AddLakeAndMountains(mats);
            AddLeccoShore(mats);

            // GDD Scene 1: "The sky is grey, the water dull" (Phase 7 makes it brighter level by level).
            GameObject.Find("Water").GetComponent<Renderer>().sharedMaterial = mats.waterDull;
            RenderSettings.skybox = mats.skyGrey;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.55f, 0.57f, 0.6f);
            RenderSettings.fogStartDistance = 50f;
            RenderSettings.fogEndDistance = 260f;

            var kayakGo = (GameObject)PrefabUtility.InstantiatePrefab(kayakPrefab, scene);
            kayakGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var kayak = kayakGo.transform;
            var mover = kayakGo.GetComponent<KayakMover>();
            var head = kayak.Find("XR Origin (XR Rig)/Camera Offset/Main Camera");

            TrashType Find(string id) => types.First(t => t.id == id);
            var bottle = Find("PLASTIC_BOTTLE");
            var bag = Find("PLASTIC_BAG");

            var languagePanel = BuildLanguagePanel(kayak);
            var logo = BuildLogo();
            var sebastian = BuildSebastian(mats);
            var statuePerch = BuildStatue(mats);
            var farTrash = BuildFarTrash(mats);
            var circle = BuildTutorialCircle(mats);

            var practiceGo = new GameObject("Practice Area");
            var practice = practiceGo.AddComponent<PracticeArea>();
            SetField(practice, "kayak", kayak);
            SetField(practice, "kayakRewards", kayakGo.GetComponent<TrashRewards>());
            SetField(practice, "cargo", kayakGo.GetComponent<KayakCargo>());
            SetArray(practice, "practiceTypes", new Object[] { bottle, bag });

            var minimap = kayak.Find("Minimap").gameObject;
            var hud = kayakGo.GetComponentInChildren<LevelHud>(true);
            var menus = kayakGo.GetComponent<KayakMenus>();

            var tutorialGo = new GameObject("Tutorial");
            var tutorial = tutorialGo.AddComponent<Tutorial>();
            SetField(tutorial, "kayak", mover);
            SetField(tutorial, "hud", hud);
            SetField(tutorial, "minimap", minimap);
            SetField(tutorial, "menus", menus);
            SetField(tutorial, "hints", kayakGo.GetComponent<ControllerHints>());
            SetField(tutorial, "circle", circle);
            SetField(tutorial, "practice", practice);
            SetField(tutorial, "firstTrash", bottle);
            SetArray(tutorial, "moreTrash", new Object[] { bottle, bag, bottle, bag });

            var flowGo = new GameObject("Intro Flow");
            var skip = BuildSkipHold(flowGo, kayak);
            var flow = flowGo.AddComponent<IntroFlow>();
            SetField(flow, "kayak", mover);
            SetField(flow, "fader", kayakGo.GetComponentInChildren<ScreenFader>(true));
            SetField(flow, "hud", hud);
            SetField(flow, "minimap", minimap);
            SetField(flow, "menus", menus);
            SetField(flow, "head", head);
            SetField(flow, "lario", kayakGo.GetComponent<LarioEffect>());
            SetField(flow, "kayakPerch", kayak.Find("Sebastian Perch"));
            SetField(flow, "languagePanel", languagePanel);
            SetField(flow, "logo", logo);
            SetField(flow, "sebastian", sebastian);
            SetField(flow, "statuePerch", statuePerch);
            SetField(flow, "tutorial", tutorial);
            SetField(flow, "practice", practice);
            SetField(flow, "skip", skip);
            SetField(flow, "farTrash", farTrash);

            EditorSceneManager.SaveScene(scene, IntroScenePath);
        }

        // ---------------------------------------------------------------- Scene 0: language

        static LanguagePanel BuildLanguagePanel(Transform kayak)
        {
            // Floats over the water in front of the kayak, at eye height.
            var canvas = UiCanvas(kayak, "Language Panel", new Vector2(1300f, 800f), new Vector3(0f, 1.15f, 2.3f), Vector3.zero);
            var panel = UiPanel(canvas, "Panel", Vector2.zero, new Vector2(1300f, 800f), PanelColor);
            // Both languages at once: nobody has chosen yet.
            var title = UiText(panel, "Title", new Vector2(0f, 290f), new Vector2(1200f, 160f), 64f, "Scegli la lingua\n<size=80%>Choose your language</size>");
            title.fontStyle = FontStyles.Bold;

            var italian = LanguageButton(panel, "Italiano Button", -300f, "Italiano", new Color(0.2f, 0.65f, 0.35f));
            var english = LanguageButton(panel, "English Button", 300f, "English", new Color(0.25f, 0.45f, 0.85f));

            var component = canvas.gameObject.AddComponent<LanguagePanel>();
            SetField(component, "panel", panel.gameObject);
            SetField(component, "italianButton", italian);
            SetField(component, "englishButton", english);
            panel.gameObject.SetActive(false);
            return component;
        }

        static WorldButton LanguageButton(RectTransform panel, string name, float x, string word, Color flagColor)
        {
            var button = UiButton(panel, name, new Vector2(x, -80f), new Vector2(500f, 420f), null, 80f);
            var rect = (RectTransform)button.transform;
            UiIcon(rect, "Icon (D) Flag", new Vector2(0f, 95f), new Vector2(220f, 140f), flagColor);
            UiIcon(rect, "Icon (D) Speaker", new Vector2(170f, 150f), new Vector2(70f, 70f), Color.white);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.text = word;
            Place((RectTransform)label.transform, new Vector2(0f, -110f), new Vector2(480f, 140f));
            return button;
        }

        // ---------------------------------------------------------------- Scene 1: logo, Sebastian, statue

        static LogoRiser BuildLogo()
        {
            var root = new GameObject("Logo Riser");
            var logo = new GameObject("Logo (D)", typeof(RectTransform));
            logo.transform.SetParent(root.transform, false);
            var text = logo.AddComponent<TextMeshPro>();
            text.text = "CLEAN WATERS\n<size=45%>Lago di Como</size>";
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.9f, 0.97f, 1f);
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = 2000f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            ((RectTransform)logo.transform).sizeDelta = new Vector2(150f, 45f); // metres, ~120 m away

            var riser = root.AddComponent<LogoRiser>();
            SetField(riser, "logo", logo.transform);
            return riser;
        }

        static SeagullActor BuildSebastian(Materials mats)
        {
            var gull = new GameObject("Sebastian (greybox gull)");
            gull.transform.position = new Vector3(-30f, 18f, 45f); // far away, he flies in

            var body = new GameObject("Body").transform;
            body.SetParent(gull.transform, false);
            Visual(PrimitiveType.Sphere, "Belly", body, new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.18f, 0.34f), mats.gullWhite);
            Visual(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 0.25f, 0.14f), Vector3.one * 0.13f, mats.gullWhite);
            Visual(PrimitiveType.Cube, "Beak", body, new Vector3(0f, 0.24f, 0.23f), new Vector3(0.03f, 0.03f, 0.08f), mats.beak);
            Visual(PrimitiveType.Cube, "Wing Left", body, new Vector3(-0.1f, 0.15f, -0.03f), new Vector3(0.03f, 0.1f, 0.26f), mats.gullGrey);
            Visual(PrimitiveType.Cube, "Wing Right", body, new Vector3(0.1f, 0.15f, -0.03f), new Vector3(0.03f, 0.1f, 0.26f), mats.gullGrey);
            Visual(PrimitiveType.Cube, "Tail", body, new Vector3(0f, 0.12f, -0.2f), new Vector3(0.1f, 0.03f, 0.1f), mats.gullGrey);

            var cry = gull.AddComponent<AudioSource>();
            cry.playOnAwake = false;
            cry.spatialBlend = 1f;

            var actor = gull.AddComponent<SeagullActor>();
            SetField(actor, "cry", cry);
            SetField(actor, "body", body);
            return actor;
        }

        /// <summary>The San Nicolò statue on its rock in the water beside the kayak. Returns Sebastian's spot on top.</summary>
        static Transform BuildStatue(Materials mats)
        {
            var statue = new GameObject("San Nicolo Statue (greybox)").transform;
            statue.position = StatuePosition;
            Visual(PrimitiveType.Cylinder, "Rock", statue, new Vector3(0f, 0.2f, 0f), new Vector3(1.4f, 0.45f, 1.4f), mats.mountain);
            Visual(PrimitiveType.Cylinder, "Pedestal", statue, new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 0.35f, 0.7f), mats.statue);
            Visual(PrimitiveType.Capsule, "Figure", statue, new Vector3(0f, 1.95f, 0f), new Vector3(0.45f, 0.7f, 0.45f), mats.statue);
            var perch = new GameObject("Sebastian Perch").transform;
            perch.SetParent(statue, false);
            perch.localPosition = new Vector3(0f, 2.65f, 0f);
            return perch;
        }

        static GameObject BuildFarTrash(Materials mats)
        {
            // GDD Scene 1: "a few pieces of trash float far away". Mood only: not pickable.
            var root = new GameObject("Far Trash (mood)");
            var rng = new System.Random(3);
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 20f) * Mathf.Deg2Rad;
                float d = 35f + (float)rng.NextDouble() * 15f;
                bool isBag = i % 2 == 1;
                Visual(isBag ? PrimitiveType.Cube : PrimitiveType.Cylinder, isBag ? "Bag" : "Bottle", root.transform,
                    new Vector3(Mathf.Sin(a) * d, 0.05f, Mathf.Cos(a) * d),
                    isBag ? new Vector3(0.5f, 0.1f, 0.5f) : new Vector3(0.15f, 0.2f, 0.15f),
                    isBag ? mats.bag : mats.plastic);
            }
            return root;
        }

        // ---------------------------------------------------------------- Scene 2: tutorial

        static WaterCircle BuildTutorialCircle(Materials mats)
        {
            var go = new GameObject("Tutorial Circle");
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = mats.tutorialCircle;
            line.startColor = line.endColor = new Color(0.4f, 1f, 0.95f, 0.9f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            // Default "View" alignment: the ring stays thick even when seen low over the water from the seat.
            var circle = go.AddComponent<WaterCircle>();
            go.SetActive(false);
            return circle;
        }

        static SkipHold BuildSkipHold(GameObject owner, Transform kayak)
        {
            // Small hint on the deck, behind the HUD: "Hold B to skip" + a bar that fills.
            var canvas = UiCanvas(kayak, "Skip Hint", new Vector2(520f, 110f), new Vector3(0f, 0.36f, 0.4f), new Vector3(50f, 0f, 0f));
            var hint = UiPanel(canvas, "Hint", Vector2.zero, new Vector2(520f, 110f), PanelColor);
            var text = UiText(hint, "Text", new Vector2(0f, 12f), new Vector2(500f, 60f), 36f, "UI_SKIP_HOLD");
            AddLocalized(text, "UI_SKIP_HOLD");
            var barBack = UiPanel(hint, "Bar Back", new Vector2(0f, -35f), new Vector2(460f, 16f), new Color(1f, 1f, 1f, 0.2f));
            var fill = UiPanel(barBack, "Bar Fill", Vector2.zero, Vector2.zero, new Color(1f, 0.85f, 0.3f));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            var skip = owner.AddComponent<SkipHold>();
            SetField(skip, "hint", hint.gameObject);
            SetField(skip, "fill", fill);
            return skip;
        }
    }
}

using CleanWaters.Core;
using CleanWaters.Kayak;
using CleanWaters.Level;
using CleanWaters.Meta;
using CleanWaters.Trash;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Phase 5 greybox: characters (data + placeholder models), the GameConfig in Resources,
    /// and on the kayak: lake map, characters screen, the two bow buttons, character stats.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string GameConfigPath = ResourcesDir + "/GameConfig.asset";

        struct CharacterDef
        {
            public string id, file, nameId, kindId;
            public int price, speed, overview;
            public Color color;
        }

        // GDD "Characters screen" (prices are placeholders to tune after playtests).
        static readonly CharacterDef[] CharacterDefs =
        {
            new CharacterDef { id = "RUNE", file = "Character_Rune", nameId = "UI_CHAR_RUNE", kindId = "UI_CHAR_RUNE_KIND",
                price = 0, speed = 1, overview = 2, color = new Color(0.95f, 0.55f, 0.2f) },
            new CharacterDef { id = "BOB", file = "Character_Bob", nameId = "UI_CHAR_BOB", kindId = "UI_CHAR_BOB_KIND",
                price = 180, speed = 3, overview = 1, color = new Color(0.6f, 0.42f, 0.25f) },
            new CharacterDef { id = "ADA", file = "Character_Ada", nameId = "UI_CHAR_ADA", kindId = "UI_CHAR_ADA_KIND",
                price = 400, speed = 2, overview = 5, color = new Color(0.62f, 0.66f, 0.7f) },
        };

        // ---------------------------------------------------------------- data

        static void EnsureCharacters(Materials mats)
        {
            foreach (var def in CharacterDefs)
            {
                var model = BuildCharacterModel(def.id, mats);
                var prefab = PrefabUtility.SaveAsPrefabAsset(model, $"{CharacterPrefabsDir}/{def.file}.prefab");
                Object.DestroyImmediate(model);

                string path = $"{CharactersDataDir}/{def.file}.asset";
                bool isNew = AssetDatabase.LoadAssetAtPath<CharacterData>(path) == null;
                var data = LoadOrCreate<CharacterData>(path);
                if (isNew)
                {
                    data.id = def.id;
                    data.nameLineId = def.nameId;
                    data.kindLineId = def.kindId;
                    data.price = def.price;
                    data.startSpeed = def.speed;
                    data.startOverview = def.overview;
                    data.color = def.color;
                }
                if (data.previewModel == null) data.previewModel = prefab;
                EditorUtility.SetDirty(data);
            }
        }

        /// <summary>Placeholder models (E replaces them). Pivot at the feet, facing +Z, about 0.5 m tall.</summary>
        static GameObject BuildCharacterModel(string id, Materials mats)
        {
            var root = new GameObject($"Character_{id}");
            var t = root.transform;
            switch (id)
            {
                case "RUNE": // a kid in a life vest
                    Visual(PrimitiveType.Capsule, "Body", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.22f, 0.2f, 0.22f), mats.rune);
                    Visual(PrimitiveType.Sphere, "Head", t, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.18f, mats.building);
                    Visual(PrimitiveType.Cube, "Cap", t, new Vector3(0f, 0.58f, 0.03f), new Vector3(0.17f, 0.04f, 0.2f), mats.bowMarker);
                    break;
                case "BOB": // a nutria: long low body, orange teeth, thin tail
                    var body = Visual(PrimitiveType.Capsule, "Body", t, new Vector3(0f, 0.13f, 0f), new Vector3(0.25f, 0.22f, 0.25f), mats.bob);
                    body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Visual(PrimitiveType.Sphere, "Head", t, new Vector3(0f, 0.17f, 0.25f), Vector3.one * 0.17f, mats.bob);
                    Visual(PrimitiveType.Sphere, "Nose", t, new Vector3(0f, 0.16f, 0.34f), Vector3.one * 0.05f, mats.seat);
                    Visual(PrimitiveType.Cube, "Teeth", t, new Vector3(0f, 0.11f, 0.33f), new Vector3(0.05f, 0.04f, 0.02f), mats.buoy);
                    var tail = Visual(PrimitiveType.Cylinder, "Tail", t, new Vector3(0f, 0.06f, -0.36f), new Vector3(0.04f, 0.15f, 0.04f), mats.seat);
                    tail.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
                    break;
                default: // ADA, a grey heron: tall, long neck, yellow beak and legs
                    Visual(PrimitiveType.Sphere, "Body", t, new Vector3(0f, 0.42f, 0f), new Vector3(0.2f, 0.22f, 0.32f), mats.ada);
                    Visual(PrimitiveType.Cylinder, "Neck", t, new Vector3(0f, 0.62f, 0.1f), new Vector3(0.05f, 0.12f, 0.05f), mats.ada);
                    Visual(PrimitiveType.Sphere, "Head", t, new Vector3(0f, 0.76f, 0.12f), Vector3.one * 0.09f, mats.ada);
                    Visual(PrimitiveType.Cube, "Beak", t, new Vector3(0f, 0.76f, 0.22f), new Vector3(0.03f, 0.03f, 0.14f), mats.paddleBlade);
                    Visual(PrimitiveType.Cylinder, "Leg L", t, new Vector3(-0.05f, 0.16f, 0f), new Vector3(0.025f, 0.16f, 0.025f), mats.paddleBlade);
                    Visual(PrimitiveType.Cylinder, "Leg R", t, new Vector3(0.05f, 0.16f, 0f), new Vector3(0.025f, 0.16f, 0.025f), mats.paddleBlade);
                    break;
            }
            return root;
        }

        static void EnsureGameConfig()
        {
            var config = LoadOrCreate<GameConfig>(GameConfigPath);
            var levels = new LevelData[LevelDefs.Length];
            for (int i = 0; i < levels.Length; i++)
                levels[i] = AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath(LevelDefs[i]));
            var characters = new CharacterData[CharacterDefs.Length];
            for (int i = 0; i < characters.Length; i++)
                characters[i] = AssetDatabase.LoadAssetAtPath<CharacterData>($"{CharactersDataDir}/{CharacterDefs[i].file}.asset");
            config.levels = levels;
            config.characters = characters;
            config.dialogue = AssetDatabase.LoadAssetAtPath<Dialogue.DialogueDatabase>(VoiceLibraryUpdater.DatabasePath);
            EditorUtility.SetDirty(config);
        }

        // ---------------------------------------------------------------- on the kayak

        static void BuildKayakMeta(Transform kayak, Camera headCamera, KayakMover mover, KayakUi ui, Materials mats)
        {
            // While the map is open the head camera draws only the Overlay layer:
            // the hands, the aim lines, the subtitles and the fade must be on it.
            SetLayerRecursive(kayak.Find("XR Origin (XR Rig)").gameObject, OverlayLayerIndex); // includes the fader
            SetLayerRecursive(kayak.Find("Subtitles").gameObject, OverlayLayerIndex);
            foreach (var pointer in kayak.GetComponentsInChildren<HandPointer>(true))
                pointer.gameObject.layer = OverlayLayerIndex;

            // Bow buttons beside the mini-map, each with an icon placeholder.
            var charactersButton = BowButton(ui.minimapCanvas, "Characters Button", -300f, "UI_CHARACTERS", new Color(0.95f, 0.55f, 0.2f));
            var mapButton = BowButton(ui.minimapCanvas, "Lake Map Button", 300f, "UI_LAKE_MAP", new Color(0.35f, 0.7f, 0.95f));

            var lakeMap = BuildLakeMap(kayak, headCamera, mover, ui.fader, mats);
            var characters = BuildCharacterScreen(kayak, mover, ui.recap, mats);

            var menus = kayak.gameObject.AddComponent<KayakMenus>();
            SetField(menus, "lakeMap", lakeMap);
            SetField(menus, "characters", characters);
            SetField(menus, "mapButton", mapButton);
            SetField(menus, "charactersButton", charactersButton);

            var applier = kayak.gameObject.AddComponent<CharacterApplier>();
            SetField(applier, "kayak", mover);
            SetField(applier, "minimap", ui.minimapCamera);

            BuildKayakSettings(kayak, headCamera, mover, ui, lakeMap, characters, mats); // Phase 10
        }

        static WorldButton BowButton(RectTransform minimapCanvas, string name, float x, string lineId, Color iconColor)
        {
            var button = UiButton(minimapCanvas, name, new Vector2(x, 0f), new Vector2(250f, 190f), lineId, 34f);
            var rect = (RectTransform)button.transform;
            UiIcon(rect, "Icon (D)", new Vector2(0f, 40f), new Vector2(70f, 70f), iconColor);
            var label = (RectTransform)button.GetComponentInChildren<TextMeshProUGUI>().transform;
            Place(label, new Vector2(0f, -50f), new Vector2(240f, 80f));
            return button;
        }

        // ---------------------------------------------------------------- lake map

        static LakeMap BuildLakeMap(Transform kayak, Camera headCamera, KayakMover mover, ScreenFader fader, Materials mats)
        {
            var holder = new GameObject("Lake Map");
            holder.transform.SetParent(kayak, false);

            // A tilted "table" in front of the player: far edge raised so the whole lake is in view.
            var root = new GameObject("Map");
            root.transform.SetParent(holder.transform, false);
            root.transform.localPosition = new Vector3(0f, 0.5f, 2.5f);
            root.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            var r = root.transform;

            Visual(PrimitiveType.Cube, "Ground", r, new Vector3(0f, -0.03f, 0.1f), new Vector3(2.9f, 0.04f, 3.1f), mats.mapGround);

            // Lake Como, an upside-down Y: north arm to Colico, south-west arm to Como, south-east arm to Lecco.
            var fork = new Vector2(0f, 0.25f); // Bellagio
            MapWater(r, new Vector2(0.05f, 1.45f), fork, 0.3f, mats);
            MapWater(r, fork, new Vector2(-0.85f, -1.15f), 0.24f, mats);
            MapWater(r, fork, new Vector2(0.75f, -1.15f), 0.2f, mats);

            var rng = new System.Random(5);
            for (int i = 0; i < 8; i++)
            {
                float z = -1.3f + i * 0.4f;
                MapMountain(r, new Vector2(-1.25f, z), rng, mats);
                MapMountain(r, new Vector2(1.25f, z), rng, mats);
            }
            MapMountain(r, new Vector2(0f, -0.7f), rng, mats);  // the "Triangolo Lariano" between the arms
            MapMountain(r, new Vector2(0f, -1.2f), rng, mats);
            MapMountain(r, new Vector2(-0.55f, 1.3f), rng, mats);
            MapMountain(r, new Vector2(0.6f, 1.3f), rng, mats);

            var map = holder.AddComponent<LakeMap>();

            // One area per level, where its town is.
            var positions = new[] { new Vector2(0.75f, -1.1f), new Vector2(0.28f, 0.55f), new Vector2(-0.85f, -1.1f), new Vector2(0.05f, 1.35f) };
            var areas = new MapArea[LevelDefs.Length];
            for (int i = 0; i < areas.Length; i++)
                areas[i] = BuildMapArea(r, map, AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath(LevelDefs[i])), positions[i], mats);

            // The moon between Como and Colico: replays the night interlude once seen (Phase 9).
            var storyMarker = BuildStoryMarker(r, map, new Vector2(-0.6f, 0.45f), mats);

            // Title at the top, Close at the bottom (GDD).
            var title = UiCanvas(r, "Title", new Vector2(1000f, 140f), new Vector3(0f, 0.3f, 1.75f), new Vector3(20f, 0f, 0f));
            var titleText = UiText(title, "Text", Vector2.zero, new Vector2(1000f, 140f), 90f, "UI_LAKE_MAP");
            titleText.fontStyle = FontStyles.Bold;
            AddLocalized(titleText, "UI_LAKE_MAP");

            var closeCanvas = UiCanvas(r, "Close", new Vector2(360f, 140f), new Vector3(0f, 0.12f, -1.55f), new Vector3(60f, 0f, 0f));
            var close = UiButton(closeCanvas, "Close Button", Vector2.zero, new Vector2(340f, 120f), "UI_CLOSE", 56f);

            // Preview card, moved beside the pointed area at runtime.
            var card = UiCanvas(r, "Preview Card", new Vector2(640f, 440f), Vector3.zero, Vector3.zero);
            var panel = UiPanel(card, "Panel", Vector2.zero, new Vector2(640f, 440f), PanelColor);
            var cardTitle = UiText(panel, "Title", new Vector2(0f, 160f), new Vector2(600f, 90f), 60f, "Lecco");
            cardTitle.fontStyle = FontStyles.Bold;
            var cardInfo = UiText(panel, "Info", new Vector2(0f, 85f), new Vector2(600f, 60f), 42f, "5:00 · 10");
            cardInfo.color = CoinColor;
            var cardStory = UiText(panel, "Story", new Vector2(0f, -40f), new Vector2(600f, 180f), 34f, "Story");
            var cardStatus = UiText(panel, "Status", new Vector2(0f, -170f), new Vector2(600f, 60f), 40f, "");
            cardStatus.fontStyle = FontStyles.Italic;

            // Everything draws on Overlay; colliders stay on Pointable for the hand pointer.
            SetLayerRecursive(root, OverlayLayerIndex);
            foreach (var b in root.GetComponentsInChildren<WorldButton>(true)) b.gameObject.layer = PointableLayerIndex;
            foreach (var a in areas) a.gameObject.layer = PointableLayerIndex;
            storyMarker.gameObject.layer = PointableLayerIndex;

            SetField(map, "mapRoot", root);
            SetArray(map, "areas", areas);
            SetField(map, "closeButton", close);
            SetField(map, "headCamera", headCamera);
            SetField(map, "fader", fader);
            SetField(map, "kayak", mover);
            var so = new SerializedObject(map);
            so.FindProperty("overlayLayer").intValue = OverlayLayerIndex;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetField(map, "previewCard", card);
            SetField(map, "previewTitle", cardTitle);
            SetField(map, "previewInfo", cardInfo);
            SetField(map, "previewStory", cardStory);
            SetField(map, "previewStatus", cardStatus);
            return map;
        }

        static void MapWater(Transform root, Vector2 a, Vector2 b, float width, Materials mats)
        {
            var from = new Vector3(a.x, 0f, a.y);
            var to = new Vector3(b.x, 0f, b.y);
            var water = Visual(PrimitiveType.Cube, "Water", root, (from + to) * 0.5f + Vector3.up * 0.002f,
                new Vector3(width, 0.012f, Vector3.Distance(from, to) + width * 0.5f), mats.mapWater);
            water.transform.localRotation = Quaternion.LookRotation(to - from);
        }

        static void MapMountain(Transform root, Vector2 pos, System.Random rng, Materials mats)
        {
            float h = 0.08f + (float)rng.NextDouble() * 0.22f;
            float w = 0.18f + (float)rng.NextDouble() * 0.1f;
            var m = Visual(PrimitiveType.Cube, "Mountain", root, new Vector3(pos.x, h * 0.5f, pos.y), new Vector3(w, h, w), mats.mapMountain);
            m.transform.localRotation = Quaternion.Euler(0f, 45f + (float)rng.NextDouble() * 20f, 0f);
        }

        static MapArea BuildMapArea(Transform root, LakeMap map, LevelData level, Vector2 pos, Materials mats)
        {
            var go = new GameObject($"Area {level.id}");
            var t = go.transform;
            t.SetParent(root, false);
            t.localPosition = new Vector3(pos.x, 0.02f, pos.y);

            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.05f, 0f);
            collider.size = new Vector3(0.5f, 0.14f, 0.5f);
            collider.isTrigger = true;

            var area = Visual(PrimitiveType.Cylinder, "Area", t, Vector3.zero, new Vector3(0.42f, 0.006f, 0.42f), mats.mapArea);
            var outline = Visual(PrimitiveType.Cylinder, "Outline", t, new Vector3(0f, -0.004f, 0f), new Vector3(0.5f, 0.004f, 0.5f), mats.mapOutline);

            var padlock = new GameObject("Padlock (D)").transform;
            padlock.SetParent(t, false);
            padlock.localPosition = new Vector3(0f, 0.07f, 0f);
            Visual(PrimitiveType.Cube, "Body", padlock, Vector3.zero, new Vector3(0.1f, 0.08f, 0.04f), mats.padlock);
            Visual(PrimitiveType.Cube, "Shackle", padlock, new Vector3(0f, 0.06f, 0f), new Vector3(0.065f, 0.05f, 0.015f), mats.padlock);

            var star = Visual(PrimitiveType.Cube, "Star (D)", t, new Vector3(-0.14f, 0.06f, 0.14f), Vector3.one * 0.07f, mats.minimapDot);
            star.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            var treasureIcon = Visual(PrimitiveType.Cube, "Treasure Icon (D)", t, new Vector3(0.14f, 0.04f, 0.14f), new Vector3(0.11f, 0.05f, 0.06f), mats.treasure);
            var cloud = Visual(PrimitiveType.Sphere, "Cloud", t, new Vector3(0.05f, 0.25f, 0.02f), new Vector3(0.5f, 0.1f, 0.32f), mats.cloud);

            // Town name lying on the map just south of the area.
            var label = UiCanvas(t, "Name", new Vector2(420f, 100f), new Vector3(0f, 0.01f, -0.31f), new Vector3(60f, 0f, 0f));
            UiPanel(label, "Background", Vector2.zero, new Vector2(420f, 100f), new Color(0f, 0f, 0f, 0.55f));
            var name = UiText(label, "Text", Vector2.zero, new Vector2(400f, 90f), 64f, level.nameIt);
            name.fontStyle = FontStyles.Bold;

            var component = go.AddComponent<MapArea>();
            SetField(component, "level", level);
            SetField(component, "map", map);
            SetField(component, "area", area.GetComponent<Renderer>());
            SetField(component, "outline", outline);
            SetField(component, "padlock", padlock.gameObject);
            SetField(component, "star", star);
            SetField(component, "treasureIcon", treasureIcon);
            SetField(component, "cloud", cloud);
            return component;
        }

        // ---------------------------------------------------------------- characters screen

        static CharacterScreen BuildCharacterScreen(Transform kayak, KayakMover mover, RecapBoard recap, Materials mats)
        {
            // Same spot as the recap board (which hides while this is open).
            var canvas = UiCanvas(kayak, "Characters Screen", new Vector2(1200f, 900f), new Vector3(0f, 1.15f, 2.05f), Vector3.zero);
            var screen = UiPanel(canvas, "Screen", Vector2.zero, new Vector2(1200f, 900f), PanelColor);

            var title = UiText(screen, "Title", new Vector2(-100f, 380f), new Vector2(800f, 100f), 70f, "UI_CHARACTERS");
            title.fontStyle = FontStyles.Bold;
            AddLocalized(title, "UI_CHARACTERS");
            UiIcon(screen, "Icon (D) Coin", new Vector2(420f, 380f), new Vector2(56f, 56f), CoinColor);
            var coins = UiText(screen, "Coins", new Vector2(520f, 380f), new Vector2(160f, 80f), 56f, "0");
            coins.color = CoinColor;

            var tilesRoot = new GameObject("Tiles", typeof(RectTransform)).GetComponent<RectTransform>();
            tilesRoot.SetParent(screen, false);
            Place(tilesRoot, Vector2.zero, new Vector2(1200f, 900f));
            var tiles = new CharacterTile[CharacterDefs.Length];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = BuildCharacterTile(tilesRoot, i, (i - 1) * 380f);

            var close = UiButton(screen, "Close Button", new Vector2(0f, -380f), new Vector2(320f, 110f), "UI_CLOSE", 52f);

            // --- pop-up
            var popup = UiPanel(screen, "Popup", Vector2.zero, new Vector2(1120f, 820f), new Color(0.08f, 0.12f, 0.18f, 0.98f));
            var popupName = UiText(popup, "Name", new Vector2(-280f, 320f), new Vector2(500f, 90f), 70f, "Rune");
            popupName.fontStyle = FontStyles.Bold;
            var popupKind = UiText(popup, "Kind", new Vector2(-280f, 245f), new Vector2(500f, 60f), 42f, "Kind");

            // Model stand in front of the panel. Canvas units are mm, so scale back up to metres.
            var stand = new GameObject("Model Stand").transform;
            stand.SetParent(popup, false);
            stand.localPosition = new Vector3(-280f, -280f, -200f);
            stand.localRotation = Quaternion.Euler(0f, 180f, 0f); // models face +Z; the canvas faces away from the player
            stand.localScale = Vector3.one * 900f;
            stand.gameObject.AddComponent<Spinner>();

            UiLabel(popup, "Speed Label", new Vector2(260f, 290f), "UI_SPEED");
            var speedBar = BuildSegmentBar(popup, "Speed Bar", new Vector2(260f, 215f));
            var speedUpgrade = UiButton(popup, "Speed Upgrade", new Vector2(260f, 125f), new Vector2(420f, 95f), null, 40f);
            UiLabel(popup, "Overview Label", new Vector2(260f, 20f), "UI_OVERVIEW");
            var overviewBar = BuildSegmentBar(popup, "Overview Bar", new Vector2(260f, -55f));
            var overviewUpgrade = UiButton(popup, "Overview Upgrade", new Vector2(260f, -145f), new Vector2(420f, 95f), null, 40f);
            var action = UiButton(popup, "Buy Or Choose", new Vector2(260f, -300f), new Vector2(460f, 120f), null, 52f);
            var popupClose = UiButton(popup, "Close Popup", new Vector2(500f, 350f), new Vector2(90f, 90f), null, 50f);
            popupClose.GetComponentInChildren<TextMeshProUGUI>().text = "X";

            var component = canvas.gameObject.AddComponent<CharacterScreen>();
            SetField(component, "screen", screen.gameObject);
            SetField(component, "kayak", mover);
            SetField(component, "coinsText", coins);
            SetField(component, "tilesRoot", tilesRoot.gameObject);
            SetArray(component, "tiles", tiles);
            SetField(component, "closeButton", close);
            SetArray(component, "hideWhileOpen", new Object[] { recap.transform.Find("Board").gameObject });
            SetField(component, "popup", popup.gameObject);
            SetField(component, "popupName", popupName);
            SetField(component, "popupKind", popupKind);
            SetField(component, "modelStand", stand);
            SetField(component, "speedBar", speedBar);
            SetField(component, "overviewBar", overviewBar);
            SetField(component, "speedUpgrade", speedUpgrade);
            SetField(component, "overviewUpgrade", overviewUpgrade);
            SetField(component, "actionButton", action);
            SetField(component, "popupClose", popupClose);
            return component;
        }

        static CharacterTile BuildCharacterTile(RectTransform parent, int index, float x)
        {
            var button = UiButton(parent, $"Tile {index + 1}", new Vector2(x, 10f), new Vector2(340f, 560f), null, 40f);
            var rect = (RectTransform)button.transform;
            Object.DestroyImmediate(rect.Find("Label").gameObject);

            var iconRect = UiPanel(rect, "Icon (D)", new Vector2(0f, 120f), new Vector2(220f, 220f), Color.white);
            var padlock = UiPanel(rect, "Padlock (D)", new Vector2(100f, 210f), new Vector2(70f, 70f), new Color(0.1f, 0.1f, 0.12f));
            var name = UiText(rect, "Name", new Vector2(0f, -60f), new Vector2(320f, 80f), 52f, "Name");
            name.fontStyle = FontStyles.Bold;
            var status = UiText(rect, "Status", new Vector2(0f, -170f), new Vector2(320f, 70f), 40f, "");
            status.color = CoinColor;

            var tile = button.gameObject.AddComponent<CharacterTile>();
            SetField(tile, "button", button);
            SetField(tile, "icon", iconRect.GetComponent<Image>());
            SetField(tile, "nameText", name);
            SetField(tile, "statusText", status);
            SetField(tile, "padlock", padlock.gameObject);
            return tile;
        }

        static SegmentBar BuildSegmentBar(RectTransform parent, string name, Vector2 position)
        {
            var bar = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(parent, false);
            Place(bar, position, new Vector2(440f, 50f));
            var segments = new Object[6];
            for (int i = 0; i < segments.Length; i++)
                segments[i] = UiPanel(bar, $"Segment {i + 1}", new Vector2(-185f + i * 74f, 0f), new Vector2(64f, 44f), Color.white).GetComponent<Image>();
            var component = bar.gameObject.AddComponent<SegmentBar>();
            SetArray(component, "segments", segments);
            return component;
        }

        static void UiLabel(RectTransform parent, string name, Vector2 position, string lineId)
        {
            var text = UiText(parent, name, position, new Vector2(440f, 60f), 44f, lineId);
            AddLocalized(text, lineId);
        }

        static void AddLocalized(TMP_Text text, string lineId)
        {
            var localized = text.gameObject.AddComponent<LocalizedText>();
            var so = new SerializedObject(localized);
            so.FindProperty("lineId").stringValue = lineId;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

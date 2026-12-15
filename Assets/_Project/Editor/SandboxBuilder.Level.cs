using System.Linq;
using CleanWaters.Core;
using CleanWaters.Kayak;
using CleanWaters.Level;
using CleanWaters.Meta;
using CleanWaters.Sorting;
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
    /// Level 1 (Lecco) greybox for Phase 4: town shore, 10 trash items, the sorting dock with
    /// 4 bins, the hidden treasure boat and the LevelFlow that runs it all.
    /// P replaces the look later; positions and wiring stay.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string LeccoLevelPath = LevelsDataDir + "/Level_Lecco.asset";
        static readonly Vector3 BerthPosition = new Vector3(18f, 0f, 0f);

        struct LevelDef
        {
            public string id, file, nameIt, nameEn, rankIt, rankEn, scene, story;
            public int day, trash;
            public float time;
            public string[] start, treasure, success;
            public string mid, minute, lario, failHint;
            public float larioStrength, larioSeconds; // each Lario moment a little longer (GDD)
            public string larioFollowUp;
            public bool larioSweep;
            public string afterWin;     // story scene after a win (Phase 9)
            public bool afterWinOnce;
        }

        // GDD "Lake map" + level pages. Lines that do not exist in the CSV yet stay empty.
        static readonly LevelDef[] LevelDefs =
        {
            new LevelDef { id = "LECCO", larioStrength = 0.2f, larioSeconds = 2.5f, file = "Level_Lecco", nameIt = "Lecco", nameEn = "Lecco", day = 1,
                rankIt = "Kayaker Principiante", rankEn = "Beginner Kayaker", scene = "Level1_Lecco", time = 300f, trash = 10,
                story = "MAP_L1_STORY", start = new[] { "SEB_L1_START_01", "SEB_L1_START_02" }, mid = "SEB_L1_MID_01",
                minute = "SEB_L1_MINUTE_01", treasure = new[] { "SEB_L1_TREASURE_01", "SEB_L1_TREASURE_02", "SEB_L1_TREASURE_03" },
                lario = "SEB_L1_LARIO_01", success = new[] { "SEB_L1_END_01" }, failHint = "SEB_L1_FAILHINT_01" },
            new LevelDef { id = "VARENNA", larioStrength = 0.25f, larioSeconds = 3f, file = "Level_Varenna", nameIt = "Varenna", nameEn = "Varenna", day = 2,
                rankIt = "Pescatore", rankEn = "Fisherman", scene = "Level2_Varenna", time = 285f, trash = 12,
                story = "MAP_L2_STORY", start = new[] { "SEB_L2_START_01", "SEB_L2_START_02" }, mid = "SEB_L2_MID_01",
                minute = "", treasure = new[] { "SEB_L2_TREASURE_01", "SEB_L2_TREASURE_02", "SEB_L2_TREASURE_03" },
                lario = "SEB_L2_LARIO_01", success = new[] { "SEB_L2_END_01" }, failHint = "SEB_L2_FAILHINT_01" },
            new LevelDef { id = "COMO", larioStrength = 0.3f, larioSeconds = 3.5f, larioFollowUp = "SEB_L3_LARIO_02", larioSweep = true,
                afterWin = "Interlude_Night", afterWinOnce = true, file = "Level_Como", nameIt = "Como", nameEn = "Como", day = 3,
                rankIt = "Custode Esperto", rankEn = "Advanced Janitor", scene = "Level3_Como", time = 270f, trash = 14,
                story = "MAP_L3_STORY", start = new[] { "SEB_L3_START_01", "SEB_L3_START_02", "SEB_L3_START_03" }, mid = "SEB_L3_MID_01",
                minute = "", treasure = new[] { "SEB_L3_TREASURE_01", "SEB_L3_TREASURE_02", "SEB_L3_TREASURE_03" },
                lario = "SEB_L3_LARIO_01", success = new[] { "SEB_L3_END_01" }, failHint = "SEB_L3_FAILHINT_01" },
            new LevelDef { id = "COLICO", larioStrength = 0.35f, larioSeconds = 4.5f, afterWin = "Finale_Feast", file = "Level_Colico", nameIt = "Colico", nameEn = "Colico", day = 4,
                rankIt = "Esploratore del Lago Pro", rankEn = "Pro Lake Explorer", scene = "Level4_Colico", time = 255f, trash = 16,
                story = "MAP_L4_STORY", start = new[] { "SEB_L4_START_01", "SEB_L4_START_02" }, mid = "SEB_L4_MID_01",
                minute = "", treasure = new[] { "SEB_L4_TREASURE_01", "SEB_L4_TREASURE_02", "SEB_L4_TREASURE_03" },
                lario = "SEB_L4_LARIO_01", success = new[] { "SEB_L4_END_01", "SEB_L4_END_02" }, failHint = "SEB_L4_FAILHINT_01" },
        };

        static string LevelPath(LevelDef def) => $"{LevelsDataDir}/{def.file}.asset";

        /// <summary>
        /// New level assets get everything. Existing ones only get fields that are still empty
        /// (added in a later phase), so P's tuning and line choices are kept.
        /// </summary>
        static void EnsureLevelData()
        {
            foreach (var def in LevelDefs)
            {
                string path = LevelPath(def);
                bool isNew = AssetDatabase.LoadAssetAtPath<LevelData>(path) == null;
                var level = LoadOrCreate<LevelData>(path);
                if (isNew)
                {
                    level.id = def.id;
                    level.nameIt = def.nameIt;
                    level.nameEn = def.nameEn;
                    level.day = def.day;
                    level.rankIt = def.rankIt;
                    level.rankEn = def.rankEn;
                    level.timeLimit = def.time;
                    level.startLines = def.start;
                    level.midLine = def.mid;
                    level.oneMinuteLine = def.minute;
                    level.treasureLines = def.treasure;
                    level.larioLine = def.lario;
                    level.successLines = def.success;
                    level.failHintLine = def.failHint;
                }
                if (string.IsNullOrEmpty(level.sceneName)) level.sceneName = def.scene;
                if (string.IsNullOrEmpty(level.previewLineId)) level.previewLineId = def.story;
                if (level.previewTrashCount == 0) level.previewTrashCount = def.trash;
                // Como's Lario: a second line and a wave rolling from one hand to the other (filled once).
                if (string.IsNullOrEmpty(level.larioFollowUpLine) && !string.IsNullOrEmpty(def.larioFollowUp))
                {
                    level.larioFollowUpLine = def.larioFollowUp;
                    level.larioSweep = def.larioSweep;
                }
                // Phase 9: the night interlude after Como (once), the Feast after Colico (filled once).
                if (string.IsNullOrEmpty(level.afterWinScene) && !string.IsNullOrEmpty(def.afterWin))
                {
                    level.afterWinScene = def.afterWin;
                    level.afterWinOnce = def.afterWinOnce;
                }
                // Lario strength/length: only replaced while still the untouched defaults (0.25 / 2 s).
                if (isNew || Mathf.Approximately(level.larioSeconds, 2f) && Mathf.Approximately(level.larioHapticStrength, 0.25f))
                {
                    level.larioHapticStrength = def.larioStrength;
                    level.larioSeconds = def.larioSeconds;
                }
                EditorUtility.SetDirty(level);
            }
        }

        static void BuildLeccoScene(Scene scene, Materials mats, GameObject kayakPrefab, TrashType[] types)
        {
            var level = BeginLevelScene(scene, mats, kayakPrefab, AddLeccoShore);
            AddLeccoLife(mats, Vector3.zero);

            // Lecco: 4 plastic bottles, 4 plastic bags, 2 sunglasses (GDD level page), 3 clusters.
            TrashType Find(string id) => types.First(t => t.id == id);
            var bottle = Find("PLASTIC_BOTTLE");
            var bag = Find("PLASTIC_BAG");
            var glasses = Find("SUNGLASSES");
            var trash = new GameObject("Trash").transform;
            PlaceCluster(trash, new Vector3(-4f, 0f, 9f), bottle, bag, bottle);
            PlaceCluster(trash, new Vector3(6f, 0f, 14f), bag, glasses, bottle, bag);
            PlaceCluster(trash, new Vector3(-2f, 0f, 22f), bottle, bag, glasses);

            var treasure = BuildTreasure(mats);
            FinishLevelScene(level, mats, LeccoLevelPath, treasure);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/Level1_Lecco.unity");
        }

        // ---------------------------------------------------------------- shared by every level scene

        struct LevelScene
        {
            public GameObject kayak;
            public KayakMover mover;
        }

        /// <summary>Sun, simulator, lake, town, sky/water that follow progress, and the kayak at the origin facing +Z.</summary>
        static LevelScene BeginLevelScene(Scene scene, Materials mats, GameObject kayakPrefab, System.Action<Materials> addTown)
        {
            var sun = AddSun();
            AddSimulatorSpawner();
            AddLakeAndMountains(mats);
            addTown(mats);
            AddEnvironment(mats, sun); // grey and dull until the lake gets cleaner (Phase 7)

            var kayakGo = (GameObject)PrefabUtility.InstantiatePrefab(kayakPrefab, scene);
            kayakGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return new LevelScene { kayak = kayakGo, mover = kayakGo.GetComponent<KayakMover>() };
        }

        /// <summary>Sorting dock, hand grabbers and the LevelFlow that runs it all. The caller saves the scene.</summary>
        static LevelFlow FinishLevelScene(LevelScene s, Materials mats, string levelPath, TreasureRiser treasure)
        {
            var kayakGo = s.kayak;
            var station = BuildSortingDock(mats);
            BuildSortingGrabbers(kayakGo.transform, station);

            var flowGo = new GameObject("Level Flow");
            var flow = flowGo.AddComponent<LevelFlow>();
            SetField(flow, "level", AssetDatabase.LoadAssetAtPath<LevelData>(levelPath));
            SetField(flow, "kayak", s.mover);
            SetField(flow, "paddle", kayakGo.GetComponentInChildren<PaddleController>(true));
            SetField(flow, "cargo", kayakGo.GetComponent<KayakCargo>());
            SetField(flow, "hud", kayakGo.GetComponentInChildren<LevelHud>(true));
            SetField(flow, "recap", kayakGo.GetComponentInChildren<RecapBoard>(true));
            SetField(flow, "fader", kayakGo.GetComponentInChildren<ScreenFader>(true));
            SetField(flow, "station", station);
            SetField(flow, "treasure", treasure);
            SetField(flow, "menus", kayakGo.GetComponent<KayakMenus>());
            SetField(flow, "lario", kayakGo.GetComponent<LarioEffect>());
            return flow;
        }

        static void PlaceAt(Transform parent, TrashType type, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(type.prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, (position.x * 37f + position.z * 53f) % 360f, 0f));
        }

        /// <summary>A level's secret: hidden 3 m down, ahead of the dock, so the player sees it rise from the berth.</summary>
        static TreasureRiser MakeTreasure(string levelId, string name, System.Action<Transform> build)
        {
            var root = new GameObject(name);
            root.transform.position = BerthPosition + new Vector3(0f, -3f, 9f);
            build(root.transform);
            var riser = root.AddComponent<TreasureRiser>();
            SetField(riser, "treasure", root.transform);
            SetField(riser, "sparkle", SoundSlot(root.transform, "Sparkle (D)", true));
            var so = new SerializedObject(riser);
            so.FindProperty("levelId").stringValue = levelId;
            so.ApplyModifiedPropertiesWithoutUndo();
            return riser;
        }

        // ---------------------------------------------------------------- town

        static void AddLeccoShore(Materials mats)
        {
            var town = new GameObject("Lecco Town (greybox)").transform;
            Visual(PrimitiveType.Cube, "Shore", town, new Vector3(0f, 0.2f, 58f), new Vector3(90f, 1f, 8f), mats.ground);
            var rng = new System.Random(11);
            for (int i = 0; i < 16; i++)
            {
                float x = -40f + i * 5.3f;
                float h = 6f + (float)rng.NextDouble() * 8f;
                float w = 4f + (float)rng.NextDouble() * 1.2f;
                var house = Visual(PrimitiveType.Cube, $"House {i + 1}", town, new Vector3(x, h * 0.5f, 60f + (float)rng.NextDouble() * 3f),
                    new Vector3(w, h, 5f), mats.building);
                Visual(PrimitiveType.Cube, "Roof", house.transform, new Vector3(0f, 0.5f + 0.4f / h, 0f), new Vector3(1.05f, 0.8f / h, 1.05f), mats.roof);
            }
            // Bell tower (Basilica di San Nicolò) so the town reads from the water.
            Visual(PrimitiveType.Cube, "Bell Tower", town, new Vector3(6f, 15f, 64f), new Vector3(4f, 30f, 4f), mats.building);
        }

        // ---------------------------------------------------------------- sorting dock

        static SortingStation BuildSortingDock(Materials mats)
        {
            var dock = new GameObject("Sorting Dock");
            dock.transform.SetPositionAndRotation(BerthPosition, Quaternion.identity);

            // U-shaped floating pontoons around the berth; the kayak slides into the U (bow toward +Z).
            Visual(PrimitiveType.Cube, "Pontoon Left", dock.transform, new Vector3(-1.05f, 0.05f, 0.4f), new Vector3(1.2f, 0.2f, 4.2f), mats.dock);
            Visual(PrimitiveType.Cube, "Pontoon Right", dock.transform, new Vector3(1.05f, 0.05f, 0.4f), new Vector3(1.2f, 0.2f, 4.2f), mats.dock);
            Visual(PrimitiveType.Cube, "Pontoon Front", dock.transform, new Vector3(0f, 0.05f, 2.9f), new Vector3(3.3f, 0.2f, 0.8f), mats.dock);
            Visual(PrimitiveType.Cylinder, "Flag Pole", dock.transform, new Vector3(1.5f, 1.5f, 2.9f), new Vector3(0.08f, 1.5f, 0.08f), mats.paddleShaft);

            var berth = new GameObject("Berth").transform;
            berth.SetParent(dock.transform, false);

            var table = new GameObject("Table").transform;
            table.SetParent(dock.transform, false);
            table.localPosition = new Vector3(0f, 0.62f, 0.45f);
            Visual(PrimitiveType.Cylinder, "Tray", table, new Vector3(0f, -0.06f, 0f), new Vector3(0.32f, 0.01f, 0.32f), mats.tray);
            Visual(PrimitiveType.Cylinder, "Table Leg", dock.transform, new Vector3(0f, 0.27f, 0.45f), new Vector3(0.04f, 0.27f, 0.04f), mats.paddleShaft);

            var station = dock.AddComponent<SortingStation>();
            var bins = new[]
            {
                BuildBin(dock.transform, station, BinType.Multileggero, "UI_BIN_MULTILEGGERO", new Vector3(-0.62f, 0f, -0.05f), mats.binMultileggero, mats),
                BuildBin(dock.transform, station, BinType.Vetro, "UI_BIN_VETRO", new Vector3(-0.62f, 0f, 0.5f), mats.binVetro, mats),
                BuildBin(dock.transform, station, BinType.Indifferenziato, "UI_BIN_INDIFFERENZIATO", new Vector3(0.62f, 0f, -0.05f), mats.binIndifferenziato, mats),
                BuildBin(dock.transform, station, BinType.RAEE, "UI_BIN_RAEE", new Vector3(0.62f, 0f, 0.5f), mats.binRaee, mats),
            };
            SetArray(station, "bins", bins);
            SetField(station, "berth", berth);
            SetField(station, "table", table);
            return station;
        }

        static SortingBin BuildBin(Transform dock, SortingStation station, BinType type, string labelId, Vector3 localPos, Material color, Materials mats)
        {
            float side = Mathf.Sign(localPos.x); // -1 left of the player, +1 right
            var bin = new GameObject($"Bin {type}");
            bin.transform.SetParent(dock, false);
            bin.transform.localPosition = localPos;
            bin.layer = PointableLayerIndex;

            Visual(PrimitiveType.Cube, "Body", bin.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, 0.5f, 0.4f), color);

            var mouth = new GameObject("Mouth").transform;
            mouth.SetParent(bin.transform, false);
            mouth.localPosition = new Vector3(0f, 0.6f, 0f);

            // Lid hinged at the side away from the player.
            var lid = new GameObject("Lid Pivot").transform;
            lid.SetParent(bin.transform, false);
            lid.localPosition = new Vector3(0f, 0.56f, 0.2f);
            Visual(PrimitiveType.Cube, "Lid", lid, new Vector3(0f, 0f, -0.2f), new Vector3(0.42f, 0.03f, 0.42f), color);

            var glow = Visual(PrimitiveType.Cube, "Glow", bin.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.46f, 0.56f, 0.46f), mats.focus);
            glow.SetActive(false);

            // Generous pointing/drop target.
            var collider = bin.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.35f, 0f);
            collider.size = new Vector3(0.5f, 0.7f, 0.5f);
            collider.isTrigger = true;

            // Label: word + icon placeholder + colour strip, facing the player in the kayak.
            var label = UiCanvas(bin.transform, "Label", new Vector2(420f, 160f), new Vector3(-side * 0.21f, 0.3f, 0f), Vector3.zero);
            // A canvas reads correctly when its forward points away from the viewer.
            label.localRotation = Quaternion.LookRotation(new Vector3(side, 0f, 0f));
            UiPanel(label, "Background", Vector2.zero, new Vector2(420f, 160f), new Color(1f, 1f, 1f, 0.95f));
            UiIcon(label, "Icon (D)", new Vector2(-150f, 0f), new Vector2(90f, 90f), color.GetColor("_BaseColor"));
            var word = UiText(label, "Word", new Vector2(45f, 0f), new Vector2(300f, 140f), 44f, labelId);
            word.color = new Color(0.1f, 0.1f, 0.12f);
            word.fontStyle = FontStyles.Bold;
            word.enableAutoSizing = true;
            word.fontSizeMin = 24f;
            word.fontSizeMax = 44f;
            var localized = word.gameObject.AddComponent<LocalizedText>();
            var so = new SerializedObject(localized);
            so.FindProperty("lineId").stringValue = labelId;
            so.ApplyModifiedPropertiesWithoutUndo();

            var right = bin.AddComponent<AudioSource>();
            right.playOnAwake = false;
            right.spatialBlend = 1f;
            var wrong = bin.AddComponent<AudioSource>();
            wrong.playOnAwake = false;
            wrong.spatialBlend = 1f;

            var component = bin.AddComponent<SortingBin>();
            SetEnum(component, "binType", (int)type);
            SetField(component, "station", station);
            SetField(component, "mouth", mouth);
            SetField(component, "lid", lid);
            SetField(component, "glow", glow);
            SetField(component, "rightSound", right);
            SetField(component, "wrongSound", wrong);
            return component;
        }

        static void BuildSortingGrabbers(Transform kayak, SortingStation station)
        {
            foreach (var (hand, path, map) in new[]
                     {
                         (Hand.Left, "XR Origin (XR Rig)/Camera Offset/Left Controller", "XRI Left Interaction"),
                         (Hand.Right, "XR Origin (XR Rig)/Camera Offset/Right Controller", "XRI Right Interaction"),
                     })
            {
                var controller = kayak.Find(path);
                if (controller == null) { Debug.LogError($"[SandboxBuilder] {path} not found on the kayak."); continue; }
                var go = new GameObject($"Sorting Grabber {hand}");
                go.transform.SetParent(station.transform, false);
                var grabber = go.AddComponent<SortingGrabber>();
                SetEnum(grabber, "hand", (int)hand);
                SetField(grabber, "station", station);
                SetField(grabber, "handTransform", controller);
                SetAction(grabber, "grip", map + "/Select Value");
            }
        }

        // ---------------------------------------------------------------- treasure

        static TreasureRiser BuildTreasure(Materials mats) =>
            // Lecco's secret: an old wooden boat, hidden under the water ahead of the dock.
            MakeTreasure("LECCO", "Treasure Boat", boat => TreasureBoatModel(boat, mats));

        // The four treasure models are shared with the Feast's stands (Phase 9).
        static void TreasureBoatModel(Transform boat, Materials mats)
        {
            Visual(PrimitiveType.Cube, "Hull", boat, new Vector3(0f, 0.15f, 0f), new Vector3(1.4f, 0.4f, 4f), mats.treasure);
            Visual(PrimitiveType.Cube, "Bow", boat, new Vector3(0f, 0.3f, 2.1f), new Vector3(0.8f, 0.5f, 0.5f), mats.treasure);
            Visual(PrimitiveType.Cube, "Bench", boat, new Vector3(0f, 0.35f, 0f), new Vector3(1.3f, 0.06f, 0.35f), mats.dock);
        }
    }
}

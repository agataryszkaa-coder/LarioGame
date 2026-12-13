using System.Linq;
using CleanWaters.Core;
using CleanWaters.Kayak;
using CleanWaters.Level;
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

        static void EnsureLevelData()
        {
            if (AssetDatabase.LoadAssetAtPath<LevelData>(LeccoLevelPath) != null) return; // keep P's tuning
            var level = LoadOrCreate<LevelData>(LeccoLevelPath);
            level.id = "LECCO";
            level.nameIt = "Lecco";
            level.nameEn = "Lecco";
            level.day = 1;
            level.rankIt = "Kayaker Principiante";
            level.rankEn = "Beginner Kayaker";
            level.timeLimit = 300f;
            level.startLines = new[] { "SEB_L1_START_01", "SEB_L1_START_02" };
            level.midLine = "SEB_L1_MID_01";
            level.oneMinuteLine = "SEB_L1_MINUTE_01";
            level.treasureLines = new[] { "SEB_L1_TREASURE_01", "SEB_L1_TREASURE_02", "SEB_L1_TREASURE_03" };
            level.larioLine = "SEB_L1_LARIO_01";
            level.successLines = new[] { "SEB_L1_END_01" };
            level.failHintLine = "SEB_L1_FAILHINT_01";
            EditorUtility.SetDirty(level);
        }

        static void BuildLeccoScene(Scene scene, Materials mats, GameObject kayakPrefab, TrashType[] types)
        {
            AddSun();
            AddSimulatorSpawner();
            AddLakeAndMountains(mats);
            AddLeccoShore(mats);

            var kayakGo = (GameObject)PrefabUtility.InstantiatePrefab(kayakPrefab, scene);
            kayakGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Lecco: 4 plastic bottles, 4 plastic bags, 2 sunglasses (GDD level page), 3 clusters.
            TrashType Find(string id) => types.First(t => t.id == id);
            var bottle = Find("PLASTIC_BOTTLE");
            var bag = Find("PLASTIC_BAG");
            var glasses = Find("SUNGLASSES");
            var trash = new GameObject("Trash").transform;
            PlaceCluster(trash, new Vector3(-4f, 0f, 9f), bottle, bag, bottle);
            PlaceCluster(trash, new Vector3(6f, 0f, 14f), bag, glasses, bottle, bag);
            PlaceCluster(trash, new Vector3(-2f, 0f, 22f), bottle, bag, glasses);

            var station = BuildSortingDock(mats);
            BuildSortingGrabbers(kayakGo.transform, station);
            var treasure = BuildTreasure(mats);

            var flowGo = new GameObject("Level Flow");
            var flow = flowGo.AddComponent<LevelFlow>();
            SetField(flow, "level", AssetDatabase.LoadAssetAtPath<LevelData>(LeccoLevelPath));
            SetField(flow, "kayak", kayakGo.GetComponent<KayakMover>());
            SetField(flow, "paddle", kayakGo.GetComponentInChildren<PaddleController>(true));
            SetField(flow, "cargo", kayakGo.GetComponent<KayakCargo>());
            SetField(flow, "hud", kayakGo.GetComponentInChildren<LevelHud>(true));
            SetField(flow, "recap", kayakGo.GetComponentInChildren<RecapBoard>(true));
            SetField(flow, "fader", kayakGo.GetComponentInChildren<ScreenFader>(true));
            SetField(flow, "station", station);
            SetField(flow, "treasure", treasure);

            EditorSceneManager.SaveScene(scene, ScenesDir + "/Level1_Lecco.unity");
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

        static TreasureRiser BuildTreasure(Materials mats)
        {
            // Lecco's secret: an old wooden boat, hidden under the water ahead of the dock.
            var boat = new GameObject("Treasure Boat");
            boat.transform.position = BerthPosition + new Vector3(0f, -3f, 9f);
            Visual(PrimitiveType.Cube, "Hull", boat.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.4f, 0.4f, 4f), mats.treasure);
            Visual(PrimitiveType.Cube, "Bow", boat.transform, new Vector3(0f, 0.3f, 2.1f), new Vector3(0.8f, 0.5f, 0.5f), mats.treasure);
            Visual(PrimitiveType.Cube, "Bench", boat.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.3f, 0.06f, 0.35f), mats.dock);

            var riser = boat.AddComponent<TreasureRiser>();
            SetField(riser, "treasure", boat.transform);
            return riser;
        }
    }
}

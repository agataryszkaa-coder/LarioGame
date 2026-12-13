using System.Linq;
using CleanWaters.Core;
using CleanWaters.Hazards;
using CleanWaters.Level;
using CleanWaters.Trash;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Phase 8: levels 2–4 as greybox scenes (P dresses them later; positions and wiring stay).
    ///  - Varenna: colourful houses, Villa Monastero gardens, a ferry whose wake moves the trash.
    ///  - Como: Volta temple, seaplanes, two soft currents, glass that sinks and comes back up, the electric machine.
    ///  - Colico: beach, reeds, the fort on its hill, 3 fog patches, a breeze that turns the kayak, the cannon.
    /// Every level: kayak at the origin facing the town (+Z), sorting dock on the right, treasure ahead of the dock.
    /// </summary>
    public static partial class SandboxBuilder
    {
        static string LevelAssetPath(string id) => LevelPath(LevelDefs.First(d => d.id == id));

        /// <summary>Each scene starts fresh and (re)loads its assets AFTER the scene switch (see BuildAll).</summary>
        static void BuildLevels234()
        {
            foreach (var build in new System.Action<Scene, Materials, GameObject, System.Func<string, TrashType>>[]
                     { BuildVarennaScene, BuildComoScene, BuildColicoScene })
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var mats = new Materials();
                var types = AssetDatabase.FindAssets("t:TrashType", new[] { TrashDataDir })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<TrashType>(AssetDatabase.GUIDToAssetPath(guid)))
                    .ToArray();
                var kayakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Kayak.prefab");
                build(scene, mats, kayakPrefab, id => types.First(t => t.id == id));
            }
        }

        // ================================================================ Level 2: Varenna

        static void BuildVarennaScene(Scene scene, Materials mats, GameObject kayakPrefab, System.Func<string, TrashType> T)
        {
            var level = BeginLevelScene(scene, mats, kayakPrefab, AddVarennaShore);

            AddLakeLife(mats, "VARENNA", "Heron On The Wall", parent =>
            {
                // "A heron lands on the Villa Monastero wall."
                var h = new GameObject("Heron (E)").transform;
                h.SetParent(parent, false);
                h.position = new Vector3(30f, 2.2f, 53.5f);
                Visual(PrimitiveType.Capsule, "Body", h, new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 0.3f, 0.45f), mats.gullGrey);
                Visual(PrimitiveType.Cylinder, "Neck", h, new Vector3(0f, 1f, 0.12f), new Vector3(0.06f, 0.25f, 0.06f), mats.gullGrey);
            }, riseFromWater: false);

            // 12 items spread along the shore (GDD): 4 bottles, 4 bags, 2 sunglasses, 2 RAEE.
            var trash = new GameObject("Trash").transform;
            string[] kinds = { "PLASTIC_BOTTLE", "PLASTIC_BAG", "SUNGLASSES", "PLASTIC_BOTTLE", "OLD_PHONE", "PLASTIC_BAG",
                               "PLASTIC_BOTTLE", "PLASTIC_BAG", "OLD_HAIRDRYER", "SUNGLASSES", "PLASTIC_BAG", "PLASTIC_BOTTLE" };
            for (int i = 0; i < kinds.Length; i++)
            {
                float x = -38f + i * 6.8f;
                float z = 34f + (i % 3) * 5f; // a ribbon along the shore, inside the ferry's wake
                PlaceAt(trash, T(kinds[i]), new Vector3(x, 0f, z));
            }

            BuildFerry(mats, level.mover);
            new GameObject("First RAEE Line").AddComponent<FirstItemLine>(); // defaults: RAEE, SEB_L2_RAEE_01

            var treasure = MakeTreasure("VARENNA", "Treasure Marble Statue", statue => MarbleStatueModel(statue, mats));

            FinishLevelScene(level, mats, LevelAssetPath("VARENNA"), treasure);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/Level2_Varenna.unity");
        }

        static void AddVarennaShore(Materials mats)
        {
            var town = new GameObject("Varenna (greybox)").transform;
            Visual(PrimitiveType.Cube, "Rocks", town, new Vector3(-10f, 0.6f, 58f), new Vector3(70f, 2f, 8f), mats.mountain);
            var colors = new[] { mats.houseColors1, mats.houseColors2, mats.houseColors3, mats.building };
            var rng = new System.Random(12);
            for (int i = 0; i < 12; i++)
            {
                // Colourful houses stacked up the hill.
                float x = -42f + i * 5.5f;
                float h = 7f + (float)rng.NextDouble() * 6f;
                float z = 60f + (i % 3) * 3f;
                var house = Visual(PrimitiveType.Cube, $"House {i + 1}", town, new Vector3(x, 1.6f + h * 0.5f + (i % 3) * 2f, z),
                    new Vector3(4.6f, h, 5f), colors[i % colors.Length]);
                Visual(PrimitiveType.Cube, "Roof", house.transform, new Vector3(0f, 0.5f + 0.4f / h, 0f), new Vector3(1.05f, 0.8f / h, 1.05f), mats.roof);
            }
            // Villa Monastero gardens: a white wall along the water, hedges and cypresses behind it.
            var villa = new GameObject("Villa Monastero Gardens").transform;
            villa.SetParent(town, false);
            Visual(PrimitiveType.Cube, "Garden", villa, new Vector3(30f, 0.4f, 58f), new Vector3(24f, 1.2f, 9f), mats.ground);
            Visual(PrimitiveType.Cube, "Wall", villa, new Vector3(30f, 1.4f, 53.8f), new Vector3(24f, 1.6f, 0.5f), mats.marble);
            for (int i = 0; i < 6; i++)
                Visual(PrimitiveType.Capsule, $"Cypress {i + 1}", villa, new Vector3(20f + i * 4f, 4f, 59f), new Vector3(1.2f, 3.5f, 1.2f), mats.reed);
            Visual(PrimitiveType.Cube, "Villa", villa, new Vector3(36f, 5f, 61f), new Vector3(12f, 9f, 6f), mats.building);
        }

        static void BuildFerry(Materials mats, Kayak.KayakMover kayak)
        {
            var root = new GameObject("Ferry Route").transform;
            var start = new GameObject("Start").transform;
            start.SetParent(root, false);
            start.position = new Vector3(-95f, 0f, 27f);
            var end = new GameObject("End").transform;
            end.SetParent(root, false);
            end.position = new Vector3(95f, 0f, 27f);

            var ferry = new GameObject("Ferry");
            ferry.transform.SetParent(root, false);
            Visual(PrimitiveType.Cube, "Hull (E)", ferry.transform, new Vector3(0f, 0.8f, 0f), new Vector3(7f, 2f, 22f), mats.building);
            Visual(PrimitiveType.Cube, "Deck", ferry.transform, new Vector3(0f, 2.3f, -1f), new Vector3(6f, 1.2f, 14f), mats.marble);
            Visual(PrimitiveType.Cube, "Bridge", ferry.transform, new Vector3(0f, 3.6f, 4f), new Vector3(4f, 1.4f, 3f), mats.houseColors3);
            Visual(PrimitiveType.Cube, "Wake Foam", ferry.transform, new Vector3(0f, 0.02f, -16f), new Vector3(9f, 0.04f, 12f), mats.bag);
            var icon = Visual(PrimitiveType.Cube, "Minimap Ferry", ferry.transform, new Vector3(0f, 2f, 0f), new Vector3(6f, 0.1f, 20f), mats.minimapKayak);
            icon.layer = MinimapLayerIndex;

            var component = ferry.AddComponent<Ferry>();
            SetField(component, "start", start);
            SetField(component, "end", end);
            SetField(component, "kayak", kayak);
            var horn = SoundSlot(ferry.transform, "Horn (D)", true);
            horn.minDistance = 15f;
            horn.maxDistance = 250f;
            SetField(component, "horn", horn);
        }

        // ================================================================ Level 3: Como

        static void BuildComoScene(Scene scene, Materials mats, GameObject kayakPrefab, System.Func<string, TrashType> T)
        {
            var level = BeginLevelScene(scene, mats, kayakPrefab, AddComoShore);

            AddLakeLife(mats, "COMO", "Agone Fish", parent =>
            {
                // "Agone fish jump": a few silver fish leaping by the kayak.
                for (int i = 0; i < 3; i++)
                {
                    var fish = Visual(PrimitiveType.Capsule, $"Agone {i + 1} (E)", parent, new Vector3(-3f + i * 2.5f, 0.25f, 7f + i * 1.5f),
                        new Vector3(0.12f, 0.2f, 0.12f), mats.marble);
                    fish.transform.localRotation = Quaternion.Euler(60f, i * 40f, 0f);
                }
            }, riseFromWater: true);

            // 14 items: 3 bottles, 3 bags, 2 sunglasses, 2 glass bottles, 2 glass jars, 2 mugs. Glass where the currents are.
            var trash = new GameObject("Trash").transform;
            (string id, Vector3 p)[] items =
            {
                ("PLASTIC_BOTTLE", new Vector3(-6f, 0f, 9f)), ("PLASTIC_BAG", new Vector3(-3f, 0f, 11f)), ("SUNGLASSES", new Vector3(-8f, 0f, 12f)),
                ("GLASS_BOTTLE", new Vector3(-20f, 0f, 19f)), ("GLASS_JAR", new Vector3(-12f, 0f, 22f)), ("PLASTIC_BAG", new Vector3(-24f, 0f, 24f)),
                ("CERAMIC_MUG", new Vector3(-30f, 0f, 30f)), ("PLASTIC_BOTTLE", new Vector3(4f, 0f, 22f)), ("SUNGLASSES", new Vector3(8f, 0f, 18f)),
                ("GLASS_BOTTLE", new Vector3(14f, 0f, 31f)), ("GLASS_JAR", new Vector3(22f, 0f, 34f)), ("PLASTIC_BAG", new Vector3(26f, 0f, 29f)),
                ("CERAMIC_MUG", new Vector3(-2f, 0f, 38f)), ("PLASTIC_BOTTLE", new Vector3(10f, 0f, 42f)),
            };
            foreach (var (id, p) in items) PlaceAt(trash, T(id), p);

            // Two soft currents (GDD): one flowing east, one flowing west, shown by arrows on the water and the mini-map.
            BuildCurrent(mats, level.mover, "Current West Side", new Vector3(-14f, 0f, 20f), 90f);
            BuildCurrent(mats, level.mover, "Current East Side", new Vector3(16f, 0f, 32f), -90f);

            new GameObject("Glass Sinking").AddComponent<GlassSinking>();

            var treasure = MakeTreasure("COMO", "Treasure Electric Machine", machine => ElectricMachineModel(machine, mats));
            BuildMachineSwitch(mats, treasure);

            FinishLevelScene(level, mats, LevelAssetPath("COMO"), treasure);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/Level3_Como.unity");
        }

        static void AddComoShore(Materials mats)
        {
            var town = new GameObject("Como (greybox)").transform;
            Visual(PrimitiveType.Cube, "Lakefront", town, new Vector3(0f, 0.3f, 58f), new Vector3(100f, 1.2f, 9f), mats.dock);
            var rng = new System.Random(13);
            for (int i = 0; i < 14; i++)
            {
                float x = -45f + i * 6.5f;
                if (Mathf.Abs(x - 18f) < 8f) continue; // room for the temple
                float h = 9f + (float)rng.NextDouble() * 9f;
                Visual(PrimitiveType.Cube, $"Building {i + 1}", town, new Vector3(x, h * 0.5f + 0.9f, 64f), new Vector3(5.5f, h, 6f), mats.building);
            }
            // Tempio Voltiano: round, columns, a dome.
            var temple = new GameObject("Volta Temple").transform;
            temple.SetParent(town, false);
            temple.position = new Vector3(18f, 0.9f, 59f);
            Visual(PrimitiveType.Cylinder, "Drum", temple, new Vector3(0f, 3f, 0f), new Vector3(8f, 3f, 8f), mats.marble);
            Visual(PrimitiveType.Sphere, "Dome", temple, new Vector3(0f, 6f, 0f), new Vector3(7f, 4f, 7f), mats.statue);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Visual(PrimitiveType.Cylinder, $"Column {i + 1}", temple, new Vector3(Mathf.Cos(a) * 4.6f, 2.5f, Mathf.Sin(a) * 4.6f), new Vector3(0.5f, 2.5f, 0.5f), mats.marble);
            }
            // Seaplanes parked by the lakefront.
            for (int i = 0; i < 2; i++)
            {
                var plane = new GameObject($"Seaplane {i + 1} (E)").transform;
                plane.SetParent(town, false);
                plane.position = new Vector3(-28f + i * 9f, 0.6f, 51f);
                Visual(PrimitiveType.Capsule, "Body", plane, Vector3.zero, new Vector3(1f, 3f, 1f), mats.marble).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Visual(PrimitiveType.Cube, "Wing", plane, new Vector3(0f, 0.8f, 0.4f), new Vector3(9f, 0.12f, 1.4f), mats.houseColors1);
                Visual(PrimitiveType.Cube, "Float L", plane, new Vector3(-1.5f, -0.5f, 0f), new Vector3(0.4f, 0.3f, 4f), mats.marble);
                Visual(PrimitiveType.Cube, "Float R", plane, new Vector3(1.5f, -0.5f, 0f), new Vector3(0.4f, 0.3f, 4f), mats.marble);
            }
            // The funicular up to Brunate.
            Visual(PrimitiveType.Cube, "Brunate Hill", town, new Vector3(-38f, 12f, 82f), new Vector3(30f, 30f, 20f), mats.ground);
            Visual(PrimitiveType.Cube, "Funicular Track", town, new Vector3(-38f, 13f, 70f), new Vector3(1f, 0.3f, 30f), mats.paddleShaft)
                .transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
        }

        static void BuildCurrent(Materials mats, Kayak.KayakMover kayak, string name, Vector3 center, float yaw)
        {
            var zone = new GameObject(name);
            zone.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            var current = zone.AddComponent<CurrentZone>();
            var arrows = new Transform[5];
            for (int i = 0; i < arrows.Length; i++)
            {
                var arrow = new GameObject($"Arrow {i + 1}").transform;
                arrow.SetParent(zone.transform, false);
                arrow.localPosition = new Vector3((i % 2 - 0.5f) * 4f, 0.04f, -15f + i * 6f);
                ArrowShape(arrow, mats.currentArrow, 1f, 0);
                // A bigger copy only the mini-map sees ("arrows for currents", GDD HUD).
                var mini = new GameObject("Minimap Arrow").transform;
                mini.SetParent(arrow, false);
                mini.localPosition = new Vector3(0f, 2f, 0f);
                ArrowShape(mini, mats.currentArrow, 2.5f, MinimapLayerIndex);
                arrows[i] = arrow;
            }
            SetField(current, "kayak", kayak);
            SetArray(current, "arrows", arrows);
        }

        static void ArrowShape(Transform parent, Material mat, float size, int layer)
        {
            var shaft = Visual(PrimitiveType.Cube, "Shaft", parent, Vector3.zero, new Vector3(0.25f, 0.02f, 1.6f) * size, mat);
            var left = Visual(PrimitiveType.Cube, "Head L", parent, new Vector3(-0.25f, 0f, 0.55f) * size, new Vector3(0.22f, 0.02f, 0.8f) * size, mat);
            left.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            var right = Visual(PrimitiveType.Cube, "Head R", parent, new Vector3(0.25f, 0f, 0.55f) * size, new Vector3(0.22f, 0.02f, 0.8f) * size, mat);
            right.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
            shaft.layer = left.layer = right.layer = layer;
        }

        static void BuildMachineSwitch(Materials mats, TreasureRiser treasure)
        {
            var root = treasure.gameObject;
            root.layer = PointableLayerIndex;
            var collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 0.8f, 0f);
            collider.size = new Vector3(2.8f, 1.8f, 2f);

            // Lamps along the lakefront that switch on one by one.
            var lampsRoot = new GameObject("Lakefront Lamps").transform;
            var lamps = new GameObject[8];
            for (int i = 0; i < lamps.Length; i++)
            {
                var post = Visual(PrimitiveType.Cylinder, $"Lamp Post {i + 1}", lampsRoot, new Vector3(-28f + i * 8f, 2.4f, 54f), new Vector3(0.12f, 1.5f, 0.12f), mats.paddleShaft);
                lamps[i] = Visual(PrimitiveType.Sphere, "Light", post.transform.parent, post.transform.localPosition + new Vector3(0f, 1.6f, 0f), Vector3.one * 0.5f, mats.lamp);
                lamps[i].name = $"Lamp Light {i + 1}";
            }

            var sparksGo = new GameObject("Sparks");
            sparksGo.transform.SetParent(root.transform, false);
            sparksGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var sparks = sparksGo.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = 0.5f;
            main.startSpeed = 3f;
            main.startSize = 0.05f;
            main.startColor = new Color(0.7f, 0.85f, 1f);
            var emission = sparks.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            sparksGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats.larioRing;

            var sw = root.AddComponent<TreasureSwitch>();
            SetField(sw, "treasure", treasure);
            SetArray(sw, "lights", lamps.Cast<Object>().ToArray());
            SetField(sw, "sparks", sparks);
        }

        // ================================================================ Level 4: Colico

        static readonly Vector3[] ColicoFogCenters =
        {
            new Vector3(-26f, 0f, 30f),
            new Vector3(30f, 0f, 36f),
            new Vector3(-12f, 0f, -32f),
        };

        static void BuildColicoScene(Scene scene, Materials mats, GameObject kayakPrefab, System.Func<string, TrashType> T)
        {
            var level = BeginLevelScene(scene, mats, kayakPrefab, AddColicoShore);

            AddLakeLife(mats, "COLICO", "Bob The Nutria", parent =>
            {
                // GDD Colico success: "Bob, a heron and jumping agone fish are all visible."
                var bob = new GameObject("Nutria (E)").transform;
                bob.SetParent(parent, false);
                bob.position = new Vector3(-4f, 0f, 8f);
                Visual(PrimitiveType.Sphere, "Body", bob, new Vector3(0f, 0.05f, 0f), new Vector3(0.35f, 0.2f, 0.6f), mats.bob);
                Visual(PrimitiveType.Sphere, "Head", bob, new Vector3(0f, 0.12f, 0.32f), Vector3.one * 0.2f, mats.bob);
            }, riseFromWater: true);

            // 16 items spread widest: 5 in each fog patch, one in the open (all six kinds, 3 RAEE).
            var trash = new GameObject("Trash").transform;
            string[][] groups =
            {
                new[] { "PLASTIC_BOTTLE", "GLASS_BOTTLE", "OLD_PHONE", "PLASTIC_BAG", "CERAMIC_MUG" },
                new[] { "PLASTIC_BAG", "SUNGLASSES", "GLASS_JAR", "OLD_HAIRDRYER", "PLASTIC_BOTTLE" },
                new[] { "GLASS_BOTTLE", "PLASTIC_BAG", "OLD_PHONE", "SUNGLASSES", "CERAMIC_MUG" },
            };
            for (int g = 0; g < groups.Length; g++)
                for (int i = 0; i < groups[g].Length; i++)
                {
                    float a = i / (float)groups[g].Length * Mathf.PI * 2f + g;
                    float r = 2.5f + (i % 2) * 3f;
                    PlaceAt(trash, T(groups[g][i]), ColicoFogCenters[g] + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
            PlaceAt(trash, T("PLASTIC_BOTTLE"), new Vector3(4f, 0f, 12f)); // the one in the open, to start with

            var fog = BuildFogPatches(mats);
            var breeze = new GameObject("Breeze").AddComponent<Breeze>();
            SetField(breeze, "kayak", level.mover);

            var treasure = MakeTreasure("COLICO", "Treasure Cannon", cannon => CannonModel(cannon, mats));

            var flow = FinishLevelScene(level, mats, LevelAssetPath("COLICO"), treasure);
            SetField(fog, "flow", flow);
            EditorSceneManager.SaveScene(scene, ScenesDir + "/Level4_Colico.unity");
        }

        static void AddColicoShore(Materials mats)
        {
            var shore = new GameObject("Colico (greybox)").transform;
            Visual(PrimitiveType.Cube, "Beach", shore, new Vector3(0f, 0.15f, 58f), new Vector3(100f, 0.8f, 10f), mats.sand);
            var rng = new System.Random(14);
            // Reeds of the Pian di Spagna reserve.
            for (int i = 0; i < 40; i++)
            {
                float x = -48f + (float)rng.NextDouble() * 35f;
                float z = 53f + (float)rng.NextDouble() * 4f;
                float h = 1.2f + (float)rng.NextDouble();
                Visual(PrimitiveType.Cylinder, $"Reed {i + 1}", shore, new Vector3(x, h * 0.5f, z), new Vector3(0.08f, h * 0.5f, 0.08f), mats.reed);
            }
            // Forte di Fuentes ruins on the hill.
            Visual(PrimitiveType.Cube, "Fort Hill", shore, new Vector3(30f, 8f, 78f), new Vector3(34f, 18f, 26f), mats.ground);
            for (int i = 0; i < 4; i++)
                Visual(PrimitiveType.Cube, $"Fort Wall {i + 1}", shore, new Vector3(20f + i * 6.5f, 19f + (i % 2) * 1.2f, 76f), new Vector3(5f, 4f + (i % 2) * 2f, 1.2f), mats.statue);
            // Windsurf sails out on the lake.
            foreach (var p in new[] { new Vector3(-50f, 0f, -18f), new Vector3(55f, 0f, -38f) })
            {
                var board = new GameObject("Windsurf (E)").transform;
                board.SetParent(shore, false);
                board.position = p;
                Visual(PrimitiveType.Cube, "Board", board, new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.1f, 2.6f), mats.marble);
                Visual(PrimitiveType.Cube, "Sail", board, new Vector3(0f, 2.2f, 0f), new Vector3(0.05f, 4f, 2f), mats.sail)
                    .transform.localRotation = Quaternion.Euler(0f, 20f, 8f);
            }
            // Campers on the beach (the "camper" with the bag from the cutscene comes with the litter feature).
            Visual(PrimitiveType.Cube, "Tent", shore, new Vector3(-6f, 1.2f, 59f), new Vector3(3f, 1.6f, 3f), mats.houseColors1);
        }

        static FogPatches BuildFogPatches(Materials mats)
        {
            var root = new GameObject("Fog Patches");
            var renderers = new System.Collections.Generic.List<Renderer>();
            var rng = new System.Random(15);
            for (int p = 0; p < ColicoFogCenters.Length; p++)
            {
                var patch = new GameObject($"Fog Patch {p + 1}").transform;
                patch.SetParent(root.transform, false);
                patch.position = ColicoFogCenters[p];
                for (int i = 0; i < 4; i++)
                {
                    var puff = Visual(PrimitiveType.Sphere, $"Puff {i + 1}", patch,
                        new Vector3(((float)rng.NextDouble() - 0.5f) * 6f, 1.5f, ((float)rng.NextDouble() - 0.5f) * 6f),
                        new Vector3(14f + (float)rng.NextDouble() * 4f, 5f, 14f + (float)rng.NextDouble() * 4f), mats.fogPatch);
                    var r = puff.GetComponent<Renderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    renderers.Add(r);
                }
            }
            var fog = root.AddComponent<FogPatches>();
            SetArray(fog, "patches", renderers.Cast<Object>().ToArray());
            return fog;
        }

        // ---------------------------------------------------------------- treasure models (also on the Feast stands)

        static void MarbleStatueModel(Transform statue, Materials mats)
        {
            // A woman holding a shell, lying on her side among stones (invented, GDD).
            Visual(PrimitiveType.Capsule, "Body", statue, new Vector3(0f, 0.35f, 0f), new Vector3(0.6f, 0.9f, 0.5f), mats.marble)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Visual(PrimitiveType.Sphere, "Head", statue, new Vector3(1.05f, 0.4f, 0f), Vector3.one * 0.38f, mats.marble);
            Visual(PrimitiveType.Sphere, "Shell", statue, new Vector3(0.2f, 0.75f, 0.2f), new Vector3(0.45f, 0.12f, 0.35f), mats.marble);
            Visual(PrimitiveType.Cube, "Stone 1", statue, new Vector3(-0.9f, 0.1f, 0.5f), new Vector3(0.6f, 0.3f, 0.5f), mats.mountain);
            Visual(PrimitiveType.Cube, "Stone 2", statue, new Vector3(0.6f, 0.08f, -0.6f), new Vector3(0.5f, 0.25f, 0.4f), mats.mountain);
        }

        static void ElectricMachineModel(Transform machine, Materials mats)
        {
            Visual(PrimitiveType.Cube, "Base", machine, new Vector3(0f, 0.2f, 0f), new Vector3(2.4f, 0.4f, 1.6f), mats.copper);
            for (int i = 0; i < 2; i++)
                Visual(PrimitiveType.Cylinder, $"Wheel {i + 1}", machine, new Vector3(-0.6f + i * 1.2f, 1f, 0f), new Vector3(1.1f, 0.05f, 1.1f), mats.brass)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 4; i++)
                Visual(PrimitiveType.Cylinder, $"Glass Jar {i + 1}", machine, new Vector3(-0.9f + i * 0.6f, 0.65f, 0.6f), new Vector3(0.3f, 0.25f, 0.3f), mats.glass);
            Visual(PrimitiveType.Cylinder, "Electrophorus", machine, new Vector3(0f, 0.45f, -0.5f), new Vector3(0.8f, 0.05f, 0.8f), mats.brass);
            Visual(PrimitiveType.Cube, "Crank", machine, new Vector3(1.3f, 1f, 0f), new Vector3(0.1f, 0.6f, 0.1f), mats.brass);
        }

        static void CannonModel(Transform cannon, Materials mats)
        {
            Visual(PrimitiveType.Cylinder, "Barrel", cannon, new Vector3(0f, 0.55f, 0f), new Vector3(0.45f, 1.3f, 0.45f), mats.bronze)
                .transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
            Visual(PrimitiveType.Cube, "Carriage", cannon, new Vector3(0f, 0.3f, -0.3f), new Vector3(0.8f, 0.35f, 1.4f), mats.treasure);
            Visual(PrimitiveType.Cylinder, "Wheel L", cannon, new Vector3(-0.5f, 0.35f, -0.3f), new Vector3(0.7f, 0.05f, 0.7f), mats.treasure)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Visual(PrimitiveType.Cylinder, "Wheel R", cannon, new Vector3(0.5f, 0.35f, -0.3f), new Vector3(0.7f, 0.05f, 0.7f), mats.treasure)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
    }
}

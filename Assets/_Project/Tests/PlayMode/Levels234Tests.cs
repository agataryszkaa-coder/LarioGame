using System;
using System.Collections;
using System.Linq;
using CleanWaters.Core;
using CleanWaters.Hazards;
using CleanWaters.Kayak;
using CleanWaters.Level;
using CleanWaters.Sorting;
using CleanWaters.Trash;
using CleanWaters.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CleanWaters.Tests
{
    /// <summary>Phase 8: Varenna (ferry), Como (currents, sinking glass, machine), Colico (fog, breeze).</summary>
    public class Levels234Tests
    {
        const float TimeoutRealSeconds = 60f;

        KayakMover kayak;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // no headset: XR start-up noise
            GameSession.ResetAll();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameSession.ResetAll();
        }

        IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            kayak = Object.FindFirstObjectByType<KayakMover>();
            Assert.NotNull(kayak);
        }

        static IEnumerator Until(Func<bool> condition, string what)
        {
            float end = Time.realtimeSinceStartup + TimeoutRealSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out waiting for: {what}");
                yield return null;
            }
        }

        static IEnumerator WaitGameSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        // ------------------------------------------------------------------ all three

        [UnityTest]
        public IEnumerator EveryLevel_HasItsTrash_AndIsWired()
        {
            var expected = new (string scene, string id, int total, int raee, int glass)[]
            {
                ("Level2_Varenna", "VARENNA", 12, 2, 0),
                ("Level3_Como", "COMO", 14, 0, 4),
                ("Level4_Colico", "COLICO", 16, 3, 3),
            };
            foreach (var e in expected)
            {
                yield return Load(e.scene);
                var flow = Object.FindFirstObjectByType<LevelFlow>();
                Assert.AreEqual(e.id, flow.Level.id, e.scene);
                Assert.AreEqual(e.total, flow.Total, $"{e.scene} trash");
                Assert.AreEqual(e.raee, TrashItem.Floating.Count(t => t.Type.bin == BinType.RAEE), $"{e.scene} RAEE");
                Assert.AreEqual(e.glass, TrashItem.Floating.Count(t => t.Type.bin == BinType.Vetro), $"{e.scene} glass");
                Assert.NotNull(Object.FindFirstObjectByType<EnvironmentController>(), e.scene);
                Assert.NotNull(Object.FindFirstObjectByType<TreasureRiser>(), e.scene);
                Assert.AreEqual(4, Object.FindFirstObjectByType<SortingStation>().Bins.Count, e.scene);
                Assert.AreEqual(e.scene, flow.Level.sceneName);
            }
        }

        // ------------------------------------------------------------------ Varenna

        [UnityTest]
        public IEnumerator Varenna_FerryWake_MovesTrash_AndTheKayakOnlyWithWavesOn()
        {
            yield return Load("Level2_Varenna");
            var ferry = Object.FindFirstObjectByType<Ferry>();
            var item = TrashItem.Floating.OrderBy(t => t.FloatingPosition.z).First(); // closest to the ferry lane

            // Put the ferry right next to the item: the wake pushes it away.
            ferry.SetProgress(Mathf.InverseLerp(-95f, 95f, item.FloatingPosition.x));
            Vector3 before = item.FloatingPosition;
            yield return WaitGameSeconds(1.5f);
            Assert.Greater(FlatDistance(item.FloatingPosition, before), 0.2f, "the wake moved the item");
            Assert.LessOrEqual(item.FloatingPosition.z, LakeBounds.MaxZ + 0.01f, "never onto the shore");

            // Waves OFF: the kayak stays where it is, even right beside the ferry.
            ComfortSettings.WavesOn = false;
            kayak.TeleportTo(ferry.transform.position + new Vector3(0f, 0f, -6f), kayak.transform.rotation);
            ferry.SetProgress(Mathf.InverseLerp(-95f, 95f, ferry.transform.position.x));
            Vector3 k0 = kayak.transform.position;
            yield return WaitGameSeconds(1f);
            Assert.Less(FlatDistance(kayak.transform.position, k0), 0.02f, "waves off: no push");
            Assert.IsTrue(GameSession.HasFlag(Ferry.FirstPassFlag), "Sebastian's ferry line (once)");

            // Waves ON: a light push.
            ComfortSettings.WavesOn = true;
            kayak.TeleportTo(ferry.transform.position + new Vector3(0f, 0f, -6f), kayak.transform.rotation);
            ferry.SetProgress(Mathf.InverseLerp(-95f, 95f, ferry.transform.position.x));
            k0 = kayak.transform.position;
            yield return WaitGameSeconds(1f);
            Assert.Greater(FlatDistance(kayak.transform.position, k0), 0.02f, "waves on: a light push");
        }

        [UnityTest]
        public IEnumerator Varenna_FirstRaee_SebastianSaysWhereItGoes()
        {
            yield return Load("Level2_Varenna");
            var cargo = Object.FindFirstObjectByType<KayakCargo>();
            var phone = TrashItem.Floating.First(t => t.Type.bin == BinType.RAEE);
            Time.timeScale = 5f;
            Assert.IsTrue(cargo.TryCollect(phone));
            yield return Until(() => cargo.Count == 1, "phone in the kayak");
            Assert.IsTrue(GameSession.HasFlag("FIRST_RAEE_SAID"));
        }

        // ------------------------------------------------------------------ Como

        [UnityTest]
        public IEnumerator Como_Current_CarriesTrash_AndTheKayakOnlyWithWavesOn()
        {
            yield return Load("Level3_Como");
            var zone = Object.FindObjectsByType<CurrentZone>(FindObjectsSortMode.None).First();
            var item = TrashItem.Floating.First(t => zone.Contains(t.FloatingPosition));
            Vector3 before = item.FloatingPosition;
            yield return WaitGameSeconds(2f);
            Assert.Greater(Vector3.Dot(item.FloatingPosition - before, zone.Direction), 0.5f, "carried downstream");

            ComfortSettings.WavesOn = false;
            kayak.TeleportTo(zone.transform.position, kayak.transform.rotation);
            Vector3 k0 = kayak.transform.position;
            yield return WaitGameSeconds(1f);
            Assert.Less(FlatDistance(kayak.transform.position, k0), 0.02f, "waves off: the kayak is not pushed");

            ComfortSettings.WavesOn = true;
            kayak.TeleportTo(zone.transform.position, kayak.transform.rotation);
            k0 = kayak.transform.position;
            yield return WaitGameSeconds(1.5f);
            Assert.Greater(Vector3.Dot(kayak.transform.position - k0, zone.Direction), 0.02f, "waves on: a soft push downstream");
        }

        [UnityTest]
        public IEnumerator Como_Glass_SinksOrange_GoesOutOfReach_ThenComesBack()
        {
            yield return Load("Level3_Como");
            var sinking = Object.FindFirstObjectByType<GlassSinking>();
            var glass = TrashItem.Floating.First(t => t.Type.sinks);
            Time.timeScale = 30f;

            sinking.SinkNow(glass);
            yield return Until(() => glass.IsWarning, "orange: it starts to sink");
            Assert.IsTrue(glass.CanBePicked, "still reachable while sinking");
            Assert.IsTrue(GameSession.HasFlag(GlassSinking.FirstSinkFlag), "Sebastian's first sinking line");

            yield return Until(() => glass.IsSubmerged, "at the bottom");
            Assert.IsFalse(glass.CanBePicked, "out of reach");
            Assert.Greater(glass.Depth, 0f);

            yield return Until(() => !glass.IsSubmerged && glass.Depth == 0f, "back up after 30 s");
            Assert.IsTrue(glass.CanBePicked, "nothing is ever lost");
            Assert.IsFalse(glass.IsWarning);
        }

        [UnityTest]
        public IEnumerator Como_Machine_SwitchesTheLakefrontLightsOn_AndTheyStayOn()
        {
            GameSession.RecordResult("COMO", new LevelResult(14, 14, 14, 14, 1f, 1f, Outcome.Clean, 0, 0, false));
            yield return Load("Level3_Como");
            var sw = Object.FindFirstObjectByType<TreasureSwitch>();
            Assert.IsTrue(sw.IsPointable, "the machine is up (found before)");
            Assert.IsFalse(sw.LightsOn);
            Time.timeScale = 10f;
            sw.SwitchOn();
            Assert.IsTrue(sw.LightsOn);
            yield return WaitGameSeconds(4f);

            yield return Load("Level3_Como");
            Assert.IsTrue(Object.FindFirstObjectByType<TreasureSwitch>().LightsOn, "lights stay on (saved)");
        }

        // ------------------------------------------------------------------ Colico

        [UnityTest]
        public IEnumerator Colico_Breeze_TurnsTheKayak_OnlyWithWavesOn()
        {
            yield return Load("Level4_Colico");
            float yaw0 = kayak.transform.eulerAngles.y;
            ComfortSettings.WavesOn = false;
            yield return WaitGameSeconds(2f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw0, kayak.transform.eulerAngles.y)), 0.1f, "waves off: no breeze");

            ComfortSettings.WavesOn = true;
            yaw0 = kayak.transform.eulerAngles.y;
            yield return WaitGameSeconds(3f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw0, kayak.transform.eulerAngles.y)), 1f, "the breeze slowly turns the kayak");
        }

        [UnityTest]
        public IEnumerator Colico_Win_BlowsTheFogAway()
        {
            yield return Load("Level4_Colico");
            var flow = Object.FindFirstObjectByType<LevelFlow>();
            var cargo = Object.FindFirstObjectByType<KayakCargo>();
            var station = Object.FindFirstObjectByType<SortingStation>();
            var fog = Object.FindFirstObjectByType<FogPatches>();
            Assert.IsFalse(fog.IsCleared);
            Time.timeScale = 20f;

            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
            while (TrashItem.Floating.Count > 0) Assert.IsTrue(cargo.TryCollect(TrashItem.Floating[0]));
            yield return Until(() => flow.Current == LevelFlow.State.Sorting, "Sorting state");
            while (true)
            {
                yield return Until(() => station.IsFinished ||
                                         (station.Current != null && station.Current.CurrentState == TrashItem.State.Presented), "item on the table");
                if (station.IsFinished) break;
                station.DropCurrentInto(station.BinFor(station.Current));
            }
            yield return Until(() => flow.Current == LevelFlow.State.Done, "Done state");
            Assert.AreEqual(Outcome.Clean, flow.Result.Outcome);
            Assert.AreEqual(16, station.FirstTryCorrect, "all six kinds sort into the right bins");
            yield return Until(() => fog.IsCleared, "the Lario wind clears the fog");
        }
    }
}

using System;
using System.Collections;
using System.Linq;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Level;
using CleanWaters.Meta;
using CleanWaters.Sorting;
using CleanWaters.Story;
using CleanWaters.Trash;
using CleanWaters.UI;
using CleanWaters.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CleanWaters.Tests
{
    /// <summary>Phase 9: the night interlude after Como, the moon on the map, and the Feast finale.</summary>
    public class StoryTests
    {
        const float TimeoutRealSeconds = 90f;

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

        static IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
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

        static bool NarratorQuiet()
        {
            var n = Narrator.Instance;
            return n == null || (!n.IsSpeaking && n.QueuedCount == 0);
        }

        static string ActiveScene => SceneManager.GetActiveScene().name;

        /// <summary>Collect everything, sort it right, wait for the recap.</summary>
        static IEnumerator WinLevel(LevelFlow flow)
        {
            var cargo = Object.FindFirstObjectByType<KayakCargo>();
            var station = Object.FindFirstObjectByType<SortingStation>();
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
            Assert.IsTrue(flow.Result.Won);
        }

        // ------------------------------------------------------------------ the night interlude

        [UnityTest]
        public IEnumerator ComoWin_Continue_PlaysTheNight_ThenTheMapOpensWithColicoUnlocked()
        {
            yield return Load("Level3_Como");
            Time.timeScale = 20f;
            var flow = Object.FindFirstObjectByType<LevelFlow>();
            yield return WinLevel(flow);
            Assert.AreEqual(NightInterlude.SceneName, flow.StorySceneAfterWin());

            Object.FindFirstObjectByType<RecapBoard>().ContinueButton.Click();
            yield return Until(() => ActiveScene == NightInterlude.SceneName, "the night interlude loads");
            yield return null;

            var night = Object.FindFirstObjectByType<NightInterlude>();
            var kayak = Object.FindFirstObjectByType<KayakMover>();
            var menus = Object.FindFirstObjectByType<KayakMenus>();
            var lario = Object.FindFirstObjectByType<LarioEffect>();
            var path = Object.FindFirstObjectByType<MoonPath>();
            Assert.NotNull(night);
            Assert.IsFalse(night.SeenBefore);
            Assert.IsFalse(night.Skip.Armed, "no skip the first time");
            Assert.IsTrue(kayak.IsFrozen, "nothing moves");
            Assert.IsFalse(menus.Available);
            Assert.Greater(Object.FindFirstObjectByType<StarField>().StarCount, 100, "stars");
            Assert.IsFalse(RenderSettings.fog);

            Time.timeScale = 30f;
            yield return Until(() => night.Current == NightInterlude.State.Legend, "the legend");
            yield return Until(() => night.Current == NightInterlude.State.Gusts, "the gusts");
            Assert.GreaterOrEqual(lario.PlayCount, 1, "the Lario rose when the legend began");
            Assert.Greater(path.Brightness, 0.3f, "the moonlight grew brighter");
            yield return Until(() => night.Current == NightInterlude.State.Done, "dawn and the end");
            Assert.AreEqual(3, night.GustCount);
            Assert.AreEqual(3, path.WaveCount, "the moonlight drew the path three times");
            Assert.AreEqual(4, lario.PlayCount, "one Lario + three gusts");
            Assert.IsTrue(GameSession.HasFlag(NightInterlude.SeenFlag));

            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "the lake map opens");
            Assert.AreEqual(MapArea.State.Open, menus.LakeMap.Areas.First(a => a.Level.id == "COLICO").CurrentState);
            Assert.IsTrue(menus.Available);
        }

        [UnityTest]
        public IEnumerator ComoWin_AfterTheNightWasSeen_ContinueOpensTheMap()
        {
            GameSession.MarkFlag(NightInterlude.SeenFlag);
            yield return Load("Level3_Como");
            Time.timeScale = 20f;
            var flow = Object.FindFirstObjectByType<LevelFlow>();
            yield return WinLevel(flow);
            Assert.IsNull(flow.StorySceneAfterWin(), "the night plays only once after a win");

            var menus = Object.FindFirstObjectByType<KayakMenus>();
            Object.FindFirstObjectByType<RecapBoard>().ContinueButton.Click();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open");
            Assert.AreEqual("Level3_Como", ActiveScene);
        }

        [UnityTest]
        public IEnumerator Night_CanBeSkippedOnlyAfterTheFirstViewing()
        {
            yield return Load(NightInterlude.SceneName);
            var night = Object.FindFirstObjectByType<NightInterlude>();
            Assert.IsFalse(night.Skip.Armed);
            night.Skip.Skip();
            Assert.AreNotEqual(NightInterlude.State.Done, night.Current, "not armed: nothing happens");

            GameSession.MarkFlag(NightInterlude.SeenFlag);
            yield return Load(NightInterlude.SceneName);
            night = Object.FindFirstObjectByType<NightInterlude>();
            Assert.IsTrue(night.SeenBefore);
            Assert.IsTrue(night.Skip.Armed, "seen before: hold B to skip");
            yield return null;
            night.Skip.Skip();
            Assert.AreEqual(NightInterlude.State.Done, night.Current);
            Assert.IsFalse(Object.FindFirstObjectByType<LarioEffect>().IsPlaying);
            var menus = Object.FindFirstObjectByType<KayakMenus>();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open after the skip");
        }

        [UnityTest]
        public IEnumerator MapMoon_AppearsAfterTheNight_AndReplaysIt()
        {
            yield return Load("Level1_Lecco");
            var menus = Object.FindFirstObjectByType<KayakMenus>();
            var marker = Object.FindObjectsByType<MapStoryMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            var moon = marker.transform.Find("Moon (D)").gameObject;
            Assert.AreEqual(LayerMask.NameToLayer("Pointable"), marker.gameObject.layer);

            menus.OpenMap();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open");
            Assert.IsFalse(moon.activeSelf, "not seen yet: no moon");
            Assert.IsFalse(marker.IsPointable);
            menus.LakeMap.Close();
            yield return Until(() => !menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map closed");

            GameSession.MarkFlag(NightInterlude.SeenFlag);
            menus.OpenMap();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open again");
            Assert.IsTrue(moon.activeSelf, "the moon is on the map");
            Assert.IsTrue(marker.IsPointable);
            marker.OnPointerClick(Hand.Right);
            yield return Until(() => ActiveScene == NightInterlude.SceneName, "the night replays");
        }

        // ------------------------------------------------------------------ the Feast

        [UnityTest]
        public IEnumerator Feast_Stands_KindLines_Lario_Credits_PlayAgain()
        {
            yield return Load(FeastFinale.SceneName);
            var feast = Object.FindFirstObjectByType<FeastFinale>();
            var kayak = Object.FindFirstObjectByType<KayakMover>();
            var menus = Object.FindFirstObjectByType<KayakMenus>();
            var lario = Object.FindFirstObjectByType<LarioEffect>();
            Assert.NotNull(feast);
            Assert.AreEqual(4, feast.Stands.Length);
            Assert.IsTrue(kayak.IsFrozen, "pulled up on the shore");
            Assert.IsFalse(feast.Skip.Armed, "no skip the first time");
            Assert.AreEqual(1f, Object.FindFirstObjectByType<EnvironmentController>().TargetProgress, "the lake is clean and sunny");
            foreach (var stand in feast.Stands)
            {
                Assert.AreEqual(LayerMask.NameToLayer("Pointable"), stand.gameObject.layer);
                var head = kayak.transform.Find("XR Origin (XR Rig)/Camera Offset/Main Camera");
                Assert.Less(Vector3.Distance(head.position, stand.transform.position), 9.5f, $"{stand.name} within pointer reach");
            }
            Assert.IsFalse(feast.Stands[0].IsPointable, "not before Sebastian has spoken");

            Time.timeScale = 20f;
            yield return Until(() => feast.Current == FeastFinale.State.Stands, "the stands");
            var lines = feast.Stands.Select(s => s.LineId).ToArray();
            CollectionAssert.AreEqual(new[] { "SEB_FEAST_02", "SEB_FEAST_03", "SEB_FEAST_04", "SEB_FEAST_05" }, lines);
            foreach (var stand in feast.Stands)
            {
                yield return Until(NarratorQuiet, "Sebastian free to talk");
                stand.OnPointerClick(Hand.Right);
                Assert.IsTrue(stand.Visited, stand.name);
            }
            Assert.AreEqual(4, feast.VisitedCount);

            yield return Until(() => feast.Current == FeastFinale.State.Kind, "the kind lines after all stands");
            Assert.IsFalse(feast.Stands[0].IsPointable, "stands rest while he talks");
            yield return Until(() => feast.Current == FeastFinale.State.Lario, "the Lario wakes");
            yield return Until(() => lario.IsPlaying, "wind and vibration");
            var flags = Object.FindObjectsByType<FlagFlutter>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(flags.Length, 4);
            yield return Until(() => flags.All(f => f.Wind > 0.6f), "the flags flutter");
            Assert.IsTrue(Object.FindObjectsByType<FeastWalker>(FindObjectsSortMode.None).Any(w => w.IsCheering), "people cheer");

            yield return Until(() => feast.Current == FeastFinale.State.Credits, "credits");
            Assert.IsTrue(GameSession.HasFlag(FeastFinale.SeenFlag));
            yield return Until(() => feast.PlayAgainButton.isActiveAndEnabled, "the Play again / Quit panel");
            Assert.IsTrue(feast.QuitButton.isActiveAndEnabled);
            Assert.IsTrue(flags.All(f => f.Wind < 0.6f), "a soft breeze stays");

            feast.QuitButton.Click();
            Assert.IsTrue(feast.QuitRequested);
            feast.PlayAgainButton.Click();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "Play again: the lake map");
            Assert.IsTrue(menus.Available);
        }

        [UnityTest]
        public IEnumerator Feast_NoStandsPointed_GoesOnAfter30Seconds()
        {
            yield return Load(FeastFinale.SceneName);
            var feast = Object.FindFirstObjectByType<FeastFinale>();
            Time.timeScale = 20f;
            yield return Until(() => feast.Current == FeastFinale.State.Stands, "the stands");
            float start = Time.time;
            yield return Until(() => feast.Current == FeastFinale.State.Kind, "the kind lines without any stand");
            Assert.GreaterOrEqual(Time.time - start, 29.9f);
            Assert.AreEqual(0, feast.VisitedCount);
        }

        [UnityTest]
        public IEnumerator Feast_SeenBefore_SkipGoesToTheCredits()
        {
            GameSession.MarkFlag(FeastFinale.SeenFlag);
            yield return Load(FeastFinale.SceneName);
            var feast = Object.FindFirstObjectByType<FeastFinale>();
            Assert.IsTrue(feast.Skip.Armed);
            yield return null;
            feast.Skip.Skip();
            yield return Until(() => feast.Current == FeastFinale.State.Credits, "credits");
            yield return Until(() => feast.PlayAgainButton.isActiveAndEnabled, "the panel");
            Assert.IsFalse(Object.FindFirstObjectByType<LarioEffect>().IsPlaying);
        }
    }
}

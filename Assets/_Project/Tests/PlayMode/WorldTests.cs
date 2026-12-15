using System;
using System.Collections;
using System.Linq;
using CleanWaters.Core;
using CleanWaters.Level;
using CleanWaters.Meta;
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
    /// <summary>Phase 7: Lecco gets cleaner after a won level, and stays that way.</summary>
    public class WorldTests
    {
        const string SceneName = "Level1_Lecco";
        const float TimeoutRealSeconds = 60f;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // no headset: XR start-up noise
            GameSession.ResetAll();
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        static IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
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

        static ProgressFeature Feature(string name) =>
            Object.FindObjectsByType<ProgressFeature>(FindObjectsSortMode.None).First(f => f.name == name);

        static void Record(string id, Outcome outcome) =>
            GameSession.RecordResult(id, new LevelResult(10, 10, 10, 10, 1f, 1f, outcome, 0, 0, false));

        [UnityTest]
        public IEnumerator NewGame_LeccoIsGreyWithLitter()
        {
            yield return Load();
            var env = Object.FindFirstObjectByType<EnvironmentController>();
            Assert.NotNull(env, "EnvironmentController");
            Assert.AreEqual(0f, env.ShownProgress);
            Assert.IsTrue(Feature("Picnic Litter").IsShown);
            Assert.IsFalse(Feature("Bin And Family").IsShown);
            Assert.IsFalse(Feature("Grebe").IsShown);
            Assert.IsFalse(Feature("Birds (flock 1)").IsShown);
            var clouds = Object.FindFirstObjectByType<CloudLayer>();
            Assert.AreEqual(clouds.Count, clouds.ShownCount, "full cloud cover");
            Assert.IsFalse(Object.FindFirstObjectByType<TreasureRiser>().HasRisen);
        }

        [UnityTest]
        public IEnumerator WinningClean_BrightensTheLake_AndLifeComesBack()
        {
            yield return Load();
            var flow = Object.FindFirstObjectByType<LevelFlow>();
            var cargo = Object.FindFirstObjectByType<KayakCargo>();
            var station = Object.FindFirstObjectByType<SortingStation>();
            var env = Object.FindFirstObjectByType<EnvironmentController>();
            var clouds = Object.FindFirstObjectByType<CloudLayer>();
            int cloudsBefore = clouds.ShownCount;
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
            Assert.AreEqual(1, Object.FindFirstObjectByType<LarioEffect>().PlayCount, "the Lario echo played once");

            Assert.AreEqual(0.25f, env.TargetProgress, 1e-4f, "one area of four is clean");
            yield return Until(() => !env.IsChanging, "sky and water finish blending");
            Assert.AreEqual(0.25f, env.ShownProgress, 1e-4f);
            Assert.Less(clouds.ShownCount, cloudsBefore, "clouds open a little");

            Assert.IsFalse(Feature("Picnic Litter").IsShown, "the bag is gone from the shore");
            Assert.IsTrue(Feature("Bin And Family").IsShown, "the family uses the new bin");
            Assert.IsTrue(Feature("Grebe").IsShown, "a grebe surfaces");
            Assert.IsTrue(Feature("Birds (flock 1)").IsShown, "birds come back");
            Assert.IsFalse(Feature("Heron").IsShown, "the heron waits for half the lake");

            // Map weather: no cloud over a clean Lecco.
            var menus = Object.FindFirstObjectByType<KayakMenus>();
            menus.OpenMap();
            yield return Until(() => menus.LakeMap.IsOpen, "lake map open");
            var lecco = menus.LakeMap.Areas.First(a => a.Level.id == "LECCO");
            Assert.AreEqual(Outcome.Clean, lecco.Cleanliness);
        }

        [UnityTest]
        public IEnumerator SecondVisit_StartsBright_AndTheTreasureIsStillThere()
        {
            Record("LECCO", Outcome.Clean);
            yield return Load();
            var env = Object.FindFirstObjectByType<EnvironmentController>();
            Assert.AreEqual(0.25f, env.ShownProgress, 1e-4f, "no blend at the start: it is already brighter");
            Assert.IsFalse(env.IsChanging);
            Assert.IsTrue(Object.FindFirstObjectByType<TreasureRiser>().HasRisen, "the boat floats where it rose");
            Assert.IsTrue(Feature("Grebe").IsShown);
        }

        [UnityTest]
        public IEnumerator PartlyRestored_FamilyButNoGrebe_AndTheLakeKeepsAddingUp()
        {
            Record("LECCO", Outcome.Partial);
            Record("VARENNA", Outcome.Clean);
            Record("COMO", Outcome.Clean);
            yield return Load();
            Assert.IsTrue(Feature("Bin And Family").IsShown);
            Assert.IsFalse(Feature("Grebe").IsShown, "the grebe needs a clean Lecco");
            Assert.IsTrue(Feature("Heron").IsShown, "5 of 8 steps: past half the lake");
            Assert.AreEqual(5f / 8f, Object.FindFirstObjectByType<EnvironmentController>().ShownProgress, 1e-4f);
        }
    }
}

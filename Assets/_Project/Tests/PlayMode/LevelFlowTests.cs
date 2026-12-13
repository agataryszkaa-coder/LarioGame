using System;
using System.Collections;
using CleanWaters.Core;
using CleanWaters.Level;
using CleanWaters.Sorting;
using CleanWaters.Trash;
using CleanWaters.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CleanWaters.Tests
{
    /// <summary>
    /// Plays the real Level1_Lecco scene from start to recap, sped up.
    /// Picking and sorting are done from code (the same calls the hands make).
    /// </summary>
    public class LevelFlowTests
    {
        const string SceneName = "Level1_Lecco";
        const float Speed = 20f;
        const float TimeoutRealSeconds = 60f;

        LevelFlow flow;
        KayakCargo cargo;
        SortingStation station;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // no headset: XR start-up noise
            GameSession.ResetAll();
            yield return LoadLevel();
            Time.timeScale = Speed;
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        IEnumerator LoadLevel()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            flow = Object.FindFirstObjectByType<LevelFlow>();
            cargo = Object.FindFirstObjectByType<KayakCargo>();
            station = Object.FindFirstObjectByType<SortingStation>();
            Assert.NotNull(flow, "LevelFlow");
            Assert.NotNull(cargo, "KayakCargo");
            Assert.NotNull(station, "SortingStation");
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

        void CollectAll()
        {
            while (TrashItem.Floating.Count > 0)
                Assert.IsTrue(cargo.TryCollect(TrashItem.Floating[0]));
        }

        IEnumerator WaitForItemOnTable() =>
            Until(() => station.IsFinished ||
                        (station.Current != null && station.Current.CurrentState == TrashItem.State.Presented),
                "item on the table");

        IEnumerator SortRestCorrectly()
        {
            while (true)
            {
                yield return WaitForItemOnTable();
                if (station.IsFinished) yield break;
                station.DropCurrentInto(station.BinFor(station.Current));
            }
        }

        [UnityTest]
        public IEnumerator Scene_IsWired()
        {
            Assert.AreEqual(10, flow.Total);
            Assert.AreEqual(10, flow.Target);
            Assert.AreEqual(4, station.Bins.Count);
            Assert.NotNull(Object.FindFirstObjectByType<LevelHud>());
            Assert.NotNull(Object.FindFirstObjectByType<RecapBoard>());
            Assert.NotNull(Object.FindFirstObjectByType<TrashCardPresenter>());
            Assert.AreEqual(2, Object.FindObjectsByType<SortingGrabber>(FindObjectsSortMode.None).Length);
            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
        }

        [UnityTest]
        public IEnumerator FullLoop_AllCorrect_IsClean_AndTheTreasureRises()
        {
            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
            CollectAll();

            // A first-time item shows the big card.
            yield return Until(() => Object.FindFirstObjectByType<TrashCardPresenter>().IsCardShowing, "trash card");

            yield return Until(() => flow.Current == LevelFlow.State.Sorting, "Sorting state");
            var kayak = cargo.GetComponent<Kayak.KayakMover>();
            Assert.IsTrue(kayak.IsFrozen, "kayak is held at the dock");
            Assert.Less(Vector3.Distance(kayak.transform.position, station.Berth.position), 0.05f, "kayak at the berth");

            yield return SortRestCorrectly();
            Assert.AreEqual(10, station.FirstTryCorrect);
            Assert.AreEqual(0, cargo.Count);

            yield return Until(() => flow.Current == LevelFlow.State.Done, "Done state");
            Assert.AreEqual(Outcome.Clean, flow.Result.Outcome);
            Assert.IsTrue(flow.Result.Won);
            Assert.IsTrue(Object.FindFirstObjectByType<TreasureRiser>().HasRisen);
            Assert.IsTrue(Object.FindFirstObjectByType<RecapBoard>().IsShowing);
            Assert.Greater(GameSession.Coins, 0);
            Assert.AreEqual(GameSession.Coins, flow.Result.CoinsEarned);
            Assert.AreEqual(10, GameSession.GetRetryTarget("LECCO", 10), "a win keeps the full target");
        }

        [UnityTest]
        public IEnumerator WrongBinTwice_ItemComesBack_RightBinGlows_FirstTryNotCounted()
        {
            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
            CollectAll();
            yield return Until(() => flow.Current == LevelFlow.State.Sorting, "Sorting state");

            yield return WaitForItemOnTable();
            var item = station.Current;
            var right = station.BinFor(item);
            SortingBin wrong = null;
            foreach (var b in station.Bins)
                if (b != right) { wrong = b; break; }

            station.DropCurrentInto(wrong);
            Assert.AreSame(item, station.Current, "same item again after a wrong try");
            yield return WaitForItemOnTable();
            Assert.IsFalse(right.IsHinting, "no glow after one wrong try");

            station.DropCurrentInto(wrong);
            yield return WaitForItemOnTable();
            Assert.AreSame(item, station.Current);
            Assert.IsTrue(right.IsHinting, "right bin glows after two wrong tries");

            yield return SortRestCorrectly();
            Assert.IsFalse(right.IsHinting);
            Assert.AreEqual(10, station.SortedCount);
            Assert.AreEqual(9, station.FirstTryCorrect);

            yield return Until(() => flow.Current == LevelFlow.State.Done, "Done state");
            Assert.AreEqual(Outcome.Clean, flow.Result.Outcome, "9/10 first try is still Clean");
        }

        [UnityTest]
        public IEnumerator FewCollected_DoneButton_IsPolluted_AndLowersTheTarget()
        {
            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
            for (int i = 0; i < 3; i++) cargo.TryCollect(TrashItem.Floating[0]);
            yield return Until(() => flow.Collected == 3, "3 items landed");

            Object.FindFirstObjectByType<LevelHud>().DoneButton.Click();
            yield return Until(() => flow.Current == LevelFlow.State.Sorting, "Sorting state");
            yield return SortRestCorrectly();
            yield return Until(() => flow.Current == LevelFlow.State.Done, "Done state");

            Assert.AreEqual(Outcome.Polluted, flow.Result.Outcome);
            Assert.IsFalse(flow.Result.Won);
            Assert.IsFalse(Object.FindFirstObjectByType<TreasureRiser>().HasRisen);
            Assert.AreEqual(9, GameSession.GetRetryTarget("LECCO", 10));

            // Retry: same level, lower bar.
            int coins = GameSession.Coins;
            flow.Retry();
            yield return null;
            yield return Until(() => Object.FindFirstObjectByType<LevelFlow>() != null &&
                                     Object.FindFirstObjectByType<LevelFlow>() != flow, "level reloaded");
            yield return LoadedFlowReady();
            Assert.AreEqual(9, flow.Target);
            Assert.AreEqual(10, flow.Total);
            Assert.AreEqual(coins, GameSession.Coins, "coins are kept on retry");
        }

        IEnumerator LoadedFlowReady()
        {
            yield return null;
            flow = Object.FindFirstObjectByType<LevelFlow>();
            cargo = Object.FindFirstObjectByType<KayakCargo>();
            station = Object.FindFirstObjectByType<SortingStation>();
            yield return Until(() => flow.Current != LevelFlow.State.None, "new flow started");
        }
    }
}

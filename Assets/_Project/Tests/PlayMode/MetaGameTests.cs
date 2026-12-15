using System;
using System.Collections;
using System.Linq;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Level;
using CleanWaters.Meta;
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
    /// Phase 5 in the real Level1_Lecco scene: GameManager + save file, the lake map,
    /// the characters screen and how the chosen character changes the kayak.
    /// </summary>
    public class MetaGameTests
    {
        const string SceneName = "Level1_Lecco";
        const float TimeoutRealSeconds = 60f;
        const int OverlayLayer = 9;

        LevelFlow flow;
        KayakMenus menus;
        KayakMover kayak;
        Camera head;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // no headset: XR start-up noise
            GameSession.ResetAll();
            yield return LoadLevel();
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        IEnumerator LoadLevel()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            flow = Object.FindFirstObjectByType<LevelFlow>();
            menus = Object.FindFirstObjectByType<KayakMenus>();
            kayak = Object.FindFirstObjectByType<KayakMover>();
            head = kayak.GetComponentInChildren<Camera>();
            Assert.NotNull(menus, "KayakMenus on the kayak");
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

        static LevelResult Won() => new LevelResult(10, 10, 10, 10, 1f, 1f, Outcome.Clean, 120, 450, false);

        MapArea Area(string id) => menus.LakeMap.Areas.First(a => a.Level.id == id);

        IEnumerator OpenMap()
        {
            // Let the arrival fade-in finish first (in the game the map only opens after a level).
            yield return Until(() => flow.Current >= LevelFlow.State.Collect, "arrival done");
            menus.OpenMap();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open");
        }

        // ------------------------------------------------------------------ game manager & save

        [UnityTest]
        public IEnumerator GameManager_StartsByItself_AndSurvivesSceneLoads()
        {
            var manager = GameManager.Instance;
            Assert.NotNull(manager);
            Assert.NotNull(manager.Config);
            Assert.AreEqual(4, manager.Config.levels.Length);
            Assert.AreEqual("RUNE", manager.SelectedCharacter.id, "the free character by default");

            yield return LoadLevel();
            Assert.AreSame(manager, GameManager.Instance);
            Assert.AreEqual(1, Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator Coins_AreSaved_ToTheSaveFile()
        {
            int saves = GameManager.Instance.SaveCount;
            GameSession.AddCoins(55);
            yield return Until(() => GameManager.Instance.SaveCount > saves, "save written");
            Assert.AreEqual(TestSaveSandbox.TestSavePath, SaveFile.Path, "tests never touch the real save");
            Assert.AreEqual(55, SaveFile.Load(SaveFile.Path).coins);
        }

        [UnityTest]
        public IEnumerator LanguageChoice_IsSaved()
        {
            Localization.SetLanguage(Language.English);
            Assert.AreEqual("en", GameSession.Data.language);
            Localization.SetLanguage(Language.Italian);
            Assert.AreEqual("it", GameSession.Data.language);
            yield return null;
        }

        // ------------------------------------------------------------------ bow buttons

        [UnityTest]
        public IEnumerator MenuButtons_AreHidden_WhileTheLevelRuns()
        {
            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
            Assert.IsFalse(menus.Available);
        }

        // ------------------------------------------------------------------ lake map

        [UnityTest]
        public IEnumerator LakeMap_ShowsLockedOpenAndFinishedAreas()
        {
            GameSession.RecordResult("LECCO", Won());
            int normalMask = head.cullingMask;
            yield return OpenMap();

            Assert.AreEqual(1 << OverlayLayer, head.cullingMask, "only the map, hands and subtitles are drawn");
            Assert.IsTrue(kayak.IsFrozen, "kayak held still while the map is open");

            var lecco = Area("LECCO");
            Assert.AreEqual(MapArea.State.Finished, lecco.CurrentState);
            Assert.IsTrue(lecco.HasTreasure);
            Assert.IsTrue(lecco.CanLoad);
            var varenna = Area("VARENNA");
            Assert.AreEqual(MapArea.State.Open, varenna.CurrentState, "unlocked by finishing Lecco");
            Assert.IsTrue(varenna.CanLoad, "Varenna's scene is in Build Settings (Phase 8)");
            Assert.AreEqual(MapArea.State.Locked, Area("COMO").CurrentState);
            Assert.AreEqual(MapArea.State.Locked, Area("COLICO").CurrentState);

            // Pointing at Lecco shows its card: time, items, best score.
            lecco.OnPointerEnter(Hand.Right);
            StringAssert.Contains("5:00", menus.LakeMap.PreviewInfoText);
            StringAssert.Contains("10", menus.LakeMap.PreviewInfoText);
            StringAssert.Contains("10 / 10", menus.LakeMap.PreviewStatusText);
            lecco.OnPointerExit(Hand.Right);
            Assert.IsNull(menus.LakeMap.PreviewArea);

            // A locked area cannot be chosen.
            menus.LakeMap.Choose(Area("COMO"));
            yield return null;
            Assert.IsTrue(menus.LakeMap.IsOpen);

            menus.LakeMap.Close();
            yield return Until(() => !menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map closed");
            Assert.AreEqual(normalMask, head.cullingMask);
            Assert.IsFalse(kayak.IsFrozen, "kayak free again");
        }

        [UnityTest]
        public IEnumerator LakeMap_ChoosingAnOpenLevel_LoadsIt()
        {
            yield return OpenMap();
            Assert.AreEqual(MapArea.State.Open, Area("LECCO").CurrentState, "Lecco is open from the start");
            var oldFlow = flow;
            menus.LakeMap.Choose(Area("LECCO"));
            yield return Until(() =>
            {
                var f = Object.FindFirstObjectByType<LevelFlow>();
                return f != null && f != oldFlow;
            }, "level loaded");
        }

        [UnityTest]
        public IEnumerator FullWin_ContinueOpensTheMap_WithVarennaUnlocked()
        {
            Time.timeScale = 20f;
            var cargo = Object.FindFirstObjectByType<KayakCargo>();
            var station = Object.FindFirstObjectByType<SortingStation>();

            yield return Until(() => flow.Current == LevelFlow.State.Collect, "Collect state");
            while (TrashItem.Floating.Count > 0) cargo.TryCollect(TrashItem.Floating[0]);
            yield return Until(() => flow.Current == LevelFlow.State.Sorting, "Sorting state");
            while (true)
            {
                yield return Until(() => station.IsFinished ||
                                         (station.Current != null && station.Current.CurrentState == TrashItem.State.Presented),
                    "item on the table");
                if (station.IsFinished) break;
                station.DropCurrentInto(station.BinFor(station.Current));
            }
            yield return Until(() => flow.Current == LevelFlow.State.Done, "Done state");

            Assert.IsTrue(GameSession.IsFinished("LECCO"));
            Assert.IsTrue(menus.Available, "Characters + Lake map buttons between levels");

            Object.FindFirstObjectByType<RecapBoard>().ContinueButton.Click();
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open");
            Assert.AreEqual(MapArea.State.Finished, Area("LECCO").CurrentState);
            Assert.AreEqual(MapArea.State.Open, Area("VARENNA").CurrentState);
        }

        // ------------------------------------------------------------------ characters

        [UnityTest]
        public IEnumerator Characters_BuyBob_ChangesTheKayak_AndUpgradesNeedCoins()
        {
            var config = GameManager.Instance.Config;
            var minimap = Object.FindFirstObjectByType<MinimapCamera>();
            yield return null;
            Assert.AreEqual(config.SpeedMultiplier(1), kayak.SpeedMultiplier, 1e-4f, "Rune: speed 1");
            Assert.AreEqual(config.MinimapRadius(2), minimap.ViewRadius, 1e-4f, "Rune: overview 2");

            GameSession.AddCoins(200);
            menus.OpenCharacters();
            var screen = menus.Characters;
            Assert.IsTrue(screen.IsOpen);
            Assert.IsTrue(kayak.IsFrozen);

            var bobTile = screen.Tiles.First(t => t.Character.id == "BOB");
            StringAssert.Contains("180", bobTile.StatusText, "locked: shows the price");
            screen.OnTile(bobTile);
            Assert.IsTrue(screen.IsPopupOpen);
            StringAssert.Contains("180", screen.ActionLabel);
            Assert.AreEqual(3, screen.SpeedBar.Value);

            screen.BuyOrChoose();
            Assert.AreEqual(20, GameSession.Coins);
            Assert.AreEqual("BOB", GameManager.Instance.SelectedCharacter.id, "bought = chosen");
            Assert.AreEqual(config.SpeedMultiplier(3), kayak.SpeedMultiplier, 1e-4f);
            Assert.AreEqual(config.MinimapRadius(1), minimap.ViewRadius, 1e-4f, "Bob sits low: small map");

            // 20 coins is not enough for an upgrade: nothing changes, Sebastian says so.
            screen.UpgradeSpeed();
            Assert.AreEqual(3, screen.SpeedBar.Value);
            yield return Until(() => Narrator.Instance.CurrentLineId == "SEB_CHAR_02", "Sebastian: not enough coins");

            GameSession.AddCoins(100);
            screen.UpgradeSpeed();
            Assert.AreEqual(4, screen.SpeedBar.Value);
            Assert.AreEqual(20, GameSession.Coins);
            Assert.AreEqual(config.SpeedMultiplier(4), kayak.SpeedMultiplier, 1e-4f);

            screen.Close();
            Assert.IsFalse(screen.IsOpen);
            Assert.IsFalse(kayak.IsFrozen);
        }

        [UnityTest]
        public IEnumerator Characters_LockedOne_SaysItsPrice()
        {
            menus.OpenCharacters();
            var screen = menus.Characters;
            var adaTile = screen.Tiles.First(t => t.Character.id == "ADA");
            screen.OnTile(adaTile);
            yield return Until(() => Narrator.Instance.CurrentLineId == "SEB_CHAR_PRICE_01", "price said aloud");
            screen.BuyOrChoose();
            Assert.AreEqual("RUNE", GameManager.Instance.SelectedCharacter.id, "not enough coins: nothing bought");
            yield return Until(() => Narrator.Instance.CurrentLineId == "SEB_CHAR_02", "Sebastian: not enough coins");
        }
    }
}

using System.IO;
using CleanWaters.Core;
using CleanWaters.Level;
using CleanWaters.Meta;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CleanWaters.Tests
{
    /// <summary>Save file, level unlocking, buying and upgrading characters: no scene needed.</summary>
    public class SaveAndProgressTests
    {
        string path;
        CharacterData rune, bob, ada;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), $"cleanwaters_test_{System.Guid.NewGuid():N}.json");
            GameSession.ResetAll();
            rune = Character("RUNE", 0, 1, 2);
            bob = Character("BOB", 180, 3, 1);
            ada = Character("ADA", 400, 2, 5);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var p in new[] { path, path + ".broken", path + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
            Object.DestroyImmediate(rune);
            Object.DestroyImmediate(bob);
            Object.DestroyImmediate(ada);
            GameSession.ResetAll();
        }

        static CharacterData Character(string id, int price, int speed, int overview)
        {
            var c = ScriptableObject.CreateInstance<CharacterData>();
            c.id = id;
            c.price = price;
            c.startSpeed = speed;
            c.startOverview = overview;
            return c;
        }

        static LevelResult Result(int collected, int total, Outcome outcome, int years = 450) =>
            new LevelResult(collected, total, total, collected, 1f, 1f, outcome, collected * 10, years, false);

        // ------------------------------------------------------------------ save file

        [Test]
        public void SaveFile_RoundTrip_KeepsEverything()
        {
            GameSession.AddCoins(123);
            GameSession.MarkTrashSeen("PLASTIC_BOTTLE");
            GameSession.SetRetryTarget("LECCO", 8);
            GameSession.RecordResult("LECCO", Result(10, 10, Outcome.Clean));
            GameSession.AddCoins(200);
            Assert.AreEqual(GameSession.PurchaseResult.Done, GameSession.Buy(bob));
            Assert.AreEqual(GameSession.PurchaseResult.Done, GameSession.Upgrade(bob, GameSession.Stat.Overview));
            GameSession.SetLanguageCode("en");

            Assert.IsTrue(SaveFile.Save(path, GameSession.Data));
            GameSession.ResetAll();
            Assert.AreEqual(0, GameSession.Coins);

            GameSession.Load(SaveFile.Load(path));
            Assert.AreEqual(123 + 200 - 180 - 100, GameSession.Coins);
            Assert.IsFalse(GameSession.MarkTrashSeen("PLASTIC_BOTTLE"), "seen trash is remembered");
            Assert.AreEqual(8, GameSession.GetRetryTarget("LECCO", 10));
            Assert.IsTrue(GameSession.IsFinished("LECCO"));
            Assert.IsTrue(GameSession.HasTreasure("LECCO"));
            Assert.IsTrue(GameSession.Owns(bob));
            Assert.AreEqual(2, GameSession.GetStat(bob, GameSession.Stat.Overview));
            Assert.AreEqual("en", GameSession.Data.language);
        }

        [Test]
        public void SaveFile_Missing_StartsANewGame()
        {
            var data = SaveFile.Load(path);
            Assert.AreEqual(0, data.coins);
            Assert.AreEqual("it", data.language);
            Assert.IsEmpty(data.levels);
        }

        [Test]
        public void SaveFile_Broken_StartsANewGame_AndKeepsTheOldFile()
        {
            File.WriteAllText(path, "{ this is not json");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be read"));
            var data = SaveFile.Load(path);
            Assert.AreEqual(0, data.coins);
            Assert.IsTrue(File.Exists(path + ".broken"));
        }

        [Test]
        public void SaveFile_OldFileWithMissingLists_IsFilledIn()
        {
            File.WriteAllText(path, "{\"version\":1,\"coins\":42}");
            var data = SaveFile.Load(path);
            Assert.AreEqual(42, data.coins);
            Assert.NotNull(data.levels);
            Assert.NotNull(data.characters);
            Assert.NotNull(data.settings);
        }

        // ------------------------------------------------------------------ levels

        [Test]
        public void Levels_UnlockInOrder()
        {
            var ids = new[] { "LECCO", "VARENNA", "COMO", "COLICO" };
            Assert.IsTrue(GameSession.IsUnlocked(ids, 0), "Lecco is open from the start");
            Assert.IsFalse(GameSession.IsUnlocked(ids, 1));

            GameSession.RecordResult("LECCO", Result(3, 10, Outcome.Polluted));
            Assert.IsFalse(GameSession.IsUnlocked(ids, 1), "a lost level unlocks nothing");
            Assert.IsFalse(GameSession.HasTreasure("LECCO"));

            GameSession.RecordResult("LECCO", Result(7, 10, Outcome.Partial));
            Assert.IsTrue(GameSession.IsUnlocked(ids, 1), "Partial counts as won");
            Assert.IsFalse(GameSession.IsUnlocked(ids, 2));
            Assert.IsFalse(GameSession.IsUnlocked(ids, 4), "out of range");
        }

        [Test]
        public void Levels_BestScoreOnlyGoesUp()
        {
            GameSession.RecordResult("LECCO", Result(9, 10, Outcome.Clean, 450));
            GameSession.RecordResult("LECCO", Result(5, 10, Outcome.Partial, 20));
            var p = GameSession.GetLevel("LECCO");
            Assert.AreEqual(9, p.bestCollected);
            Assert.AreEqual(10, p.bestTotal);
            Assert.AreEqual(450, p.bestYears);
            Assert.AreEqual((int)Outcome.Clean, p.bestOutcome);
            Assert.IsTrue(p.finished, "finished stays finished");
        }

        [Test]
        public void RetryTarget_ResetGoesBackToAll()
        {
            GameSession.SetRetryTarget("LECCO", 9);
            Assert.AreEqual(9, GameSession.GetRetryTarget("LECCO", 10));
            GameSession.ResetRetryTarget("LECCO");
            Assert.AreEqual(10, GameSession.GetRetryTarget("LECCO", 10));
        }

        // ------------------------------------------------------------------ coins & characters

        [Test]
        public void Coins_NeverGoBelowZero_AndSpendingNeedsEnough()
        {
            GameSession.AddCoins(50);
            Assert.IsFalse(GameSession.TrySpend(60));
            Assert.AreEqual(50, GameSession.Coins);
            Assert.IsTrue(GameSession.TrySpend(50));
            Assert.AreEqual(0, GameSession.Coins);
            GameSession.AddCoins(-10);
            Assert.AreEqual(0, GameSession.Coins);
        }

        [Test]
        public void Rune_IsFree_OthersMustBeBought()
        {
            Assert.IsTrue(GameSession.Owns(rune));
            Assert.IsFalse(GameSession.Owns(bob));
            Assert.AreEqual(GameSession.PurchaseResult.AlreadyOwned, GameSession.Buy(rune));
            Assert.IsFalse(GameSession.Select(bob), "cannot choose a character you don't have");
        }

        [Test]
        public void Buying_NeedsEnoughCoins()
        {
            GameSession.AddCoins(179);
            Assert.AreEqual(GameSession.PurchaseResult.NotEnoughCoins, GameSession.Buy(bob));
            Assert.AreEqual(179, GameSession.Coins, "nothing taken");
            GameSession.AddCoins(1);
            Assert.AreEqual(GameSession.PurchaseResult.Done, GameSession.Buy(bob));
            Assert.AreEqual(0, GameSession.Coins);
            Assert.IsTrue(GameSession.Owns(bob));
            Assert.IsTrue(GameSession.Select(bob));
            Assert.AreEqual("BOB", GameSession.SelectedCharacterId);
        }

        [Test]
        public void Upgrades_Cost100_StartFromTheCharacter_AndStopAt6()
        {
            Assert.AreEqual(2, GameSession.GetStat(ada, GameSession.Stat.Speed));
            Assert.AreEqual(5, GameSession.GetStat(ada, GameSession.Stat.Overview));
            Assert.AreEqual(GameSession.PurchaseResult.NotOwned, GameSession.Upgrade(ada, GameSession.Stat.Overview));

            GameSession.AddCoins(400 + 250);
            GameSession.Buy(ada);
            Assert.AreEqual(GameSession.PurchaseResult.Done, GameSession.Upgrade(ada, GameSession.Stat.Overview));
            Assert.AreEqual(6, GameSession.GetStat(ada, GameSession.Stat.Overview));
            Assert.AreEqual(150, GameSession.Coins);
            Assert.AreEqual(GameSession.PurchaseResult.AtMaximum, GameSession.Upgrade(ada, GameSession.Stat.Overview));
            Assert.AreEqual(150, GameSession.Coins, "nothing taken at the maximum");

            Assert.AreEqual(GameSession.PurchaseResult.Done, GameSession.Upgrade(ada, GameSession.Stat.Speed));
            Assert.AreEqual(GameSession.PurchaseResult.NotEnoughCoins, GameSession.Upgrade(ada, GameSession.Stat.Speed));
            Assert.AreEqual(3, GameSession.GetStat(ada, GameSession.Stat.Speed));
        }

        [Test]
        public void Changed_FiresOnEveryChange()
        {
            int changes = 0;
            void Count() => changes++;
            GameSession.Changed += Count;
            try
            {
                GameSession.AddCoins(10);
                GameSession.MarkFlag("X");
                GameSession.MarkFlag("X"); // second time: no change
                GameSession.SetRetryTarget("LECCO", 9);
                Assert.AreEqual(3, changes);
            }
            finally
            {
                GameSession.Changed -= Count;
            }
        }

        // ------------------------------------------------------------------ stats → numbers

        [Test]
        public void GameConfig_BarsBecomeNumbers_ThatGrowWithEachStep()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                Assert.AreEqual(1f, config.SpeedMultiplier(1), 1e-5f, "Rune's speed 1/6 = normal push");
                for (int level = 2; level <= 6; level++)
                {
                    Assert.Greater(config.SpeedMultiplier(level), config.SpeedMultiplier(level - 1));
                    Assert.Greater(config.MinimapRadius(level), config.MinimapRadius(level - 1));
                }
                Assert.LessOrEqual(config.SpeedMultiplier(6), 1.5f, "top speed stays comfortable");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        // ------------------------------------------------------------------ practice area (Phase 6)

        [Test]
        public void Practice_First50_ThenFourAtNormalValue_ThenNothing()
        {
            int[] paid = new int[7];
            for (int i = 0; i < paid.Length; i++) paid[i] = GameSession.PayPracticeItem(10);
            CollectionAssert.AreEqual(new[] { 50, 10, 10, 10, 10, 0, 0 }, paid);
            Assert.AreEqual(90, GameSession.Coins, "GDD: the tutorial gives 90 coins in total");
            Assert.AreEqual(GameSession.PracticePaidItems, GameSession.PracticeItemsPaid);
        }

        [Test]
        public void Practice_PaidItems_AreSaved()
        {
            GameSession.PayPracticeItem(10);
            GameSession.PayPracticeItem(10);
            Assert.IsTrue(SaveFile.Save(path, GameSession.Data));
            GameSession.Load(SaveFile.Load(path));
            Assert.AreEqual(2, GameSession.PracticeItemsPaid);
            Assert.AreEqual(10, GameSession.PayPracticeItem(10), "the first-item bonus is not paid twice");
        }

        [Test]
        public void Waves_AreOnByDefault_AndTheChoiceIsSaved()
        {
            Assert.IsTrue(ComfortSettings.WavesOn);
            ComfortSettings.WavesOn = false;
            Assert.IsTrue(SaveFile.Save(path, GameSession.Data));
            GameSession.Load(SaveFile.Load(path));
            Assert.IsFalse(ComfortSettings.WavesOn);
        }

        [Test]
        public void BuildSettings_HaveEveryLevelScene()
        {
            var config = Resources.Load<GameConfig>(GameConfig.ResourcePath);
            var paths = System.Array.ConvertAll(UnityEditor.EditorBuildSettings.scenes, s => s.path);
            foreach (var level in config.levels)
                Assert.IsTrue(System.Array.Exists(paths, p => p.EndsWith("/" + level.sceneName + ".unity")), level.sceneName);
            var como = config.levels[2];
            Assert.AreEqual("SEB_L3_LARIO_02", como.larioFollowUpLine);
            Assert.IsTrue(como.larioSweep, "Como: the wave rolls from one hand to the other");
        }

        [Test]
        public void StoryScenes_AreInBuildSettings_AndFollowComoAndColico()
        {
            var paths = System.Array.ConvertAll(UnityEditor.EditorBuildSettings.scenes, s => s.path);
            foreach (var scene in new[] { "Interlude_Night", "Finale_Feast" })
                Assert.IsTrue(System.Array.Exists(paths, p => p.EndsWith("/" + scene + ".unity")), scene);

            var config = Resources.Load<GameConfig>(GameConfig.ResourcePath);
            var como = config.levels[2];
            var colico = config.levels[3];
            Assert.AreEqual("Interlude_Night", como.afterWinScene);
            Assert.IsTrue(como.afterWinOnce, "the night plays once (then from the map)");
            Assert.AreEqual("Finale_Feast", colico.afterWinScene);
            Assert.IsFalse(colico.afterWinOnce, "the Feast after every Colico win");
            Assert.IsTrue(string.IsNullOrEmpty(config.levels[0].afterWinScene), "Lecco: straight to the map");
            Assert.AreEqual("SEEN_Interlude_Night", GameSession.SeenFlag("Interlude_Night"));
        }

        [Test]
        public void BuildSettings_StartWithTheIntroScene()
        {
            var scenes = UnityEditor.EditorBuildSettings.scenes;
            Assert.Greater(scenes.Length, 1);
            StringAssert.EndsWith("/Intro.unity", scenes[0].path, "the headset starts the first scene in the list");
            Assert.IsTrue(scenes[0].enabled);
        }

        [Test]
        public void BuilderConfig_HasFourLevelsInOrder_AndThreeCharacters()
        {
            var config = Resources.Load<GameConfig>(GameConfig.ResourcePath);
            Assert.NotNull(config, "Resources/GameConfig.asset (run Build Greybox Content)");
            CollectionAssert.AreEqual(new[] { "LECCO", "VARENNA", "COMO", "COLICO" }, config.LevelIds());
            Assert.AreEqual(3, config.characters.Length);
            Assert.AreEqual(0, config.DefaultCharacter.price, "the first character is free");
            Assert.AreEqual("Level1_Lecco", config.levels[0].sceneName);
            Assert.NotNull(config.dialogue);
        }
    }
}

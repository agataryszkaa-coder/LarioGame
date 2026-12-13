using CleanWaters.Core;
using CleanWaters.Level;
using CleanWaters.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CleanWaters.Tests
{
    /// <summary>Phase 7: how clean the lake is, and the colours for it. No scene needed.</summary>
    public class WorldStateTests
    {
        static readonly string[] Ids = { "LECCO", "VARENNA", "COMO", "COLICO" };

        [SetUp]
        public void SetUp() => GameSession.ResetAll();

        [TearDown]
        public void TearDown() => GameSession.ResetAll();

        static void Play(string id, Outcome outcome) =>
            GameSession.RecordResult(id, new LevelResult(10, 10, 10, 10, 1f, 1f, outcome, 0, 0, false));

        [Test]
        public void NewGame_EveryAreaPolluted_LakeAtZero()
        {
            foreach (var id in Ids) Assert.AreEqual(Outcome.Polluted, EnvironmentState.AreaState(id));
            Assert.AreEqual(0f, EnvironmentState.LakeProgress(Ids));
            Assert.AreEqual(0, GameSession.Data.levels.Count, "just looking never adds to the save");
        }

        [Test]
        public void Progress_AddsUpAcrossAreas_PartialCountsHalf()
        {
            Play("LECCO", Outcome.Partial);
            Assert.AreEqual(1f / 8f, EnvironmentState.LakeProgress(Ids), 1e-5f);
            Play("LECCO", Outcome.Clean);
            Assert.AreEqual(0.25f, EnvironmentState.LakeProgress(Ids), 1e-5f);
            Play("VARENNA", Outcome.Partial);
            Assert.AreEqual(3f / 8f, EnvironmentState.LakeProgress(Ids), 1e-5f);
            foreach (var id in Ids) Play(id, Outcome.Clean);
            Assert.AreEqual(1f, EnvironmentState.LakeProgress(Ids), 1e-5f);
        }

        [Test]
        public void WorseReplay_NeverMakesTheLakeDirtyAgain()
        {
            Play("LECCO", Outcome.Clean);
            Play("LECCO", Outcome.Polluted);
            Play("LECCO", Outcome.Partial);
            Assert.AreEqual(Outcome.Clean, EnvironmentState.AreaState("LECCO"));
        }

        [Test]
        public void Palette_BlendsThroughThreeStates()
        {
            var p = ScriptableObject.CreateInstance<EnvironmentPalette>();
            try
            {
                p.polluted.cloudCover = 1f;
                p.partial.cloudCover = 0.5f;
                p.clean.cloudCover = 0f;
                p.polluted.waterColor = Color.black;
                p.partial.waterColor = Color.grey;
                p.clean.waterColor = Color.white;
                Assert.AreEqual(1f, p.Evaluate(0f).cloudCover, 1e-5f);
                Assert.AreEqual(0.75f, p.Evaluate(0.25f).cloudCover, 1e-5f);
                Assert.AreEqual(0.5f, p.Evaluate(0.5f).cloudCover, 1e-5f);
                Assert.AreEqual(0f, p.Evaluate(1f).cloudCover, 1e-5f);
                Assert.AreEqual(1f, p.Evaluate(-3f).cloudCover, 1e-5f, "below 0 counts as polluted");
                Assert.AreEqual(Color.white, p.Evaluate(1f).waterColor);
            }
            finally
            {
                Object.DestroyImmediate(p);
            }
        }

        [Test]
        public void BuilderPalette_CleanIsBluerAndClearer()
        {
            var p = AssetDatabase.LoadAssetAtPath<EnvironmentPalette>("Assets/_Project/Data/EnvironmentPalette.asset");
            Assert.NotNull(p, "Data/EnvironmentPalette.asset (run Build Greybox Content)");
            Assert.Greater(p.clean.waterColor.b, p.polluted.waterColor.b, "bluer water");
            Assert.Greater(p.clean.skyTint.b, p.polluted.skyTint.b, "bluer sky");
            Assert.Less(p.clean.cloudCover, p.partial.cloudCover);
            Assert.Less(p.partial.cloudCover, p.polluted.cloudCover);
            Assert.Greater(p.clean.fogEnd, p.polluted.fogEnd, "clearer air");
        }

        [Test]
        public void BuilderLevels_EachLarioMomentIsALittleLonger()
        {
            var config = Resources.Load<Meta.GameConfig>(Meta.GameConfig.ResourcePath);
            for (int i = 1; i < config.levels.Length; i++)
            {
                Assert.Greater(config.levels[i].larioSeconds, config.levels[i - 1].larioSeconds, config.levels[i].id);
                Assert.LessOrEqual(config.levels[i].larioHapticStrength, 0.5f, "still gentle");
            }
        }
    }
}

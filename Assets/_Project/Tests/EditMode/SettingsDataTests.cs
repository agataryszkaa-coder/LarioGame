using CleanWaters.Core;
using NUnit.Framework;
using UnityEngine;

namespace CleanWaters.Tests
{
    /// <summary>Phase 10: the settings values (no scene needed).</summary>
    public class SettingsDataTests
    {
        [SetUp]
        public void SetUp() => GameSession.ResetAll();

        [TearDown]
        public void TearDown() => GameSession.ResetAll();

        [Test]
        public void NewGame_Defaults()
        {
            Assert.IsFalse(GameSettings.SimpleMode);
            Assert.IsFalse(GameSettings.AutoPaddle);
            Assert.IsTrue(GameSettings.HapticsOn);
            Assert.IsTrue(Haptics.Enabled);
            Assert.IsTrue(GameSettings.WavesOn);
            Assert.IsTrue(GameSettings.VignetteOn);
            Assert.AreEqual(1, GameSettings.SubtitleSize, "M");
            Assert.AreEqual(GameSettings.VolumeSteps, GameSettings.VolumeStep(SoundChannel.Voice));
            Assert.AreEqual(5, GameSettings.VolumeStep(SoundChannel.Music), "0.8 shows as 5 of 6");
        }

        [Test]
        public void Volume_StepsStayInsideTheBar()
        {
            GameSettings.StepVolume(SoundChannel.Effects, +3);
            Assert.AreEqual(GameSettings.VolumeSteps, GameSettings.VolumeStep(SoundChannel.Effects));
            for (int i = 0; i < 10; i++) GameSettings.StepVolume(SoundChannel.Effects, -1);
            Assert.AreEqual(0, GameSettings.VolumeStep(SoundChannel.Effects));
            Assert.AreEqual(0f, GameSettings.Volume(SoundChannel.Effects));
            GameSettings.StepVolume(SoundChannel.Effects, +3);
            Assert.AreEqual(0.5f, GameSettings.Volume(SoundChannel.Effects), 1e-5f);
        }

        [Test]
        public void SubtitleSize_IsClamped_AndChangesAreAnnounced()
        {
            int changes = 0;
            void Count() => changes++;
            GameSession.Changed += Count;
            try
            {
                GameSettings.SubtitleSize = 7;
                Assert.AreEqual(2, GameSettings.SubtitleSize);
                GameSettings.SubtitleSize = -1;
                Assert.AreEqual(0, GameSettings.SubtitleSize);
                GameSettings.AutoPaddle = true;
                Haptics.Enabled = false;
                Assert.IsFalse(GameSettings.HapticsOn, "Haptics.Enabled is the saved setting");
                Assert.GreaterOrEqual(changes, 4);
            }
            finally
            {
                GameSession.Changed -= Count;
            }
        }

        [Test]
        public void GamePause_AnnouncesChangesOnce()
        {
            int changes = 0;
            void Count(bool _) => changes++;
            GamePause.Changed += Count;
            try
            {
                GamePause.Set(true);
                GamePause.Set(true);
                Assert.IsTrue(GamePause.IsPaused);
                GamePause.Set(false);
                Assert.IsFalse(GamePause.IsPaused);
                Assert.AreEqual(2, changes);
            }
            finally
            {
                GamePause.Changed -= Count;
                GamePause.Set(false);
            }
        }

        [Test]
        public void SoundCues_IgnoreEmptyCaptions()
        {
            string last = null;
            void Seen(string id) => last = id;
            SoundCues.Raised += Seen;
            try
            {
                SoundCues.Raise("");
                Assert.IsNull(last);
                SoundCues.Raise(SoundCues.Gull);
                Assert.AreEqual(SoundCues.Gull, last);
            }
            finally
            {
                SoundCues.Raised -= Seen;
            }
        }

        [Test]
        public void SoundMix_KeepsTheInspectorVolume_AsTheMaximum()
        {
            var go = new GameObject("Sound");
            try
            {
                var source = go.AddComponent<AudioSource>();
                source.volume = 0.5f;
                GameSettings.SetVolume(SoundChannel.Effects, 0.5f);
                SoundMix.Apply(source, SoundChannel.Effects);
                Assert.AreEqual(0.25f, source.volume, 1e-5f);
                GameSettings.SetVolume(SoundChannel.Effects, 1f);
                SoundMix.Apply(source, SoundChannel.Effects);
                Assert.AreEqual(0.5f, source.volume, 1e-5f, "not 0.25 × 1");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

using System;
using System.Collections;
using System.Linq;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.Trash;
using CleanWaters.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CleanWaters.Tests
{
    /// <summary>Phase 10: settings screen + pause, auto-paddle, comfort vignette, music ducking.</summary>
    public class SettingsTests
    {
        const float TimeoutRealSeconds = 30f;

        SettingsScreen settings;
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
            if (settings != null && settings.IsOpen) settings.Close();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Localization.SetLanguage(Language.Italian);
            GameSession.ResetAll();
        }

        IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            settings = Object.FindFirstObjectByType<SettingsScreen>();
            kayak = Object.FindFirstObjectByType<KayakMover>();
            Assert.NotNull(settings, "SettingsScreen on the kayak");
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

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        [UnityTest]
        public IEnumerator Settings_OpenPauses_EverySwitchWorks_AndIsSaved()
        {
            yield return Load("Sandbox_Kayak");
            Assert.IsFalse(kayak.IsFrozen);
            settings.OpenButton.Click();
            Assert.IsTrue(settings.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "paused");
            Assert.IsTrue(kayak.IsFrozen);
            yield return null;

            Assert.AreEqual("UI_OFF", settings.SimpleMode.state.LineId);
            settings.SimpleMode.button.Click();
            Assert.IsTrue(GameSettings.SimpleMode);
            Assert.AreEqual("UI_ON", settings.SimpleMode.state.LineId);
            Assert.IsTrue(settings.SimpleMode.onMark.activeSelf);
            settings.AutoPaddle.button.Click();
            Assert.IsTrue(GameSettings.AutoPaddle);
            settings.Waves.button.Click();
            Assert.IsFalse(ComfortSettings.WavesOn);
            settings.Haptics.button.Click();
            Assert.IsFalse(Haptics.Enabled, "vibration off everywhere");
            settings.Vignette.button.Click();
            Assert.IsFalse(GameSettings.VignetteOn);

            // Subtitles: L is bigger than M.
            var subtitles = Object.FindFirstObjectByType<SubtitleView>();
            float medium = subtitles.FontSize;
            settings.SubtitleButtons[2].Click();
            Assert.AreEqual(2, GameSettings.SubtitleSize);
            Assert.Greater(subtitles.FontSize, medium);
            settings.SubtitleButtons[0].Click();
            Assert.Less(subtitles.FontSize, medium);

            // Volume: music 5 → 3 bars.
            settings.VolumeDown[1].Click();
            settings.VolumeDown[1].Click();
            Assert.AreEqual(3, GameSettings.VolumeStep(SoundChannel.Music));
            Assert.AreEqual(3, settings.VolumeBars[1].Value);
            Assert.IsFalse(settings.VolumeUp[0].Interactable, "voice already full");

            settings.LanguageButtons[1].Click();
            Assert.AreEqual(Language.English, Localization.CurrentLanguage);

            // Saved to the file.
            GameManager.Instance.SaveNow();
            var saved = SaveFile.Load(TestSaveSandbox.TestSavePath);
            Assert.IsTrue(saved.settings.simpleMode);
            Assert.IsTrue(saved.settings.autoPaddle);
            Assert.IsFalse(saved.settings.wavesOn);
            Assert.IsFalse(saved.settings.hapticsOn);
            Assert.IsFalse(saved.settings.vignetteOn);
            Assert.AreEqual(0, saved.settings.subtitleSize);
            Assert.AreEqual(0.5f, saved.settings.musicVolume, 1e-4f);
            Assert.AreEqual("en", saved.language);

            settings.CloseButton.Click();
            Assert.IsFalse(settings.IsOpen);
            Assert.AreEqual(1f, Time.timeScale, "unpaused");
            Assert.IsFalse(kayak.IsFrozen, "the kayak is free again");
            Assert.IsFalse(AudioListener.pause);
            Assert.IsFalse(GamePause.IsPaused);
        }

        [UnityTest]
        public IEnumerator Pause_BlocksTheRepeatButtonAndTrash_ButNotTheMenu()
        {
            yield return Load("Sandbox_Kayak");
            settings.Open();
            Assert.IsTrue(GamePause.IsPaused, "the settings screen pauses the game");
            var pointer = Object.FindObjectsByType<HandPointer>(FindObjectsSortMode.None).First();
            yield return null;
            Assert.IsNull(pointer.TrashTarget, "no trash can be picked while paused");
            settings.SubtitleButtons[2].Click();
            Assert.AreEqual(2, GameSettings.SubtitleSize, "menu buttons still work");
            settings.Close();
            Assert.IsFalse(GamePause.IsPaused);
        }

        [UnityTest]
        public IEnumerator OnlyOneComfortVignette_TheOneTheSettingSwitches()
        {
            yield return Load("Sandbox_Kayak");
            Assert.AreEqual(1, Object.FindObjectsByType<ComfortVignette>(FindObjectsSortMode.None).Length);
            Assert.IsFalse(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                    .Any(m => m.GetType().Name == "TunnelingVignetteController"),
                "the old XRI vignette would ignore the setting");
        }

        [UnityTest]
        public IEnumerator SoundFlash_ShowsImportantSounds_ThenFades()
        {
            yield return Load("Sandbox_Kayak");
            var flash = Object.FindFirstObjectByType<SoundFlash>(FindObjectsInactive.Include);
            Assert.NotNull(flash, "Sound Flash on the kayak");
            Assert.IsFalse(flash.IsShowing);

            var lario = kayak.GetComponent<LarioEffect>();
            kayak.StartCoroutine(lario.Play(0.1f, 0.3f));
            yield return null;
            yield return null;
            Assert.IsTrue(flash.IsShowing, "the Lario's wind flashes");
            Assert.AreEqual(SoundCues.Wind, flash.CurrentCue);

            SoundCues.Raise(SoundCues.Ferry);
            Assert.AreEqual(SoundCues.Ferry, flash.CurrentCue);
            yield return Until(() => !flash.IsShowing, "the flash fades out");
        }

        [UnityTest]
        public IEnumerator KayakSounds_CoinSoundOnlyWhenEarning()
        {
            yield return Load("Sandbox_Kayak");
            var sounds = Object.FindFirstObjectByType<KayakSounds>();
            Assert.NotNull(sounds);
            int before = sounds.CoinsPlayed;
            GameSession.AddCoins(20);
            Assert.AreEqual(before + 1, sounds.CoinsPlayed);
            GameSession.AddCoins(-10);
            Assert.AreEqual(before + 1, sounds.CoinsPlayed, "spending is silent");
        }

        [UnityTest]
        public IEnumerator OpeningTheMap_ClosesSettingsFirst()
        {
            yield return Load("Sandbox_Kayak");
            var menus = Object.FindFirstObjectByType<KayakMenus>();
            settings.Open();
            Assert.IsTrue(settings.IsOpen);
            menus.OpenMap();
            Assert.IsFalse(settings.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            yield return Until(() => menus.LakeMap.IsOpen && !menus.LakeMap.IsBusy, "map open");
            settings.Open();
            Assert.IsFalse(settings.IsOpen, "not over the map");
            Assert.IsFalse(settings.OpenButton.gameObject.activeSelf, "gear hidden while the map is open");
        }

        [UnityTest]
        public IEnumerator AutoPaddle_GlidesToTheNearestTrash_AndStopsInFrontOfIt()
        {
            yield return Load("Sandbox_Kayak");
            var input = kayak.GetComponent<KayakSimpleInput>();
            Vector3 start = kayak.transform.position;

            // Setting off: holding the trigger does nothing.
            input.ForceTrigger = true;
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(input.IsAutoPaddling);
            Assert.Less(FlatDistance(kayak.transform.position, start), 0.05f);

            GameSettings.AutoPaddle = true;
            yield return null;
            yield return null;
            Assert.IsTrue(input.IsAutoPaddling);
            var target = input.AutoTarget;
            float before = FlatDistance(kayak.transform.position, target.FloatingPosition);
            Time.timeScale = 4f;
            yield return Until(() => FlatDistance(kayak.transform.position, target.FloatingPosition) < 4.5f || input.AutoTarget != target,
                "the kayak glides to the item");
            Assert.AreEqual(target, input.AutoTarget, "still heading for the same item");
            Assert.Less(FlatDistance(kayak.transform.position, target.FloatingPosition), before);
            yield return new WaitForSeconds(3f);
            Assert.Greater(FlatDistance(kayak.transform.position, target.FloatingPosition), 1.5f, "stops in front, not on top");
            Assert.Less(FlatDistance(kayak.transform.position, target.FloatingPosition), 5f, "close enough to point at it");

            input.ForceTrigger = false;
            yield return null;
            Assert.IsFalse(input.IsAutoPaddling, "letting go stops the glide");
        }

        [UnityTest]
        public IEnumerator Vignette_DarkensTheEdgesOnlyWhileMoving_AndCanBeTurnedOff()
        {
            yield return Load("Sandbox_Kayak");
            var vignette = Object.FindFirstObjectByType<ComfortVignette>();
            Assert.NotNull(vignette);
            Assert.AreEqual(0f, vignette.Strength);
            Assert.IsFalse(vignette.GetComponent<MeshRenderer>().enabled, "still: nothing drawn");

            float end = Time.time + 2f;
            while (Time.time < end)
            {
                kayak.Body.linearVelocity = kayak.transform.forward * 2f;
                yield return null;
            }
            Assert.Greater(vignette.Strength, 0.5f, "moving: edges darken");
            Assert.IsTrue(vignette.GetComponent<MeshRenderer>().enabled);

            GameSettings.VignetteOn = false;
            end = Time.time + 1f;
            while (Time.time < end)
            {
                kayak.Body.linearVelocity = kayak.transform.forward * 2f;
                yield return null;
            }
            Assert.AreEqual(0f, vignette.Strength, 0.01f, "off in the settings");
        }

        [UnityTest]
        public IEnumerator Music_DucksUnderTheVoice_AndFollowsItsSlider()
        {
            yield return Load("Sandbox_Kayak");
            var music = Object.FindFirstObjectByType<MusicPlayer>();
            Assert.NotNull(music);
            Narrator.Instance.StopAll(); // whatever the scene says at start
            yield return Until(() => music.Duck >= 1f, "full volume when nobody speaks");
            float full = music.TargetVolume;

            Narrator.Instance.Say("SEB_INTRO_01");
            yield return Until(() => music.Duck < 0.5f, "music ducks while Sebastian speaks");
            Narrator.Instance.StopAll();
            yield return Until(() => music.Duck >= 1f, "music comes back");

            GameSettings.SetVolume(SoundChannel.Music, 0f);
            Assert.AreEqual(0f, music.TargetVolume);
            GameSettings.SetVolume(SoundChannel.Music, 0.8f);
            Assert.AreEqual(full, music.TargetVolume, 1e-4f);
        }
    }
}

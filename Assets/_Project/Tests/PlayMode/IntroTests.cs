using System;
using System.Collections;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Intro;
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
    /// <summary>
    /// Plays the real Intro scene sped up: language → intro → the 7 tutorial steps → practice.
    /// Paddling and picking are done from code (teleport into the circle, the same collect call the hands make).
    /// </summary>
    public class IntroTests
    {
        const string SceneName = "Intro";
        const float Speed = 20f;
        const float TimeoutRealSeconds = 60f;

        IntroFlow flow;
        KayakMover kayak;
        KayakCargo cargo;
        KayakMenus menus;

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
            Localization.SetLanguage(Language.Italian);
        }

        IEnumerator LoadIntro()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            flow = Object.FindFirstObjectByType<IntroFlow>();
            kayak = Object.FindFirstObjectByType<KayakMover>();
            cargo = Object.FindFirstObjectByType<KayakCargo>();
            menus = Object.FindFirstObjectByType<KayakMenus>();
            Assert.NotNull(flow, "IntroFlow");
            Assert.NotNull(kayak, "KayakMover");
            Time.timeScale = Speed;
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

        IEnumerator ChooseLanguage(bool english)
        {
            yield return Until(() => flow.LanguagePanel.IsShowing, "language panel");
            (english ? flow.LanguagePanel.EnglishButton : flow.LanguagePanel.ItalianButton).Click();
            yield return null;
        }

        IEnumerator PaddleIntoCircle(int step)
        {
            var tutorial = flow.Tutorial;
            yield return Until(() => tutorial.StepIndex == step && tutorial.Circle.IsShowing, $"circle of step {step + 1}");
            kayak.TeleportTo(tutorial.Circle.transform.position, kayak.transform.rotation);
            yield return Until(() => tutorial.StepIndex > step, $"step {step + 1} done");
        }

        IEnumerator CollectAndWait(TrashItem item)
        {
            int before = cargo.Count;
            Assert.IsTrue(cargo.TryCollect(item), "item can be picked");
            yield return Until(() => cargo.Count != before || item == null, "item lands in the kayak");
        }

        [UnityTest]
        public IEnumerator NewPlayer_Language_Intro_SevenSteps_ThenPractice()
        {
            yield return LoadIntro();
            Assert.AreEqual(IntroFlow.State.Language, flow.Current);
            Assert.IsFalse(menus.Available, "no menus before the tutorial");
            Assert.IsTrue(kayak.IsFrozen, "the kayak sits still at the start");

            // Scene 0: choosing a language saves it.
            yield return ChooseLanguage(english: true);
            Assert.AreEqual(Language.English, Localization.CurrentLanguage);
            Assert.AreEqual("en", GameSession.Data.language);
            Assert.IsFalse(flow.LanguagePanel.IsShowing);

            // Scene 1: logo, Sebastian lands, mission lines, the Lario hint.
            yield return Until(() => flow.Current == IntroFlow.State.Intro, "intro");
            Assert.IsTrue(flow.Skip.Armed, "the intro can be skipped");
            var lario = kayak.GetComponent<LarioEffect>();
            yield return Until(() => lario.PlayCount > 0, "the Lario hint");
            yield return Until(() => flow.Current == IntroFlow.State.Tutorial, "tutorial");
            Assert.IsTrue(Object.FindFirstObjectByType<LogoRiser>().HasRisen, "the logo stays in the sky");
            var gull = Object.FindFirstObjectByType<SeagullActor>();
            Assert.IsTrue(gull.Perch != null && gull.Perch.parent.name.StartsWith("San Nicolo"), "Sebastian sits on the statue");
            Assert.IsFalse(kayak.IsFrozen, "now the player paddles");

            // Steps 1–3: forward, right, left.
            for (int step = 0; step < 3; step++)
                yield return PaddleIntoCircle(step);

            // Step 4: the first bottle.
            var tutorial = flow.Tutorial;
            yield return Until(() => tutorial.StepIndex == 3 && tutorial.FirstBottle != null, "first bottle");
            Assert.AreEqual(ControllerHints.Button.Trigger, kayak.GetComponent<ControllerHints>().Showing);
            yield return CollectAndWait(tutorial.FirstBottle);

            // Step 5: card + 50 coins.
            Assert.AreEqual(50, GameSession.Coins, "the very first item gives 50");
            Assert.IsTrue(Object.FindFirstObjectByType<TrashCardPresenter>().IsCardShowing, "the bottle card");

            // Step 6–7: four more items, the mini-map, then the menu buttons.
            yield return Until(() => flow.Current == IntroFlow.State.Free, "practice");
            Assert.IsTrue(tutorial.IsDone);
            Assert.AreEqual(4, TrashItem.Floating.Count, "four more items");
            Assert.IsTrue(menus.Available, "Characters + Lake map buttons");
            Assert.IsTrue(GameSession.HasFlag(IntroFlow.TutorialDoneFlag));
            Assert.IsFalse(flow.Skip.Armed);

            // Coins: the 4 items give their normal value (90 in total), after that nothing.
            while (TrashItem.Floating.Count > 0) yield return CollectAndWait(TrashItem.Floating[0]);
            Assert.AreEqual(90, GameSession.Coins);
            var practice = Object.FindFirstObjectByType<PracticeArea>();
            yield return CollectAndWait(practice.SpawnAround(practice.RandomType(), 0f, 3f));
            Assert.AreEqual(90, GameSession.Coins, "practice after the first 5 items gives no coins");
        }

        [UnityTest]
        public IEnumerator HoldingB_SkipsToPractice()
        {
            yield return LoadIntro();
            yield return ChooseLanguage(english: false);
            yield return Until(() => flow.Current == IntroFlow.State.Intro, "intro");

            flow.Skip.Skip();
            yield return null;

            Assert.AreEqual(IntroFlow.State.Free, flow.Current);
            Assert.IsTrue(GameSession.HasFlag(IntroFlow.TutorialDoneFlag));
            Assert.IsTrue(menus.Available);
            Assert.IsFalse(kayak.IsFrozen);
            Assert.AreEqual(4, TrashItem.Floating.Count, "practice trash is there");
            Assert.IsFalse(kayak.GetComponent<LarioEffect>().IsPlaying);
            Assert.IsNull(Narrator.Instance.CurrentInstructionId, "no instruction left to repeat");

            // Practice still pays for the first 5 items when the tutorial was skipped.
            yield return CollectAndWait(TrashItem.Floating[0]);
            Assert.AreEqual(50, GameSession.Coins);
        }

        [UnityTest]
        public IEnumerator ReturningPlayer_GoesFromLanguageStraightToPractice()
        {
            GameSession.MarkFlag(IntroFlow.TutorialDoneFlag);
            yield return LoadIntro();
            yield return ChooseLanguage(english: false);

            Assert.AreEqual(IntroFlow.State.Free, flow.Current);
            Assert.IsTrue(flow.ReturningPlayer);
            Assert.AreEqual(-1, flow.Tutorial.StepIndex, "no tutorial again");
            Assert.IsTrue(menus.Available);

            // The lake map works from here.
            menus.OpenMap();
            yield return Until(() => menus.LakeMap.IsOpen, "lake map open");
        }
    }
}

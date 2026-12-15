using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace CleanWaters.Tests
{
    /// <summary>Narrator queue, subtitles, missing audio, repeat button and idle repeat.</summary>
    public class NarratorTests
    {
        const string Csv =
            "id,speaker,it,en\n" +
            "L1,Sebastian,Uno,One\n" +
            "L2,Sebastian,Due,Two\n" +
            "INSTR,Sebastian,Rema avanti,Paddle forward\n" +
            "INSTR_SHORT,Sebastian,Avanti,Forward\n" +
            "FMT,Sebastian,Ne bastano {0},{0} are enough\n" +
            "CARD,Narrator,Carta,Card\n";

        GameObject root;
        Narrator narrator;
        SubtitleView subtitles;
        DialogueDatabase db;
        NarratorSettings settings;
        readonly List<string> started = new List<string>();
        readonly List<string> finished = new List<string>();

        [SetUp]
        public void SetUp()
        {
            Localization.SetLanguage(Language.Italian);

            db = ScriptableObject.CreateInstance<DialogueDatabase>();
            db.csv = new TextAsset(Csv);
            db.speakers.Add(new DialogueDatabase.SpeakerStyle { speaker = "Sebastian", displayName = "Sebastian", color = Color.yellow });
            db.speakers.Add(new DialogueDatabase.SpeakerStyle { speaker = "Narrator", displayName = "", color = Color.white });

            settings = ScriptableObject.CreateInstance<NarratorSettings>();
            settings.idleRepeatSeconds = 1.5f;
            settings.minSecondsNoVoice = 0.5f;
            settings.secondsPerCharacterNoVoice = 0.01f;
            settings.gapBetweenLines = 0.05f;

            root = new GameObject("Test Narrator");
            root.SetActive(false);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform);
            var label = panel.AddComponent<TextMeshPro>();
            subtitles = root.AddComponent<SubtitleView>();
            Set(subtitles, "panel", panel);
            Set(subtitles, "label", (TMP_Text)label);

            narrator = root.AddComponent<Narrator>();
            Set(narrator, "database", db);
            Set(narrator, "settings", settings);
            Set(narrator, "subtitles", subtitles);
            Set(narrator, "voice", root.AddComponent<AudioSource>());

            root.SetActive(true);
            started.Clear();
            finished.Clear();
            narrator.LineStarted += started.Add;
            narrator.LineFinished += finished.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(root);
            Object.Destroy(db);
            Object.Destroy(settings);
            Localization.SetLanguage(Language.Italian);
        }

        [UnityTest]
        public IEnumerator Lines_PlayOneAtATime_InOrder()
        {
            narrator.Say("L1");
            narrator.Say("L2");
            yield return null;

            Assert.AreEqual("L1", narrator.CurrentLineId);
            Assert.AreEqual(1, narrator.QueuedCount);
            StringAssert.Contains("Uno", subtitles.CurrentText);

            yield return new WaitUntil(() => finished.Count == 2);
            CollectionAssert.AreEqual(new[] { "L1", "L2" }, started);
            Assert.IsFalse(subtitles.IsShowing, "subtitle hides when nobody speaks");
        }

        [UnityTest]
        public IEnumerator Subtitle_HasColouredSpeakerName_NarratorHasNone()
        {
            narrator.Say("L1");
            yield return null;
            StringAssert.Contains("<color=#", subtitles.CurrentText);
            StringAssert.Contains("Sebastian:", subtitles.CurrentText);

            narrator.Interrupt("CARD");
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual("Carta", subtitles.CurrentText);
        }

        [UnityTest]
        public IEnumerator MissingRecording_ShowsSubtitleForReadingTime_NoError()
        {
            float start = Time.time;
            narrator.Say("L1");
            yield return new WaitUntil(() => finished.Count == 1);
            Assert.GreaterOrEqual(Time.time - start, settings.minSecondsNoVoice - 0.05f);
        }

        [UnityTest]
        public IEnumerator English_IsUsed_AfterLanguageChange()
        {
            Localization.SetLanguage(Language.English);
            narrator.Say("FMT", 9);
            yield return null;
            StringAssert.Contains("9 are enough", subtitles.CurrentText);
        }

        [UnityTest]
        public IEnumerator UnknownId_ShowsHashId_DoesNotCrash()
        {
            LogAssert.ignoreFailingMessages = true;
            narrator.Say("NOPE");
            yield return null;
            StringAssert.Contains("#NOPE", subtitles.CurrentText);
        }

        [UnityTest]
        public IEnumerator Instruction_RepeatsShortForm_AfterIdleTime()
        {
            narrator.SayInstruction("INSTR", "INSTR_SHORT");
            yield return new WaitUntil(() => finished.Count == 1);

            yield return new WaitForSeconds(settings.idleRepeatSeconds + 0.3f);
            Assert.Contains("INSTR_SHORT", started);
        }

        [UnityTest]
        public IEnumerator PlayerActivity_PostponesTheRepeat()
        {
            narrator.SayInstruction("INSTR", "INSTR_SHORT");
            yield return new WaitUntil(() => finished.Count == 1);

            for (float t = 0f; t < settings.idleRepeatSeconds * 1.5f; t += 0.25f)
            {
                PlayerActivity.Report();
                yield return new WaitForSeconds(0.25f);
            }
            Assert.IsFalse(started.Contains("INSTR_SHORT"), "no repeat while the player is busy");
        }

        [UnityTest]
        public IEnumerator ClearedInstruction_IsNotRepeated()
        {
            narrator.SayInstruction("INSTR", "INSTR_SHORT");
            yield return new WaitUntil(() => finished.Count == 1);
            narrator.ClearInstruction();

            yield return new WaitForSeconds(settings.idleRepeatSeconds + 0.3f);
            Assert.AreEqual(1, started.Count);
        }

        [UnityTest]
        public IEnumerator RepeatButton_SaysFullInstructionAgain()
        {
            narrator.SayInstruction("INSTR", "INSTR_SHORT");
            yield return new WaitUntil(() => finished.Count == 1);

            narrator.RepeatInstruction();
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual("INSTR", narrator.CurrentLineId);
            Assert.AreEqual(2, started.FindAll(id => id == "INSTR").Count);
        }

        static void Set(object target, string field, object value)
        {
            var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f, field);
            f.SetValue(target, value);
        }
    }
}

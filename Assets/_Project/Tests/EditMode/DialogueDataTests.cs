using System.IO;
using CleanWaters.Dialogue;
using CleanWaters.EditorTools;
using NUnit.Framework;

namespace CleanWaters.Tests
{
    public class DialogueDataTests
    {
        [Test]
        public void Csv_QuotedFields_CommasQuotesAndNewlines()
        {
            var rows = CsvParser.Parse("a,b,c\n\"x, y\",\"say \"\"hi\"\"\",\"two\nlines\"\r\n");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("x, y", rows[1][0]);
            Assert.AreEqual("say \"hi\"", rows[1][1]);
            Assert.AreEqual("two\nlines", rows[1][2]);
        }

        [Test]
        public void Csv_SkipsEmptyLines_AndByteOrderMark()
        {
            var rows = CsvParser.Parse("﻿id,it\n\n,\nA,1\n");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("id", rows[0][0]);
        }

        [Test]
        public void Table_ReadsColumnsByName_IgnoresCommentsAndExtraColumns()
        {
            var t = DialogueTable.FromCsv("notes,en,id,it,speaker\nx,Hello,SEB_01,Ciao,Sebastian\n# comment,,,,\n");
            Assert.AreEqual(1, t.Count);
            Assert.IsTrue(t.TryGet("SEB_01", out var line));
            Assert.AreEqual("Ciao", line.GetText(Language.Italian));
            Assert.AreEqual("Hello", line.GetText(Language.English));
            Assert.AreEqual("Sebastian", line.Speaker);
            Assert.IsEmpty(t.Problems);
        }

        [Test]
        public void Table_ReportsDuplicatesAndMissingColumns()
        {
            var dup = DialogueTable.FromCsv("id,speaker,it,en\nA,S,1,1\nA,S,2,2\n");
            Assert.AreEqual(1, dup.Count);
            Assert.AreEqual(1, dup.Problems.Count);

            var bad = DialogueTable.FromCsv("id,text\nA,1\n");
            Assert.AreEqual(0, bad.Count);
            Assert.IsNotEmpty(bad.Problems);
        }

        [Test]
        public void Line_FallsBackToOtherLanguage_WhenEmpty()
        {
            var line = new DialogueLine("X", "S", "Solo italiano", "");
            Assert.AreEqual("Solo italiano", line.GetText(Language.English));
        }

        [TestCase("SEB_INTRO_01_IT", "SEB_INTRO_01", Language.Italian)]
        [TestCase("SEB_INTRO_01_EN", "SEB_INTRO_01", Language.English)]
        [TestCase("CARD_OLD_PHONE_en", "CARD_OLD_PHONE", Language.English)]
        public void VoiceFileName_IsParsed(string file, string id, Language lang)
        {
            Assert.IsTrue(VoiceLibraryUpdater.TryParseName(file, out var gotId, out var gotLang));
            Assert.AreEqual(id, gotId);
            Assert.AreEqual(lang, gotLang);
        }

        [TestCase("SEB_INTRO_01")]
        [TestCase("recording")]
        public void VoiceFileName_WithoutLanguage_IsRejected(string file)
        {
            Assert.IsFalse(VoiceLibraryUpdater.TryParseName(file, out _, out _));
        }

        [Test]
        public void ProjectCsv_IsValid_AndHasAllTrashCards()
        {
            string text = File.ReadAllText("Assets/_Project/Localization/Dialogue.csv");
            var table = DialogueTable.FromCsv(text);
            Assert.IsEmpty(table.Problems, string.Join("\n", table.Problems));
            Assert.Greater(table.Count, 90);
            foreach (var id in new[] { "CARD_PLASTIC_BOTTLE", "CARD_PLASTIC_BAG", "CARD_GLASS_BOTTLE", "CARD_GLASS_JAR",
                                       "CARD_SUNGLASSES", "CARD_CERAMIC_MUG", "CARD_OLD_PHONE", "CARD_OLD_HAIRDRYER" })
                Assert.IsTrue(table.TryGet(id, out _), id);
            Assert.IsTrue(table.TryGet("SEB_L1_TREASURE_02", out var quoted));
            StringAssert.Contains("\"lucia\"", quoted.Italian);
        }
    }
}

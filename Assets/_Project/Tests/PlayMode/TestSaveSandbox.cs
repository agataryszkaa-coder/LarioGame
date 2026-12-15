using System.IO;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace CleanWaters.Tests
{
    /// <summary>
    /// Runs once around ALL PlayMode tests: the game saves into a throw-away file instead of
    /// the developer's real save, and every run starts from a new game in Italian.
    /// </summary>
    [SetUpFixture]
    public class TestSaveSandbox
    {
        public static string TestSavePath => Path.Combine(Application.temporaryCachePath, "test_save.json");

        [OneTimeSetUp]
        public void Before()
        {
            SaveFile.Path = TestSavePath;
            SaveFile.Delete(TestSavePath);
            GameSession.ResetAll();
            Localization.SetLanguage(Language.Italian);
        }

        [OneTimeTearDown]
        public void After()
        {
            SaveFile.Delete(TestSavePath);
            SaveFile.Path = null;
        }
    }
}

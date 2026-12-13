using System;
using System.Collections.Generic;

namespace CleanWaters.Core
{
    /// <summary>
    /// Everything the game remembers between sessions, saved as JSON (GDD "Game memory").
    /// Plain data only: no Unity objects, so it is easy to save, load and test.
    /// JsonUtility cannot save dictionaries, so per-level and per-character data are lists.
    /// Change <see cref="CurrentVersion"/> and add a step in <see cref="SaveFile"/> if the layout changes.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        /// <summary>"it" or "en".</summary>
        public string language = "it";
        public int coins;
        public string selectedCharacter = "";
        /// <summary>Items already paid in the practice area (only the first 5 give coins, GDD "Coins and prices").</summary>
        public int practiceItemsPaid;

        public List<LevelProgress> levels = new List<LevelProgress>();
        public List<CharacterProgress> characters = new List<CharacterProgress>();
        /// <summary>Trash kinds already collected once (big card the first time, short note after).</summary>
        public List<string> seenTrash = new List<string>();
        /// <summary>One-time things already seen: Sebastian's first map line, first characters screen…</summary>
        public List<string> flags = new List<string>();

        public SettingsData settings = new SettingsData();
    }

    [Serializable]
    public class LevelProgress
    {
        public string id;
        /// <summary>Won at least once (Clean or Partial). Unlocks the next level.</summary>
        public bool finished;
        public bool treasureFound;
        /// <summary>Items needed on the next try, or -1 for "all of them".</summary>
        public int retryTarget = -1;

        // Best score shown on the map (GDD "Replay extras").
        public int bestCollected;
        public int bestTotal;
        public int bestYears;
        public bool bestYearsIsMinimum;
        /// <summary>Best <see cref="Level.Outcome"/> as an int, -1 = never played to the end.</summary>
        public int bestOutcome = -1;
    }

    [Serializable]
    public class CharacterProgress
    {
        public string id;
        public bool owned;
        /// <summary>Upgrade steps bought (added to the character's starting value).</summary>
        public int speedSteps;
        public int overviewSteps;
    }

    /// <summary>Settings menu values (Phase 10 builds the menu; they are saved from now on).</summary>
    [Serializable]
    public class SettingsData
    {
        public bool simpleMode;
        public bool hapticsOn = true;
        /// <summary>Ferry wakes, currents and breeze push the kayak (off = only the trash moves).</summary>
        public bool wavesOn = true;
        /// <summary>0 = S, 1 = M, 2 = L.</summary>
        public int subtitleSize = 1;
        public float voiceVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
    }
}

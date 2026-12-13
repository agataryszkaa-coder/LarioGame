using System.Collections.Generic;
using CleanWaters.Level;
using CleanWaters.Meta;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// The one door to what the game remembers: coins, level progress, characters, seen trash.
    /// Holds a <see cref="SaveData"/>; <see cref="GameManager"/> loads it at start and writes it
    /// to disk whenever <see cref="Changed"/> fires. Nothing else touches the save file.
    /// </summary>
    public static class GameSession
    {
        public enum PurchaseResult
        {
            Done,
            NotEnoughCoins,
            AlreadyOwned,
            NotOwned,
            AtMaximum,
        }

        public enum Stat
        {
            Speed,
            Overview,
        }

        public static SaveData Data { get; private set; } = new SaveData();

        public static int Coins => Data.coins;

        /// <summary>Raised with the new total whenever coins change.</summary>
        public static event System.Action<int> CoinsChanged;

        /// <summary>Raised after anything in <see cref="Data"/> changes (the GameManager saves then).</summary>
        public static event System.Action Changed;

        /// <summary>Use loaded data (GameManager at start). Listeners are told everything changed.</summary>
        public static void Load(SaveData data)
        {
            Data = data ?? new SaveData();
            CoinsChanged?.Invoke(Coins);
            Changed?.Invoke();
        }

        /// <summary>Forget everything (new game, tests). Listeners stay subscribed.</summary>
        public static void ResetAll() => Load(new SaveData());

        // ------------------------------------------------------------------ coins

        public static void AddCoins(int amount)
        {
            if (amount == 0) return;
            Data.coins = Mathf.Max(0, Data.coins + amount);
            CoinsChanged?.Invoke(Coins);
            Changed?.Invoke();
        }

        /// <summary>Take coins if there are enough. Returns false (and takes nothing) otherwise.</summary>
        public static bool TrySpend(int amount)
        {
            if (amount < 0 || Data.coins < amount) return false;
            AddCoins(-amount);
            return true;
        }

        // ------------------------------------------------------------------ levels

        public static LevelProgress GetLevel(string levelId)
        {
            if (TryFindLevel(levelId, out var found)) return found;
            var created = new LevelProgress { id = levelId };
            Data.levels.Add(created);
            return created;
        }

        static bool TryFindLevel(string levelId, out LevelProgress progress)
        {
            foreach (var l in Data.levels)
                if (l.id == levelId) { progress = l; return true; }
            progress = null;
            return false;
        }

        public static bool IsFinished(string levelId) => TryFindLevel(levelId, out var p) && p.finished;

        public static bool HasTreasure(string levelId) => TryFindLevel(levelId, out var p) && p.treasureFound;

        /// <summary>Something in <see cref="Data"/> was changed directly (settings): save it.</summary>
        public static void NotifyChanged() => Changed?.Invoke();

        /// <summary>Forget all level results (finished, treasures, best scores, retry targets). Debug menu.</summary>
        public static void ResetLevels()
        {
            Data.levels.Clear();
            Changed?.Invoke();
        }

        /// <summary>Best outcome (Outcome as int), or -1 if never played. Reading never adds to the save.</summary>
        public static int BestOutcome(string levelId) => TryFindLevel(levelId, out var p) ? p.bestOutcome : -1;

        /// <summary>Levels open in order: the first always, each next one once the one before is finished.</summary>
        public static bool IsUnlocked(IReadOnlyList<string> levelIdsInOrder, int index)
        {
            if (index < 0 || index >= levelIdsInOrder.Count) return false;
            return index == 0 || IsFinished(levelIdsInOrder[index - 1]);
        }

        /// <summary>The current target for a level, or the given default (all items) the first time.</summary>
        public static int GetRetryTarget(string levelId, int defaultTarget) =>
            TryFindLevel(levelId, out var p) && p.retryTarget > 0 ? p.retryTarget : defaultTarget;

        public static void SetRetryTarget(string levelId, int target)
        {
            GetLevel(levelId).retryTarget = target;
            Changed?.Invoke();
        }

        public static void ResetRetryTarget(string levelId)
        {
            if (!TryFindLevel(levelId, out var p)) return;
            p.retryTarget = -1;
            Changed?.Invoke();
        }

        /// <summary>Remember a played level: finished + treasure when won, best score always.</summary>
        public static void RecordResult(string levelId, LevelResult result)
        {
            var p = GetLevel(levelId);
            if (result.Won)
            {
                p.finished = true;
                p.treasureFound = true; // the treasure rises after every won level
            }
            if ((int)result.Outcome > p.bestOutcome) p.bestOutcome = (int)result.Outcome;
            if (result.Collected >= p.bestCollected)
            {
                p.bestCollected = result.Collected;
                p.bestTotal = result.Total;
            }
            if (result.SummaryYears > p.bestYears)
            {
                p.bestYears = result.SummaryYears;
                p.bestYearsIsMinimum = result.SummaryYearsIsMinimum;
            }
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ trash & one-time things

        /// <summary>True the first time a trash type is collected (big card), false afterwards (short note).</summary>
        public static bool MarkTrashSeen(string trashId) => AddOnce(Data.seenTrash, trashId);

        /// <summary>True the first time a flag is set (e.g. Sebastian's first map line).</summary>
        public static bool MarkFlag(string flag) => AddOnce(Data.flags, flag);

        public static bool HasFlag(string flag) => Data.flags.Contains(flag);

        /// <summary>The flag a story scene (interlude, finale) sets once it has been watched.</summary>
        public static string SeenFlag(string sceneName) => "SEEN_" + sceneName;

        // ------------------------------------------------------------------ practice area (tutorial)

        public const int PracticeFirstItemCoins = 50;
        public const int PracticePaidItems = 5;

        public static int PracticeItemsPaid => Data.practiceItemsPaid;

        /// <summary>
        /// Coins for an item collected in the practice area (GDD "Coins and prices"):
        /// the very first item gives 50, the next 4 their normal value, after that nothing
        /// (so nobody can farm coins in the tutorial).
        /// </summary>
        public static int PracticeCoins(int alreadyPaid, int normalCoins)
        {
            if (alreadyPaid <= 0) return PracticeFirstItemCoins;
            return alreadyPaid < PracticePaidItems ? normalCoins : 0;
        }

        /// <summary>Pay for one practice item and remember it. Returns the coins given.</summary>
        public static int PayPracticeItem(int normalCoins)
        {
            int coins = PracticeCoins(Data.practiceItemsPaid, normalCoins);
            if (Data.practiceItemsPaid < PracticePaidItems) Data.practiceItemsPaid++;
            if (coins > 0) AddCoins(coins); // raises Changed
            else Changed?.Invoke();
            return coins;
        }

        static bool AddOnce(List<string> list, string value)
        {
            if (list.Contains(value)) return false;
            list.Add(value);
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ characters

        static CharacterProgress GetCharacter(string id)
        {
            foreach (var c in Data.characters)
                if (c.id == id) return c;
            var created = new CharacterProgress { id = id };
            Data.characters.Add(created);
            return created;
        }

        /// <summary>Free characters (price 0) are always owned.</summary>
        public static bool Owns(CharacterData character)
        {
            if (character == null) return false;
            if (character.price <= 0) return true;
            foreach (var c in Data.characters)
                if (c.id == character.id) return c.owned;
            return false;
        }

        public static PurchaseResult Buy(CharacterData character)
        {
            if (Owns(character)) return PurchaseResult.AlreadyOwned;
            if (!TrySpend(character.price)) return PurchaseResult.NotEnoughCoins;
            GetCharacter(character.id).owned = true;
            Changed?.Invoke();
            return PurchaseResult.Done;
        }

        /// <summary>The chosen character's ID, or "" for the default (first) one.</summary>
        public static string SelectedCharacterId => Data.selectedCharacter;

        public static bool Select(CharacterData character)
        {
            if (!Owns(character)) return false;
            if (Data.selectedCharacter == character.id) return true;
            Data.selectedCharacter = character.id;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Current bar value, 1..max: the character's starting value plus upgrades bought.</summary>
        public static int GetStat(CharacterData character, Stat stat)
        {
            int start = stat == Stat.Speed ? character.startSpeed : character.startOverview;
            int steps = 0;
            foreach (var c in Data.characters)
                if (c.id == character.id) steps = stat == Stat.Speed ? c.speedSteps : c.overviewSteps;
            return Mathf.Clamp(start + steps, 1, character.maxLevel);
        }

        public static PurchaseResult Upgrade(CharacterData character, Stat stat)
        {
            if (!Owns(character)) return PurchaseResult.NotOwned;
            if (GetStat(character, stat) >= character.maxLevel) return PurchaseResult.AtMaximum;
            if (!TrySpend(character.upgradeCost)) return PurchaseResult.NotEnoughCoins;
            var p = GetCharacter(character.id);
            if (stat == Stat.Speed) p.speedSteps++;
            else p.overviewSteps++;
            Changed?.Invoke();
            return PurchaseResult.Done;
        }

        // ------------------------------------------------------------------ language

        public static void SetLanguageCode(string code)
        {
            if (Data.language == code) return;
            Data.language = code;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            CoinsChanged = null;
            Changed = null;
            Data = new SaveData();
        }
    }
}

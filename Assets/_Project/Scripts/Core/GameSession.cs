using System.Collections.Generic;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// What the game remembers while it runs: coins, retry targets, trash types already seen.
    /// TEMPORARY home: Phase 5 moves this into the saved game (JSON on the headset).
    /// Keep all access going through here so that move is easy.
    /// </summary>
    public static class GameSession
    {
        static readonly Dictionary<string, int> retryTargets = new Dictionary<string, int>();
        static readonly HashSet<string> seenTrashTypes = new HashSet<string>();

        public static int Coins { get; private set; }

        /// <summary>Raised with the new total whenever coins change.</summary>
        public static event System.Action<int> CoinsChanged;

        public static void AddCoins(int amount)
        {
            if (amount == 0) return;
            Coins = Mathf.Max(0, Coins + amount);
            CoinsChanged?.Invoke(Coins);
        }

        /// <summary>The current target for a level, or the given default (all items) the first time.</summary>
        public static int GetRetryTarget(string levelId, int defaultTarget) =>
            retryTargets.TryGetValue(levelId, out int t) ? t : defaultTarget;

        public static void SetRetryTarget(string levelId, int target) => retryTargets[levelId] = target;

        public static void ResetRetryTarget(string levelId) => retryTargets.Remove(levelId);

        /// <summary>True the first time a trash type is collected (big card), false afterwards (short note).</summary>
        public static bool MarkTrashSeen(string trashId) => seenTrashTypes.Add(trashId);

        /// <summary>Forget coins, targets and seen trash (new game, tests). Listeners stay subscribed.</summary>
        public static void ResetAll()
        {
            Coins = 0;
            retryTargets.Clear();
            seenTrashTypes.Clear();
            CoinsChanged?.Invoke(Coins);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            CoinsChanged = null;
            ResetAll();
        }
    }
}

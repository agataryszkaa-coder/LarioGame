using System.Collections.Generic;
using CleanWaters.Core;
using CleanWaters.Level;

namespace CleanWaters.World
{
    /// <summary>
    /// How clean the lake is (GDD "The world brightens cumulatively").
    /// One number per area: its best outcome so far (Polluted → Partial → Clean; never played = Polluted).
    /// The whole lake = the areas added up, 0..1. It comes from the save, so it adds up across levels
    /// and never goes back (a worse replay keeps the best result).
    /// </summary>
    public static class EnvironmentState
    {
        /// <summary>The best result in one area so far.</summary>
        public static Outcome AreaState(string levelId)
        {
            int best = GameSession.BestOutcome(levelId);
            return best < 0 ? Outcome.Polluted : (Outcome)best;
        }

        /// <summary>0 = every area polluted, 1 = every area clean. Partial counts half.</summary>
        public static float LakeProgress(IReadOnlyList<string> levelIds)
        {
            if (levelIds == null || levelIds.Count == 0) return 0f;
            int sum = 0;
            foreach (var id in levelIds) sum += (int)AreaState(id);
            return sum / (2f * levelIds.Count);
        }

        /// <summary>The whole lake, using the levels in GameConfig.</summary>
        public static float LakeProgress()
        {
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            return config != null ? LakeProgress(config.LevelIds()) : 0f;
        }
    }
}

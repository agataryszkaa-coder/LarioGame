namespace CleanWaters.Level
{
    public enum Outcome
    {
        Polluted,
        Partial,
        Clean,
    }

    /// <summary>Everything the recap and the save need about one finished attempt.</summary>
    public readonly struct LevelResult
    {
        public readonly int Collected;
        public readonly int Total;
        public readonly int Target;
        public readonly int FirstTryCorrect;
        public readonly float CollectScore;
        public readonly float SortScore;
        public readonly Outcome Outcome;
        public readonly int CoinsEarned;
        public readonly int SummaryYears;      // 0 = nothing to show
        public readonly bool SummaryYearsIsMinimum;

        public bool Won => Outcome != Outcome.Polluted;

        public LevelResult(int collected, int total, int target, int firstTryCorrect, float collectScore, float sortScore,
            Outcome outcome, int coinsEarned, int summaryYears, bool summaryYearsIsMinimum)
        {
            Collected = collected;
            Total = total;
            Target = target;
            FirstTryCorrect = firstTryCorrect;
            CollectScore = collectScore;
            SortScore = sortScore;
            Outcome = outcome;
            CoinsEarned = coinsEarned;
            SummaryYears = summaryYears;
            SummaryYearsIsMinimum = summaryYearsIsMinimum;
        }
    }

    /// <summary>
    /// The level result rules (team decision, PLAN Part E). Plain C#, no Unity parts, easy to test.
    ///
    ///   collect score = collected ÷ target          (capped at 1)
    ///   sort score    = first-try correct ÷ collected
    ///   Clean    = both ≥ 80 %
    ///   Polluted = either &lt; 50 %
    ///   Partial  = anything in between
    ///   Won      = Clean or Partial
    ///
    /// The target is all items on the first try and drops by one per failed try, never below half.
    /// </summary>
    public static class OutcomeCalculator
    {
        public const float CleanThreshold = 0.8f;
        public const float PollutedThreshold = 0.5f;

        public static Outcome Evaluate(int collected, int target, int firstTryCorrect)
        {
            float collectScore = CollectScore(collected, target);
            float sortScore = SortScore(collected, firstTryCorrect);

            if (collectScore < PollutedThreshold || sortScore < PollutedThreshold)
                return Outcome.Polluted;
            if (collectScore >= CleanThreshold && sortScore >= CleanThreshold)
                return Outcome.Clean;
            return Outcome.Partial;
        }

        public static float CollectScore(int collected, int target)
        {
            if (target <= 0) return 1f;
            return System.Math.Min(1f, collected / (float)target);
        }

        public static float SortScore(int collected, int firstTryCorrect)
        {
            if (collected <= 0) return 0f;
            return System.Math.Min(1f, firstTryCorrect / (float)collected);
        }

        /// <summary>Smallest target allowed for a level: half the items, rounded up.</summary>
        public static int MinimumTarget(int total) => (total + 1) / 2;

        /// <summary>The target after one more failed try.</summary>
        public static int LowerTarget(int currentTarget, int total) =>
            System.Math.Max(MinimumTarget(total), currentTarget - 1);
    }
}

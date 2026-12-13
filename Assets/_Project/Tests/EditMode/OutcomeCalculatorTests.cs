using CleanWaters.Level;
using NUnit.Framework;

namespace CleanWaters.Tests
{
    public class OutcomeCalculatorTests
    {
        [TestCase(10, 10, 10, Outcome.Clean)]   // perfect
        [TestCase(8, 10, 7, Outcome.Clean)]     // 80 % collected, 7/8 = 87.5 % sorted
        [TestCase(8, 10, 6, Outcome.Partial)]   // 6/8 = 75 % sorted
        [TestCase(7, 10, 7, Outcome.Partial)]   // 70 % collected
        [TestCase(5, 10, 5, Outcome.Partial)]   // exactly 50 % both
        [TestCase(4, 10, 4, Outcome.Polluted)]  // 40 % collected
        [TestCase(10, 10, 4, Outcome.Polluted)] // 40 % sorted right first time
        [TestCase(0, 10, 0, Outcome.Polluted)]  // nothing collected
        public void FirstTry_UsesGddThresholds(int collected, int target, int firstTry, Outcome expected)
        {
            Assert.AreEqual(expected, OutcomeCalculator.Evaluate(collected, target, firstTry));
        }

        [Test]
        public void LowerTarget_MakesTheSameCollectionScoreHigher()
        {
            // 4 of 10 fails on the first try (target 10)...
            Assert.AreEqual(Outcome.Polluted, OutcomeCalculator.Evaluate(4, 10, 4));
            // ...but with a target of 7 (after 3 failed tries) 4/7 = 57 % is Partial = won.
            Assert.AreEqual(Outcome.Partial, OutcomeCalculator.Evaluate(4, 7, 4));
        }

        [Test]
        public void CollectingMoreThanTarget_IsCapped()
        {
            Assert.AreEqual(1f, OutcomeCalculator.CollectScore(10, 8));
            Assert.AreEqual(Outcome.Clean, OutcomeCalculator.Evaluate(10, 8, 9));
        }

        [TestCase(10, 5)]
        [TestCase(11, 6)]
        [TestCase(1, 1)]
        public void MinimumTarget_IsHalfRoundedUp(int total, int expected)
        {
            Assert.AreEqual(expected, OutcomeCalculator.MinimumTarget(total));
        }

        [Test]
        public void LowerTarget_DropsByOne_NeverBelowHalf()
        {
            int t = 10;
            int[] expected = { 9, 8, 7, 6, 5, 5, 5 };
            foreach (int e in expected)
            {
                t = OutcomeCalculator.LowerTarget(t, 10);
                Assert.AreEqual(e, t);
            }
        }

        [Test]
        public void Won_IsCleanOrPartial()
        {
            Assert.IsTrue(Make(Outcome.Clean).Won);
            Assert.IsTrue(Make(Outcome.Partial).Won);
            Assert.IsFalse(Make(Outcome.Polluted).Won);
        }

        static LevelResult Make(Outcome o) => new LevelResult(0, 0, 0, 0, 0f, 0f, o, 0, 0, false);
    }
}

using CleanWaters.Dialogue;
using CleanWaters.Level;
using TMPro;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// End-of-level board (GDD "Recap scene" + "Summary board"): how the lake looks now,
    /// trash collected, sorting right first time, coins earned, and ONE big years number
    /// (the longest break-down time among the items collected, never a sum).
    /// Two big buttons: try again / continue (or map after a fail).
    /// </summary>
    public class RecapBoard : MonoBehaviour
    {
        [SerializeField] GameObject board;
        [SerializeField] TMP_Text outcomeText;
        [SerializeField] TMP_Text collectedText;
        [SerializeField] TMP_Text sortedText;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] TMP_Text yearsText;
        [SerializeField] WorldButton retryButton;
        [SerializeField] WorldButton continueButton;
        [SerializeField] LocalizedText continueLabel;

        public WorldButton RetryButton => retryButton;
        public WorldButton ContinueButton => continueButton;
        public bool IsShowing => board.activeSelf;
        public string OutcomeText => outcomeText.text;
        public string YearsText => yearsText.text;

        void Awake() => board.SetActive(false);

        public void Hide() => board.SetActive(false);

        public void Show(LevelResult result)
        {
            outcomeText.text = Localization.Get(OutcomeLineId(result.Outcome));
            collectedText.text = Format("UI_RECAP_COLLECTED", result.Collected, result.Total);
            sortedText.text = Format("UI_RECAP_SORTED", Mathf.RoundToInt(result.SortScore * 100f));
            coinsText.text = Format("UI_RECAP_COINS", result.CoinsEarned);

            yearsText.gameObject.SetActive(result.SummaryYears > 0);
            if (result.SummaryYears > 0)
                yearsText.text = Format("SEB_SUMMARY_01", FormatYears(result.SummaryYears, result.SummaryYearsIsMinimum));

            // Won: continue to the next level. Not won: back to the map (retry is always there).
            continueLabel.LineId = result.Won ? "UI_CONTINUE" : "UI_MAP";
            board.SetActive(true);
        }

        public static string OutcomeLineId(Outcome outcome) => outcome switch
        {
            Outcome.Clean => "UI_OUTCOME_CLEAN",
            Outcome.Partial => "UI_OUTCOME_PARTIAL",
            _ => "UI_OUTCOME_POLLUTED",
        };

        /// <summary>450 → "450", 1000 + minimum → "1.000+" (IT) / "1,000+" (EN).</summary>
        public static string FormatYears(int years, bool isMinimum)
        {
            string sep = Localization.IsItalian ? "." : ",";
            string number = years >= 1000 ? $"{years / 1000}{sep}{years % 1000:000}" : years.ToString();
            return isMinimum ? number + "+" : number;
        }

        static string Format(string id, params object[] args)
        {
            string text = Localization.Get(id);
            try { return string.Format(text, args); }
            catch (System.FormatException) { return text; }
        }
    }
}

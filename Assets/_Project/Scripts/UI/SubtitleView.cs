using TMPro;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// Subtitle panel on the kayak (World Space, never glued to the face).
    /// Speaker name in colour, at most two lines (GDD "Audio and narration").
    /// </summary>
    public class SubtitleView : MonoBehaviour
    {
        [Tooltip("The whole panel (background + text). Hidden when nobody speaks.")]
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text label;
        [SerializeField, Min(1)] int maxLines = 2;

        public bool IsShowing => panel != null && panel.activeSelf;
        public string CurrentText => label != null ? label.text : string.Empty;

        void Awake()
        {
            label.maxVisibleLines = maxLines;
            label.overflowMode = TextOverflowModes.Ellipsis;
            Hide();
        }

        /// <summary>Show a line. speakerName may be empty (narrator: no name).</summary>
        public void Show(string speakerName, Color speakerColor, string text)
        {
            label.text = string.IsNullOrEmpty(speakerName)
                ? text
                : $"<b><color=#{ColorUtility.ToHtmlStringRGB(speakerColor)}>{speakerName}:</color></b> {text}";
            panel.SetActive(true);
        }

        public void Hide() => panel.SetActive(false);
    }
}

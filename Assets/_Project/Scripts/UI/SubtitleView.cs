using CleanWaters.Core;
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
        [Tooltip("Text size for the S / M / L setting, as a factor of the size set in the inspector.")]
        [SerializeField] float[] sizeFactors = { 0.8f, 1f, 1.25f };
        [Tooltip("The panel grows with the text (optional).")]
        [SerializeField] RectTransform panelRect;

        [Header("Name tag (optional)")]
        [Tooltip("A separate tag above the panel that shows the speaker's name. Hidden when the narrator speaks. Empty = the name is written in front of the line instead.")]
        [SerializeField] GameObject nameTag;
        [Tooltip("The text inside the name tag.")]
        [SerializeField] TMP_Text nameLabel;

        float baseFontSize;
        Vector2 basePanelSize;

        public float FontSize => label != null ? label.fontSize : 0f;

        public bool IsShowing => panel != null && panel.activeSelf;
        public string CurrentText => label != null ? label.text : string.Empty;

        void Awake()
        {
            label.maxVisibleLines = maxLines;
            label.overflowMode = TextOverflowModes.Ellipsis;
            baseFontSize = label.fontSize;
            if (panelRect != null) basePanelSize = panelRect.sizeDelta;
            ApplySize();
            Hide();
        }

        void OnEnable() => GameSession.Changed += ApplySize;

        void OnDisable() => GameSession.Changed -= ApplySize;

        /// <summary>Subtitle size S / M / L from the settings (GDD "Reading").</summary>
        public void ApplySize()
        {
            if (label == null || baseFontSize <= 0f) return;
            float k = sizeFactors[Mathf.Clamp(GameSettings.SubtitleSize, 0, sizeFactors.Length - 1)];
            label.fontSize = baseFontSize * k;
            if (panelRect != null) panelRect.sizeDelta = new Vector2(basePanelSize.x, basePanelSize.y * k);
        }

        /// <summary>Show a line. speakerName may be empty (narrator: no name).</summary>
        public void Show(string speakerName, Color speakerColor, string text)
        {
            if (nameLabel != null)
            {
                bool hasName = !string.IsNullOrEmpty(speakerName);
                nameLabel.text = hasName ? speakerName : string.Empty;
                if (nameTag != null) nameTag.SetActive(hasName);
                label.text = text;
                panel.SetActive(true);
                return;
            }

            label.text = string.IsNullOrEmpty(speakerName)
                ? text
                : $"<b><color=#{ColorUtility.ToHtmlStringRGB(speakerColor)}>{speakerName}:</color></b> {text}";
            panel.SetActive(true);
        }

        public void Hide() => panel.SetActive(false);
    }
}

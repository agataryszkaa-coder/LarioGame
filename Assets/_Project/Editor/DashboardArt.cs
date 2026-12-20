using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// The pictures for the kayak dashboard. Fill the slots, then run Clean Waters → Kayak → Build Dashboard.
    /// Empty slots keep what is there now. PNGs must be imported as Texture Type "Sprite (2D and UI)".
    /// </summary>
    [CreateAssetMenu(fileName = "Dashboard Art", menuName = "Clean Waters/Dashboard Art")]
    public class DashboardArt : ScriptableObject
    {
        [Header("Main panel")]
        [Tooltip("The long white-edged panel behind the map button, mini-map and character button.")]
        public Sprite panel;
        [Tooltip("Round frame around the mini-map.")]
        public Sprite minimapFrame;

        [Header("Buttons on the panel")]
        [Tooltip("Left: the island picture that opens the main lake map.")]
        public Sprite lakeMapButton;
        [Tooltip("Right: the character picture that opens the characters screen.")]
        public Sprite charactersButton;
        [Tooltip("Finish button (beside the dashboard, not on it).")]
        public Sprite finishButton;
        [Tooltip("Settings button (under the panel).")]
        public Sprite settingsButton;

        [Header("Hover pictures (shown while pointing at the button; same size as the normal one)")]
        public Sprite lakeMapButtonHover;
        public Sprite charactersButtonHover;
        public Sprite finishButtonHover;
        public Sprite settingsButtonHover;

        [Header("Trash counter (top left)")]
        [Tooltip("Whole badge picture, icon included; the number is written on it.")]
        public Sprite counterBadge;

        [Header("Coins (top right)")]
        [Tooltip("Whole badge picture, icon included; the number is written on it.")]
        public Sprite coinsBadge;

        [Header("Timer (top middle)")]
        public Sprite timeBarBack;
        public Sprite timeBarFill;
    }
}

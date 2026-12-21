using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// One playable character (GDD "Characters screen"): Rune (free), Bob (nutria), Ada (grey heron).
    /// Speed = how hard one stroke pushes. Overview = how high the mini-map camera sits.
    /// </summary>
    [CreateAssetMenu(fileName = "Character_", menuName = "Clean Waters/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Tooltip("Stable ID for saves, e.g. RUNE.")]
        public string id;
        [Tooltip("Line ID of the name (Dialogue.csv).")]
        public string nameLineId;
        [Tooltip("Line ID of the short 'who' text under the name.")]
        public string kindLineId;

        [Header("Shop")]
        [Tooltip("0 = free and owned from the start.")]
        [Min(0)] public int price;
        [Min(0)] public int upgradeCost = 100;

        [Header("Bars (out of maxLevel)")]
        [Min(1)] public int startSpeed = 1;
        [Min(1)] public int startOverview = 2;
        [Min(1)] public int maxLevel = 6;

        [Header("Look")]
        [Tooltip("Model that turns slowly on the characters screen (E replaces the greybox).")]
        public GameObject previewModel;
        [Tooltip("Size of the turning model compared to the others (1 = full height, 0.75 = a quarter smaller).")]
        [Min(0.1f)] public float previewScale = 1f;
        public Color color = Color.white;

        [Header("Card on the characters screen")]
        [Tooltip("The whole card picture (frame, name tag, portrait, empty description box). Empty = the old coloured tile.")]
        public Sprite cardImage;
        [Tooltip("Same card while a hand points at it (same size as Card Image).")]
        public Sprite cardHoverImage;
        [Tooltip("Line ID of the short description written on the card (Dialogue.csv).")]
        public string descriptionLineId;
    }
}

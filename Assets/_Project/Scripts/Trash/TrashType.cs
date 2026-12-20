using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>The four sorting stations in Lecco (GDD "Sorting station").</summary>
    public enum BinType
    {
        Multileggero,     // purple/grey bag: plastic packaging, Tetrapak, cans
        Vetro,            // blue bin: clean glass bottles and jars
        Indifferenziato,  // red bag: what can't be recycled
        RAEE,             // crate: electronics, to the collection centre
    }

    /// <summary>
    /// One data file per kind of trash (GDD "Trash catalogue").
    /// New trash = new asset, no new code. P can change coins/texts without touching scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "Trash_", menuName = "Clean Waters/Trash Type")]
    public class TrashType : ScriptableObject
    {
        [Tooltip("Short stable ID used in code, saves and the CSV, e.g. PLASTIC_BOTTLE.")]
        public string id;

        [Header("Names")]
        public string nameIt;
        public string nameEn;

        [Header("Sorting")]
        public BinType bin;

        [Header("Card (read aloud)")]
        [Tooltip("Line ID in the dialogue CSV for the card text (Phase 3). Fallback texts below are used until then.")]
        public string cardLineId;
        [TextArea] public string cardTextIt;
        [TextArea] public string cardTextEn;
        [Tooltip("Picture of the item shown on its card (a PNG set to Texture Type: Sprite (2D and UI)).")]
        public Sprite cardImage;

        [Header("Rewards and summary")]
        [Min(0)] public int coins = 10;

        [Tooltip("Break-down time for the summary board. Untick for RAEE (no reliable figure).")]
        public bool countsForSummary = true;
        [Min(0)] public int yearsForSummary;
        [Tooltip("Shown as '1,000+' on the board when ticked.")]
        public bool yearsIsMinimum;

        [Header("Behaviour")]
        [Tooltip("Glass sinks slowly in Como (Phase 8).")]
        public bool sinks;

        [Tooltip("The 3D prefab for this trash (must have a TrashItem).")]
        public GameObject prefab;

        public string GetName(bool italian) => italian ? nameIt : nameEn;
        public string GetCardText(bool italian) => italian ? cardTextIt : cardTextEn;
    }
}

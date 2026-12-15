using UnityEngine;

namespace CleanWaters.Level
{
    /// <summary>
    /// One level's numbers and line IDs (GDD "How every level runs" + the level pages).
    /// The trash itself is placed in the level scene by P; the level counts what it finds.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_", menuName = "Clean Waters/Level Data")]
    public class LevelData : ScriptableObject
    {
        [Tooltip("Stable ID for saves, e.g. LECCO.")]
        public string id;
        public string nameIt;
        public string nameEn;
        [Min(1)] public int day = 1;
        [Tooltip("Scene to load from the lake map. Must be in Build Settings.")]
        public string sceneName;

        [Header("Lake map preview card")]
        [Tooltip("Story line read when the level is pointed at on the map (MAP_Lx_STORY).")]
        public string previewLineId;
        [Tooltip("Items shown on the preview card (the level itself counts what it finds).")]
        [Min(0)] public int previewTrashCount;

        [Header("Rank earned (IT / EN)")]
        public string rankIt;
        public string rankEn;

        [Header("Timer")]
        [Tooltip("Seconds. Lecco 300, Varenna 285, Como 270, Colico 255.")]
        [Min(10f)] public float timeLimit = 300f;
        [Tooltip("Small bonus for collecting everything before time runs out: coins per 30 s left.")]
        [Min(0)] public int timeBonusCoinsPer30s = 2;

        [Header("Sebastian (line IDs from Dialogue.csv)")]
        public string[] startLines;
        public string midLine;
        public string oneMinuteLine;
        public string[] treasureLines;
        [Tooltip("Said after the Lario moment that follows the treasure.")]
        public string larioLine;
        public string[] successLines;
        public string failHintLine;

        [Header("Lario moment after the treasure (Phase 7 makes the full effect)")]
        [Range(0f, 1f)] public float larioHapticStrength = 0.25f;
        [Min(0f)] public float larioSeconds = 2f;
        [Header("Music (Phase 10)")]
        [Tooltip("Soft acoustic loop for this level, brighter each day (GDD). Empty = no music.")]
        public AudioClip music;

        [Header("Story scene after a win (Phase 9)")]
        [Tooltip("Played when 'Continue' is pressed after a won level, before the lake map (Como: the night interlude; Colico: the feast).")]
        public string afterWinScene;
        [Tooltip("Only the first time (the interlude). Off = after every win (the feast).")]
        public bool afterWinOnce;

        [Tooltip("A second line after the Lario line (Como: 'Did I say something?'). Empty = none.")]
        public string larioFollowUpLine;
        [Tooltip("The vibration passes from the left controller to the right (Como: a slow wave rolling across).")]
        public bool larioSweep;

        public string GetName(bool italian) => italian ? nameIt : nameEn;
    }
}

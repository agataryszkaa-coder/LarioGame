using CleanWaters.Dialogue;
using CleanWaters.Level;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// The list of everything in the game: levels in order, characters, the dialogue database,
    /// and how character bars turn into numbers. Lives in a Resources folder so the
    /// <see cref="Core.GameManager"/> can find it from any scene.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Clean Waters/Game Config")]
    public class GameConfig : ScriptableObject
    {
        public const string ResourcePath = "GameConfig";

        [Tooltip("In play order: Lecco, Varenna, Como, Colico.")]
        public LevelData[] levels;
        [Tooltip("The first one is the free starting character.")]
        public CharacterData[] characters;
        public DialogueDatabase dialogue;

        [Header("Speed bar → push strength and top speed (KayakMover.SpeedMultiplier)")]
        [Tooltip("Multiplier at bar 1. Rune can finish every level with this.")]
        [Min(0.1f)] public float speedAtLevel1 = 1f;
        [Tooltip("Added per bar step. Keep it small: the top speed grows too (comfort).")]
        [Min(0f)] public float speedPerStep = 0.06f;

        [Header("Overview bar → mini-map radius, m")]
        [Min(5f)] public float minimapRadiusAtLevel1 = 12f;
        [Min(0f)] public float minimapRadiusPerStep = 7f;

        public float SpeedMultiplier(int level) => speedAtLevel1 + speedPerStep * (Mathf.Max(1, level) - 1);

        public float MinimapRadius(int level) => minimapRadiusAtLevel1 + minimapRadiusPerStep * (Mathf.Max(1, level) - 1);

        public CharacterData DefaultCharacter => characters != null && characters.Length > 0 ? characters[0] : null;

        public CharacterData FindCharacter(string id)
        {
            if (characters == null) return null;
            foreach (var c in characters)
                if (c != null && c.id == id) return c;
            return null;
        }

        public int IndexOfLevel(string id)
        {
            if (levels == null) return -1;
            for (int i = 0; i < levels.Length; i++)
                if (levels[i] != null && levels[i].id == id) return i;
            return -1;
        }

        public string[] LevelIds()
        {
            var ids = new string[levels?.Length ?? 0];
            for (int i = 0; i < ids.Length; i++) ids[i] = levels[i] != null ? levels[i].id : "";
            return ids;
        }
    }
}

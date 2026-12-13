using CleanWaters.Core;
using CleanWaters.Kayak;
using CleanWaters.Level;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// Turns the chosen character's bars into numbers on the kayak:
    /// Speed → <see cref="KayakMover.SpeedMultiplier"/>, Overview → mini-map radius.
    /// Updates at once when the player buys, chooses or upgrades.
    /// </summary>
    public class CharacterApplier : MonoBehaviour
    {
        [SerializeField] KayakMover kayak;
        [SerializeField] MinimapCamera minimap;

        public CharacterData Applied { get; private set; }

        void OnEnable() => GameSession.Changed += Apply;
        void OnDisable() => GameSession.Changed -= Apply;
        void Start() => Apply();

        public void Apply()
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.Config == null) return;
            var character = manager.SelectedCharacter;
            if (character == null) return;

            Applied = character;
            var config = manager.Config;
            if (kayak != null)
                kayak.SpeedMultiplier = config.SpeedMultiplier(GameSession.GetStat(character, GameSession.Stat.Speed));
            if (minimap != null)
                minimap.ViewRadius = config.MinimapRadius(GameSession.GetStat(character, GameSession.Stat.Overview));
        }
    }
}

using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>
    /// Gives the coins for each collected item (GDD "Coins and prices": coins only come from trash).
    /// Listens to <see cref="TrashEvents"/>; the picker and cargo know nothing about coins.
    /// </summary>
    public class TrashRewards : MonoBehaviour
    {
        [Tooltip("Off = items give no coins (tutorial practice after the first items, Phase 6).")]
        [SerializeField] bool giveCoins = true;

        public bool GiveCoins
        {
            get => giveCoins;
            set => giveCoins = value;
        }

        void OnEnable() => TrashEvents.OnTrashCollected += OnCollected;
        void OnDisable() => TrashEvents.OnTrashCollected -= OnCollected;

        void OnCollected(TrashItem item)
        {
            if (giveCoins && item.Type != null)
                GameSession.AddCoins(item.Type.coins);
        }
    }
}

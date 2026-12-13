using CleanWaters.Trash;
using TMPro;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// Temporary debug text "5 / 10" (PLAN Phase 2 check). Replaced by the real HUD in Phase 4.
    /// Only listens to <see cref="TrashEvents"/>: it does not know who picked the item.
    /// </summary>
    public class TrashCounterDebug : MonoBehaviour
    {
        [SerializeField] TMP_Text label;

        int collected;
        int total;

        void OnEnable() => TrashEvents.OnTrashCollected += OnCollected;
        void OnDisable() => TrashEvents.OnTrashCollected -= OnCollected;

        void Start()
        {
            // Everything floating when the scene starts is the level total.
            total = TrashItem.Floating.Count;
            Refresh();
        }

        void OnCollected(TrashItem item)
        {
            collected++;
            Refresh();
        }

        void Refresh() => label.SetText("{0} / {1}", collected, total);
    }
}

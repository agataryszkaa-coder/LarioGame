using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Sebastian's line for the first item of one bin ever collected
    /// (GDD Varenna: "An old phone! This doesn't go in any bag: it goes to the collection centre").
    /// Said once per game (saved flag).
    /// </summary>
    public class FirstItemLine : MonoBehaviour
    {
        [SerializeField] BinType bin = BinType.RAEE;
        [SerializeField] string lineId = "SEB_L2_RAEE_01";
        [SerializeField] string flag = "FIRST_RAEE_SAID";

        void OnEnable() => TrashEvents.OnTrashCollected += OnCollected;

        void OnDisable() => TrashEvents.OnTrashCollected -= OnCollected;

        void OnCollected(TrashItem item)
        {
            if (item.Type == null || item.Type.bin != bin) return;
            if (GameSession.MarkFlag(flag)) Narrator.Instance?.Say(lineId);
        }
    }
}

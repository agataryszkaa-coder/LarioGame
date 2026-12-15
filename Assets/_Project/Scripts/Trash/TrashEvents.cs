using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>
    /// Game-wide trash events. The picker and the cargo only raise them; the counter, coins,
    /// cards and Sebastian listen. Nobody has to know about anybody else.
    /// </summary>
    public static class TrashEvents
    {
        /// <summary>An item has landed in the kayak.</summary>
        public static event System.Action<TrashItem> OnTrashCollected;

        public static void RaiseCollected(TrashItem item) => OnTrashCollected?.Invoke(item);

        // Static events survive between Play sessions when "Enter Play Mode Options" skip
        // the domain reload. Clear them at start so old listeners never fire.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => OnTrashCollected = null;
    }
}

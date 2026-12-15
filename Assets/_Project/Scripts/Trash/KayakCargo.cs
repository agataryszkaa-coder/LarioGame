using System.Collections.Generic;
using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>
    /// The back of the kayak: a set of slots where pulled-in trash lands, and the list of
    /// everything collected (needed later at the sorting dock).
    /// </summary>
    public class KayakCargo : MonoBehaviour
    {
        [Tooltip("Spots in the back of the kayak, children of the kayak. Filled in order.")]
        [SerializeField] Transform[] slots;

        [Tooltip("When all slots are used, extra items stack this far above the last one, m.")]
        [SerializeField] float overflowStackHeight = 0.12f;

        readonly List<TrashItem> items = new List<TrashItem>();
        int reservedSlots;
        Transform overflowParent;
        readonly List<Transform> overflowStacks = new List<Transform>();

        public IReadOnlyList<TrashItem> Items => items;
        public int Count => items.Count;
        public int SlotCount => slots.Length;

        /// <summary>Raised when an item has landed in the kayak (instance version of TrashEvents).</summary>
        public event System.Action<TrashItem> ItemAdded;

        /// <summary>Send an item flying into the next free slot. Returns false if it cannot be picked.</summary>
        public bool TryCollect(TrashItem item)
        {
            if (item == null || !item.CanBePicked)
                return false;

            item.FlyTo(NextSlot(), OnItemLanded);
            return true;
        }

        /// <summary>Remove an item (sorting dock takes it out). The slot is not reused this level.</summary>
        public bool Remove(TrashItem item) => items.Remove(item);

        /// <summary>
        /// Throw away everything stored and start again from the first slot
        /// (practice area: the back of the kayak never fills up). Call when nothing is flying in.
        /// </summary>
        public void Clear()
        {
            foreach (var item in items)
                if (item != null) Destroy(item.gameObject);
            items.Clear();
            foreach (var stack in overflowStacks)
                if (stack != null) Destroy(stack.gameObject);
            overflowStacks.Clear();
            reservedSlots = 0;
        }

        Transform NextSlot()
        {
            if (reservedSlots < slots.Length)
                return slots[reservedSlots++];

            // More items than slots: stack on top of the last slot.
            if (overflowParent == null)
                overflowParent = slots.Length > 0 ? slots[slots.Length - 1] : transform;
            var stack = new GameObject($"Overflow {reservedSlots}").transform;
            stack.SetParent(overflowParent, false);
            stack.localPosition = Vector3.up * overflowStackHeight * (reservedSlots - slots.Length + 1);
            overflowStacks.Add(stack);
            reservedSlots++;
            return stack;
        }

        void OnItemLanded(TrashItem item)
        {
            items.Add(item);
            ItemAdded?.Invoke(item);
            TrashEvents.RaiseCollected(item);
        }
    }
}

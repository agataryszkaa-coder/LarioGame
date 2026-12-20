using System.Collections.Generic;
using CleanWaters.Dialogue;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Sorting
{
    /// <summary>
    /// The floating sorting dock (GDD "Sorting station"). Takes the items out of the kayak one by one,
    /// puts the current one on the table in front of the player, and checks the bin it goes into.
    ///  - Right bin: happy sound, lid flaps, next item.
    ///  - Wrong bin: the item floats back, Sebastian gives a one-line hint, the player tries again.
    ///    After 2 wrong tries the right bin glows. Nothing is ever lost or punished.
    /// Only the first try counts for the sorting score (team decision).
    /// </summary>
    public class SortingStation : MonoBehaviour
    {
        [SerializeField] SortingBin[] bins;

        [Tooltip("Where the kayak waits while sorting (the fade moves it here).")]
        [SerializeField] Transform berth;
        [Tooltip("Where the current item waits to be grabbed, in front of the player.")]
        [SerializeField] Transform table;
        [Tooltip("Size of items on the table, relative to their floating size (bigger = easier to see and grab).")]
        [SerializeField, Min(0.1f)] float tableScale = 1.6f;
        [Tooltip("Longest side of an item on the table, m. Every item is shown at this size, however big it floats " +
                 "in the water. 0 = use Table Scale (relative to its water size) instead.")]
        [SerializeField, Min(0f)] float tableItemSize = 0.5f;
        [Tooltip("On: the Table is put in front of the Berth when sorting starts, so you only need to move/turn the Berth " +
                 "(the kayak's spot and facing). Offset = right, up, forward from the Berth, m.")]
        [SerializeField] bool tableFollowsBerth = true;
        [SerializeField] Vector3 tableOffset = new Vector3(0f, 0.62f, 0.45f);
        [Tooltip("An item let go within this distance of a bin's opening counts as dropped in it, m.")]
        [SerializeField, Min(0.05f)] float dropRadius = 0.35f;
        [SerializeField, Min(1)] int wrongTriesBeforeGlow = 2;

        [Header("Hints (line IDs)")]
        [Tooltip("Item-specific hint: prefix + trash id, e.g. SEB_SORT_WRONG_CERAMIC_MUG.")]
        [SerializeField] string hintPrefix = "SEB_SORT_WRONG_";
        [SerializeField] string genericHint = "SEB_SORT_WRONG_GENERIC";

        readonly Queue<TrashItem> waiting = new Queue<TrashItem>();
        KayakCargo cargo;
        int wrongTriesThisItem;

        public Transform Berth { get { EnsureSpots(); return berth; } }

        /// <summary>
        /// If the Berth or Table link was lost (e.g. cleared in a scene), make them here instead of
        /// failing: Berth at the Sorting Dock's own position and facing, Table in front of the Berth.
        /// </summary>
        void EnsureSpots()
        {
            if (berth == null)
            {
                Debug.LogWarning($"[{name}] No Berth set: using a spot in front of the dock. Set Sorting Station → Berth.", this);
                berth = new GameObject("Berth (auto)").transform;
                berth.SetParent(transform, false);
            }
            if (table == null)
            {
                table = new GameObject("Table (auto)").transform;
                table.SetParent(transform, false);
                table.localPosition = tableOffset;
            }
        }
        public IReadOnlyList<SortingBin> Bins => bins;
        public TrashItem Current { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsFinished { get; private set; }
        public int SortedCount { get; private set; }
        public int FirstTryCorrect { get; private set; }

        /// <summary>An item can be put in a bin right now (on the table or in a hand).</summary>
        public bool CanDrop => Current != null &&
                               (Current.CurrentState == TrashItem.State.Presented || Current.CurrentState == TrashItem.State.Held);

        public event System.Action<TrashItem, bool> ItemSorted;   // item, right on the first try?
        public event System.Action<TrashItem, SortingBin> WrongTry;
        public event System.Action Finished;

        /// <summary>Start sorting everything in the kayak.</summary>
        public void Begin(KayakCargo kayakCargo)
        {
            cargo = kayakCargo;
            EnsureSpots();
            ShowTableSpot();
            if (tableFollowsBerth && table != null && berth != null)
            {
                var yaw = Quaternion.Euler(0f, berth.eulerAngles.y, 0f);
                table.SetPositionAndRotation(berth.position + yaw * tableOffset, yaw);
            }
            waiting.Clear();
            foreach (var item in cargo.Items) waiting.Enqueue(item);
            SortedCount = 0;
            FirstTryCorrect = 0;
            IsFinished = false;
            IsRunning = true;
            PresentNext();
        }

        /// <summary>A hand grabbed the item on the table.</summary>
        public bool Grab(Transform hand)
        {
            if (Current == null || Current.CurrentState != TrashItem.State.Presented) return false;
            Current.Hold(hand);
            return true;
        }

        /// <summary>The hand let go: into the nearest bin if close enough, otherwise back to the table.</summary>
        public void Release()
        {
            if (Current == null || Current.CurrentState != TrashItem.State.Held) return;
            var bin = NearestBin(Current.transform.position);
            if (bin != null) DropCurrentInto(bin);
            else ReturnToTable();
        }

        /// <summary>Put the current item into a bin (hand drop, or pointing at the bin + trigger).</summary>
        public void DropCurrentInto(SortingBin bin)
        {
            if (!CanDrop || bin == null) return;
            var item = Current;

            if (bin.Type == item.Type.bin)
            {
                bool firstTry = wrongTriesThisItem == 0;
                if (firstTry) FirstTryCorrect++;
                SortedCount++;
                bin.PlayRight();
                foreach (var b in bins) b.SetHint(false);
                cargo.Remove(item);
                item.MoveTo(bin.Mouth, TableScaleFor(item) * 0.4f, TrashItem.State.Sorted, it => it.gameObject.SetActive(false));
                ItemSorted?.Invoke(item, firstTry);
                PresentNext();
                return;
            }

            wrongTriesThisItem++;
            bin.PlayWrong();
            ReturnToTable();
            SayHint(item);
            if (wrongTriesThisItem >= wrongTriesBeforeGlow)
                BinFor(item)?.SetHint(true);
            WrongTry?.Invoke(item, bin);
        }

        public SortingBin BinFor(TrashItem item)
        {
            foreach (var b in bins)
                if (b.Type == item.Type.bin) return b;
            return null;
        }

        void PresentNext()
        {
            wrongTriesThisItem = 0;
            if (waiting.Count == 0)
            {
                Current = null;
                IsRunning = false;
                IsFinished = true;
                Finished?.Invoke();
                return;
            }

            Current = waiting.Dequeue();
            Current.gameObject.SetActive(true);
            Current.MoveTo(table, TableScaleFor(Current), TrashItem.State.Presented);
        }

        /// <summary>
        /// Items sit on the Table while waiting: if it was switched off in the scene (to hide the old tray),
        /// the items would be invisible. Switch it back on, but keep its own visuals (tray) hidden.
        /// </summary>
        void ShowTableSpot()
        {
            if (table == null || table.gameObject.activeInHierarchy) return;
            bool wasHidden = !table.gameObject.activeSelf;
            for (var t = table; t != null && t != transform.parent; t = t.parent)
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            if (wasHidden)
                foreach (var r in table.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
        }

        void ReturnToTable() => Current.MoveTo(table, TableScaleFor(Current), TrashItem.State.Presented);

        /// <summary>Size on the table relative to the item's water size.</summary>
        float TableScaleFor(TrashItem item)
        {
            if (tableItemSize <= 0f || item.FloatingSize <= 0.001f) return tableScale;
            return tableItemSize / item.FloatingSize;
        }

        SortingBin NearestBin(Vector3 position)
        {
            SortingBin best = null;
            float bestDist = dropRadius;
            foreach (var b in bins)
            {
                float d = Vector3.Distance(position, b.Mouth.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = b;
                }
            }
            return best;
        }

        void SayHint(TrashItem item)
        {
            var narrator = Narrator.Instance;
            if (narrator == null) return;
            string specific = hintPrefix + item.Type.id;
            narrator.Interrupt(Localization.TryGetLine(specific, out _) ? specific : genericHint);
        }
    }
}

using System.Collections.Generic;
using CleanWaters.Core;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// The tutorial area as a free practice place (GDD Step 6–7):
    ///  - pays coins with the practice rule (first item 50, then 4 more at their normal value, then nothing),
    ///  - places trash around the kayak when the tutorial asks for it,
    ///  - once practice is open, slowly brings new trash while there is little left.
    /// The kayak's own <see cref="TrashRewards"/> must be off in this scene (the area pays instead).
    /// </summary>
    public class PracticeArea : MonoBehaviour
    {
        [SerializeField] Transform kayak;
        [SerializeField] TrashRewards kayakRewards;
        [Tooltip("Emptied when full, so endless practice never piles up.")]
        [SerializeField] KayakCargo cargo;
        [Tooltip("Kinds of trash that respawn (plastic bottles and bags).")]
        [SerializeField] TrashType[] practiceTypes;

        [Header("Respawn")]
        [SerializeField, Min(1f)] float respawnSeconds = 20f;
        [SerializeField, Min(0)] int keepFloating = 3;
        [SerializeField, Min(1f)] float minDistance = 7f;
        [SerializeField, Min(2f)] float maxDistance = 16f;
        [Tooltip("Trash stays inside this square around the area centre (keeps it away from the shore).")]
        [SerializeField, Min(5f)] float areaHalfSize = 40f;

        readonly List<TrashItem> spawned = new List<TrashItem>();
        readonly List<Vector3> respawnSpots = new List<Vector3>();
        float nextRespawn;

        public bool RespawnOn { get; private set; }
        public int LastCoins { get; private set; }
        public IReadOnlyList<TrashItem> Spawned => spawned;

        /// <summary>Raised after an item is paid (coins given, 0 after the first five).</summary>
        public event System.Action<TrashItem, int> Paid;

        void Awake()
        {
            if (kayakRewards != null) kayakRewards.GiveCoins = false;
        }

        void OnEnable() => TrashEvents.OnTrashCollected += OnCollected;

        void OnDisable() => TrashEvents.OnTrashCollected -= OnCollected;

        void Update()
        {
            if (!RespawnOn || Time.time < nextRespawn) return;
            nextRespawn = Time.time + respawnSeconds;
            if (TrashItem.Floating.Count >= keepFloating || practiceTypes.Length == 0) return;
            if (respawnSpots.Count > 0) SpawnAtFreeSpot(RandomType());
            else SpawnAround(RandomType(), Random.Range(0f, 360f));
        }

        /// <summary>Practice respawns reuse the spots of the hand-placed tutorial trash (never random places).</summary>
        public void AddRespawnSpot(Vector3 position)
        {
            position.y = Lake.WaterHeight;
            respawnSpots.Add(position);
        }

        /// <summary>A random hand-placed spot that is not right under the kayak and has no trash on it.</summary>
        void SpawnAtFreeSpot(TrashType type)
        {
            var free = new List<Vector3>();
            foreach (var spot in respawnSpots)
            {
                if (kayak != null && Vector3.Distance(kayak.position, spot) < minDistance * 0.5f) continue;
                bool taken = false;
                foreach (var item in TrashItem.Floating)
                    if (item != null && Vector3.Distance(item.transform.position, spot) < 1.5f) { taken = true; break; }
                if (!taken) free.Add(spot);
            }
            if (free.Count > 0) SpawnAt(type, free[Random.Range(0, free.Count)]);
        }

        public TrashType RandomType() => practiceTypes[Random.Range(0, practiceTypes.Length)];

        public void SetRespawn(bool on)
        {
            RespawnOn = on;
            nextRespawn = Time.time + respawnSeconds;
        }

        /// <summary>Place one item on the water around the kayak, at an angle from its nose (0 = ahead).</summary>
        public TrashItem SpawnAround(TrashType type, float angleFromBow, float distance = -1f)
        {
            if (distance < 0f) distance = Random.Range(minDistance, maxDistance);
            var dir = Quaternion.Euler(0f, kayak.eulerAngles.y + angleFromBow, 0f) * Vector3.forward;
            var pos = kayak.position + dir * distance;
            pos.x = Mathf.Clamp(pos.x, transform.position.x - areaHalfSize, transform.position.x + areaHalfSize);
            pos.z = Mathf.Clamp(pos.z, transform.position.z - areaHalfSize, transform.position.z + areaHalfSize);
            return SpawnAt(type, pos);
        }

        /// <summary>Place one item on the water at a fixed world position (Y is set to the water).</summary>
        public TrashItem SpawnAt(TrashType type, Vector3 pos)
        {
            pos.y = Lake.WaterHeight;
            var go = Instantiate(type.prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            var item = go.GetComponent<TrashItem>();
            spawned.Add(item);
            return item;
        }

        void OnCollected(TrashItem item)
        {
            int normal = item.Type != null ? item.Type.coins : 0;
            LastCoins = GameSession.PayPracticeItem(normal);
            Paid?.Invoke(item, LastCoins);
            if (cargo != null && cargo.Count >= cargo.SlotCount) cargo.Clear(); // the back is full: start again
        }
    }
}

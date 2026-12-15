using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// The kayak's own sounds (GDD "Audio"): a clear, different sound for picking an item and for coins,
    /// and the calm water-lapping loop around the kayak. Everything goes through the effects slider.
    /// The AudioSources are on the kayak prefab, waiting for D's clips; a missing clip is simply silent.
    /// </summary>
    public class KayakSounds : MonoBehaviour
    {
        [SerializeField] HandPointer[] pointers;
        [SerializeField] AudioSource pickup;
        [SerializeField] AudioSource coin;
        [Tooltip("Looping water lapping (ambience). Its inspector volume is the maximum.")]
        [SerializeField] AudioSource water;

        int lastCoins;
        float waterBaseVolume;

        public int PickupsPlayed { get; private set; }
        public int CoinsPlayed { get; private set; }

        void Awake()
        {
            if (water != null) waterBaseVolume = water.volume;
        }

        void OnEnable()
        {
            lastCoins = GameSession.Coins;
            GameSession.CoinsChanged += OnCoinsChanged;
            if (pointers != null)
                foreach (var p in pointers)
                    if (p != null) p.Picked += OnPicked;
        }

        void OnDisable()
        {
            GameSession.CoinsChanged -= OnCoinsChanged;
            if (pointers != null)
                foreach (var p in pointers)
                    if (p != null) p.Picked -= OnPicked;
        }

        void Start()
        {
            if (water != null && water.clip != null)
            {
                water.loop = true;
                water.volume = waterBaseVolume * SoundMix.Volume(SoundChannel.Effects);
                water.Play();
            }
        }

        void Update()
        {
            // The ambience follows the effects slider live (it loops for the whole scene).
            if (water != null) water.volume = waterBaseVolume * SoundMix.Volume(SoundChannel.Effects);
        }

        void OnPicked(TrashItem _)
        {
            PickupsPlayed++;
            if (pickup != null && pickup.clip != null) SoundMix.Play(pickup, SoundChannel.Effects);
        }

        void OnCoinsChanged(int coins)
        {
            bool gained = coins > lastCoins;
            lastCoins = coins;
            if (!gained) return; // spending in the shop has no coin sound
            CoinsPlayed++;
            if (coin != null && coin.clip != null) SoundMix.Play(coin, SoundChannel.Effects);
        }
    }
}

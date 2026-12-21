using System.Collections.Generic;
using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>
    /// A piece of trash on the lake. Bobs on the water (cheap sine wave, no physics),
    /// shows an outline when focused, and flies into the kayak when picked.
    /// At the sorting dock it is presented, held, and finally sorted into a bin.
    /// </summary>
    public class TrashItem : MonoBehaviour
    {
        public enum State
        {
            Floating,  // on the lake, can be picked
            Flying,    // moving somewhere (into the kayak, to the dock table, into a bin)
            Stored,    // in the back of the kayak
            Presented, // on the sorting table, waiting to be grabbed
            Held,      // in the player's hand at the dock
            Sorted,    // in the right bin, done
        }

        [SerializeField] TrashType type;
        [SerializeField] TrashSettings settings;

        [Tooltip("Renderers that switch to the outline material when focused. Empty = all child renderers.")]
        [SerializeField] Renderer[] renderers;
        [Tooltip("Material used while focused (bright, high contrast). Greybox outline: we pick the final method later.")]
        [SerializeField] Material focusMaterial;
        [Tooltip("Material while the item is sinking (orange, Como glass). Empty = no warning look.")]
        [SerializeField] Material warningMaterial;
        [Tooltip("Dot shown on the mini-map while the item floats.")]
        [SerializeField] GameObject minimapIcon;

        static readonly List<TrashItem> floatingItems = new List<TrashItem>();

        /// <summary>Every item currently floating and pickable. Do not modify.</summary>
        public static IReadOnlyList<TrashItem> Floating => floatingItems;

        public TrashType Type => type;
        public State CurrentState { get; private set; } = State.Floating;
        public bool IsFocused { get; private set; }
        public bool CanBePicked => CurrentState == State.Floating && !IsSubmerged;

        /// <summary>Where it floats (x/z) on the lake. Move it with <see cref="PlaceOnWater"/>.</summary>
        public Vector3 FloatingPosition => floatingPosition;
        /// <summary>How far below the surface it is, m (sinking glass). 0 = on the surface.</summary>
        public float Depth { get; set; }
        /// <summary>Too deep to reach: cannot be picked until it comes back up.</summary>
        public bool IsSubmerged { get; set; }
        /// <summary>Orange look: "this one is sinking, get it first".</summary>
        public bool IsWarning { get; private set; }

        Material[][] normalMaterials;
        Material[][] focusMaterials;
        Material[][] warningMaterials;
        Collider[] colliders;

        [Tooltip("On: no bobbing or tilting, the item just sits on the water.")]
        [SerializeField] bool stillOnWater;

        float bobPhase;
        Vector3 floatingPosition;
        Quaternion floatingRotation;

        // Flight
        Transform flightTarget;
        Vector3 flightStartLocal;
        Vector3 flightStartScale;
        Vector3 flightEndScale;
        Quaternion flightStartLocalRotation;
        float flightTime;
        State flightArriveState;
        System.Action<TrashItem> onLanded;
        Vector3 baseScale;

        void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();

            // Build both material sets once, so focusing never allocates.
            normalMaterials = new Material[renderers.Length][];
            focusMaterials = new Material[renderers.Length][];
            warningMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                normalMaterials[i] = renderers[i].sharedMaterials;
                var focused = new Material[normalMaterials[i].Length];
                var warning = new Material[normalMaterials[i].Length];
                for (int m = 0; m < focused.Length; m++)
                {
                    focused[m] = focusMaterial != null ? focusMaterial : normalMaterials[i][m];
                    warning[m] = warningMaterial != null ? warningMaterial : normalMaterials[i][m];
                }
                focusMaterials[i] = focused;
                warningMaterials[i] = warning;
            }

            // Random start so a group of items does not bob in sync.
            bobPhase = Random.value * Mathf.PI * 2f;
            floatingPosition = transform.position;
            floatingPosition.y = Lake.WaterHeight;
            floatingRotation = transform.rotation;
            baseScale = transform.localScale;

            // Longest side of the item as it floats, m (so sorting can show every item at the same real size).
            FloatingSize = 0f;
            foreach (var r in renderers)
                if (r != null)
                {
                    var s = r.bounds.size;
                    FloatingSize = Mathf.Max(FloatingSize, s.x, s.y, s.z);
                }
        }

        /// <summary>Longest side of the item in the water, in metres (0 if it has no renderer).</summary>
        public float FloatingSize { get; private set; }

        void OnEnable()
        {
            if (CurrentState == State.Floating && !floatingItems.Contains(this))
                floatingItems.Add(this);
        }

        void OnDisable() => floatingItems.Remove(this);

        void Update()
        {
            switch (CurrentState)
            {
                case State.Floating: Bob(); break;
                case State.Flying: Fly(Time.deltaTime); break;
            }
        }

        /// <summary>Move a floating item to a new spot on the water (spawners, ferry wakes, currents).</summary>
        public void PlaceOnWater(Vector3 position)
        {
            position.y = Lake.WaterHeight;
            floatingPosition = position;
        }

        public void SetFocused(bool focused)
        {
            if (focused == IsFocused) return;
            IsFocused = focused;
            RefreshMaterials();
        }

        /// <summary>Orange "sinking" look. Focus (yellow) still wins while pointed at / near.</summary>
        public void SetWarning(bool warning)
        {
            if (warning == IsWarning) return;
            IsWarning = warning;
            RefreshMaterials();
        }

        void RefreshMaterials()
        {
            var sets = IsFocused ? focusMaterials : IsWarning ? warningMaterials : normalMaterials;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterials = sets[i];
        }

        /// <summary>
        /// Picked from the lake: fly into a cargo slot. The item becomes a child of the slot so it
        /// moves with the kayak, and it can no longer be picked.
        /// </summary>
        public void FlyTo(Transform slot, System.Action<TrashItem> landed)
        {
            if (!CanBePicked) return;

            floatingItems.Remove(this);
            Depth = 0f;
            IsWarning = false;
            SetFocused(false);
            RefreshMaterials();
            SetCollidersEnabled(false);
            if (minimapIcon != null) minimapIcon.SetActive(false);
            StartFlight(slot, settings.storedScale, State.Stored, landed);
        }

        /// <summary>
        /// Sorting dock: move a collected item to a target (table, bin) and enter arriveState.
        /// scaleFactor is relative to the item's floating size.
        /// </summary>
        public void MoveTo(Transform target, float scaleFactor, State arriveState, System.Action<TrashItem> arrived = null)
        {
            if (CurrentState == State.Floating) return; // use FlyTo for lake items
            StartFlight(target, scaleFactor, arriveState, arrived);
        }

        /// <summary>Put the item in a hand: it follows the hand exactly.</summary>
        public void Hold(Transform hand)
        {
            if (CurrentState != State.Presented) return;
            transform.SetParent(hand, worldPositionStays: false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            CurrentState = State.Held;
        }

        void StartFlight(Transform target, float scaleFactor, State arriveState, System.Action<TrashItem> arrived)
        {
            CurrentState = State.Flying;
            flightTarget = target;
            flightArriveState = arriveState;
            onLanded = arrived;
            flightTime = 0f;
            flightStartScale = transform.localScale;
            flightEndScale = baseScale * scaleFactor;

            transform.SetParent(target, worldPositionStays: true);
            flightStartLocal = transform.localPosition;
            flightStartLocalRotation = transform.localRotation;
        }

        /// <summary>On: sits still on the surface instead of bobbing (e.g. a scaled-up tutorial item, whose tilt looks huge).</summary>
        public bool StillOnWater { get => stillOnWater; set { stillOnWater = value; stillLiftKnown = false; } }
        float stillLift;
        bool stillLiftKnown;

        void Bob()
        {
            if (stillOnWater)
            {
                if (!stillLiftKnown)
                {
                    // Sit with about 40% of the item above the water, whatever the model's pivot (big tutorial items sank).
                    transform.SetPositionAndRotation(floatingPosition, floatingRotation);
                    stillLift = 0f;
                    bool any = false;
                    Bounds b = default;
                    foreach (var r in GetComponentsInChildren<Renderer>())
                    {
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    }
                    if (any) stillLift = Mathf.Max(0f, (floatingPosition.y - b.size.y * 0.6f) - b.min.y);
                    stillLiftKnown = any; // hidden item: measure again once it shows
                }
                transform.SetPositionAndRotation(floatingPosition + Vector3.up * (stillLift - Depth), floatingRotation);
                return;
            }
            float t = Time.time * settings.bobSpeed + bobPhase;
            Vector3 p = floatingPosition;
            p.y += Mathf.Sin(t) * settings.bobHeight - Depth;
            Quaternion tilt = Quaternion.Euler(Mathf.Sin(t * 0.8f) * settings.bobTilt, 0f, Mathf.Cos(t * 0.6f) * settings.bobTilt);
            transform.SetPositionAndRotation(p, floatingRotation * tilt);
        }

        void Fly(float dt)
        {
            if (flightTarget == null)
            {
                // Slot vanished (kayak destroyed?). Just stop where we are.
                Land();
                return;
            }

            flightTime += dt;
            float t = Mathf.Clamp01(flightTime / settings.flightDuration);
            float eased = t * t * (3f - 2f * t); // smoothstep

            // Interpolate in the slot's local space so the item follows the moving kayak.
            Vector3 local = Vector3.Lerp(flightStartLocal, Vector3.zero, eased);
            local.y += Mathf.Sin(t * Mathf.PI) * settings.flightArcHeight;
            transform.localPosition = local;
            transform.localRotation = Quaternion.Slerp(flightStartLocalRotation, Quaternion.identity, eased);
            transform.localScale = Vector3.Lerp(flightStartScale, flightEndScale, eased);

            if (t >= 1f)
                Land();
        }

        void Land()
        {
            CurrentState = flightArriveState;
            var callback = onLanded;
            onLanded = null;
            callback?.Invoke(this);
        }

        void SetCollidersEnabled(bool value)
        {
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = value;
        }
    }
}

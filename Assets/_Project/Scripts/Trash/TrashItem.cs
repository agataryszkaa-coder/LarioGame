using System.Collections.Generic;
using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>
    /// A piece of trash on the lake. Bobs on the water (cheap sine wave, no physics),
    /// shows an outline when focused, and flies into the kayak when picked.
    /// </summary>
    public class TrashItem : MonoBehaviour
    {
        public enum State
        {
            Floating,
            Flying,
            Stored,
        }

        [SerializeField] TrashType type;
        [SerializeField] TrashSettings settings;

        [Tooltip("Renderers that switch to the outline material when focused. Empty = all child renderers.")]
        [SerializeField] Renderer[] renderers;
        [Tooltip("Material used while focused (bright, high contrast). Greybox outline: we pick the final method later.")]
        [SerializeField] Material focusMaterial;

        static readonly List<TrashItem> floatingItems = new List<TrashItem>();

        /// <summary>Every item currently floating and pickable. Do not modify.</summary>
        public static IReadOnlyList<TrashItem> Floating => floatingItems;

        public TrashType Type => type;
        public State CurrentState { get; private set; } = State.Floating;
        public bool IsFocused { get; private set; }
        public bool CanBePicked => CurrentState == State.Floating;

        Material[][] normalMaterials;
        Material[][] focusMaterials;
        Collider[] colliders;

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
        System.Action<TrashItem> onLanded;

        void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();

            // Build both material sets once, so focusing never allocates.
            normalMaterials = new Material[renderers.Length][];
            focusMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                normalMaterials[i] = renderers[i].sharedMaterials;
                var focused = new Material[normalMaterials[i].Length];
                for (int m = 0; m < focused.Length; m++)
                    focused[m] = focusMaterial != null ? focusMaterial : normalMaterials[i][m];
                focusMaterials[i] = focused;
            }

            // Random start so a group of items does not bob in sync.
            bobPhase = Random.value * Mathf.PI * 2f;
            floatingPosition = transform.position;
            floatingPosition.y = Lake.WaterHeight;
            floatingRotation = transform.rotation;
        }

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
            var sets = focused ? focusMaterials : normalMaterials;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterials = sets[i];
        }

        /// <summary>
        /// Start flying into a cargo slot. The item becomes a child of the slot so it
        /// moves with the kayak, and it can no longer be picked.
        /// </summary>
        public void FlyTo(Transform slot, System.Action<TrashItem> landed)
        {
            if (!CanBePicked) return;

            CurrentState = State.Flying;
            floatingItems.Remove(this);
            SetFocused(false);
            SetCollidersEnabled(false);

            flightTarget = slot;
            onLanded = landed;
            flightTime = 0f;
            flightStartScale = transform.localScale;
            flightEndScale = flightStartScale * settings.storedScale;

            transform.SetParent(slot, worldPositionStays: true);
            flightStartLocal = transform.localPosition;
            flightStartLocalRotation = transform.localRotation;
        }

        void Bob()
        {
            float t = Time.time * settings.bobSpeed + bobPhase;
            Vector3 p = floatingPosition;
            p.y += Mathf.Sin(t) * settings.bobHeight;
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
            CurrentState = State.Stored;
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

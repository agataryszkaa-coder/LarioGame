using CleanWaters.Core;
using CleanWaters.Level;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// One level's area on the lake map (GDD "Lake map"):
    ///  - Open: white outline that blinks; point + trigger loads the level.
    ///  - Locked: grey and dim with a padlock; pointing at it only says "Locked".
    ///  - Finished: outline, a star, the treasure icon if found, clearer sky; can be replayed.
    /// The collider sits on this object (Pointable layer); the visuals are children on the Overlay layer.
    /// </summary>
    public class MapArea : MonoBehaviour, IPointerTarget
    {
        public enum State
        {
            Locked,
            Open,
            Finished,
        }

        [SerializeField] LevelData level;
        [SerializeField] LakeMap map;

        [Header("Visuals")]
        [SerializeField] Renderer area;
        [SerializeField] Color openColor = new Color(0.35f, 0.7f, 0.95f);
        [SerializeField] Color lockedColor = new Color(0.35f, 0.37f, 0.4f);
        [SerializeField] Color finishedColor = new Color(0.2f, 0.75f, 1f);
        [SerializeField] GameObject outline;
        [SerializeField] GameObject padlock;
        [SerializeField] GameObject star;
        [SerializeField] GameObject treasureIcon;
        [Tooltip("Cloud over the area: thins out (hides) once the level is finished.")]
        [SerializeField] GameObject cloud;
        [SerializeField, Min(0.1f)] float blinkSeconds = 1f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        int hoveredBy;

        public LevelData Level => level;
        public State CurrentState { get; private set; } = State.Locked;
        public bool HasTreasure { get; private set; }
        /// <summary>The level's scene exists (false = "coming soon" while the level is not built yet).</summary>
        public bool CanLoad { get; private set; }
        public bool IsHovered => hoveredBy > 0;

        public bool IsPointable => map != null && map.IsOpen && !map.IsBusy;

        public void Refresh(State state, bool hasTreasure, bool canLoad)
        {
            CurrentState = state;
            HasTreasure = hasTreasure;
            CanLoad = canLoad;

            block ??= new MaterialPropertyBlock();
            if (area != null)
            {
                area.GetPropertyBlock(block);
                block.SetColor(BaseColor, state switch
                {
                    State.Locked => lockedColor,
                    State.Finished => finishedColor,
                    _ => openColor,
                });
                area.SetPropertyBlock(block);
            }
            if (padlock != null) padlock.SetActive(state == State.Locked);
            if (star != null) star.SetActive(state == State.Finished);
            if (treasureIcon != null) treasureIcon.SetActive(hasTreasure);
            if (cloud != null) cloud.SetActive(state != State.Finished);
            UpdateOutline();
        }

        void Update() => UpdateOutline();

        void OnDisable() => hoveredBy = 0;

        void UpdateOutline()
        {
            if (outline == null) return;
            bool on = CurrentState switch
            {
                State.Locked => false,
                State.Finished => true,
                _ => IsHovered || Mathf.Repeat(Time.unscaledTime, blinkSeconds) < blinkSeconds * 0.6f, // open: blinks
            };
            if (outline.activeSelf != on) outline.SetActive(on);
        }

        public void OnPointerEnter(Hand hand)
        {
            hoveredBy++;
            map.ShowPreview(this);
        }

        public void OnPointerExit(Hand hand)
        {
            hoveredBy = Mathf.Max(0, hoveredBy - 1);
            if (hoveredBy == 0) map.HidePreview(this);
        }

        public void OnPointerClick(Hand hand) => map.Choose(this);
    }
}

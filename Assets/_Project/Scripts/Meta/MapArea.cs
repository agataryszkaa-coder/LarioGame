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
        [Tooltip("Finished but only partly restored: water not yet fully blue.")]
        [SerializeField] Color partialColor = new Color(0.3f, 0.6f, 0.7f);
        [SerializeField] GameObject outline;
        [Tooltip("White outline of the area's island piece, shown only while pointed at.")]
        [SerializeField] GameObject hoverOutline;
        [Tooltip("Background behind the city name: grey while the area is locked.")]
        [SerializeField] UnityEngine.UI.Graphic nameBackground;
        [SerializeField] Color nameLockedColor = new Color(0.55f, 0.58f, 0.6f);
        [Tooltip("Optional grey picture for the name while locked (otherwise the colour above is used).")]
        [SerializeField] Sprite nameLockedSprite;
        Sprite nameSprite;
        [SerializeField] GameObject padlock;
        [SerializeField] GameObject star;
        [SerializeField] GameObject treasureIcon;
        [Tooltip("Cloud over the area (GDD: weather follows progress): full while polluted, thin when partly restored, gone when clean.")]
        [SerializeField] GameObject cloud;
        [SerializeField, Range(0.1f, 1f)] float partialCloudSize = 0.55f;
        [SerializeField, Min(0.1f)] float blinkSeconds = 1f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        int hoveredBy;
        Vector3 cloudScale;
        bool cloudScaleKnown;
        Color nameColor;
        bool nameColorKnown;

        public LevelData Level => level;
        public State CurrentState { get; private set; } = State.Locked;
        public bool HasTreasure { get; private set; }
        /// <summary>The area's best result so far (map weather).</summary>
        public Outcome Cleanliness { get; private set; }
        /// <summary>The level's scene exists (false = "coming soon" while the level is not built yet).</summary>
        public bool CanLoad { get; private set; }
        public bool IsHovered => hoveredBy > 0;

        public bool IsPointable => map != null && map.IsOpen && !map.IsBusy;

        public void Refresh(State state, bool hasTreasure, bool canLoad)
        {
            CurrentState = state;
            HasTreasure = hasTreasure;
            CanLoad = canLoad;
            Cleanliness = level != null ? World.EnvironmentState.AreaState(level.id) : Outcome.Polluted;
            bool partlyRestored = state == State.Finished && Cleanliness == Outcome.Partial;

            block ??= new MaterialPropertyBlock();
            if (area != null)
            {
                area.GetPropertyBlock(block);
                block.SetColor(BaseColor, state switch
                {
                    State.Locked => lockedColor,
                    State.Finished => partlyRestored ? partialColor : finishedColor,
                    _ => openColor,
                });
                area.SetPropertyBlock(block);
            }
            if (nameBackground != null)
            {
                if (!nameColorKnown) { nameColor = nameBackground.color; nameColorKnown = true; }
                if (nameBackground is UnityEngine.UI.Image img && nameLockedSprite != null)
                {
                    if (nameSprite == null) nameSprite = img.sprite;
                    img.sprite = state == State.Locked ? nameLockedSprite : nameSprite;
                    img.color = Color.white; // the pictures carry their own colours
                }
                else
                    nameBackground.color = state == State.Locked ? nameLockedColor : nameColor;
            }
            if (padlock != null) padlock.SetActive(state == State.Locked);
            if (star != null) star.SetActive(state == State.Finished);
            if (treasureIcon != null) treasureIcon.SetActive(hasTreasure);
            if (cloud != null)
            {
                if (!cloudScaleKnown) { cloudScale = cloud.transform.localScale; cloudScaleKnown = true; }
                cloud.SetActive(Cleanliness != Outcome.Clean);
                cloud.transform.localScale = cloudScale * (Cleanliness == Outcome.Partial ? partialCloudSize : 1f);
            }
            UpdateOutline();
        }

        void Update() => UpdateOutline();

        void OnDisable()
        {
            hoveredBy = 0;
            if (hoverOutline != null) hoverOutline.SetActive(false);
        }

        void UpdateOutline()
        {
            if (hoverOutline != null && hoverOutline.activeSelf != IsHovered) hoverOutline.SetActive(IsHovered);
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

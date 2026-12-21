using CleanWaters.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CleanWaters.UI
{
    /// <summary>
    /// A big button on a World Space canvas, pressed by pointing with the aim line and clicking
    /// the trigger (GDD: every menu works by pointing with either hand).
    /// Needs a BoxCollider on the "Pointable" layer (the builder adds it).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WorldButton : MonoBehaviour, IPointerTarget
    {
        [SerializeField] Image background;
        [SerializeField] Color normalColor = new Color(0.12f, 0.35f, 0.55f, 0.95f);
        [SerializeField] Color hoverColor = new Color(0.2f, 0.55f, 0.85f, 1f);
        [SerializeField] Color disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.7f);
        [SerializeField] bool interactable = true;
        [Tooltip("Optional: picture shown while a hand points at the button (same size as the normal picture). Empty = only the colour changes.")]
        [SerializeField] Sprite hoverSprite;

        Sprite normalSprite;
        bool normalSpriteKnown;

        public UnityEvent onClick = new UnityEvent();

        /// <summary>Code-friendly version of onClick.</summary>
        public event System.Action Clicked;

        int hovering; // number of hands pointing at it

        public bool Interactable
        {
            get => interactable;
            set { interactable = value; Refresh(); }
        }

        public bool IsPointable => interactable && isActiveAndEnabled;

        void OnEnable() => Refresh();

        void OnDisable() => hovering = 0;

        public void OnPointerEnter(Hand hand)
        {
            hovering++;
            Refresh();
        }

        public void OnPointerExit(Hand hand)
        {
            hovering = Mathf.Max(0, hovering - 1);
            Refresh();
        }

        public void OnPointerClick(Hand hand) => Click();

        /// <summary>Press the button from code (tests, keyboard shortcuts).</summary>
        public void Click()
        {
            if (!interactable) return;
            onClick.Invoke();
            Clicked?.Invoke();
        }

        public Sprite NormalSprite => normalSpriteKnown ? normalSprite : background != null ? background.sprite : null;
        public Sprite HoverSprite => hoverSprite;

        /// <summary>Change the button's normal and hover pictures (e.g. one card per character).</summary>
        public void SetSprites(Sprite normal, Sprite hover)
        {
            if (background == null) return;
            normalSprite = normal;
            normalSpriteKnown = true;
            hoverSprite = hover;
            background.sprite = normal;
            Refresh();
        }

        void Refresh()
        {
            if (background == null) return;
            bool hovered = interactable && hovering > 0;
            background.color = !interactable ? disabledColor : hovered ? hoverColor : normalColor;

            if (hoverSprite == null) return;
            if (!normalSpriteKnown) { normalSprite = background.sprite; normalSpriteKnown = true; }
            background.sprite = hovered ? hoverSprite : normalSprite;
        }
    }
}

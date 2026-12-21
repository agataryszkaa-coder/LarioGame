using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.Meta
{
    /// <summary>
    /// One character on the characters screen. Pressing it opens the pop-up.
    ///  - With card art (CharacterData.cardImage): the button shows the designed card (name and
    ///    portrait are in the picture), a price tag with leaf icon + price, "Bought" or "Chosen",
    ///    and the description text.
    ///  - Without card art: the old tile (icon, name, padlock + "180 coins", grey when not bought).
    /// </summary>
    public class CharacterTile : MonoBehaviour
    {
        [SerializeField] WorldButton button;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text statusText;
        [SerializeField] GameObject padlock;
        [SerializeField] Color notBoughtTint = new Color(0.45f, 0.45f, 0.45f);

        [Header("Card art (optional)")]
        [Tooltip("Leaf icon on the price tag: shown only while the character is not bought.")]
        [SerializeField] GameObject priceIcon;
        [SerializeField] TMP_Text descriptionText;

        public CharacterData Character { get; private set; }
        public WorldButton Button => button;
        public string StatusText => statusText.text;

        float statusX;
        bool statusXKnown;

        bool HasCard => Character != null && Character.cardImage != null;

        public void Bind(CharacterData character)
        {
            Character = character;
            gameObject.SetActive(character != null);
            if (HasCard)
                button.SetSprites(Character.cardImage, Character.cardHoverImage);
        }

        public void Refresh(bool selected)
        {
            if (Character == null) return;
            bool owned = GameSession.Owns(Character);
            bool card = HasCard;

            if (nameText != null)
            {
                nameText.gameObject.SetActive(!card); // the name is in the card picture
                nameText.text = Localization.Get(Character.nameLineId);
            }
            if (icon != null)
            {
                icon.gameObject.SetActive(!card);
                icon.color = owned ? Character.color : Character.color * notBoughtTint; // not bought = grey (GDD)
            }
            if (padlock != null) padlock.SetActive(!owned && !card);
            if (priceIcon != null)
            {
                priceIcon.SetActive(!owned);
                // Price sits beside the leaf; "Chosen"/"Bought" is centred on the tag.
                var statusRect = (RectTransform)statusText.transform;
                if (!statusXKnown) { statusX = statusRect.anchoredPosition.x; statusXKnown = true; }
                statusRect.anchoredPosition = new Vector2(owned ? 0f : statusX, statusRect.anchoredPosition.y);
            }

            if (!owned)
                statusText.text = card ? Character.price.ToString() : string.Format(Localization.Get("UI_PRICE"), Character.price);
            else if (selected)
                statusText.text = Localization.Get("UI_SELECTED");
            else
                statusText.text = card ? Localization.Get("UI_BOUGHT") : "";

            if (descriptionText != null)
                descriptionText.text = string.IsNullOrEmpty(Character.descriptionLineId) ? "" : Localization.Get(Character.descriptionLineId);
        }
    }
}

using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.Meta
{
    /// <summary>
    /// One character on the characters screen: icon, name and a status line
    /// (padlock + price when not bought, "Chosen" when in use). Pressing it opens the pop-up.
    /// </summary>
    public class CharacterTile : MonoBehaviour
    {
        [SerializeField] WorldButton button;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text statusText;
        [SerializeField] GameObject padlock;
        [SerializeField] Color notBoughtTint = new Color(0.45f, 0.45f, 0.45f);

        public CharacterData Character { get; private set; }
        public WorldButton Button => button;
        public string StatusText => statusText.text;

        public void Bind(CharacterData character)
        {
            Character = character;
            gameObject.SetActive(character != null);
        }

        public void Refresh(bool selected)
        {
            if (Character == null) return;
            bool owned = GameSession.Owns(Character);
            nameText.text = Localization.Get(Character.nameLineId);
            icon.color = owned ? Character.color : Character.color * notBoughtTint; // not bought = grey (GDD)
            padlock.SetActive(!owned);
            statusText.text = !owned ? string.Format(Localization.Get("UI_PRICE"), Character.price)
                : selected ? Localization.Get("UI_SELECTED")
                : "";
        }
    }
}

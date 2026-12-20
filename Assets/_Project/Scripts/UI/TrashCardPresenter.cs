using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Trash;
using TMPro;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>
    /// Trash cards (GDD "How every level runs", point 3):
    ///  - the first time a kind of trash is collected, a card pops up beside the kayak with the
    ///    item's name and one sentence, read aloud by the calm narrator voice;
    ///    it closes when the voice ends, or with the X button;
    ///  - repeated items only show a short note with the name.
    /// </summary>
    public class TrashCardPresenter : MonoBehaviour
    {
        [Header("Big card")]
        [SerializeField] GameObject card;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [Tooltip("UI Image on the card that shows the trash type's Card Image (hidden when the type has none).")]
        [SerializeField] UnityEngine.UI.Image picture;
        [Tooltip("On: the picture is the whole designed card (text included), so the name/text boxes are hidden when a picture is set.")]
        [SerializeField] bool pictureIsWholeCard = false;
        [SerializeField] WorldButton closeButton;
        [Tooltip("Used only if there is no narrator in the scene.")]
        [SerializeField, Min(1f)] float cardSecondsWithoutNarrator = 6f;

        [Header("Short note for repeats")]
        [SerializeField] GameObject note;
        [SerializeField] TMP_Text noteText;
        [SerializeField, Min(0.5f)] float noteSeconds = 2f;

        Sprite background;
        Color backgroundColor;
        bool backgroundKnown;
        string cardLineId;
        float cardHideAt = float.MaxValue;
        float noteHideAt;
        Narrator narrator;

        public bool IsCardShowing => card.activeSelf;
        public bool IsNoteShowing => note.activeSelf;
        public string CardTitle => titleText.text;

        void Awake()
        {
            card.SetActive(false);
            note.SetActive(false);
            // The new card design may have no X button: the card still closes when the voice ends.
            if (closeButton != null) closeButton.Clicked += CloseCard;
        }

        void OnEnable() => TrashEvents.OnTrashCollected += OnCollected;

        void OnDisable()
        {
            TrashEvents.OnTrashCollected -= OnCollected;
            SetNarrator(null);
        }

        void Update()
        {
            if (card.activeSelf && Time.time >= cardHideAt) CloseCard();
            if (note.activeSelf && Time.time >= noteHideAt) note.SetActive(false);
        }

        void OnCollected(TrashItem item)
        {
            var type = item.Type;
            if (type == null) return;
            bool italian = Localization.IsItalian;

            if (GameSession.MarkTrashSeen(type.id))
                ShowCard(type, italian);
            else
                ShowNote(type.GetName(italian));
        }

        void ShowCard(TrashType type, bool italian)
        {
            note.SetActive(false);
            titleText.text = type.GetName(italian);
            bodyText.text = type.GetCardText(italian);
            // No Picture set: use the card's own background image.
            if (picture == null) picture = card.GetComponent<UnityEngine.UI.Image>();
            bool hasPicture = type.cardImage != null && picture != null;
            if (picture != null)
            {
                if (picture.gameObject == card)
                {
                    if (!backgroundKnown) { background = picture.sprite; backgroundColor = picture.color; backgroundKnown = true; }
                    picture.sprite = hasPicture ? type.cardImage : background;
                    picture.color = hasPicture ? Color.white : backgroundColor;
                }
                else
                {
                    picture.sprite = type.cardImage;
                    picture.gameObject.SetActive(hasPicture);
                }
                picture.preserveAspect = true;
            }
            bool showText = !(hasPicture && pictureIsWholeCard);
            titleText.gameObject.SetActive(showText);
            bodyText.gameObject.SetActive(showText);
            card.SetActive(true);

            SetNarrator(Narrator.Instance);
            if (narrator != null && !string.IsNullOrEmpty(type.cardLineId))
            {
                cardLineId = type.cardLineId;
                narrator.Say(cardLineId);
                cardHideAt = float.MaxValue; // closes when the voice ends
            }
            else
            {
                cardLineId = null;
                cardHideAt = Time.time + cardSecondsWithoutNarrator;
            }
        }

        void ShowNote(string itemName)
        {
            if (card.activeSelf) return; // the card already tells the story
            noteText.text = itemName;
            note.SetActive(true);
            noteHideAt = Time.time + noteSeconds;
        }

        public void CloseCard()
        {
            card.SetActive(false);
            cardLineId = null;
            cardHideAt = float.MaxValue;
        }

        void OnLineFinished(string id)
        {
            // Small pause after the voice so the card does not vanish mid-glance.
            if (id == cardLineId) cardHideAt = Time.time + 1f;
        }

        void SetNarrator(Narrator n)
        {
            if (narrator == n) return;
            if (narrator != null) narrator.LineFinished -= OnLineFinished;
            narrator = n;
            if (narrator != null) narrator.LineFinished += OnLineFinished;
        }
    }
}

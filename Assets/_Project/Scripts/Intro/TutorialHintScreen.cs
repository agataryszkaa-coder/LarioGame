using System.Collections;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CleanWaters.Intro
{
    /// <summary>
    /// Tutorial hint screens: the view dims, the kayak stops, and a panel plays a short picture
    /// animation (e.g. grip-1 / grip-2) with a line of text and a Continue button.
    /// Each page = its own pictures + text. Continue goes to the next page; after the last one the
    /// screen closes and the game goes on.
    ///
    /// Set up (one time):
    ///  - Dimmer: a dark, half-transparent Image on a canvas just in front of the head camera
    ///    (with a CanvasGroup). It is faded in and out.
    ///  - Panel: a World Space canvas with a Picture (Image), Text (TMP), optional Title (TMP),
    ///    and your Continue button (any button with a WorldButton component).
    ///  - Fill the pages below: drag the pictures in, in play order, and edit the texts.
    /// Desk test: Enter = Continue.
    /// </summary>
    public class TutorialHintScreen : MonoBehaviour
    {
        [System.Serializable]
        public class Page
        {
            [Tooltip("Only for you, to find the page in the list.")]
            public string name = "Page";
            [Tooltip("Animation frames, played in order and looped. One picture = no animation.")]
            public Sprite[] frames;
            [Tooltip("How long each picture stays, in seconds.")]
            [Min(0.05f)] public float secondsPerFrame = 0.6f;
            [Tooltip("Optional title above the picture.")]
            public string titleEnglish;
            public string titleItalian;
            [TextArea(2, 4)] public string textEnglish;
            [TextArea(2, 4)] public string textItalian;
        }

        [Header("Pages")]
        [Tooltip("Shown after Sebastian's first line (\"Hold the side button and paddle\").")]
        [SerializeField] Page[] paddlePages =
        {
            new Page
            {
                name = "Grip",
                secondsPerFrame = 0.7f,
                titleEnglish = "Hold the paddle", titleItalian = "Afferra la pagaia",
                textEnglish = "Squeeze the grip button with your middle finger and keep holding it.",
                textItalian = "Premi il tasto laterale con il dito medio e tienilo premuto.",
            },
            new Page
            {
                name = "Paddle strokes",
                secondsPerFrame = 0.45f,
                titleEnglish = "Paddle", titleItalian = "Rema",
                textEnglish = "Keep the grip held and move your hands in circles, like a real paddle. Paddle on one side only to turn.",
                textItalian = "Tieni premuto e muovi le mani in cerchio, come con una vera pagaia. Rema da un solo lato per girare.",
            },
        };

        [Tooltip("Shown after the circles, before the first trash is picked up.")]
        [SerializeField] Page[] pickupPages =
        {
            new Page
            {
                name = "Trigger",
                secondsPerFrame = 0.7f,
                titleEnglish = "Grab the trash", titleItalian = "Prendi il rifiuto",
                textEnglish = "Let go of the grip. Point at the trash and pull the trigger with your index finger to drag it closer.",
                textItalian = "Lascia il tasto laterale. Punta il rifiuto e premi il grilletto con l'indice per avvicinarlo.",
            },
        };

        [Header("Scene objects")]
        [Tooltip("The dark overlay in front of the camera. Needs a CanvasGroup.")]
        [SerializeField] CanvasGroup dimmer;
        [Tooltip("How dark the view gets (0 = clear, 1 = black). Used when the dimmer's own image is fully opaque.")]
        [SerializeField, Range(0f, 1f)] float dimAmount = 0.7f;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.35f;
        [Tooltip("The panel with picture, text and button (switched on and off).")]
        [SerializeField] GameObject panel;
        [SerializeField] Image picture;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [Tooltip("Your Continue button from the UI collection (needs a WorldButton).")]
        [SerializeField] WorldButton continueButton;
        [Tooltip("Optional: the text on the button. Empty = the button's picture already says it.")]
        [SerializeField] TMP_Text continueLabel;
        [SerializeField] string continueEnglish = "Continue";
        [SerializeField] string continueItalian = "Continua";

        [Header("Placement")]
        [Tooltip("Panel appears in front of this (empty = main camera).")]
        [SerializeField] Transform head;
        [Tooltip("On: the panel is moved in front of the player's eyes each time it opens. Off: it stays where you put it.")]
        [SerializeField] bool placeInFrontOfHead = true;
        [SerializeField, Min(0.3f)] float distance = 1.3f;
        [SerializeField] float heightOffset = -0.1f;

        [Header("Pause")]
        [Tooltip("Stop the kayak while a hint is open.")]
        [SerializeField] KayakMover kayak;
        [SerializeField] InputAction deskContinue = new InputAction("Hint continue (desk)", InputActionType.Button, "<Keyboard>/enter");

        bool continuePressed;
        float frameTimer;
        int frameIndex;
        Page currentPage;

        public Page[] PaddlePages => paddlePages;
        public Page[] PickupPages => pickupPages;
        public bool IsOpen { get; private set; }

        void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (dimmer != null) { dimmer.alpha = 0f; dimmer.gameObject.SetActive(false); }
            if (continueButton != null) continueButton.Clicked += OnContinue;
        }

        void OnEnable() => deskContinue.Enable();
        void OnDisable() => deskContinue.Disable();

        void OnContinue() => continuePressed = true;

        public IEnumerator PlayPaddle() => Play(paddlePages);
        public IEnumerator PlayPickup() => Play(pickupPages);

        /// <summary>Dim, stop the kayak, show each page until Continue, then put everything back.</summary>
        public IEnumerator Play(Page[] pages)
        {
            if (pages == null || pages.Length == 0 || panel == null) yield break;

            IsOpen = true;
            bool wasFrozen = kayak != null && kayak.IsFrozen;
            if (kayak != null) kayak.SetFrozen(true);
            bool wasPaused = GamePause.IsPaused;
            GamePause.Set(true); // trash can't be picked while the hint is open; pointing at buttons still works

            PlaceInFront();
            panel.SetActive(true);
            yield return Fade(dimAmount);

            for (int i = 0; i < pages.Length; i++)
            {
                ShowPage(pages[i]);
                continuePressed = false;
                yield return null; // the click that opened nothing should not count
                while (!continuePressed && !deskContinue.WasPressedThisFrame())
                {
                    Animate();
                    PlayerActivity.Report(); // no idle repeat of Sebastian's line while reading
                    yield return null;
                }
            }

            panel.SetActive(false);
            yield return Fade(0f);

            GamePause.Set(wasPaused);
            if (kayak != null) kayak.SetFrozen(wasFrozen);
            currentPage = null;
            IsOpen = false;
        }

        /// <summary>Close at once (tutorial skipped).</summary>
        public void Close()
        {
            if (!IsOpen) return;
            if (panel != null) panel.SetActive(false);
            if (dimmer != null) { dimmer.alpha = 0f; dimmer.gameObject.SetActive(false); }
            GamePause.Set(false);
            if (kayak != null) kayak.SetFrozen(false);
            currentPage = null;
            IsOpen = false;
        }

        void ShowPage(Page page)
        {
            currentPage = page;
            frameIndex = 0;
            frameTimer = 0f;
            bool italian = Localization.IsItalian;

            if (titleText != null)
            {
                string title = italian && !string.IsNullOrEmpty(page.titleItalian) ? page.titleItalian : page.titleEnglish;
                titleText.text = title;
                titleText.gameObject.SetActive(!string.IsNullOrEmpty(title));
            }
            if (bodyText != null)
                bodyText.text = italian && !string.IsNullOrEmpty(page.textItalian) ? page.textItalian : page.textEnglish;
            if (continueLabel != null)
                continueLabel.text = italian ? continueItalian : continueEnglish;

            bool hasFrames = page.frames != null && page.frames.Length > 0;
            if (picture != null)
            {
                picture.gameObject.SetActive(hasFrames);
                if (hasFrames) { picture.sprite = page.frames[0]; picture.preserveAspect = true; }
            }
        }

        void Animate()
        {
            if (currentPage == null || picture == null || currentPage.frames == null || currentPage.frames.Length < 2) return;
            frameTimer += Time.unscaledDeltaTime;
            if (frameTimer < currentPage.secondsPerFrame) return;
            frameTimer = 0f;
            frameIndex = (frameIndex + 1) % currentPage.frames.Length;
            picture.sprite = currentPage.frames[frameIndex];
        }

        void PlaceInFront()
        {
            if (!placeInFrontOfHead) return;
            var h = head != null ? head : Camera.main != null ? Camera.main.transform : null;
            if (h == null) return;
            var forward = h.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            var t = panel.transform;
            t.position = h.position + forward * distance + Vector3.up * heightOffset;
            t.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        IEnumerator Fade(float target)
        {
            if (dimmer == null) yield break;
            dimmer.gameObject.SetActive(true);
            float start = dimmer.alpha;
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                dimmer.alpha = Mathf.Lerp(start, target, t / fadeSeconds);
                yield return null;
            }
            dimmer.alpha = target;
            if (target <= 0.001f) dimmer.gameObject.SetActive(false);
        }
    }
}

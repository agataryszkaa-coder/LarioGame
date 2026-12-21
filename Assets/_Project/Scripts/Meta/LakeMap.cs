using System.Collections;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Trash;
using CleanWaters.UI;
using TMPro;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// The lake map (GDD "Lake map"): a small low-poly Lake Como seen from above, with one area per level.
    /// Opening: fade to black, the head camera then only draws the Overlay layer (map, hands, subtitles),
    /// so the kayak, HUD and lake disappear without moving anything; fade in. Closing does the reverse.
    /// The kayak is held still while the map is open.
    /// </summary>
    public class LakeMap : MonoBehaviour
    {
        const string FirstMapFlag = "MAP_INTRO_SAID";

        [SerializeField] GameObject mapRoot;
        [SerializeField] MapArea[] areas;
        [SerializeField] WorldButton closeButton;

        [Header("Kayak")]
        [SerializeField] Camera headCamera;
        [SerializeField] ScreenFader fader;
        [SerializeField] KayakMover kayak;
        [Tooltip("Layer the map, the hands and the subtitles are on: the only one drawn while the map is open.")]
        [SerializeField] int overlayLayer = 9;

        [Header("Preview card (appears beside the pointed area)")]
        [SerializeField] Transform previewCard;
        [SerializeField] TMP_Text previewTitle;
        [SerializeField] TMP_Text previewInfo;
        [SerializeField] TMP_Text previewStory;
        [SerializeField] TMP_Text previewStatus;
        [SerializeField] Vector2 previewOffset = new Vector2(0.75f, 0.35f);
        [Tooltip("Card background: grey for a locked area.")]
        [SerializeField] UnityEngine.UI.Graphic previewBackground;
        [SerializeField] Color previewLockedColor = new Color(0.55f, 0.58f, 0.6f);
        Color previewColor;
        bool previewColorKnown;

        int savedMask;
        bool kayakWasFrozen;
        HandPointer[] pointers;
        bool[] pointersAllowedTrash;

        public bool IsOpen { get; private set; }
        /// <summary>A fade is running: clicks are ignored.</summary>
        public bool IsBusy { get; private set; }
        public MapArea PreviewArea { get; private set; }
        public System.Collections.Generic.IReadOnlyList<MapArea> Areas => areas;
        public string PreviewInfoText => previewInfo.text;
        public string PreviewStatusText => previewStatus.text;

        public event System.Action Opened;
        public event System.Action Closed;

        Narrator Narrator => Narrator.Instance;

        void Awake()
        {
            mapRoot.SetActive(false);
            previewCard.gameObject.SetActive(false);
            pointers = kayak != null ? kayak.GetComponentsInChildren<HandPointer>(true) : new HandPointer[0];
            pointersAllowedTrash = new bool[pointers.Length];
        }

        void OnEnable() => closeButton.Clicked += Close;
        void OnDisable() => closeButton.Clicked -= Close;

        public void Open()
        {
            if (IsOpen || IsBusy) return;
            StartCoroutine(OpenRoutine());
        }

        public void Close()
        {
            if (!IsOpen || IsBusy) return;
            StartCoroutine(CloseRoutine());
        }

        IEnumerator OpenRoutine()
        {
            IsBusy = true;
            yield return fader.FadeOut();

            kayakWasFrozen = kayak.IsFrozen;
            kayak.SetFrozen(true);
            for (int i = 0; i < pointers.Length; i++)
            {
                pointersAllowedTrash[i] = pointers[i].AllowTrash;
                pointers[i].AllowTrash = false;
            }
            savedMask = headCamera.cullingMask;
            headCamera.cullingMask = 1 << overlayLayer;

            RefreshAreas();
            previewCard.gameObject.SetActive(false);
            PreviewArea = null;
            mapRoot.SetActive(true);
            IsOpen = true;

            yield return fader.FadeIn();
            IsBusy = false;
            Opened?.Invoke();

            // Before Lecco is done: "Four days, four towns. We start from Lecco."
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            bool leccoDone = config != null && config.levels.Length > 0 && GameSession.IsFinished(config.levels[0].id);
            if (!leccoDone && GameSession.MarkFlag(FirstMapFlag)) Narrator?.Say("SEB_MAP_01");
        }

        IEnumerator CloseRoutine()
        {
            IsBusy = true;
            yield return fader.FadeOut();

            mapRoot.SetActive(false);
            IsOpen = false;
            headCamera.cullingMask = savedMask;
            for (int i = 0; i < pointers.Length; i++) pointers[i].AllowTrash = pointersAllowedTrash[i];
            kayak.SetFrozen(kayakWasFrozen);

            yield return fader.FadeIn();
            IsBusy = false;
            Closed?.Invoke();
        }

        /// <summary>Set every area to locked / open / finished from the save.</summary>
        public void RefreshAreas()
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.Config == null) return;
            string[] ids = manager.Config.LevelIds();
            foreach (var area in areas)
            {
                if (area.Level == null) continue;
                int index = manager.Config.IndexOfLevel(area.Level.id);
                var state = GameSession.IsFinished(area.Level.id) ? MapArea.State.Finished
                    : GameSession.IsUnlocked(ids, index) ? MapArea.State.Open
                    : MapArea.State.Locked;
                area.Refresh(state, GameSession.HasTreasure(area.Level.id), manager.CanLoad(area.Level));
            }
        }

        /// <summary>Point + trigger on an area: load its level if it is open.</summary>
        public void Choose(MapArea area)
        {
            if (!IsOpen || IsBusy || area == null) return;
            if (area.CurrentState == MapArea.State.Locked)
            {
                SayIfQuiet("MAP_LOCKED");
                return;
            }
            if (!area.CanLoad) return; // level not built yet ("coming soon" on the card)
            StartCoroutine(LoadRoutine(area));
        }

        /// <summary>Fade and load a story scene (the night interlude marker).</summary>
        public void LoadScene(string sceneName)
        {
            if (!IsOpen || IsBusy) return;
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        IEnumerator LoadSceneRoutine(string sceneName)
        {
            IsBusy = true;
            Narrator?.StopAll();
            yield return fader.FadeOut();
            GameManager.Instance.LoadScene(sceneName);
        }

        IEnumerator LoadRoutine(MapArea area)
        {
            IsBusy = true;
            Narrator?.StopAll();
            yield return fader.FadeOut();
            GameManager.Instance.LoadLevel(area.Level);
        }

        public void ShowPreview(MapArea area)
        {
            PreviewArea = area;
            var level = area.Level;

            previewTitle.text = level.GetName(Localization.IsItalian);
            int seconds = Mathf.RoundToInt(level.timeLimit);
            previewInfo.text = Format("UI_MAP_PREVIEW", $"{seconds / 60}:{seconds % 60:00}", level.previewTrashCount);
            previewStory.text = string.IsNullOrEmpty(level.previewLineId) ? "" : Localization.Get(level.previewLineId);
            previewStatus.text = StatusText(area);
            if (previewBackground != null)
            {
                if (!previewColorKnown) { previewColor = previewBackground.color; previewColorKnown = true; }
                previewBackground.color = area.CurrentState == MapArea.State.Locked ? previewLockedColor : previewColor;
            }

            // Beside the area, on the side toward the middle of the map, turned to the player.
            Vector3 local = mapRoot.transform.InverseTransformPoint(area.transform.position);
            float side = local.x > 0.2f ? -1f : 1f;
            Transform root = mapRoot.transform;
            previewCard.position = area.transform.position + root.right * (side * previewOffset.x) + root.up * previewOffset.y;
            previewCard.rotation = Quaternion.LookRotation(previewCard.position - headCamera.transform.position, Vector3.up);
            previewCard.gameObject.SetActive(true);

            // No text without voice (GDD): the story is read; locked areas only say "Locked".
            SayIfQuiet(area.CurrentState == MapArea.State.Locked ? "MAP_LOCKED" : level.previewLineId);
        }

        public void HidePreview(MapArea area)
        {
            if (PreviewArea != area) return;
            PreviewArea = null;
            previewCard.gameObject.SetActive(false);
        }

        static string StatusText(MapArea area)
        {
            if (area.CurrentState == MapArea.State.Locked) return Localization.Get("UI_LOCKED");
            if (!area.CanLoad) return Localization.Get("UI_COMING_SOON");
            var p = GameSession.GetLevel(area.Level.id);
            return p.bestOutcome >= 0 ? Format("UI_BEST", p.bestCollected, p.bestTotal) : "";
        }

        void SayIfQuiet(string lineId)
        {
            var n = Narrator;
            if (n == null || string.IsNullOrEmpty(lineId) || n.IsSpeaking || n.QueuedCount > 0) return;
            n.Say(lineId);
        }

        static string Format(string id, params object[] args)
        {
            string text = Localization.Get(id);
            try { return string.Format(text, args); }
            catch (System.FormatException) { return text; }
        }
    }
}

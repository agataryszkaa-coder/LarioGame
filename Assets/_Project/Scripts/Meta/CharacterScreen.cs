using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.UI;
using TMPro;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// Characters screen (GDD "Characters screen"): 3 characters, not bought in grey.
    /// Pressing one opens a pop-up with the model turning slowly, the name, two bars out of 6
    /// and an Upgrade button under each bar (100 coins per step), plus Buy or Choose.
    /// Locked characters say their price aloud. Not enough coins: Sebastian says so.
    /// </summary>
    public class CharacterScreen : MonoBehaviour
    {
        const string FirstTimeFlag = "CHARACTERS_INTRO_SAID";

        [SerializeField] GameObject screen;
        [SerializeField] KayakMover kayak;
        [SerializeField] TMP_Text coinsText;
        [Tooltip("Parent of the tiles: hidden while the pop-up is open, so the pointer cannot hit tiles behind it.")]
        [SerializeField] GameObject tilesRoot;
        [SerializeField] CharacterTile[] tiles;
        [SerializeField] WorldButton closeButton;
        [Tooltip("Hidden while the screen is open (e.g. the recap board in the same spot).")]
        [SerializeField] GameObject[] hideWhileOpen;

        [Header("Pop-up")]
        [SerializeField] GameObject popup;
        [SerializeField] TMP_Text popupName;
        [SerializeField] TMP_Text popupKind;
        [SerializeField] Transform modelStand;
        [SerializeField] SegmentBar speedBar;
        [SerializeField] SegmentBar overviewBar;
        [SerializeField] WorldButton speedUpgrade;
        [SerializeField] WorldButton overviewUpgrade;
        [SerializeField] WorldButton actionButton;
        [SerializeField] WorldButton popupClose;

        [Header("Pop-up page (new design, optional)")]
        [Tooltip("Hidden while the pop-up page is open (e.g. the screen title and its X), so only one page shows.")]
        [SerializeField] GameObject[] hideWhilePopup;
        [Tooltip("'Lvl 1/6' texts.")]
        [SerializeField] TMP_Text speedLevelText;
        [SerializeField] TMP_Text overviewLevelText;
        [Tooltip("Grey picture of the action button when the character is already in use. Empty = colour only.")]
        [SerializeField] Sprite actionInUseSprite;
        [Tooltip("On: upgrade buttons show only the price (the arrow is in the picture).")]
        [SerializeField] bool compactUpgradeLabels;
        [Tooltip("Every 3D model is scaled to this height on the stand (stand units). 0 = keep the model's own size.")]
        [SerializeField, Min(0f)] float modelHeight;

        Sprite actionNormal, actionHover;
        bool actionSpritesKnown;
        bool kayakWasFrozen;
        bool[] hiddenWereActive;
        GameObject model;

        public bool IsOpen => screen.activeSelf;
        public CharacterData PopupCharacter { get; private set; }
        public bool IsPopupOpen => popup.activeSelf;
        public System.Collections.Generic.IReadOnlyList<CharacterTile> Tiles => tiles;
        public string ActionLabel => Label(actionButton).text;
        public SegmentBar SpeedBar => speedBar;
        public SegmentBar OverviewBar => overviewBar;

        Narrator Narrator => Narrator.Instance;
        GameConfig Config => GameManager.Instance != null ? GameManager.Instance.Config : null;

        void Awake()
        {
            screen.SetActive(false);
            popup.SetActive(false);
            hiddenWereActive = new bool[hideWhileOpen.Length];
            foreach (var tile in tiles)
            {
                var t = tile;
                t.Button.Clicked += () => OnTile(t); // tiles live and die with this screen
            }
        }

        void OnEnable()
        {
            closeButton.Clicked += Close;
            popupClose.Clicked += ClosePopup;
            speedUpgrade.Clicked += UpgradeSpeed;
            overviewUpgrade.Clicked += UpgradeOverview;
            actionButton.Clicked += BuyOrChoose;
            GameSession.Changed += Refresh;
        }

        void OnDisable()
        {
            closeButton.Clicked -= Close;
            popupClose.Clicked -= ClosePopup;
            speedUpgrade.Clicked -= UpgradeSpeed;
            overviewUpgrade.Clicked -= UpgradeOverview;
            actionButton.Clicked -= BuyOrChoose;
            GameSession.Changed -= Refresh;
        }

        public void Open()
        {
            if (IsOpen) return;
            var config = Config;
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].Bind(config != null && i < config.characters.Length ? config.characters[i] : null);

            kayakWasFrozen = kayak.IsFrozen;
            kayak.SetFrozen(true);
            for (int i = 0; i < hideWhileOpen.Length; i++)
            {
                hiddenWereActive[i] = hideWhileOpen[i].activeSelf;
                hideWhileOpen[i].SetActive(false);
            }

            popup.SetActive(false);
            screen.SetActive(true);
            Refresh();

            if (GameSession.MarkFlag(FirstTimeFlag)) Narrator?.Say("SEB_CHAR_01");
        }

        public void Close()
        {
            if (!IsOpen) return;
            ClosePopup();
            screen.SetActive(false);
            for (int i = 0; i < hideWhileOpen.Length; i++)
                if (hiddenWereActive[i]) hideWhileOpen[i].SetActive(true);
            kayak.SetFrozen(kayakWasFrozen);
        }

        /// <summary>Press a character: open its pop-up; a locked one also says its price.</summary>
        public void OnTile(CharacterTile tile)
        {
            if (tile.Character == null) return;
            if (!GameSession.Owns(tile.Character))
                Narrator?.Interrupt("SEB_CHAR_PRICE_01", tile.Character.price);
            ShowPopup(tile.Character);
        }

        public void ShowPopup(CharacterData character)
        {
            PopupCharacter = character;
            if (model != null) Destroy(model);
            if (character.previewModel != null)
                model = Instantiate(character.previewModel, modelStand, false);
            tilesRoot.SetActive(false);
            SetHiddenForPopup(true);
            popup.SetActive(true);
            if (model != null) FitModel(model);
            Refresh();
        }

        public void ClosePopup()
        {
            if (model != null) Destroy(model);
            model = null;
            PopupCharacter = null;
            popup.SetActive(false);
            SetHiddenForPopup(false);
            tilesRoot.SetActive(true);
        }

        void SetHiddenForPopup(bool hidden)
        {
            if (hideWhilePopup == null) return;
            foreach (var go in hideWhilePopup)
                if (go != null) go.SetActive(!hidden);
        }

        /// <summary>Scale the model to modelHeight and stand it on the stand, centred (models come in any size).</summary>
        void FitModel(GameObject m)
        {
            if (modelHeight <= 0f) return;
            var renderers = m.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = GetBounds(renderers);
            float height = b.size.y / Mathf.Max(0.0001f, modelStand.lossyScale.y);
            if (height < 0.0001f) return;
            float scale = PopupCharacter != null ? PopupCharacter.previewScale : 1f;
            m.transform.localScale *= modelHeight * scale / height;
            b = GetBounds(renderers);
            m.transform.position += modelStand.position - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        static Bounds GetBounds(Renderer[] renderers)
        {
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        public void BuyOrChoose()
        {
            var c = PopupCharacter;
            if (c == null) return;
            if (!GameSession.Owns(c))
            {
                var result = GameSession.Buy(c);
                if (result == GameSession.PurchaseResult.NotEnoughCoins) Narrator?.Interrupt("SEB_CHAR_02");
                else if (result == GameSession.PurchaseResult.Done) GameSession.Select(c); // bought = use it now
            }
            else
            {
                GameSession.Select(c);
            }
            Refresh();
        }

        public void UpgradeSpeed() => Upgrade(GameSession.Stat.Speed);
        public void UpgradeOverview() => Upgrade(GameSession.Stat.Overview);

        void Upgrade(GameSession.Stat stat)
        {
            if (PopupCharacter == null) return;
            if (GameSession.Upgrade(PopupCharacter, stat) == GameSession.PurchaseResult.NotEnoughCoins)
                Narrator?.Interrupt("SEB_CHAR_02");
            Refresh();
        }

        void Refresh()
        {
            if (!IsOpen) return;
            coinsText.SetText("{0}", GameSession.Coins);

            var selected = GameManager.Instance != null ? GameManager.Instance.SelectedCharacter : null;
            foreach (var tile in tiles) tile.Refresh(tile.Character != null && tile.Character == selected);

            var c = PopupCharacter;
            if (c == null) return;
            bool owned = GameSession.Owns(c);
            popupName.text = Localization.Get(c.nameLineId);
            popupKind.text = Localization.Get(c.kindLineId);

            int speed = GameSession.GetStat(c, GameSession.Stat.Speed);
            int overview = GameSession.GetStat(c, GameSession.Stat.Overview);
            speedBar.SetValue(speed);
            overviewBar.SetValue(overview);
            SetUpgradeButton(speedUpgrade, owned, speed >= c.maxLevel, c.upgradeCost, compactUpgradeLabels);
            SetUpgradeButton(overviewUpgrade, owned, overview >= c.maxLevel, c.upgradeCost, compactUpgradeLabels);
            if (speedLevelText != null) speedLevelText.text = $"Lvl {speed}/{c.maxLevel}";
            if (overviewLevelText != null) overviewLevelText.text = $"Lvl {overview}/{c.maxLevel}";

            if (actionInUseSprite != null)
            {
                if (!actionSpritesKnown) { actionNormal = actionButton.NormalSprite; actionHover = actionButton.HoverSprite; actionSpritesKnown = true; }
                bool inUse = owned && c == selected;
                actionButton.SetSprites(inUse ? actionInUseSprite : actionNormal, inUse ? null : actionHover);
            }

            // Buy (price) / Choose / Chosen. Buy stays pressable without enough coins: Sebastian explains.
            if (!owned)
            {
                Label(actionButton).text = string.Format(Localization.Get("UI_BUY"), c.price);
                actionButton.Interactable = true;
            }
            else if (c == selected)
            {
                Label(actionButton).text = Localization.Get("UI_SELECTED");
                actionButton.Interactable = false;
            }
            else
            {
                Label(actionButton).text = Localization.Get("UI_SELECT");
                actionButton.Interactable = true;
            }
        }

        static void SetUpgradeButton(WorldButton button, bool owned, bool atMax, int cost, bool compact)
        {
            button.gameObject.SetActive(owned); // upgrades only for characters you have
            button.Interactable = !atMax;
            Label(button).text = atMax ? Localization.Get("UI_MAX")
                : compact ? cost.ToString()
                : string.Format(Localization.Get("UI_UPGRADE"), cost);
        }

        static TMP_Text Label(WorldButton button) => button.GetComponentInChildren<TMP_Text>(true);
    }
}

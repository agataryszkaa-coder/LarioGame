using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanWaters.Meta
{
    /// <summary>
    /// Settings (GDD "Accessibility settings" + "Audio"): simple mode, auto-paddle, waves, vibration,
    /// comfort vignette, subtitle size S/M/L, voice / music / effects volume, language.
    /// Opened with the menu button (left controller; desk: F10) anywhere, or the gear button on the bow.
    /// The game pauses while it is open (GDD controls: "Pause = Menu button"). Every change is saved at once.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [System.Serializable]
        public class Toggle
        {
            public WorldButton button;
            [Tooltip("Shows On / Off.")]
            public LocalizedText state;
            [Tooltip("Lit while on.")]
            public GameObject onMark;
        }

        [SerializeField] GameObject screen;
        [SerializeField] KayakMover kayak;
        [SerializeField] WorldButton openButton;
        [SerializeField] WorldButton closeButton;
        [SerializeField] LakeMap lakeMap;
        [SerializeField] CharacterScreen characters;
        [Tooltip("Hidden while the screen is open (boards in the same spot).")]
        [SerializeField] GameObject[] hideWhileOpen;
        [SerializeField] InputAction menuButton = new InputAction("Menu", InputActionType.Button);

        [Header("Switches")]
        [SerializeField] Toggle simpleMode;
        [SerializeField] Toggle autoPaddle;
        [SerializeField] Toggle waves;
        [SerializeField] Toggle haptics;
        [SerializeField] Toggle vignette;

        [Header("Subtitles S / M / L")]
        [SerializeField] WorldButton[] subtitleButtons;
        [SerializeField] GameObject[] subtitleMarks;

        [Header("Volume: voice, music, effects")]
        [SerializeField] WorldButton[] volumeDown;
        [SerializeField] WorldButton[] volumeUp;
        [SerializeField] SegmentBar[] volumeBars;

        [Header("Language: Italiano, English")]
        [SerializeField] WorldButton[] languageButtons;
        [SerializeField] GameObject[] languageMarks;
        [Tooltip("Optional ITA/ENG switch (new design): one button that flips the language. Its On Mark shows while English.")]
        [SerializeField] WorldButton languageSwitch;
        [SerializeField] GameObject languageSwitchOnMark;

        static readonly string[] DefaultMenuBindings =
        {
            "<XRController>{LeftHand}/menuButton",
            "<Keyboard>/f10",
        };

        static readonly SoundChannel[] Channels = { SoundChannel.Voice, SoundChannel.Music, SoundChannel.Effects };

        bool kayakWasFrozen;
        bool[] hiddenWereActive;
        float timeScaleBefore = 1f;

        public bool IsOpen => screen.activeSelf;
        public Toggle SimpleMode => simpleMode;
        public Toggle AutoPaddle => autoPaddle;
        public Toggle Waves => waves;
        public Toggle Haptics => haptics;
        public Toggle Vignette => vignette;
        public WorldButton OpenButton => openButton;
        public WorldButton CloseButton => closeButton;
        public WorldButton[] SubtitleButtons => subtitleButtons;
        public WorldButton[] VolumeDown => volumeDown;
        public WorldButton[] VolumeUp => volumeUp;
        public SegmentBar[] VolumeBars => volumeBars;
        public WorldButton[] LanguageButtons => languageButtons;

        public event System.Action Opened;
        public event System.Action Closed;

        void Awake()
        {
            if (menuButton.bindings.Count == 0)
                foreach (var path in DefaultMenuBindings)
                    menuButton.AddBinding(path);
            hiddenWereActive = new bool[hideWhileOpen.Length];
            screen.SetActive(false);

            Bind(simpleMode, () => GameSettings.SimpleMode = !GameSettings.SimpleMode);
            Bind(autoPaddle, () => GameSettings.AutoPaddle = !GameSettings.AutoPaddle);
            Bind(waves, () => GameSettings.WavesOn = !GameSettings.WavesOn);
            Bind(haptics, () => GameSettings.HapticsOn = !GameSettings.HapticsOn);
            Bind(vignette, () => GameSettings.VignetteOn = !GameSettings.VignetteOn);
            for (int i = 0; i < subtitleButtons.Length; i++)
            {
                int size = i;
                subtitleButtons[i].Clicked += () => GameSettings.SubtitleSize = size;
            }
            for (int i = 0; i < Channels.Length; i++)
            {
                var channel = Channels[i];
                volumeDown[i].Clicked += () => GameSettings.StepVolume(channel, -1);
                volumeUp[i].Clicked += () => GameSettings.StepVolume(channel, +1);
            }
            if (languageButtons.Length > 0 && languageButtons[0] != null) languageButtons[0].Clicked += () => Localization.SetLanguage(Language.Italian);
            if (languageButtons.Length > 1 && languageButtons[1] != null) languageButtons[1].Clicked += () => Localization.SetLanguage(Language.English);
            if (languageSwitch != null)
                languageSwitch.Clicked += () => Localization.SetLanguage(Localization.IsItalian ? Language.English : Language.Italian);
        }

        static void Bind(Toggle toggle, System.Action flip) => toggle.button.Clicked += () => flip();

        void OnEnable()
        {
            menuButton.Enable();
            openButton.Clicked += Open;
            closeButton.Clicked += Close;
            GameSession.Changed += Refresh;
            Localization.LanguageChanged += OnLanguageChanged;
            if (lakeMap != null)
            {
                lakeMap.Opened += HideOpenButton;
                lakeMap.Closed += ShowOpenButton;
            }
        }

        void OnDisable()
        {
            menuButton.Disable();
            openButton.Clicked -= Open;
            closeButton.Clicked -= Close;
            GameSession.Changed -= Refresh;
            Localization.LanguageChanged -= OnLanguageChanged;
            if (lakeMap != null)
            {
                lakeMap.Opened -= HideOpenButton;
                lakeMap.Closed -= ShowOpenButton;
            }
            if (IsOpen) Close(); // never leave the game paused
        }

        void Update()
        {
            if (!menuButton.WasPressedThisFrame()) return;
            if (IsOpen) Close();
            else Open();
        }

        void HideOpenButton() => openButton.gameObject.SetActive(false);

        void ShowOpenButton() => openButton.gameObject.SetActive(true);

        void OnLanguageChanged(Language _) => Refresh();

        /// <summary>Open and pause. Not while the lake map is open or fading (it draws only its own layer).</summary>
        public void Open()
        {
            if (IsOpen) return;
            if (lakeMap != null && (lakeMap.IsOpen || lakeMap.IsBusy)) return;
            if (characters != null && characters.IsOpen) characters.Close();

            kayakWasFrozen = kayak.IsFrozen;
            kayak.SetFrozen(true);
            for (int i = 0; i < hideWhileOpen.Length; i++)
            {
                hiddenWereActive[i] = hideWhileOpen[i] != null && hideWhileOpen[i].activeSelf;
                if (hideWhileOpen[i] != null) hideWhileOpen[i].SetActive(false);
            }
            screen.SetActive(true);
            Refresh();

            timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;      // the timer, Sebastian and the lake wait
            AudioListener.pause = true;
            GamePause.Set(true);      // picking trash, skipping and the repeat button wait too
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.SetActive(false);
            for (int i = 0; i < hideWhileOpen.Length; i++)
                if (hiddenWereActive[i] && hideWhileOpen[i] != null) hideWhileOpen[i].SetActive(true);
            kayak.SetFrozen(kayakWasFrozen);
            Time.timeScale = timeScaleBefore;
            AudioListener.pause = false;
            GamePause.Set(false);
            Closed?.Invoke();
        }

        public void Refresh()
        {
            if (!IsOpen) return;
            Show(simpleMode, GameSettings.SimpleMode);
            Show(autoPaddle, GameSettings.AutoPaddle);
            Show(waves, GameSettings.WavesOn);
            Show(haptics, GameSettings.HapticsOn);
            Show(vignette, GameSettings.VignetteOn);
            for (int i = 0; i < subtitleMarks.Length; i++) subtitleMarks[i].SetActive(i == GameSettings.SubtitleSize);
            for (int i = 0; i < Channels.Length; i++)
            {
                int step = GameSettings.VolumeStep(Channels[i]);
                volumeBars[i].SetValue(step);
                volumeDown[i].Interactable = step > 0;
                volumeUp[i].Interactable = step < GameSettings.VolumeSteps;
            }
            if (languageMarks.Length > 0 && languageMarks[0] != null) languageMarks[0].SetActive(Localization.IsItalian);
            if (languageMarks.Length > 1 && languageMarks[1] != null) languageMarks[1].SetActive(!Localization.IsItalian);
            if (languageSwitchOnMark != null) languageSwitchOnMark.SetActive(!Localization.IsItalian);
        }

        static void Show(Toggle toggle, bool on)
        {
            if (toggle.state != null) toggle.state.LineId = on ? "UI_ON" : "UI_OFF";
            if (toggle.onMark != null) toggle.onMark.SetActive(on);
        }
    }
}

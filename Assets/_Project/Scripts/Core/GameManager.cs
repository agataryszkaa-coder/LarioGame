using CleanWaters.Dialogue;
using CleanWaters.Level;
using CleanWaters.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanWaters.Core
{
    /// <summary>
    /// Lives for the whole game (DontDestroyOnLoad). Made automatically before the first scene loads,
    /// so pressing Play in ANY scene works. It:
    ///  - loads <see cref="GameConfig"/> (Resources) and the dialogue lines,
    ///  - loads the save into <see cref="GameSession"/> and writes it back after every change
    ///    (at most once per <see cref="saveDelay"/>, and always when the app is paused or closed),
    ///  - keeps the language in the save,
    ///  - loads levels.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        [SerializeField, Min(0f)] float saveDelay = 0.5f;

        public static GameManager Instance { get; private set; }

        public GameConfig Config { get; private set; }

        /// <summary>The chosen character, or the free one if nothing valid is chosen.</summary>
        public CharacterData SelectedCharacter
        {
            get
            {
                if (Config == null) return null;
                var c = Config.FindCharacter(GameSession.SelectedCharacterId);
                return c != null && GameSession.Owns(c) ? c : Config.DefaultCharacter;
            }
        }

        /// <summary>Times the save was written (tests).</summary>
        public int SaveCount { get; private set; }

        bool dirty;
        float saveAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            new GameObject("Game Manager").AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Config = Resources.Load<GameConfig>(GameConfig.ResourcePath);
            if (Config == null)
                Debug.LogError("[GameManager] Resources/GameConfig.asset is missing. Run Clean Waters → Setup → Build Greybox Content.");
            else
                Localization.Initialize(Config.dialogue);

            GameSession.Load(SaveFile.Load(SaveFile.Path));
            Localization.SetLanguage(GameSession.Data.language == "en" ? Language.English : Language.Italian);

            GameSession.Changed += MarkDirty;
            Localization.LanguageChanged += OnLanguageChanged;
            dirty = false;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            GameSession.Changed -= MarkDirty;
            Localization.LanguageChanged -= OnLanguageChanged;
            Instance = null;
        }

        void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DebugKeys();
#endif
            if (dirty && Time.unscaledTime >= saveAt) SaveNow();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && dirty) SaveNow(); // Quest: taking the headset off pauses the app
        }

        void OnApplicationQuit()
        {
            if (dirty) SaveNow();
        }

        void MarkDirty()
        {
            if (!dirty) saveAt = Time.unscaledTime + saveDelay;
            dirty = true;
        }

        void OnLanguageChanged(Language language) => GameSession.SetLanguageCode(language == Language.English ? "en" : "it");

        public void SaveNow()
        {
            dirty = false;
            if (SaveFile.Save(SaveFile.Path, GameSession.Data)) SaveCount++;
        }

        // ------------------------------------------------------------------ levels

        public bool CanLoad(LevelData level) =>
            level != null && !string.IsNullOrEmpty(level.sceneName) && Application.CanStreamedLevelBeLoaded(level.sceneName);

        public void LoadLevel(LevelData level)
        {
            if (!CanLoad(level))
            {
                Debug.LogWarning($"[GameManager] Level '{level?.id}' has no scene in Build Settings yet.");
                return;
            }
            if (dirty) SaveNow();
            SceneManager.LoadScene(level.sceneName);
        }

        /// <summary>Load any scene from Build Settings (story scenes). Saves first.</summary>
        public void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning($"[GameManager] Scene '{sceneName}' is not in Build Settings.");
                return;
            }
            if (dirty) SaveNow();
            SceneManager.LoadScene(sceneName);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Desk keys (the XR simulator uses most letters): F9 = +100 coins.
        static void DebugKeys()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f9Key.wasPressedThisFrame) GameSession.AddCoins(100);
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;
    }
}

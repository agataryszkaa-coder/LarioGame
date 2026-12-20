using CleanWaters.UI;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// The two buttons next to the mini-map on the bow: Characters and Lake map (GDD "HUD").
    /// They can be used between levels only: a level hides them while it runs and shows them at the end.
    /// </summary>
    public class KayakMenus : MonoBehaviour
    {
        [SerializeField] LakeMap lakeMap;
        [SerializeField] CharacterScreen characters;
        [SerializeField] WorldButton mapButton;
        [SerializeField] WorldButton charactersButton;
        [Tooltip("Shown at start (free paddling scenes). A LevelFlow hides them while the level runs.")]
        [SerializeField] bool availableAtStart = true;

        public LakeMap LakeMap => lakeMap;
        public CharacterScreen Characters => characters;
        public SettingsScreen Settings => GetComponentInChildren<SettingsScreen>(true);
        public bool Available { get; private set; }

        void Awake() => SetAvailable(availableAtStart);

        void OnEnable()
        {
            mapButton.Clicked += OpenMap;
            charactersButton.Clicked += OpenCharacters;
            lakeMap.Opened += HideButtons;
            lakeMap.Closed += RestoreButtons;
        }

        void OnDisable()
        {
            mapButton.Clicked -= OpenMap;
            charactersButton.Clicked -= OpenCharacters;
            lakeMap.Opened -= HideButtons;
            lakeMap.Closed -= RestoreButtons;
        }

        [Tooltip("Off: during a level the buttons stay on the dashboard, dimmed and not clickable. On: they disappear.")]
        [SerializeField] bool hideWhileUnavailable = false;
        [Tooltip("On: Characters and Lake map stay clickable while a level runs.")]
        [SerializeField] bool usableDuringLevels = true;

        public bool UsableDuringLevels => usableDuringLevels;

        public void SetAvailable(bool available)
        {
            Available = available;
            foreach (var b in new[] { mapButton, charactersButton })
            {
                b.gameObject.SetActive(available || !hideWhileUnavailable);
                b.Interactable = available;
            }
        }

        public void OpenMap()
        {
            if (Settings != null && Settings.IsOpen) Settings.Close(); // the map draws only its own layer
            if (characters.IsOpen) characters.Close();
            lakeMap.Open();
        }

        public void OpenCharacters()
        {
            if (lakeMap.IsOpen || lakeMap.IsBusy) return;
            if (Settings != null && Settings.IsOpen) Settings.Close();
            characters.Open();
        }

        void HideButtons()
        {
            mapButton.gameObject.SetActive(false);
            charactersButton.gameObject.SetActive(false);
        }

        void RestoreButtons() => SetAvailable(Available);
    }
}

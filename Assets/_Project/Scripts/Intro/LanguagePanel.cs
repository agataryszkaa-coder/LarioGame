using CleanWaters.Dialogue;
using CleanWaters.UI;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// Scene 0 (GDD "Language and comfort"): a floating panel with two big buttons,
    /// Italiano and English, each with a speaker icon. Point + trigger to choose.
    /// The choice is saved by the GameManager (it listens to the language change).
    /// </summary>
    public class LanguagePanel : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] WorldButton italianButton;
        [SerializeField] WorldButton englishButton;

        public bool IsShowing => panel.activeSelf;
        public WorldButton ItalianButton => italianButton;
        public WorldButton EnglishButton => englishButton;

        /// <summary>Raised once a language is chosen.</summary>
        public event System.Action<Language> Chosen;

        void Awake()
        {
            italianButton.Clicked += () => Choose(Language.Italian);
            englishButton.Clicked += () => Choose(Language.English);
        }

        public void Show() => panel.SetActive(true);

        public void Hide() => panel.SetActive(false);

        public void Choose(Language language)
        {
            if (!IsShowing) return;
            Localization.SetLanguage(language);
            Hide();
            Chosen?.Invoke(language);
        }
    }
}

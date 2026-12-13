using CleanWaters.Dialogue;
using TMPro;
using UnityEngine;

namespace CleanWaters.UI
{
    /// <summary>A text that shows a line from the CSV and updates when the language changes.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] string lineId;

        TMP_Text label;

        public string LineId
        {
            get => lineId;
            set { lineId = value; Refresh(); }
        }

        void Awake() => label = GetComponent<TMP_Text>();

        void OnEnable()
        {
            Localization.LanguageChanged += OnLanguageChanged;
            Refresh();
        }

        void OnDisable() => Localization.LanguageChanged -= OnLanguageChanged;

        void OnLanguageChanged(Language _) => Refresh();

        void Refresh()
        {
            if (label == null || string.IsNullOrEmpty(lineId) || !Localization.IsLoaded) return;
            label.text = Localization.Get(lineId);
        }
    }
}

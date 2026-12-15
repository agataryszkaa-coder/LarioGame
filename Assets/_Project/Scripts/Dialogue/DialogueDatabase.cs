using System.Collections.Generic;
using UnityEngine;

namespace CleanWaters.Dialogue
{
    /// <summary>
    /// The link between the dialogue CSV, the voice recordings and the speaker colours.
    ///
    /// - P edits the CSV (Localization/Dialogue.csv) outside Unity.
    /// - Voice files go in Audio/Voice/IT and Audio/Voice/EN, named like SEB_INTRO_01_IT.ogg.
    ///   The voice list below is filled in AUTOMATICALLY when files are added (see VoiceLibraryUpdater).
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueDatabase", menuName = "Clean Waters/Dialogue Database")]
    public class DialogueDatabase : ScriptableObject
    {
        [System.Serializable]
        public struct VoiceClip
        {
            public string lineId;
            public Language language;
            public AudioClip clip;
        }

        [System.Serializable]
        public struct SpeakerStyle
        {
            [Tooltip("Exactly as written in the CSV 'speaker' column.")]
            public string speaker;
            [Tooltip("Name shown in the subtitle. Empty = no name (for the narrator).")]
            public string displayName;
            public Color color;
        }

        [Tooltip("The dialogue CSV: id, speaker, it, en.")]
        public TextAsset csv;

        public List<SpeakerStyle> speakers = new List<SpeakerStyle>();

        [Tooltip("Filled automatically from Audio/Voice/IT and Audio/Voice/EN. Do not edit by hand.")]
        public List<VoiceClip> voiceClips = new List<VoiceClip>();

        Dictionary<(string, Language), AudioClip> clipLookup;

        public DialogueTable LoadTable() => DialogueTable.FromCsv(csv != null ? csv.text : string.Empty);

        /// <summary>The recording for this line and language, or null if it is not recorded yet.</summary>
        public AudioClip GetClip(string lineId, Language language)
        {
            if (clipLookup == null)
            {
                clipLookup = new Dictionary<(string, Language), AudioClip>();
                foreach (var v in voiceClips)
                    if (v.clip != null && !string.IsNullOrEmpty(v.lineId))
                        clipLookup[(v.lineId, v.language)] = v.clip;
            }
            return clipLookup.TryGetValue((lineId, language), out var clip) ? clip : null;
        }

        public bool TryGetSpeaker(string speaker, out SpeakerStyle style)
        {
            foreach (var s in speakers)
            {
                if (string.Equals(s.speaker, speaker, System.StringComparison.OrdinalIgnoreCase))
                {
                    style = s;
                    return true;
                }
            }
            style = default;
            return false;
        }

        // Rebuild the lookup when the asset changes (new voice files, edits in the Inspector).
        void OnValidate() => clipLookup = null;
        void OnEnable() => clipLookup = null;
    }
}

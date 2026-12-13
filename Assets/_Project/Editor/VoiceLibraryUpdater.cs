using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CleanWaters.Dialogue;
using UnityEditor;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Keeps DialogueDatabase.voiceClips in sync with the files in Audio/Voice/IT and Audio/Voice/EN.
    /// File name rule: LINEID_IT.ogg / LINEID_EN.wav (e.g. SEB_INTRO_01_IT.ogg).
    /// Runs by itself whenever audio files are added, moved or deleted there.
    /// Menu: Clean Waters → Dialogue → …
    /// </summary>
    public class VoiceLibraryUpdater : AssetPostprocessor
    {
        public const string VoiceRoot = "Assets/_Project/Audio/Voice";
        public const string DatabasePath = "Assets/_Project/Data/DialogueDatabase.asset";

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool touched = imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => p.StartsWith(VoiceRoot));
            if (touched)
                EditorApplication.delayCall += () => Refresh(log: false);
        }

        [MenuItem("Clean Waters/Dialogue/Refresh Voice Library")]
        public static void RefreshMenu() => Refresh(log: true);

        public static void Refresh(bool log)
        {
            var db = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(DatabasePath);
            if (db == null) return;

            var clips = new List<DialogueDatabase.VoiceClip>();
            var badNames = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VoiceRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!TryParseName(Path.GetFileNameWithoutExtension(path), out string id, out Language lang))
                {
                    badNames.Add(path);
                    continue;
                }
                clips.Add(new DialogueDatabase.VoiceClip
                {
                    lineId = id,
                    language = lang,
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path),
                });
            }

            db.voiceClips = clips.OrderBy(c => c.lineId).ThenBy(c => c.language).ToList();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssetIfDirty(db);

            foreach (var bad in badNames)
                Debug.LogWarning($"[Voice] '{bad}' does not end in _IT or _EN, so it is not used.");
            if (log)
                Debug.Log($"[Voice] {clips.Count} voice clips linked.");
        }

        /// <summary>"SEB_INTRO_01_IT" → id SEB_INTRO_01, Italian.</summary>
        public static bool TryParseName(string fileName, out string id, out Language language)
        {
            id = null;
            language = Language.Italian;
            int cut = fileName.LastIndexOf('_');
            if (cut <= 0) return false;
            string suffix = fileName.Substring(cut + 1).ToUpperInvariant();
            if (suffix == "IT") language = Language.Italian;
            else if (suffix == "EN") language = Language.English;
            else return false;
            id = fileName.Substring(0, cut);
            return true;
        }

        [MenuItem("Clean Waters/Dialogue/Report Missing Recordings")]
        public static void ReportMissing()
        {
            var db = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(DatabasePath);
            if (db == null) { Debug.LogError("[Voice] No DialogueDatabase at " + DatabasePath); return; }

            var table = db.LoadTable();
            foreach (var p in table.Problems) Debug.LogWarning("[Dialogue CSV] " + p);

            var sb = new StringBuilder();
            int missing = 0;
            foreach (var id in table.Ids.OrderBy(x => x))
            {
                bool it = db.GetClip(id, Language.Italian) != null;
                bool en = db.GetClip(id, Language.English) != null;
                if (it && en) continue;
                missing++;
                sb.AppendLine($"{id}: {(it ? "" : "IT ")}{(en ? "" : "EN")}");
            }
            Debug.Log($"[Voice] {table.Count} lines, {missing} still need recordings:\n{sb}");
        }
    }
}

using System.IO;
using CleanWaters.Core;
using UnityEditor;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>Editor helpers for the save file (start over, look at it).</summary>
    public static class SaveMenu
    {
        [MenuItem("Clean Waters/Save/Delete Save (start a new game)")]
        static void DeleteSave()
        {
            string path = SaveFile.Path;
            if (!File.Exists(path))
            {
                Debug.Log($"[SaveMenu] No save file at {path}.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Delete save?", $"Delete {path}?\nCoins, levels and characters start over.", "Delete", "Cancel"))
                return;
            SaveFile.Delete(path);
            if (Application.isPlaying) GameSession.ResetAll();
            Debug.Log($"[SaveMenu] Deleted {path}.");
        }

        [MenuItem("Clean Waters/Save/Show Save File")]
        static void ShowSave()
        {
            string path = SaveFile.Path;
            if (File.Exists(path)) EditorUtility.RevealInFinder(path);
            else Debug.Log($"[SaveMenu] No save file yet. It will be at {path}.");
        }
    }
}

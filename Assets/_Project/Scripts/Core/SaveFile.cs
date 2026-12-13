using System;
using System.IO;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// Reads and writes <see cref="SaveData"/> as JSON in Application.persistentDataPath
    /// (on Quest: /sdcard/Android/data/&lt;package&gt;/files/save.json).
    /// Writing goes to a temporary file first, so a crash mid-write never breaks the old save.
    /// A broken file is kept as save.json.broken and the game starts fresh instead of crashing.
    /// </summary>
    public static class SaveFile
    {
        const string FileName = "save.json";

        static string pathOverride;

        /// <summary>Where the game saves. Tests point this at a temporary file.</summary>
        public static string Path
        {
            get => pathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, FileName);
            set => pathOverride = value;
        }

        public static SaveData Load(string path)
        {
            if (!File.Exists(path)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null) throw new FormatException("empty file");
                return Upgrade(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveFile] {path} could not be read ({e.Message}). Starting a new game; the old file is kept as .broken.");
                try { File.Copy(path, path + ".broken", true); }
                catch (Exception copyError) { Debug.LogWarning($"[SaveFile] Could not keep the broken file: {copyError.Message}"); }
                return new SaveData();
            }
        }

        public static bool Save(string path, SaveData data)
        {
            try
            {
                string dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveFile] Could not save to {path}: {e.Message}");
                return false;
            }
        }

        public static void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>Bring an older save up to <see cref="SaveData.CurrentVersion"/>. Nothing to do yet.</summary>
        static SaveData Upgrade(SaveData data)
        {
            data.levels ??= new System.Collections.Generic.List<LevelProgress>();
            data.characters ??= new System.Collections.Generic.List<CharacterProgress>();
            data.seenTrash ??= new System.Collections.Generic.List<string>();
            data.flags ??= new System.Collections.Generic.List<string>();
            data.settings ??= new SettingsData();
            data.version = SaveData.CurrentVersion;
            return data;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => pathOverride = null;
    }
}

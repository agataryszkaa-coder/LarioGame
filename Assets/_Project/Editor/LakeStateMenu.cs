using CleanWaters.Core;
using CleanWaters.Level;
using CleanWaters.Meta;
using CleanWaters.World;
using UnityEditor;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Preview the lake getting cleaner without playing every level (Phase 7).
    /// During Play the change is live (the sky and water blend to the new look).
    /// Outside Play it changes the save file, so the next Play starts with it.
    /// </summary>
    public static class LakeStateMenu
    {
        [MenuItem("Clean Waters/Lake State/Next Area → Partly Restored")]
        static void NextPartial() => Change(() => FinishNext(Outcome.Partial));

        [MenuItem("Clean Waters/Lake State/Next Area → Clean")]
        static void NextClean() => Change(() => FinishNext(Outcome.Clean));

        [MenuItem("Clean Waters/Lake State/Whole Lake Clean")]
        static void AllClean() => Change(() =>
        {
            foreach (var id in Config().LevelIds()) Record(id, Outcome.Clean);
        });

        [MenuItem("Clean Waters/Lake State/Back To Polluted (forget level results)")]
        static void Reset() => Change(GameSession.ResetLevels);

        static GameConfig Config() => Resources.Load<GameConfig>(GameConfig.ResourcePath);

        /// <summary>The first area that is not clean yet gets this result.</summary>
        static void FinishNext(Outcome outcome)
        {
            foreach (var id in Config().LevelIds())
            {
                if (EnvironmentState.AreaState(id) >= outcome) continue;
                Record(id, outcome);
                return;
            }
            Debug.Log("[LakeState] Every area already has that result or better.");
        }

        static void Record(string id, Outcome outcome) =>
            GameSession.RecordResult(id, new LevelResult(10, 10, 10, 10, 1f, 1f, outcome, 0, 0, false));

        static void Change(System.Action change)
        {
            if (Application.isPlaying)
            {
                change();
            }
            else
            {
                GameSession.Load(SaveFile.Load(SaveFile.Path));
                change();
                SaveFile.Save(SaveFile.Path, GameSession.Data);
            }
            var ids = Config().LevelIds();
            Debug.Log($"[LakeState] Lake progress now {EnvironmentState.LakeProgress(ids):P0} " +
                      $"({string.Join(", ", System.Array.ConvertAll(ids, id => $"{id}: {EnvironmentState.AreaState(id)}"))}).");
        }
    }
}

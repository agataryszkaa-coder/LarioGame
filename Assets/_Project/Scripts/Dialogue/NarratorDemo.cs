using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanWaters.Dialogue
{
    /// <summary>
    /// Sandbox test for Phase 3 (remove from real levels). On start Sebastian says the intro,
    /// then gives the first tutorial instruction, which repeats after 20 s of doing nothing.
    /// Desk keys: F6 = repeat (same as B/Y), F7 = switch language and restart, F8 = restart.
    /// </summary>
    public class NarratorDemo : MonoBehaviour
    {
        [SerializeField] Narrator narrator;

        static readonly string[] IntroLines =
        {
            "SEB_INTRO_01", "SEB_INTRO_02", "SEB_INTRO_03", "SEB_INTRO_04", "SEB_INTRO_05",
        };

        void Start() => Play();

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f7Key.wasPressedThisFrame)
            {
                Localization.SetLanguage(Localization.IsItalian ? Language.English : Language.Italian);
                Debug.Log($"[NarratorDemo] Language: {Localization.CurrentLanguage}");
                Play();
            }
            else if (kb.f8Key.wasPressedThisFrame)
            {
                Play();
            }
        }

        void Play()
        {
            narrator.StopAll();
            narrator.ClearInstruction();
            foreach (var id in IntroLines)
                narrator.Say(id);
            narrator.SayInstruction("SEB_TUT_01", "SEB_TUT_01_REPEAT");
        }
    }
}

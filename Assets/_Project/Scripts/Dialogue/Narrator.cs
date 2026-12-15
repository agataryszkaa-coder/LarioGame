using System.Collections.Generic;
using CleanWaters.Core;
using CleanWaters.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanWaters.Dialogue
{
    /// <summary>
    /// Plays dialogue one line at a time: voice clip + subtitle. Lines wait in a queue.
    ///
    /// Instructions (<see cref="SayInstruction"/>) are remembered: the player can hear them
    /// again with the repeat button (B / Y), and Sebastian repeats them by himself after
    /// 20 s with no player activity (GDD design rules).
    ///
    /// A missing recording never crashes: the subtitle simply stays longer.
    /// </summary>
    public class Narrator : MonoBehaviour
    {
        [SerializeField] DialogueDatabase database;
        [SerializeField] NarratorSettings settings;
        [SerializeField] AudioSource voice;
        [SerializeField] SubtitleView subtitles;

        [Tooltip("Repeat the last instruction. Default: B, Y, and F6 on the keyboard for desk tests.")]
        [SerializeField] InputAction repeatButton = new InputAction("Repeat", InputActionType.Button);

        [Tooltip("Simple mode only (GDD controls: \"press any face button\"): A and X repeat too.")]
        [SerializeField] InputAction simpleRepeatButton = new InputAction("Repeat (simple mode)", InputActionType.Button);

        static readonly string[] DefaultSimpleRepeatBindings =
        {
            "<XRController>{LeftHand}/primaryButton",  // X
            "<XRController>{RightHand}/primaryButton", // A
        };

        static readonly string[] DefaultRepeatBindings =
        {
            "<XRController>{LeftHand}/secondaryButton",  // Y
            "<XRController>{RightHand}/secondaryButton", // B
            "<Keyboard>/f6",
        };

        struct Request
        {
            public string id;
            public object[] args;
        }

        readonly Queue<Request> queue = new Queue<Request>();
        Request current;
        bool speaking;
        float lineEndsAt;
        float nextLineAllowedAt;
        float lastActivityOrLineEnd;

        string instructionId;
        string instructionRepeatId;

        /// <summary>The narrator in the scene. Other scripts use Narrator.Instance.Say(...).</summary>
        public static Narrator Instance { get; private set; }

        public bool IsSpeaking => speaking;
        public string CurrentLineId => speaking ? current.id : null;
        public int QueuedCount => queue.Count;
        public string CurrentInstructionId => instructionId;

        /// <summary>Raised when a line starts (line id).</summary>
        public event System.Action<string> LineStarted;
        /// <summary>Raised when a line has finished (line id). Cutscenes wait for this.</summary>
        public event System.Action<string> LineFinished;

        void Awake()
        {
            if (database == null || settings == null || subtitles == null)
            {
                Debug.LogError("[Narrator] Database, settings and subtitles must be assigned.", this);
                enabled = false;
                return;
            }
            Localization.Initialize(database);
            if (repeatButton.bindings.Count == 0)
                foreach (var path in DefaultRepeatBindings)
                    repeatButton.AddBinding(path);
            if (simpleRepeatButton.bindings.Count == 0)
                foreach (var path in DefaultSimpleRepeatBindings)
                    simpleRepeatButton.AddBinding(path);
        }

        void OnEnable()
        {
            if (Instance != null && Instance != this)
                Debug.LogWarning("[Narrator] More than one Narrator in the scene.", this);
            Instance = this;
            repeatButton.Enable();
            simpleRepeatButton.Enable();
            PlayerActivity.Reported += OnPlayerActivity;
            lastActivityOrLineEnd = Time.time;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            repeatButton.Disable();
            simpleRepeatButton.Disable();
            PlayerActivity.Reported -= OnPlayerActivity;
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Add a line to the queue. Optional args fill {0}, {1}… in the text.</summary>
        public void Say(string lineId, params object[] args)
        {
            if (string.IsNullOrEmpty(lineId)) return;
            queue.Enqueue(new Request { id = lineId, args = args });
        }

        /// <summary>
        /// Say an instruction and remember it. shortRepeatId is the shorter line used for
        /// the automatic repeat (GDD: "Hold. Paddle. Forward."). Without it the full line is repeated.
        /// </summary>
        public void SayInstruction(string lineId, string shortRepeatId = null)
        {
            instructionId = lineId;
            instructionRepeatId = string.IsNullOrEmpty(shortRepeatId) ? lineId : shortRepeatId;
            Say(lineId);
        }

        /// <summary>The instruction is done (step completed): stop repeating it.</summary>
        public void ClearInstruction()
        {
            instructionId = null;
            instructionRepeatId = null;
        }

        /// <summary>Stop everything and say this line now (for important moments).</summary>
        public void Interrupt(string lineId, params object[] args)
        {
            StopAll();
            Say(lineId, args);
        }

        /// <summary>Stop the current line and empty the queue. The instruction is kept.</summary>
        public void StopAll()
        {
            queue.Clear();
            if (speaking) FinishCurrent();
        }

        /// <summary>Repeat button: hear the current instruction again (full form).</summary>
        public void RepeatInstruction()
        {
            PlayerActivity.Report();
            if (instructionId == null) return;
            if (speaking && current.id == instructionId) return; // already saying it
            Interrupt(instructionId);
        }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            bool repeat = repeatButton.WasPressedThisFrame()
                          || (GameSettings.SimpleMode && simpleRepeatButton.WasPressedThisFrame());
            if (repeat && !GamePause.IsPaused) // paused: the settings screen is open
                RepeatInstruction();

            float now = Time.time;

            if (speaking && now >= lineEndsAt)
                FinishCurrent();

            if (!speaking && queue.Count > 0 && now >= nextLineAllowedAt)
                StartLine(queue.Dequeue());

            if (!speaking && queue.Count == 0 && instructionRepeatId != null
                && now - lastActivityOrLineEnd >= settings.idleRepeatSeconds)
            {
                Say(instructionRepeatId);
                lastActivityOrLineEnd = now; // wait another full period before the next repeat
            }
        }

        void StartLine(Request request)
        {
            current = request;
            speaking = true;

            string speakerName = string.Empty;
            Color speakerColor = Color.white;
            string text;

            if (Localization.TryGetLine(request.id, out var line))
            {
                text = line.GetText(Localization.CurrentLanguage);
                if (request.args != null && request.args.Length > 0)
                    text = SafeFormat(text, request.args);
                if (database.TryGetSpeaker(line.Speaker, out var style))
                {
                    speakerName = style.displayName;
                    speakerColor = style.color;
                }
                else
                {
                    speakerName = line.Speaker;
                }
            }
            else
            {
                Debug.LogWarning($"[Narrator] Unknown line id '{request.id}'.");
                text = "#" + request.id;
            }

            subtitles.Show(speakerName, speakerColor, text);

            AudioClip clip = database.GetClip(request.id, Localization.CurrentLanguage);
            float duration;
            if (clip != null && voice != null)
            {
                voice.clip = clip;
                SoundMix.Play(voice, SoundChannel.Voice);
                duration = clip.length + settings.lingerAfterVoice;
            }
            else
            {
                // Not recorded yet: give enough time to read (longer than with voice).
                duration = Mathf.Max(settings.minSecondsNoVoice, text.Length * settings.secondsPerCharacterNoVoice);
            }

            lineEndsAt = Time.time + duration;
            LineStarted?.Invoke(request.id);
        }

        void FinishCurrent()
        {
            string id = current.id;
            speaking = false;
            if (voice != null) voice.Stop();
            subtitles.Hide();
            nextLineAllowedAt = Time.time + settings.gapBetweenLines;
            lastActivityOrLineEnd = Time.time; // the 20 s count starts when Sebastian stops talking
            LineFinished?.Invoke(id);
        }

        void OnPlayerActivity() => lastActivityOrLineEnd = Time.time;

        static string SafeFormat(string text, object[] args)
        {
            try { return string.Format(text, args); }
            catch (System.FormatException)
            {
                Debug.LogWarning($"[Narrator] Bad {{0}} placeholders in: {text}");
                return text;
            }
        }
    }
}

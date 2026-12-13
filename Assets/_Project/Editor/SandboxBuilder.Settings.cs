using CleanWaters.Core;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.Trash;
using CleanWaters.UI;
using TMPro;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Phase 10 on the kayak prefab: the settings screen (menu button / gear on the bow), auto-paddle wiring,
    /// the comfort vignette on the head camera, and the music player.
    /// </summary>
    public static partial class SandboxBuilder
    {
        static readonly Color MarkColor = new Color(1f, 0.85f, 0.25f);

        static void BuildKayakSettings(Transform kayak, Camera headCamera, KayakMover mover, KayakUi ui,
            LakeMap lakeMap, CharacterScreen characters, Materials mats)
        {
            // Auto-paddle listens to both hands' triggers.
            SetArray(kayak.GetComponent<KayakSimpleInput>(), "pointers", kayak.GetComponentsInChildren<HandPointer>(true));

            // Music: a child, so its AudioSource is not confused with others on the kayak.
            var musicGo = new GameObject("Music");
            musicGo.transform.SetParent(kayak, false);
            musicGo.AddComponent<AudioSource>();
            musicGo.AddComponent<MusicPlayer>();

            // Comfort vignette: a ring 0.3 m in front of the eyes.
            var vignetteGo = new GameObject("Comfort Vignette");
            vignetteGo.transform.SetParent(headCamera.transform, false);
            vignetteGo.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            vignetteGo.AddComponent<MeshFilter>();
            var vignetteRenderer = vignetteGo.AddComponent<MeshRenderer>();
            vignetteRenderer.sharedMaterial = mats.vignette;
            vignetteRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            vignetteRenderer.receiveShadows = false;
            var vignette = vignetteGo.AddComponent<ComfortVignette>();
            SetField(vignette, "kayak", mover);

            // Gear button on the bow, under the mini-map.
            var open = UiButton(ui.minimapCanvas, "Settings Button", new Vector2(0f, -250f), new Vector2(260f, 150f), "UI_SETTINGS", 34f);
            UiIcon((RectTransform)open.transform, "Icon (D)", new Vector2(0f, 30f), new Vector2(56f, 56f), new Color(0.75f, 0.75f, 0.8f));
            Place((RectTransform)open.GetComponentInChildren<TextMeshProUGUI>().transform, new Vector2(0f, -40f), new Vector2(250f, 70f));

            BuildSettingsScreen(kayak, mover, open, lakeMap, characters, ui.recap);
            BuildKayakSounds(kayak);
            BuildSoundFlash(kayak);
        }

        /// <summary>An empty AudioSource child for D's clip (a missing clip is silent, nothing breaks).</summary>
        static AudioSource SoundSlot(Transform parent, string name, bool spatial, bool loop = false, float volume = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = spatial ? 1f : 0f;
            return source;
        }

        /// <summary>Pickup and coin sounds + the water-lapping ambience (GDD "Audio").</summary>
        static void BuildKayakSounds(Transform kayak)
        {
            var root = new GameObject("Sounds");
            root.transform.SetParent(kayak, false);
            var sounds = root.AddComponent<KayakSounds>();
            SetArray(sounds, "pointers", kayak.GetComponentsInChildren<HandPointer>(true));
            SetField(sounds, "pickup", SoundSlot(root.transform, "Pickup (D)", false));
            SetField(sounds, "coin", SoundSlot(root.transform, "Coin (D)", false));
            SetField(sounds, "water", SoundSlot(root.transform, "Water Lapping (D)", false, loop: true, volume: 0.4f));
        }

        /// <summary>Hearing: a small tag above the deck HUD that flashes "Wind", "Ferry"... with important sounds.</summary>
        static void BuildSoundFlash(Transform kayak)
        {
            var canvas = UiCanvas(kayak, "Sound Flash", new Vector2(460f, 100f), new Vector3(0f, 0.58f, 0.78f), new Vector3(30f, 0f, 0f));
            var tag = UiPanel(canvas, "Tag", Vector2.zero, new Vector2(460f, 100f), new Color(0.05f, 0.08f, 0.12f, 0.85f));
            var group = tag.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            // A "sound waves" icon for D: three bars.
            for (int i = 0; i < 3; i++)
                UiIcon(tag, $"Icon (D) Wave {i + 1}", new Vector2(-185f + i * 22f, 0f), new Vector2(12f, 30f + i * 18f), new Color(1f, 0.85f, 0.25f));
            var caption = UiText(tag, "Caption", new Vector2(40f, 0f), new Vector2(340f, 90f), 50f, SoundCues.Wind);
            caption.fontStyle = FontStyles.Bold;
            AddLocalized(caption, SoundCues.Wind);

            var flash = canvas.gameObject.AddComponent<SoundFlash>();
            SetField(flash, "group", group);
            SetField(flash, "caption", caption.GetComponent<LocalizedText>());
        }

        static void BuildSettingsScreen(Transform kayak, KayakMover mover, WorldButton openButton, LakeMap lakeMap,
            CharacterScreen characters, RecapBoard recap)
        {
            // In front of the recap board / characters screen spot, a little closer.
            var canvas = UiCanvas(kayak, "Settings Screen", new Vector2(1300f, 950f), new Vector3(0f, 1.15f, 1.85f), Vector3.zero);
            var screen = UiPanel(canvas, "Screen", Vector2.zero, new Vector2(1300f, 950f), new Color(0.05f, 0.08f, 0.12f, 0.96f));
            // Blocks the pointer from reaching boards behind the gaps (collider just behind the buttons).
            screen.gameObject.layer = PointableLayerIndex;
            var blocker = screen.gameObject.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, 0f, 25f);
            blocker.size = new Vector3(1300f, 950f, 10f);
            blocker.isTrigger = true;

            var title = UiText(screen, "Title", new Vector2(0f, 410f), new Vector2(1000f, 90f), 66f, "UI_SETTINGS");
            title.fontStyle = FontStyles.Bold;
            AddLocalized(title, "UI_SETTINGS");

            // Left column: switches.
            var toggles = new[]
            {
                ("Simple Mode", "UI_SET_SIMPLE"), ("Auto Paddle", "UI_SET_AUTOPADDLE"), ("Waves", "UI_SET_WAVES"),
                ("Vibration", "UI_SET_HAPTICS"), ("Vignette", "UI_SET_VIGNETTE"),
            };
            var screenComponent = canvas.gameObject.AddComponent<SettingsScreen>();
            var so = new UnityEditor.SerializedObject(screenComponent);
            string[] fields = { "simpleMode", "autoPaddle", "waves", "haptics", "vignette" };
            for (int i = 0; i < toggles.Length; i++)
            {
                float y = 290f - i * 135f;
                var label = UiText(screen, toggles[i].Item1 + " Label", new Vector2(-400f, y), new Vector2(420f, 110f), 40f, toggles[i].Item2);
                label.alignment = TextAlignmentOptions.MidlineRight;
                AddLocalized(label, toggles[i].Item2);
                var button = UiButton(screen, toggles[i].Item1 + " Button", new Vector2(-80f, y), new Vector2(190f, 110f), "UI_OFF", 44f);
                var mark = UiPanel((RectTransform)button.transform, "On Mark (D)", new Vector2(0f, -46f), new Vector2(150f, 12f), MarkColor);
                var prop = so.FindProperty(fields[i]);
                prop.FindPropertyRelative("button").objectReferenceValue = button;
                prop.FindPropertyRelative("state").objectReferenceValue = button.GetComponentInChildren<LocalizedText>();
                prop.FindPropertyRelative("onMark").objectReferenceValue = mark.gameObject;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Right column: subtitles, volumes, language.
            const float rx = 330f;
            var subLabel = UiText(screen, "Subtitles Label", new Vector2(rx, 330f), new Vector2(560f, 60f), 40f, "UI_SET_SUBTITLES");
            AddLocalized(subLabel, "UI_SET_SUBTITLES");
            var subButtons = new Object[3];
            var subMarks = new Object[3];
            string[] sizes = { "S", "M", "L" };
            for (int i = 0; i < 3; i++)
            {
                var b = UiButton(screen, $"Subtitles {sizes[i]}", new Vector2(rx - 170f + i * 170f, 250f), new Vector2(150f, 90f), null, 34f + i * 10f);
                b.GetComponentInChildren<TextMeshProUGUI>().text = sizes[i];
                subButtons[i] = b;
                subMarks[i] = UiPanel((RectTransform)b.transform, "Selected (D)", new Vector2(0f, -38f), new Vector2(120f, 10f), MarkColor).gameObject;
            }

            string[] channelLines = { "UI_SET_VOICE", "UI_SET_MUSIC", "UI_SET_EFFECTS" };
            var downs = new Object[3];
            var ups = new Object[3];
            var bars = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                float y = 140f - i * 120f;
                var label = UiText(screen, channelLines[i] + " Label", new Vector2(rx, y + 35f), new Vector2(560f, 50f), 36f, channelLines[i]);
                AddLocalized(label, channelLines[i]);
                var down = UiButton(screen, channelLines[i] + " Down", new Vector2(rx - 265f, y - 20f), new Vector2(80f, 70f), null, 50f);
                down.GetComponentInChildren<TextMeshProUGUI>().text = "-";
                var up = UiButton(screen, channelLines[i] + " Up", new Vector2(rx + 265f, y - 20f), new Vector2(80f, 70f), null, 50f);
                up.GetComponentInChildren<TextMeshProUGUI>().text = "+";
                downs[i] = down;
                ups[i] = up;
                bars[i] = BuildSegmentBar(screen, channelLines[i] + " Bar", new Vector2(rx, y - 20f));
            }

            var langLabel = UiText(screen, "Language Label", new Vector2(rx, -240f), new Vector2(560f, 50f), 36f, "UI_SET_LANGUAGE");
            AddLocalized(langLabel, "UI_SET_LANGUAGE");
            var langButtons = new Object[2];
            var langMarks = new Object[2];
            string[] languages = { "Italiano", "English" };
            for (int i = 0; i < 2; i++)
            {
                var b = UiButton(screen, $"Language {languages[i]}", new Vector2(rx - 130f + i * 260f, -310f), new Vector2(240f, 90f), null, 40f);
                b.GetComponentInChildren<TextMeshProUGUI>().text = languages[i];
                langButtons[i] = b;
                langMarks[i] = UiPanel((RectTransform)b.transform, "Selected (D)", new Vector2(0f, -38f), new Vector2(200f, 10f), MarkColor).gameObject;
            }

            var close = UiButton(screen, "Close Button", new Vector2(0f, -410f), new Vector2(320f, 100f), "UI_CLOSE", 48f);

            SetField(screenComponent, "screen", screen.gameObject);
            SetField(screenComponent, "kayak", mover);
            SetField(screenComponent, "openButton", openButton);
            SetField(screenComponent, "closeButton", close);
            SetField(screenComponent, "lakeMap", lakeMap);
            SetField(screenComponent, "characters", characters);
            SetArray(screenComponent, "hideWhileOpen", new Object[] { recap.transform.Find("Board").gameObject });
            SetArray(screenComponent, "subtitleButtons", subButtons);
            SetArray(screenComponent, "subtitleMarks", subMarks);
            SetArray(screenComponent, "volumeDown", downs);
            SetArray(screenComponent, "volumeUp", ups);
            SetArray(screenComponent, "volumeBars", bars);
            SetArray(screenComponent, "languageButtons", langButtons);
            SetArray(screenComponent, "languageMarks", langMarks);
        }
    }
}

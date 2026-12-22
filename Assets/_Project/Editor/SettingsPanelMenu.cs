using CleanWaters.Meta;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Clean Waters → Settings → Build Settings Panel (new design).
    /// Rebuilds the settings screen of Prefabs/Kayak from the Figma pictures in UI/settings (plus UI/lang_panel_bg,
    /// UI/close): title + ITA/ENG switch on top, five switches on the left, three volume rows on the right,
    /// subtitles S / M / L at the bottom, close X in the corner. All words stay in Unity (Orbitron, both languages).
    /// The old screen is kept, switched off, as "Screen (old)". Safe to run again (it replaces "Screen (new design)").
    /// Backup of the previous prefab: Library/Backups/Kayak.before-settings.prefab.
    /// </summary>
    public static class SettingsPanelMenu
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Kayak.prefab";
        const string Ui = "Assets/_Project/UI/";
        const string Set = "Assets/_Project/UI/settings/";
        const string FontPath = "Assets/_Project/UI/Orbitron/Orbitron-VariableFont_wght SDF.asset";
        const int PointableLayer = 7;
        const string NewName = "Screen (new design)";

        static readonly Color Teal = new Color(0.0f, 0.36f, 0.38f);       // labels and title
        static readonly Color DarkTeal = new Color(0.0f, 0.30f, 0.32f);   // VOICE / MUSIC / EFFECTS

        // Layout (UI units, centre of the panel = 0,0). The panel is 1300 × 800.
        static readonly Vector2 PanelSize = new Vector2(1300f, 800f);
        static readonly Vector2 ClosePos = new Vector2(-605f, 365f), CloseSize = new Vector2(120f, 120f);
        static readonly Vector2 TitlePos = new Vector2(-300f, 305f), TitleSize = new Vector2(560f, 100f);
        static readonly Vector2 ItaPos = new Vector2(100f, 310f), EngPos = new Vector2(455f, 310f), LangTextSize = new Vector2(130f, 60f);
        static readonly Vector2 LangSwitchPos = new Vector2(275f, 308f);
        static readonly Vector2 SwitchSize = new Vector2(162f, 65f);
        static readonly float[] ToggleY = { 190f, 90f, -5f, -105f, -180f };
        const float ToggleLabelX = -385f, ToggleSwitchX = -185f;
        static readonly Vector2 ToggleLabelSize = new Vector2(330f, 80f);
        static readonly float[] RowY = { 175f, 20f, -135f };
        const float RowX = 278f;
        static readonly Vector2 RowSize = new Vector2(618f, 134f);
        static readonly Vector2 RowButtonSize = new Vector2(90f, 90f);
        const float MinusX = -240f, PlusX = 232f;     // from the row centre
        const float SegmentFirstX = -150f, SegmentStep = 61f, SegmentY = -20f;
        static readonly Vector2 SegmentSize = new Vector2(52f, 36f);
        static readonly Vector2 RowLabelPos = new Vector2(10f, 30f), RowLabelSize = new Vector2(300f, 40f); // left edge lines up with the first segment
        static readonly Vector2 SubLabelPos = new Vector2(-370f, -293f), SubLabelSize = new Vector2(300f, 70f);
        static readonly float[] SubX = { -88f, 132f, 352f };
        const float SubY = -292f;
        static readonly Vector2 SubSize = new Vector2(203f, 81f);

        static TMP_FontAsset font;
        static Material boldMaterial;
        const string BoldMaterialPath = "Assets/_Project/UI/settings/Orbitron Settings Bold.mat";

        /// <summary>A thicker version of the font material (face dilated + thin outline in the text colour) for contrast.</summary>
        static Material BoldMaterial()
        {
            if (font == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(BoldMaterialPath);
            if (mat == null)
            {
                mat = new Material(font.material) { name = "Orbitron Settings Bold" };
                AssetDatabase.CreateAsset(mat, BoldMaterialPath);
            }
            mat.shader = font.material.shader;
            mat.SetTexture("_MainTex", font.material.GetTexture("_MainTex"));
            if (mat.HasProperty("_FaceDilate")) mat.SetFloat("_FaceDilate", 0.25f);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.08f);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0f, 0.3f, 0.32f, 1f));
            mat.EnableKeyword("OUTLINE_ON");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Clean Waters/Settings/Build Settings Panel (new design)")]
        static void Build()
        {
            string[] needed =
            {
                Ui + "lang_panel_bg.png", Ui + "close.png", Ui + "close_hover.png",
                Set + "toggle_off.png", Set + "toggle_on.png", Set + "row_bg.png",
                Set + "btn_minus.png", Set + "btn_minus_hover.png", Set + "btn_minus-1.png", Set + "btn_minus_hover-1.png",
                Set + "bar.png", Set + "bar_filled.png", Set + "tag_unselected.png", Set + "tag_selected.png",
            };
            foreach (var p in needed) MakeSprite(p);
            foreach (var p in needed)
                if (Load(p) == null) { Say("Missing picture: " + p); return; }

            if (!EditorUtility.DisplayDialog("Settings panel",
                    "Build the new settings panel in Prefabs/Kayak from your pictures?\n\nThe old screen is kept (switched off) as \"Screen (old)\". A backup is saved in Library/Backups.",
                    "Build", "Cancel")) return;

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            System.IO.Directory.CreateDirectory("Library/Backups");
            System.IO.File.Copy(PrefabPath, "Library/Backups/Kayak.before-settings.prefab", true);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var settings = root.GetComponentInChildren<SettingsScreen>(true);
                if (settings == null) { Say("No Settings Screen found in the Kayak prefab."); return; }
                var canvas = (RectTransform)settings.transform;
                var so = new SerializedObject(settings);

                // Old screen: keep it, switched off and no longer used.
                var oldScreen = so.FindProperty("screen").objectReferenceValue as GameObject;
                if (oldScreen != null && oldScreen.name != NewName)
                {
                    oldScreen.name = "Screen (old)";
                    oldScreen.SetActive(false);
                }
                var previous = canvas.Find(NewName);
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
                if (font == null)
                {
                    var anyText = canvas.GetComponentInChildren<TMP_Text>(true);
                    if (anyText != null) font = anyText.font;
                }

                boldMaterial = BoldMaterial();
                canvas.sizeDelta = PanelSize;

                // Panel picture (also blocks the pointer from reaching boards behind it).
                var screen = Panel(canvas, NewName, Vector2.zero, PanelSize, Load(Ui + "lang_panel_bg.png"));
                screen.gameObject.layer = PointableLayer;
                var blocker = screen.gameObject.AddComponent<BoxCollider>();
                blocker.center = new Vector3(0f, 0f, 25f);
                blocker.size = new Vector3(PanelSize.x, PanelSize.y, 10f);
                blocker.isTrigger = true;

                // Title, ITA / ENG switch.
                var title = Text(screen, "Title", TitlePos, TitleSize, 62f, "UI_SETTINGS", Teal, TextAlignmentOptions.Center);
                title.fontStyle = FontStyles.Bold;
                Text(screen, "ITA", ItaPos, LangTextSize, 40f, null, Teal, TextAlignmentOptions.Center).text = "ITA";
                Text(screen, "ENG", EngPos, LangTextSize, 40f, null, Teal, TextAlignmentOptions.Center).text = "ENG";
                var langSwitch = Switch(screen, "Language Switch", LangSwitchPos, out var langOn);

                // Left: five switches.
                string[] fields = { "simpleMode", "autoPaddle", "waves", "haptics", "vignette" };
                string[] lines = { "UI_SET_SIMPLE", "UI_SET_AUTOPADDLE", "UI_SET_WAVES", "UI_SET_HAPTICS", "UI_SET_VIGNETTE" };
                for (int i = 0; i < fields.Length; i++)
                {
                    var label = Text(screen, fields[i] + " Label", new Vector2(ToggleLabelX, ToggleY[i]), ToggleLabelSize, 36f, lines[i], Teal, TextAlignmentOptions.MidlineLeft);
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 26f;
                    label.fontSizeMax = 36f;
                    var button = Switch(screen, fields[i] + " Switch", new Vector2(ToggleSwitchX, ToggleY[i]), out var onMark);
                    var prop = so.FindProperty(fields[i]);
                    prop.FindPropertyRelative("button").objectReferenceValue = button;
                    prop.FindPropertyRelative("state").objectReferenceValue = null; // the switch picture shows on/off
                    prop.FindPropertyRelative("onMark").objectReferenceValue = onMark;
                }

                // Right: three volume rows.
                string[] channels = { "UI_SET_VOICE", "UI_SET_MUSIC", "UI_SET_EFFECTS" };
                var downs = new Object[3];
                var ups = new Object[3];
                var bars = new Object[3];
                for (int i = 0; i < 3; i++)
                {
                    var row = Panel(screen, channels[i] + " Row", new Vector2(RowX, RowY[i]), RowSize, Load(Set + "row_bg.png"));
                    var label = Text(row, "Label", RowLabelPos, RowLabelSize, 28f, channels[i], DarkTeal, TextAlignmentOptions.MidlineLeft);
                    label.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                    downs[i] = PictureButton(row, "Minus", new Vector2(MinusX, 0f), RowButtonSize, Load(Set + "btn_minus.png"), Load(Set + "btn_minus_hover.png"));
                    ups[i] = PictureButton(row, "Plus", new Vector2(PlusX, 0f), RowButtonSize, Load(Set + "btn_minus-1.png"), Load(Set + "btn_minus_hover-1.png"));

                    var bar = new GameObject("Bar", typeof(RectTransform)).GetComponent<RectTransform>();
                    bar.SetParent(row, false);
                    Place(bar, Vector2.zero, RowSize);
                    var segments = new Object[6];
                    for (int s = 0; s < 6; s++)
                        segments[s] = Panel(bar, $"Segment {s + 1}", new Vector2(SegmentFirstX + s * SegmentStep, SegmentY), SegmentSize, Load(Set + "bar.png")).GetComponent<Image>();
                    var segmentBar = bar.gameObject.AddComponent<SegmentBar>();
                    var barSo = new SerializedObject(segmentBar);
                    SetArray(barSo.FindProperty("segments"), segments);
                    barSo.FindProperty("filledSprite").objectReferenceValue = Load(Set + "bar_filled.png");
                    barSo.FindProperty("emptySprite").objectReferenceValue = Load(Set + "bar.png");
                    barSo.ApplyModifiedPropertiesWithoutUndo();
                    bars[i] = segmentBar;
                }

                // Bottom: subtitles S / M / L.
                Text(screen, "Subtitles Label", SubLabelPos, SubLabelSize, 36f, "UI_SET_SUBTITLES", Teal, TextAlignmentOptions.Center);
                var subButtons = new Object[3];
                var subMarks = new Object[3];
                string[] sizes = { "S", "M", "L" };
                for (int i = 0; i < 3; i++)
                {
                    var b = PictureButton(screen, "Subtitles " + sizes[i], new Vector2(SubX[i], SubY), SubSize, Load(Set + "tag_unselected.png"), null);
                    var mark = Panel((RectTransform)b.transform, "Selected", Vector2.zero, SubSize, Load(Set + "tag_selected.png"));
                    var letter = Text((RectTransform)b.transform, "Letter", Vector2.zero, SubSize, 40f, null, Color.white, TextAlignmentOptions.Center);
                    letter.text = sizes[i];
                    letter.fontStyle = FontStyles.Bold;
                    subButtons[i] = b;
                    subMarks[i] = mark.gameObject;
                }

                // Close X in the top-left corner.
                var close = PictureButton(screen, "Close Button", ClosePos, CloseSize, Load(Ui + "close.png"), Load(Ui + "close_hover.png"));

                so.FindProperty("screen").objectReferenceValue = screen.gameObject;
                so.FindProperty("closeButton").objectReferenceValue = close;
                SetArray(so.FindProperty("subtitleButtons"), subButtons);
                SetArray(so.FindProperty("subtitleMarks"), subMarks);
                SetArray(so.FindProperty("volumeDown"), downs);
                SetArray(so.FindProperty("volumeUp"), ups);
                SetArray(so.FindProperty("volumeBars"), bars);
                SetArray(so.FindProperty("languageButtons"), new Object[0]);
                SetArray(so.FindProperty("languageMarks"), new Object[0]);
                so.FindProperty("languageSwitch").objectReferenceValue = langSwitch;
                so.FindProperty("languageSwitchOnMark").objectReferenceValue = langOn;
                so.ApplyModifiedPropertiesWithoutUndo();

                screen.gameObject.SetActive(false); // the script opens it
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Say("Settings panel built. Press Play and open it with the gear button (desk: F10).\n\nOld screen kept as \"Screen (old)\" (switched off).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------- helpers ----------

        static WorldButton Switch(RectTransform parent, string name, Vector2 pos, out GameObject onMark)
        {
            var b = PictureButton(parent, name, pos, SwitchSize, Load(Set + "toggle_off.png"), null);
            onMark = Panel((RectTransform)b.transform, "On", Vector2.zero, SwitchSize, Load(Set + "toggle_on.png")).gameObject;
            return b;
        }

        static WorldButton PictureButton(RectTransform parent, string name, Vector2 pos, Vector2 size, Sprite normal, Sprite hover)
        {
            var rect = Panel(parent, name, pos, size, normal);
            var go = rect.gameObject;
            go.layer = PointableLayer;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x, size.y, 30f);
            col.isTrigger = true;
            var button = go.AddComponent<WorldButton>();
            var so = new SerializedObject(button);
            so.FindProperty("background").objectReferenceValue = rect.GetComponent<Image>();
            so.FindProperty("normalColor").colorValue = Color.white;
            so.FindProperty("hoverColor").colorValue = hover != null ? Color.white : new Color(0.85f, 0.95f, 0.95f, 1f);
            so.FindProperty("disabledColor").colorValue = Color.white; // e.g. + at full volume: not clickable, but not dimmed
            so.FindProperty("hoverSprite").objectReferenceValue = hover;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        static RectTransform Panel(RectTransform parent, string name, Vector2 pos, Vector2 size, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            Place(rect, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = false;
            return rect;
        }

        static TextMeshProUGUI Text(RectTransform parent, string name, Vector2 pos, Vector2 size, float fontSize, string lineId, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, pos, size);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            if (boldMaterial != null) t.fontSharedMaterial = boldMaterial;
            t.text = lineId ?? "";
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            t.fontStyle = FontStyles.Bold; // all settings text bold, like the title
            if (!string.IsNullOrEmpty(lineId))
            {
                var loc = go.AddComponent<LocalizedText>();
                var so = new SerializedObject(loc);
                so.FindProperty("lineId").stringValue = lineId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return t;
        }

        static void Place(RectTransform rect, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        /// <summary>Set a PNG to Sprite (2D and UI), single, no mipmaps, if it is not already.</summary>
        static void MakeSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter imp) return;
            if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single && !imp.mipmapEnabled) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            if (imp.maxTextureSize < 4096 && path.EndsWith("lang_panel_bg.png")) imp.maxTextureSize = 4096;
            imp.SaveAndReimport();
        }

        static void Say(string message) => EditorUtility.DisplayDialog("Settings panel", message, "OK");
    }
}

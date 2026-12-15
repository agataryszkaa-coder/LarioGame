using CleanWaters.Level;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Kayak UI for Phase 4: deck HUD, trash card, recap board, fade, mini-map on the bow.
    /// Every panel is a World Space canvas on the kayak (nothing glued to the face, except the
    /// fade, which must cover the eyes). 1 canvas pixel = 1 mm.
    /// Placeholder icons are plain coloured squares named "Icon (D)": D replaces them with real art.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string MinimapTexturePath = MaterialsDir + "/MinimapTexture.renderTexture";

        static readonly Color PanelColor = new Color(0.05f, 0.08f, 0.12f, 0.85f);
        static readonly Color CoinColor = new Color(1f, 0.8f, 0.2f);

        static void EnsureMinimapTexture()
        {
            if (AssetDatabase.LoadAssetAtPath<RenderTexture>(MinimapTexturePath) != null) return;
            var rt = new RenderTexture(256, 256, 16) { name = "MinimapTexture", antiAliasing = 1 };
            AssetDatabase.CreateAsset(rt, MinimapTexturePath);
        }

        /// <summary>What <see cref="BuildKayakUi"/> made, for the menus built after it.</summary>
        struct KayakUi
        {
            public LevelHud hud;
            public RecapBoard recap;
            public ScreenFader fader;
            public MinimapCamera minimapCamera;
            public RectTransform minimapCanvas;
        }

        static KayakUi BuildKayakUi(Transform kayak, Camera headCamera, Materials mats)
        {
            var ui = new KayakUi
            {
                hud = BuildHud(kayak),
                recap = BuildRecapBoard(kayak),
                fader = BuildFader(headCamera.transform),
            };
            BuildTrashCard(kayak);
            ui.minimapCamera = BuildMinimap(kayak, headCamera, mats, out ui.minimapCanvas);
            return ui;
        }

        // ---------------------------------------------------------------- HUD on the deck

        static LevelHud BuildHud(Transform kayak)
        {
            // Lies on the deck in front of the player, tilted to face the eyes.
            var canvas = UiCanvas(kayak, "HUD", new Vector2(900f, 240f), new Vector3(0f, 0.42f, 0.62f), new Vector3(40f, 0f, 0f));

            // Left: bottle icon + counter.
            var left = UiPanel(canvas, "Counter", new Vector2(-300f, 0f), new Vector2(280f, 200f), PanelColor);
            UiIcon(left, "Icon (D) Bottle", new Vector2(-85f, 0f), new Vector2(70f, 110f), new Color(0.55f, 0.8f, 0.95f));
            var counter = UiText(left, "Count", new Vector2(40f, 0f), new Vector2(180f, 120f), 64f, "0 / 0");

            // Middle: Done button.
            var done = UiButton(canvas, "Done Button", new Vector2(0f, 0f), new Vector2(240f, 120f), "UI_DONE", 52f);

            // Right: calm time bar + time + coins.
            var right = UiPanel(canvas, "Time And Coins", new Vector2(300f, 0f), new Vector2(280f, 200f), PanelColor);
            var timeGroup = new GameObject("Time", typeof(RectTransform)).GetComponent<RectTransform>();
            timeGroup.SetParent(right, false);
            Place(timeGroup, new Vector2(0f, 45f), new Vector2(260f, 90f));
            var barBack = UiPanel(timeGroup, "Bar Back", new Vector2(0f, 22f), new Vector2(240f, 24f), new Color(1f, 1f, 1f, 0.2f));
            var fill = UiPanel(barBack, "Bar Fill", Vector2.zero, Vector2.zero, new Color(0.45f, 0.8f, 0.95f));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var time = UiText(timeGroup, "Time Text", new Vector2(0f, -18f), new Vector2(240f, 60f), 48f, "5:00");

            UiIcon(right, "Icon (D) Coin", new Vector2(-80f, -50f), new Vector2(50f, 50f), CoinColor);
            var coins = UiText(right, "Coins", new Vector2(30f, -50f), new Vector2(150f, 70f), 52f, "0");
            var gain = UiText(right, "Coins Gain", new Vector2(30f, -5f), new Vector2(150f, 50f), 40f, "+10");
            gain.color = CoinColor;

            var hud = canvas.gameObject.AddComponent<LevelHud>();
            SetField(hud, "counterText", counter);
            SetField(hud, "timeGroup", timeGroup.gameObject);
            SetField(hud, "timeText", time);
            SetField(hud, "timeFill", fill);
            SetField(hud, "coinsText", coins);
            SetField(hud, "coinsGainText", gain);
            SetField(hud, "doneButton", done);
            return hud;
        }

        // ---------------------------------------------------------------- trash card

        static void BuildTrashCard(Transform kayak)
        {
            // Beside the kayak on the right, turned toward the player.
            var canvas = UiCanvas(kayak, "Trash Card", new Vector2(620f, 380f), new Vector3(0.75f, 0.8f, 0.85f), new Vector3(0f, 35f, 0f));

            var card = UiPanel(canvas, "Card", Vector2.zero, new Vector2(620f, 380f), new Color(0.97f, 0.96f, 0.9f, 0.97f));
            UiIcon(card, "Icon (D) Item", new Vector2(-240f, 120f), new Vector2(90f, 90f), new Color(0.3f, 0.6f, 0.4f));
            var title = UiText(card, "Title", new Vector2(30f, 120f), new Vector2(460f, 90f), 50f, "Plastic bottle");
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.1f, 0.12f, 0.15f);
            title.alignment = TextAlignmentOptions.Left;
            var body = UiText(card, "Body", new Vector2(0f, -40f), new Vector2(560f, 220f), 40f, "Card text");
            body.color = new Color(0.1f, 0.12f, 0.15f);
            var close = UiButton(card, "Close Button", new Vector2(265f, 145f), new Vector2(80f, 80f), null, 50f);
            close.GetComponentInChildren<TextMeshProUGUI>().text = "X";

            var note = UiPanel(canvas, "Note", new Vector2(0f, -120f), new Vector2(480f, 90f), PanelColor);
            var noteText = UiText(note, "Text", Vector2.zero, new Vector2(460f, 80f), 42f, "Plastic bottle");

            var presenter = canvas.gameObject.AddComponent<TrashCardPresenter>();
            SetField(presenter, "card", card.gameObject);
            SetField(presenter, "titleText", title);
            SetField(presenter, "bodyText", body);
            SetField(presenter, "closeButton", close);
            SetField(presenter, "note", note.gameObject);
            SetField(presenter, "noteText", noteText);
        }

        // ---------------------------------------------------------------- recap board

        static RecapBoard BuildRecapBoard(Transform kayak)
        {
            var canvas = UiCanvas(kayak, "Recap Board", new Vector2(1200f, 900f), new Vector3(0f, 1.15f, 2.1f), Vector3.zero);
            var board = UiPanel(canvas, "Board", Vector2.zero, new Vector2(1200f, 900f), PanelColor);

            var outcome = UiText(board, "Outcome", new Vector2(0f, 340f), new Vector2(1100f, 120f), 80f, "Clean lake!");
            outcome.fontStyle = FontStyles.Bold;
            var collected = UiText(board, "Collected", new Vector2(0f, 210f), new Vector2(1100f, 80f), 52f, "Trash collected: 10 / 10");
            var sorted = UiText(board, "Sorted", new Vector2(0f, 130f), new Vector2(1100f, 80f), 52f, "Right first time: 100%");
            var coins = UiText(board, "Coins", new Vector2(0f, 50f), new Vector2(1100f, 80f), 52f, "Coins: +120");
            coins.color = CoinColor;
            var years = UiText(board, "Years", new Vector2(0f, -70f), new Vector2(1100f, 140f), 54f, "You saved the lake from up to 450 years of pollution.");
            years.fontStyle = FontStyles.Bold;

            var retry = UiButton(board, "Retry Button", new Vector2(-260f, -330f), new Vector2(420f, 150f), "UI_RETRY", 64f);
            var cont = UiButton(board, "Continue Button", new Vector2(260f, -330f), new Vector2(420f, 150f), "UI_CONTINUE", 64f);

            var recap = canvas.gameObject.AddComponent<RecapBoard>();
            SetField(recap, "board", board.gameObject);
            SetField(recap, "outcomeText", outcome);
            SetField(recap, "collectedText", collected);
            SetField(recap, "sortedText", sorted);
            SetField(recap, "coinsText", coins);
            SetField(recap, "yearsText", years);
            SetField(recap, "retryButton", retry);
            SetField(recap, "continueButton", cont);
            SetField(recap, "continueLabel", cont.GetComponentInChildren<LocalizedText>());
            return recap;
        }

        // ---------------------------------------------------------------- fade

        static ScreenFader BuildFader(Transform headCamera)
        {
            // The one thing glued to the face: a black square 12 cm in front of the eyes.
            var canvas = UiCanvas(headCamera, "Screen Fader", new Vector2(1000f, 1000f), new Vector3(0f, 0f, 0.12f), Vector3.zero);
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            var black = UiPanel(canvas, "Black", Vector2.zero, new Vector2(1000f, 1000f), Color.black);
            var group = black.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var fader = canvas.gameObject.AddComponent<ScreenFader>();
            SetField(fader, "group", group);
            return fader;
        }

        // ---------------------------------------------------------------- mini-map on the bow

        static MinimapCamera BuildMinimap(Transform kayak, Camera headCamera, Materials mats, out RectTransform canvasRect)
        {
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(MinimapTexturePath);

            // Camera high above, only sees the MinimapIcons layer.
            var camGo = new GameObject("Minimap Camera");
            camGo.transform.SetParent(kayak, false);
            camGo.transform.localPosition = new Vector3(0f, 60f, 0f);
            camGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 25f;
            cam.cullingMask = 1 << MinimapLayerIndex;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.35f, 0.55f, 1f);
            cam.targetTexture = texture;
            cam.depth = -10f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 120f;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            var minimap = camGo.AddComponent<MinimapCamera>();
            SetField(minimap, "kayak", kayak);

            // The head camera must NOT see the map icons.
            headCamera.cullingMask &= ~(1 << MinimapLayerIndex);

            // Kayak arrow in the centre of the map.
            var arrow = Visual(PrimitiveType.Cube, "Minimap Kayak", kayak, new Vector3(0f, 2f, 0f), new Vector3(1.4f, 0.1f, 3f), mats.minimapKayak);
            arrow.layer = MinimapLayerIndex;
            var arrowTip = Visual(PrimitiveType.Cube, "Minimap Kayak Tip", arrow.transform, new Vector3(0f, 0f, 0.6f), new Vector3(0.5f, 1f, 0.3f), mats.bowMarker);
            arrowTip.layer = MinimapLayerIndex;

            // Display lying on the bow, tilted toward the player.
            var canvas = UiCanvas(kayak, "Minimap", new Vector2(320f, 320f), new Vector3(0f, 0.3f, 1.05f), new Vector3(55f, 0f, 0f));
            UiPanel(canvas, "Frame (D)", Vector2.zero, new Vector2(320f, 320f), new Color(0.95f, 0.95f, 0.9f));
            var mapGo = new GameObject("Map", typeof(RectTransform));
            mapGo.transform.SetParent(canvas, false);
            Place((RectTransform)mapGo.transform, Vector2.zero, new Vector2(290f, 290f));
            var raw = mapGo.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            canvasRect = canvas;
            return minimap;
        }

        // ---------------------------------------------------------------- UI helpers

        static RectTransform UiCanvas(Transform parent, string name, Vector2 sizePx, Vector3 localPos, Vector3 localEuler)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = sizePx;
            rect.localScale = Vector3.one * 0.001f;
            rect.localPosition = localPos;
            rect.localRotation = Quaternion.Euler(localEuler);
            return rect;
        }

        static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static RectTransform UiPanel(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            Place(rect, position, size);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        static void UiIcon(RectTransform parent, string name, Vector2 position, Vector2 size, Color color) =>
            UiPanel(parent, name, position, size, color);

        static TextMeshProUGUI UiText(RectTransform parent, string name, Vector2 position, Vector2 size, float fontSize, string text)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, position, size);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>A pointable button: background, label (from the CSV if lineId is given), collider on the Pointable layer.</summary>
        static WorldButton UiButton(RectTransform parent, string name, Vector2 position, Vector2 size, string lineId, float fontSize)
        {
            var rect = UiPanel(parent, name, position, size, new Color(0.12f, 0.35f, 0.55f, 0.95f));
            var go = rect.gameObject;
            go.layer = PointableLayerIndex;

            var collider = go.AddComponent<BoxCollider>();
            collider.size = new Vector3(size.x, size.y, 30f); // canvas units: 1 = 1 mm
            collider.isTrigger = true;

            var label = UiText(rect, "Label", Vector2.zero, size, fontSize, lineId ?? "");
            label.fontStyle = FontStyles.Bold;
            if (!string.IsNullOrEmpty(lineId))
            {
                var localized = label.gameObject.AddComponent<LocalizedText>();
                var so = new SerializedObject(localized);
                so.FindProperty("lineId").stringValue = lineId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var button = go.AddComponent<WorldButton>();
            SetField(button, "background", go.GetComponent<Image>());
            return button;
        }
    }
}

using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Clean Waters → Kayak → Build Dashboard.
    /// Turns the deck HUD and the mini-map of Prefabs/Kayak into one dashboard above the bow, laid out like
    /// the design:  [ 4/10 ]   [ time bar 4:30/5:00 ]   [ 500 ]
    ///              [ lake map | ( mini-map ) | characters ]
    /// The Finish button goes off the panel, to the right and lower, turned toward the player, so pointing
    /// ahead at trash never crosses it. Pictures come from the "Dashboard Art" asset (UI/Dashboard Art.asset).
    /// Every level uses the Kayak prefab, so all get it. Safe to run again: it only moves and restyles.
    /// Backup of the previous prefab: Library/Backups/Kayak.before-dashboard.prefab (not committed).
    /// </summary>
    public static class KayakDashboardMenu
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Kayak.prefab";
        const string ArtPath = "Assets/_Project/UI/Dashboard Art.asset";

        // Placement on the kayak (m, kayak-local). Change and run again to adjust.
        static readonly Vector3 Position = new Vector3(0f, 0.5f, 0.8f);
        const float TiltDegrees = 45f;          // 0 = upright, 90 = flat on the deck
        const float Scale = 0.0008f;            // 1 UI unit = 0.8 mm → panel ≈ 0.85 m wide

        // Layout in UI units (centre of the dashboard = 0,0).
        static readonly Vector2 CanvasSize = new Vector2(1150f, 560f);
        static readonly Vector2 PanelPos = new Vector2(0f, -80f), PanelSize = new Vector2(1060f, 270f);
        static readonly Vector2 MinimapPos = new Vector2(0f, -80f);
        const float MinimapSize = 330f;
        static readonly Vector2 LakeMapPos = new Vector2(-360f, -80f), SideButtonSize = new Vector2(330f, 270f); // same height as the panel
        static readonly Vector2 CharactersPos = new Vector2(360f, -80f);
        static readonly Vector2 CounterPos = new Vector2(-330f, 145f), BadgeSize = new Vector2(260f, 90f);
        static readonly Vector2 CoinsPos = new Vector2(330f, 145f);
        // Number positions inside the badges (x from the badge centre). The badge pictures hold the icons.
        static readonly Vector2 CounterTextOffset = new Vector2(-40f, 0f), CoinsTextOffset = new Vector2(40f, 0f);
        static readonly Vector2 BadgeTextSize = new Vector2(160f, 80f);
        static readonly Vector2 TimeTextOffset = new Vector2(0f, -25f);
        static readonly Vector2 TimePos = new Vector2(0f, 205f), TimeSize = new Vector2(380f, 110f);
        static readonly Vector2 SettingsPos = new Vector2(0f, -290f);
        static readonly Vector2 DonePos = new Vector2(760f, -150f);
        const float DoneTurnDegrees = 35f;

        [MenuItem("Clean Waters/Kayak/Create Dashboard Art (picture slots)")]
        static void CreateArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<DashboardArt>(ArtPath);
            if (art == null)
            {
                System.IO.Directory.CreateDirectory("Assets/_Project/UI");
                art = ScriptableObject.CreateInstance<DashboardArt>();
                AssetDatabase.CreateAsset(art, ArtPath);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = art;
            EditorGUIUtility.PingObject(art);
        }

        [MenuItem("Clean Waters/Kayak/Build Dashboard")]
        static void Build()
        {
            var art = AssetDatabase.LoadAssetAtPath<DashboardArt>(ArtPath);
            // 0 = pictures only (keeps what you moved/resized by hand), 1 = cancel, 2 = pictures + reset layout.
            int choice = EditorUtility.DisplayDialogComplex("Kayak dashboard",
                "Update the dashboard in Prefabs/Kayak" + (art != null ? " with the pictures from Dashboard Art." : " (no Dashboard Art yet).") +
                "\n\n'Pictures only' keeps the positions and sizes you set by hand.\n'Reset layout' puts everything back to the default layout." +
                "\n\nA backup is saved in Library/Backups.", "Pictures only", "Cancel", "Reset layout");
            if (choice == 1) return;
            doLayout = choice == 2;

            System.IO.Directory.CreateDirectory("Library/Backups");
            System.IO.File.Copy(PrefabPath, "Library/Backups/Kayak.before-dashboard.prefab", true);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var hud = Find(root.transform, "HUD") as RectTransform;
                var minimap = Find(root.transform, "Minimap") as RectTransform;
                if (hud == null || minimap == null) { Say("Could not find the HUD or Minimap object in the Kayak prefab."); return; }

                // First build ever: always lay out.
                if (hud.Find("Dashboard Panel") == null) doLayout = true;

                // The HUD canvas is the dashboard.
                if (doLayout) {
                hud.localPosition = Position;
                hud.localRotation = Quaternion.Euler(TiltDegrees, 0f, 0f);
                hud.localScale = Vector3.one * Scale;
                hud.sizeDelta = CanvasSize; }

                // Panel behind the row.
                var panel = Child(hud, "Dashboard Panel");
                panel.SetAsFirstSibling();
                Rect(panel, PanelPos, PanelSize);
                var panelImg = Img(panel.gameObject);
                panelImg.raycastTarget = false;
                Picture(panelImg, art?.panel, new Color(0.65f, 0.8f, 0.82f, 0.95f));

                // Mini-map in the middle (it is hidden outside levels by the story scripts, as before).
                if (minimap.parent != hud || doLayout)
                {
                    minimap.SetParent(hud, false);
                    minimap.localRotation = Quaternion.identity;
                    minimap.localScale = Vector3.one;
                }
                Rect(minimap, MinimapPos, new Vector2(MinimapSize, MinimapSize));

                var frame = minimap.Find("Frame (D)") as RectTransform;
                if (frame != null) { Fill(frame); Picture(frame.GetComponent<Image>(), art?.minimapFrame, null); }
                var map = (minimap.Find("Map") ?? minimap.Find("Map Mask/Map")) as RectTransform;
                if (map != null)
                {
                    // Round map: the square camera picture is cut to a circle by a mask.
                    var mask = Child(minimap, "Map Mask");
                    Rect(mask, Vector2.zero, new Vector2(MinimapSize - 30f, MinimapSize - 30f));
                    var maskImg = Img(mask.gameObject);
                    maskImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                    maskImg.raycastTarget = false;
                    var m = mask.TryGetComponent<Mask>(out var existing) ? existing : mask.gameObject.AddComponent<Mask>();
                    m.showMaskGraphic = false;
                    map.SetParent(mask, false);
                    Fill(map);
                    if (frame != null) frame.SetAsLastSibling(); // frame drawn over the map edge
                }

                // Lake map / characters / settings buttons: out of the mini-map so they stay visible everywhere.
                PictureButton(Move(minimap, hud, "Lake Map Button"), LakeMapPos, SideButtonSize, art?.lakeMapButton, art?.lakeMapButtonHover);
                PictureButton(Move(minimap, hud, "Characters Button"), CharactersPos, SideButtonSize, art?.charactersButton, art?.charactersButtonHover);
                var settings = Move(minimap, hud, "Settings Button");
                if (settings != null) { if (art != null && art.settingsButton != null) PictureButton(settings, SettingsPos, settings.sizeDelta, art.settingsButton, art.settingsButtonHover); else Rect(settings, SettingsPos, settings.sizeDelta); }

                // Trash counter badge (top left).
                var counter = hud.Find("Counter") as RectTransform;
                if (counter != null)
                {
                    Rect(counter, CounterPos, BadgeSize);
                    Picture(Img(counter.gameObject), art?.counterBadge, null);
                    var count = counter.Find("Count") as RectTransform;
                    if (count != null) { Rect(count, CounterTextOffset, BadgeTextSize); Center(count); }
                    var icon = counter.Find("Icon (D) Bottle") as RectTransform;
                    if (icon != null) icon.gameObject.SetActive(false); // the badge picture has the icon
                }

                // Time and coins: the old box becomes an invisible holder; its parts go to their own places.
                var timeAndCoins = hud.Find("Time And Coins") as RectTransform;
                if (timeAndCoins != null)
                {
                    Rect(timeAndCoins, Vector2.zero, CanvasSize);
                    var holderImg = timeAndCoins.GetComponent<Image>();
                    if (holderImg != null) holderImg.enabled = false;

                    var time = timeAndCoins.Find("Time") as RectTransform;
                    if (time != null)
                    {
                        Rect(time, TimePos, TimeSize);
                        var barBack = time.Find("Bar Back") as RectTransform;
                        if (barBack != null)
                        {
                            Rect(barBack, new Vector2(0f, 30f), new Vector2(360f, 30f));
                            Picture(barBack.GetComponent<Image>(), art?.timeBarBack, null, false);
                            var fill = barBack.Find("Bar Fill");
                            if (fill != null) Picture(fill.GetComponent<Image>(), art?.timeBarFill, null, false);
                        }
                        var timeText = time.Find("Time Text") as RectTransform;
                        if (timeText != null) { Rect(timeText, TimeTextOffset, new Vector2(360f, 60f)); Center(timeText); }
                    }

                    var badge = Child(timeAndCoins, "Coins Badge");
                    badge.SetAsFirstSibling();
                    Rect(badge, CoinsPos, BadgeSize);
                    var badgeImg = Img(badge.gameObject);
                    badgeImg.raycastTarget = false;
                    Picture(badgeImg, art?.coinsBadge, new Color(0.05f, 0.08f, 0.12f, 0.85f));

                    var coinIcon = timeAndCoins.Find("Icon (D) Coin") as RectTransform;
                    if (coinIcon != null) coinIcon.gameObject.SetActive(false); // the badge picture has the icon
                    var coins = timeAndCoins.Find("Coins") as RectTransform;
                    if (coins != null) { Rect(coins, CoinsPos + CoinsTextOffset, BadgeTextSize); Center(coins); }
                    var gain = timeAndCoins.Find("Coins Gain") as RectTransform;
                    if (gain != null) Rect(gain, CoinsPos + new Vector2(30f, 70f), new Vector2(150f, 50f));
                }

                // Mini-map drawn over the side buttons where they overlap (UI draws lower in the list on top).
                minimap.SetAsLastSibling();

                // Finish button: beside the dashboard, lower, turned toward the player.
                var done = hud.Find("Done Button") as RectTransform;
                if (done != null)
                {
                    Rect(done, DonePos, done.sizeDelta);
                    if (doLayout) done.localRotation = Quaternion.Euler(0f, DoneTurnDegrees, 0f);
                    done.SetAsLastSibling();
                    var turn = done.localRotation;
                    if (art != null && art.finishButton != null) PictureButton(done, DonePos, done.sizeDelta, art.finishButton, art.finishButtonHover);
                    done.localRotation = doLayout ? Quaternion.Euler(0f, DoneTurnDegrees, 0f) : turn;
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Say("Dashboard built in Prefabs/Kayak. Press Play to see it." +
                    (art == null ? "\n\nNext: Clean Waters → Kayak → Create Dashboard Art, fill the picture slots, and run Build Dashboard again." : ""));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------- helpers ----------

        static RectTransform Move(Transform from, Transform to, string name)
        {
            var t = (from.Find(name) ?? to.Find(name)) as RectTransform;
            if (t == null) { Debug.LogWarning($"[Dashboard] '{name}' not found."); return null; }
            if (t.parent == to) return t; // already moved: keep hand changes
            t.SetParent(to, false);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return t;
        }

        /// <summary>A WorldButton whose whole face is a picture: no blue box, no label/icon, collider fits it.</summary>
        static void PictureButton(RectTransform button, Vector2 pos, Vector2 size, Sprite sprite, Sprite hover = null)
        {
            if (button == null) return;
            Rect(button, pos, size);
            if (sprite != null)
            {
                var img = button.GetComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.color = Color.white;
                var wb = button.GetComponent<CleanWaters.UI.WorldButton>();
                if (wb != null)
                {
                    var so = new SerializedObject(wb);
                    so.FindProperty("normalColor").colorValue = Color.white;
                    so.FindProperty("hoverColor").colorValue = hover != null ? Color.white : new Color(0.8f, 1f, 1f, 1f);
                    so.FindProperty("hoverSprite").objectReferenceValue = hover;
                    so.FindProperty("disabledColor").colorValue = new Color(0.8f, 0.8f, 0.8f, 1f); // slightly dimmed, not see-through
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (Transform child in button)
                    if (child.name == "Label" || child.name.StartsWith("Icon")) child.gameObject.SetActive(false);
            }
            FitChildren(button);
        }

        static void FitChildren(RectTransform button)
        {
            var box = button.GetComponent<BoxCollider>();
            if (box != null) { box.center = Vector3.zero; box.size = new Vector3(button.sizeDelta.x, button.sizeDelta.y, 10f); }
        }

        static void Picture(Image img, Sprite sprite, Color? colorWithout, bool keepShape = true)
        {
            if (img == null) return;
            if (sprite != null) { img.sprite = sprite; img.color = Color.white; img.preserveAspect = keepShape; img.type = Image.Type.Simple; }
            else if (colorWithout.HasValue && img.sprite == null) img.color = colorWithout.Value;
        }

        static void Center(RectTransform t)
        {
            if (t.TryGetComponent<TMPro.TMP_Text>(out var text)) text.alignment = TMPro.TextAlignmentOptions.Center;
        }

        static RectTransform Child(Transform parent, string name)
        {
            var t = parent.Find(name) as RectTransform;
            if (t != null) return t;
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            t = (RectTransform)go.transform;
            t.SetParent(parent, false);
            return t;
        }

        static Image Img(GameObject go) => go.TryGetComponent<Image>(out var i) ? i : go.AddComponent<Image>();

        static bool doLayout = true;

        /// <summary>Position and size (skipped in "Pictures only" mode so hand changes survive).</summary>
        static void Rect(RectTransform t, Vector2 pos, Vector2 size)
        {
            if (!doLayout) return;
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
            t.sizeDelta = size;
            t.anchoredPosition3D = new Vector3(pos.x, pos.y, 0f);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }

        static void Fill(RectTransform t)
        {
            if (!doLayout) return;
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static void Say(string msg)
        {
            Debug.Log("[Dashboard] " + msg);
            EditorUtility.DisplayDialog("Kayak dashboard", msg, "OK");
        }
    }
}

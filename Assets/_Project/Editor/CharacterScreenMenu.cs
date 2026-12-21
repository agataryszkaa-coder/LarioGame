using CleanWaters.Dialogue;
using CleanWaters.Meta;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Clean Waters → Kayak → Build Character Screen: lays out the characters screen in the Kayak
    /// prefab with the Figma pictures (panel, 3 cards + hover, price tag + leaf, close X, coin tag),
    /// bigger than before, and fills the card pictures + descriptions into the Character data.
    /// Every scene uses the Kayak prefab, so all levels change. A backup goes to Library/Backups.
    /// Sizes are in canvas units (1 unit = 1 mm in the game).
    /// </summary>
    public static class CharacterScreenMenu
    {
        const string PrefabPath = "Assets/_Project/Prefabs/Kayak.prefab";
        const string UiDir = "Assets/_Project/UI/";
        const string CharactersDir = "Assets/_Project/Data/Characters/";
        const string FontPath = UiDir + "Orbitron/Orbitron-VariableFont_wght SDF.asset";

        static readonly Vector2 PanelSize = new Vector2(1600f, 985f);
        static readonly Vector2 TitlePos = new Vector2(-170f, 320f), TitleSize = new Vector2(1000f, 130f);
        static readonly Vector2 CoinsTagPos = new Vector2(530f, 325f), CoinsTagSize = new Vector2(400f, 122f);
        static readonly Vector2 CoinsTextOffset = new Vector2(66f, 0f), CoinsTextSize = new Vector2(250f, 96f);
        static readonly Vector2 ClosePos = new Vector2(-750f, 445f), CloseSize = new Vector2(120f, 120f);
        static readonly Vector2 CardSize = new Vector2(435f, 614f);
        const float CardSpacing = 480f, CardY = -140f;
        // Inside a card (its centre = 0,0):
        static readonly Vector2 PriceTagPos = new Vector2(0f, -71f), PriceTagSize = new Vector2(300f, 90f);
        static readonly Vector2 LeafPos = new Vector2(-105f, 0f), LeafSize = new Vector2(66f, 66f);
        static readonly Vector2 StatusPos = new Vector2(25f, 0f), StatusSize = new Vector2(210f, 80f);
        static readonly Vector2 DescriptionPos = new Vector2(0f, -189f), DescriptionSize = new Vector2(295f, 105f);

        static readonly Color Teal = new Color(0.02f, 0.45f, 0.48f);
        static readonly Color DarkTeal = new Color(0.04f, 0.3f, 0.33f);

        static readonly (string asset, string art, string desc)[] Characters =
        {
            ("Character_Rune", "char_rune", "UI_CHAR_RUNE_DESC"),
            ("Character_Bob", "char_bob", "UI_CHAR_BOB_DESC"),
            ("Character_Ada", "char_ada", "UI_CHAR_ADA_DESC"),
        };

        [MenuItem("Clean Waters/Kayak/Build Character Screen")]
        static void Build()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == PrefabPath)
            {
                Say("The Kayak prefab is open. Close it first (the < arrow at the top of the Hierarchy, save if asked), then run this again.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Build Character Screen",
                "Lay out the characters screen in Prefabs/Kayak with your new pictures (used in every scene).\n\nA backup is saved in Library/Backups.",
                "Build", "Cancel")) return;

            RebuildRunePrefab();
            FillCharacterData();

            System.IO.Directory.CreateDirectory("Library/Backups");
            System.IO.File.Copy(PrefabPath, "Library/Backups/Kayak.before-characters.prefab", true);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var screenComp = root.GetComponentInChildren<CharacterScreen>(true);
                if (screenComp == null) { Say("No CharacterScreen in the Kayak prefab."); return; }
                var so = new SerializedObject(screenComp);
                var canvas = (RectTransform)screenComp.transform;
                var screen = (RectTransform)((GameObject)so.FindProperty("screen").objectReferenceValue).transform;
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

                // Panel
                canvas.sizeDelta = PanelSize;
                Place(screen, Vector2.zero, PanelSize);
                var bg = screen.GetComponent<Image>();
                bg.sprite = Sprite("lang_panel_bg");
                bg.color = Color.white;
                bg.type = Image.Type.Simple;

                // Title (live text, English/Italian)
                var title = screen.Find("Title") as RectTransform;
                if (title != null)
                {
                    Place(title, TitlePos, TitleSize);
                    var t = title.GetComponent<TextMeshProUGUI>();
                    Style(t, font, 84f, Teal, TextAlignmentOptions.Left);
                    t.fontStyle = FontStyles.Normal;
                    t.textWrappingMode = TextWrappingModes.NoWrap; // Italian is longer: shrink, don't wrap
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 48f;
                    t.fontSizeMax = 84f;
                    var loc = title.GetComponent<LocalizedText>();
                    if (loc != null) SetString(loc, "lineId", "UI_CHOOSE_CHARACTER");
                    t.text = "Choose your character";
                }

                // Coins: tag picture + live number
                var oldCoinIcon = screen.Find("Icon (D) Coin");
                if (oldCoinIcon != null) oldCoinIcon.gameObject.SetActive(false);
                var coinTag = Child(screen, "Coins Tag");
                Place(coinTag, CoinsTagPos, CoinsTagSize);
                var coinImg = Img(coinTag.gameObject);
                coinImg.sprite = Sprite("Dashboard/tag_coins");
                coinImg.color = Color.white;
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;
                var coins = so.FindProperty("coinsText").objectReferenceValue as TMP_Text;
                if (coins != null)
                {
                    coins.transform.SetParent(coinTag, false);
                    Place((RectTransform)coins.transform, CoinsTextOffset, CoinsTextSize);
                    Style(coins, font, 66f, Color.white, TextAlignmentOptions.Center);
                    coins.transform.SetAsLastSibling();
                }

                // Close X
                var close = so.FindProperty("closeButton").objectReferenceValue as WorldButton;
                if (close != null) PictureButton(close, ClosePos, CloseSize, Sprite("close"), Sprite("close_hover"));

                // Cards
                var tiles = so.FindProperty("tiles");
                for (int i = 0; i < tiles.arraySize; i++)
                {
                    var tile = tiles.GetArrayElementAtIndex(i).objectReferenceValue as CharacterTile;
                    if (tile == null) continue;
                    BuildCard(tile, new Vector2((i - (tiles.arraySize - 1) * 0.5f) * CardSpacing, CardY), font,
                        i < Characters.Length ? Characters[i].art : null);
                }

                // Character pop-up: a full second page in the same panel, drawn over the cards.
                BuildPopup(so, screen, font, title != null ? title.gameObject : null, close != null ? close.gameObject : null);
                coinTag.SetAsLastSibling(); // coins stay visible on both pages

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[Character Screen] Built in Prefabs/Kayak. Backup: Library/Backups/Kayak.before-characters.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void BuildCard(CharacterTile tile, Vector2 pos, TMP_FontAsset font, string art)
        {
            var tso = new SerializedObject(tile);
            var button = tso.FindProperty("button").objectReferenceValue as WorldButton;
            var rect = (RectTransform)tile.transform;

            // The card picture itself (CharacterData sets the right one when the screen opens).
            PictureButton(button, pos, CardSize, art != null ? Sprite(art) : null, art != null ? Sprite(art + "_hover") : null);

            var tag = Child(rect, "Price Tag");
            Place(tag, PriceTagPos, PriceTagSize);
            var tagImg = Img(tag.gameObject);
            tagImg.sprite = Sprite("price_tag");
            tagImg.color = Color.white;
            tagImg.preserveAspect = true;
            tagImg.raycastTarget = false;

            var leaf = Child(tag, "Leaf");
            Place(leaf, LeafPos, LeafSize);
            var leafImg = Img(leaf.gameObject);
            leafImg.sprite = Sprite("icon_leaf");
            leafImg.color = Color.white;
            leafImg.preserveAspect = true;
            leafImg.raycastTarget = false;

            var status = tso.FindProperty("statusText").objectReferenceValue as TMP_Text;
            if (status != null)
            {
                status.transform.SetParent(tag, false);
                Place((RectTransform)status.transform, StatusPos, StatusSize);
                Style(status, font, 50f, Color.white, TextAlignmentOptions.Center);
                status.fontStyle = FontStyles.Bold;
                status.enableAutoSizing = true;
                status.fontSizeMin = 24f;
                status.fontSizeMax = 50f;
            }

            var descGo = rect.Find("Description");
            TextMeshProUGUI desc;
            if (descGo == null)
            {
                var go = new GameObject("Description", typeof(RectTransform));
                go.transform.SetParent(rect, false);
                desc = go.AddComponent<TextMeshProUGUI>();
            }
            else desc = descGo.GetComponent<TextMeshProUGUI>();
            Place((RectTransform)desc.transform, DescriptionPos, DescriptionSize);
            Style(desc, font, 22f, DarkTeal, TextAlignmentOptions.Center);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.enableAutoSizing = true;
            desc.fontSizeMin = 12f;
            desc.fontSizeMax = 24f;
            desc.raycastTarget = false;
            desc.text = "Description";

            tso.FindProperty("priceIcon").objectReferenceValue = leaf.gameObject;
            tso.FindProperty("descriptionText").objectReferenceValue = desc;
            tso.ApplyModifiedPropertiesWithoutUndo();

            // Old tile parts: hidden in the prefab too (the code hides them when a card picture is set).
            foreach (var n in new[] { "Icon (D)", "Padlock (D)", "Name" })
            {
                var c = rect.Find(n);
                if (c != null) c.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ pop-up page

        // Centre-based positions in the 1600 × 1000 panel (from the Figma mockup).
        static readonly Vector2 SpeedBoxPos = new Vector2(268f, 150f), OverviewBoxPos = new Vector2(268f, -90f);
        static readonly Vector2 StatBoxSize = new Vector2(765f, 195f);
        static readonly Vector2 StatIconPos = new Vector2(-300f, 0f), StatIconSize = new Vector2(145f, 137f);
        static readonly Vector2 StatLabelPos = new Vector2(-55f, 32f), StatLabelSize = new Vector2(300f, 60f);
        static readonly Vector2 StatBarPos = new Vector2(-40f, -45f), StatBarSize = new Vector2(340f, 40f);
        static readonly Vector2 SegmentSize = new Vector2(48f, 34f);
        const float SegmentSpacing = 56f;
        static readonly Vector2 LevelPos = new Vector2(262f, 64f), LevelSize = new Vector2(200f, 46f);
        static readonly Vector2 UpgradePos = new Vector2(262f, -18f), UpgradeSize = new Vector2(240f, 99f);
        // The arrow is on the left of the picture: the price is centred in the space right of it.
        static readonly Vector2 UpgradeLabelPos = new Vector2(30f, 3f), UpgradeLabelSize = new Vector2(150f, 70f);
        static readonly Vector2 ActionPos = new Vector2(278f, -322f), ActionSize = new Vector2(387f, 149f);
        static readonly Vector2 ActionLabelSize = new Vector2(330f, 110f);
        static readonly Vector2 NamePos = new Vector2(-425f, -361f), NameSize = new Vector2(600f, 120f);
        static readonly Vector3 StandPos = new Vector3(-431f, -250f, -200f);
        const float ModelHeight = 0.75f; // stand units (stand scale 900 → about 0.67 m)

        static void BuildPopup(SerializedObject so, RectTransform screen, TMP_FontAsset font, GameObject title, GameObject mainClose)
        {
            var popup = (RectTransform)((GameObject)so.FindProperty("popup").objectReferenceValue).transform;
            popup.SetAsLastSibling();
            Place(popup, Vector2.zero, PanelSize);
            var bg = Img(popup.gameObject);
            bg.sprite = Sprite("lang_panel_bg");
            bg.color = Color.white;
            bg.raycastTarget = false;

            var popupClose = so.FindProperty("popupClose").objectReferenceValue as WorldButton;
            if (popupClose != null) PictureButton(popupClose, ClosePos, CloseSize, Sprite("close"), Sprite("close_hover"));

            var name = so.FindProperty("popupName").objectReferenceValue as TMP_Text;
            if (name != null)
            {
                Place((RectTransform)name.transform, NamePos, NameSize);
                Style(name, font, 96f, Teal, TextAlignmentOptions.Center);
                name.fontStyle = FontStyles.Bold;
            }
            var kind = so.FindProperty("popupKind").objectReferenceValue as TMP_Text;
            if (kind != null) kind.gameObject.SetActive(false); // not in the new design

            var stand = so.FindProperty("modelStand").objectReferenceValue as Transform;
            if (stand != null) stand.localPosition = StandPos;

            var speedLevel = BuildStat(popup, "Speed Box", SpeedBoxPos, "popup_icon_speed", popup.Find("Speed Label"),
                so.FindProperty("speedBar").objectReferenceValue as SegmentBar,
                so.FindProperty("speedUpgrade").objectReferenceValue as WorldButton, font);
            var overviewLevel = BuildStat(popup, "Overview Box", OverviewBoxPos, "popup_icon_vision", popup.Find("Overview Label"),
                so.FindProperty("overviewBar").objectReferenceValue as SegmentBar,
                so.FindProperty("overviewUpgrade").objectReferenceValue as WorldButton, font);

            var action = so.FindProperty("actionButton").objectReferenceValue as WorldButton;
            if (action != null)
            {
                PictureButton(action, ActionPos, ActionSize, Sprite("btn_bg_hover 1"), Sprite("btn_bg_hover_hover"));
                SetColor(action, "disabledColor", Color.white); // "in use" has its own grey picture
                ButtonLabel(action, Vector2.zero, ActionLabelSize, font, 64f);
            }
            if (popupClose != null) popupClose.transform.SetAsLastSibling();

            so.Update();
            so.FindProperty("speedLevelText").objectReferenceValue = speedLevel;
            so.FindProperty("overviewLevelText").objectReferenceValue = overviewLevel;
            so.FindProperty("actionInUseSprite").objectReferenceValue = Sprite("popup_btn_inuse");
            so.FindProperty("compactUpgradeLabels").boolValue = true;
            so.FindProperty("modelHeight").floatValue = ModelHeight;
            var hide = so.FindProperty("hideWhilePopup");
            hide.arraySize = 2;
            hide.GetArrayElementAtIndex(0).objectReferenceValue = title;
            hide.GetArrayElementAtIndex(1).objectReferenceValue = mainClose;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static TMP_Text BuildStat(RectTransform popup, string boxName, Vector2 pos, string icon, Transform label,
            SegmentBar bar, WorldButton upgrade, TMP_FontAsset font)
        {
            var box = Child(popup, boxName);
            Place(box, pos, StatBoxSize);
            var boxImg = Img(box.gameObject);
            boxImg.sprite = Sprite("popup_stats_box");
            boxImg.color = Color.white;
            boxImg.raycastTarget = false;

            var iconRect = Child(box, "Icon");
            Place(iconRect, StatIconPos, StatIconSize);
            var iconImg = Img(iconRect.gameObject);
            iconImg.sprite = Sprite(icon);
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            if (label != null)
            {
                label.SetParent(box, false);
                Place((RectTransform)label, StatLabelPos, StatLabelSize);
                var t = label.GetComponent<TMP_Text>();
                Style(t, font, 42f, Teal, TextAlignmentOptions.Left);
                t.fontStyle = FontStyles.UpperCase;
            }

            if (bar != null)
            {
                var barRect = (RectTransform)bar.transform;
                barRect.SetParent(box, false);
                Place(barRect, StatBarPos, StatBarSize);
                var segs = barRect.GetComponentsInChildren<Image>(true);
                float start = -(segs.Length - 1) * 0.5f * SegmentSpacing;
                for (int i = 0; i < segs.Length; i++)
                {
                    Place((RectTransform)segs[i].transform, new Vector2(start + i * SegmentSpacing, 0f), SegmentSize);
                    segs[i].preserveAspect = true;
                }
                var bso = new SerializedObject(bar);
                bso.FindProperty("filledSprite").objectReferenceValue = Sprite("popup_bar_full");
                bso.FindProperty("emptySprite").objectReferenceValue = Sprite("popup_bar_empty");
                bso.ApplyModifiedPropertiesWithoutUndo();
            }

            if (upgrade != null)
            {
                upgrade.transform.SetParent(box, false);
                PictureButton(upgrade, UpgradePos, UpgradeSize, Sprite("popup_btn_upgrade"), Sprite("popup_btn_upgrade_hover"));
                ButtonLabel(upgrade, UpgradeLabelPos, UpgradeLabelSize, font, 52f);
            }

            var levelRect = Child(box, "Level");
            Place(levelRect, LevelPos, LevelSize);
            var level = levelRect.TryGetComponent<TextMeshProUGUI>(out var existing) ? existing : levelRect.gameObject.AddComponent<TextMeshProUGUI>();
            Style(level, font, 30f, DarkTeal, TextAlignmentOptions.Center);
            level.raycastTarget = false;
            level.text = "Lvl 1/6";
            return level;
        }

        static void ButtonLabel(WorldButton button, Vector2 pos, Vector2 size, TMP_FontAsset font, float fontSize)
        {
            var label = button.transform.Find("Label");
            if (label == null) return;
            label.gameObject.SetActive(true);
            label.SetAsLastSibling();
            Place((RectTransform)label, pos, size);
            var t = label.GetComponent<TMP_Text>();
            Style(t, font, fontSize, Color.white, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = fontSize * 0.5f;
            t.fontSizeMax = fontSize;
        }

        static void SetColor(Object target, string field, Color value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ models

        const string RunePrefabPath = "Assets/_Project/Prefabs/Characters/Character_Rune.prefab";
        const string RuneModelPath = "Assets/_Project/Models/characters/rune-new.fbx";

        /// <summary>Character_Rune now holds the new Rune model (the old one was deleted). Size is fitted on screen.</summary>
        const string RuneTexturesDir = "Assets/_Project/Models/characters/rune_textures/";
        const string RuneMaterialPath = "Assets/_Project/Materials/Rune.mat";

        /// <summary>
        /// Clean Waters → Kayak → Rune Material From Textures: makes a URP material from the Blender
        /// textures in Models/characters/rune_textures (colour Image_0, normal Image_2) and puts it on rune-new.fbx.
        /// </summary>
        [MenuItem("Clean Waters/Kayak/Rune Material From Textures")]
        static void RuneMaterial()
        {
            // Found by name anywhere in _Project (Image_0 = colour, Image_2 = normal map).
            string colourPath = FindTexture("Image_0"), normalPath = FindTexture("Image_2");
            var colour = colourPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(colourPath) : null;
            if (colour == null)
            {
                Say("Put the Blender textures (Image_0.jpg, Image_2.jpg) anywhere in Assets/_Project first.");
                return;
            }
            if (normalPath != null && AssetImporter.GetAtPath(normalPath) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            var normal = normalPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(RuneMaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, RuneMaterialPath);
            }
            mat.SetTexture("_BaseMap", colour);
            mat.SetColor("_BaseColor", Color.white);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.25f); // Blender roughness/metallic maps are not in URP's format: a soft matte look instead
            EditorUtility.SetDirty(mat);

            // Every material inside the model uses it.
            var importer = (ModelImporter)AssetImporter.GetAtPath(RuneModelPath);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(RuneModelPath))
                if (asset is Material embedded)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), mat);
            importer.SaveAndReimport();
            AssetDatabase.SaveAssets();
            Debug.Log("[Rune] Material " + RuneMaterialPath + " made and put on rune-new.fbx.");
        }

        static string FindTexture(string startsWith)
        {
            foreach (var guid in AssetDatabase.FindAssets(startsWith + " t:Texture2D", new[] { "Assets/_Project" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileName(path).StartsWith(startsWith + ".")) return path;
            }
            return null;
        }

        static void RebuildRunePrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RuneModelPath);
            if (model == null) { Debug.LogWarning("[Character Screen] " + RuneModelPath + " not found: Rune keeps its old model."); return; }
            var root = new GameObject("Character_Rune");
            try
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                inst.transform.SetParent(root.transform, false);
                // Lying down (exported Z-up)? Stand it up.
                var rs = inst.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    if (b.size.y < Mathf.Max(b.size.x, b.size.z) * 0.6f)
                        inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, RunePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static void FillCharacterData()
        {
            foreach (var (asset, art, desc) in Characters)
            {
                var data = AssetDatabase.LoadAssetAtPath<CharacterData>(CharactersDir + asset + ".asset");
                if (data == null) { Debug.LogWarning($"[Character Screen] {asset} not found."); continue; }
                data.cardImage = Sprite(art);
                data.cardHoverImage = Sprite(art + "_hover");
                data.descriptionLineId = desc;
                if (asset == "Character_Bob") data.previewScale = 0.75f; // a nutria is smaller than Rune
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ helpers

        static void PictureButton(WorldButton button, Vector2 pos, Vector2 size, Sprite normal, Sprite hover)
        {
            var rect = (RectTransform)button.transform;
            Place(rect, pos, size);
            var img = button.GetComponent<Image>();
            if (normal != null) img.sprite = normal;
            img.color = Color.white;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            var bso = new SerializedObject(button);
            bso.FindProperty("normalColor").colorValue = Color.white;
            bso.FindProperty("hoverColor").colorValue = Color.white;
            bso.FindProperty("disabledColor").colorValue = new Color(1f, 1f, 1f, 0.5f);
            bso.FindProperty("hoverSprite").objectReferenceValue = hover;
            bso.ApplyModifiedPropertiesWithoutUndo();
            var col = button.GetComponent<BoxCollider>();
            if (col != null) { col.size = new Vector3(size.x, size.y, 30f); col.center = Vector3.zero; }
            var label = rect.Find("Label");
            if (label != null) label.gameObject.SetActive(false);
        }

        static void Style(TMP_Text t, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
        }

        static void Place(RectTransform rect, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        static RectTransform Child(RectTransform parent, string name)
        {
            var t = parent.Find(name) as RectTransform;
            if (t != null) return t;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image Img(GameObject go) => go.TryGetComponent<Image>(out var i) ? i : go.AddComponent<Image>();

        static Sprite Sprite(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(UiDir + name + ".png");
            if (s == null) Debug.LogWarning($"[Character Screen] Picture not found (or not a Sprite): {UiDir}{name}.png");
            return s;
        }

        static void SetString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Say(string message) => EditorUtility.DisplayDialog("Build Character Screen", message, "OK");
    }
}

using System.Collections.Generic;
using System.Linq;
using CleanWaters.Kayak;
using CleanWaters.Meta;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// One-click fixes across scenes and the Kayak prefab (Clean Waters menu). Each logs what it did.
    /// </summary>
    static class SceneFixesMenu
    {
        const string KayakPath = "Assets/_Project/Prefabs/Kayak.prefab";
        const string ScenesDir = "Assets/_Project/Scenes/";
        const string UiDir = "Assets/_Project/UI/";
        const string FontPath = UiDir + "Orbitron/Orbitron-VariableFont_wght SDF.asset";
        static readonly Color Teal = new Color(0.02f, 0.45f, 0.48f);
        static readonly Color DarkTeal = new Color(0.04f, 0.3f, 0.33f);
        static readonly Color LockedGrey = new Color(0.62f, 0.64f, 0.66f);

        // ------------------------------------------------------------------ captions

        /// <summary>
        /// The captions designed in the Intro scene (changes made there on the kayak's Subtitles) become the Kayak
        /// prefab's own, so every scene shows them. Other scenes' own caption changes are removed.
        /// </summary>
        [MenuItem("Clean Waters/Captions/Use Intro Captions In All Scenes")]
        static void IntroCaptionsEverywhere()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var kayakAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KayakPath);

            int applied = WithScene(ScenesDir + "Intro.unity", scene =>
            {
                int n = 0;
                foreach (var root in KayakInstances(scene, kayakAsset))
                {
                    var subs = root.transform.Find("Subtitles");
                    if (subs == null) continue;
                    bool Under(Object o) => o is GameObject g ? g.transform.IsChildOf(subs)
                        : o is Component c && (c.transform.IsChildOf(subs) || c is SubtitleView);
                    foreach (var a in PrefabUtility.GetAddedGameObjects(root).Where(a => a.instanceGameObject.transform.IsChildOf(subs)).ToList())
                    { a.Apply(KayakPath, InteractionMode.AutomatedAction); n++; }
                    foreach (var a in PrefabUtility.GetAddedComponents(root).Where(a => Under(a.instanceComponent)).ToList())
                    { a.Apply(KayakPath, InteractionMode.AutomatedAction); n++; }
                    foreach (var r in PrefabUtility.GetRemovedComponents(root).Where(r => r.containingInstanceGameObject.transform.IsChildOf(subs)).ToList())
                    { r.Apply(KayakPath, InteractionMode.AutomatedAction); n++; }
                    foreach (var o in PrefabUtility.GetObjectOverrides(root).Where(o => Under(o.instanceObject)).ToList())
                    { o.Apply(KayakPath, InteractionMode.AutomatedAction); n++; }
                }
                return n;
            });
            Debug.Log("[Captions] Intro caption changes moved into the Kayak prefab: " + applied);

            foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                if (path.EndsWith("Intro.unity")) continue;
                int reverted = WithScene(path, scene =>
                {
                    int n = 0;
                    foreach (var root in KayakInstances(scene, kayakAsset))
                    {
                        var subs = root.transform.Find("Subtitles");
                        if (subs == null) continue;
                        foreach (var o in PrefabUtility.GetObjectOverrides(root).Where(o =>
                                     o.instanceObject is GameObject g ? g.transform.IsChildOf(subs)
                                     : o.instanceObject is Component c && (c.transform.IsChildOf(subs) || c is SubtitleView)).ToList())
                        { o.Revert(InteractionMode.AutomatedAction); n++; }
                    }
                    return n;
                });
                if (reverted > 0) Debug.Log("[Captions] " + System.IO.Path.GetFileName(path) + ": removed " + reverted + " old caption change(s).");
            }
        }

        static IEnumerable<GameObject> KayakInstances(Scene scene, GameObject asset)
        {
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) &&
                        PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == asset)
                        yield return t.gameObject;
        }

        /// <summary>Open a scene next to the current ones (or use it if open), change it, save it, close it again.</summary>
        static int WithScene(string path, System.Func<Scene, int> change)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            int n = change(scene);
            if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            return n;
        }

        // ------------------------------------------------------------------ pop-ups

        /// <summary>The small pop-ups on the kayak use the UI pictures: trash-name note, results board.</summary>
        [MenuItem("Clean Waters/Kayak/Style Pop-ups (note + results)")]
        static void StylePopups()
        {
            EditKayak(root =>
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

                // Trash name note ("Sunglasses") → teal button shape, white bold text.
                var presenter = root.GetComponentInChildren<TrashCardPresenter>(true);
                if (presenter != null)
                {
                    var so = new SerializedObject(presenter);
                    var note = so.FindProperty("note").objectReferenceValue as GameObject;
                    var noteText = so.FindProperty("noteText").objectReferenceValue as TMP_Text;
                    if (note != null)
                    {
                        var img = Picture(note, "btn_bg");
                        var rt = (RectTransform)note.transform;
                        rt.sizeDelta = new Vector2(rt.sizeDelta.y * 3.8f, rt.sizeDelta.y);
                        if (noteText != null) Style(noteText, font, Color.white, true);
                        Debug.Log("[Pop-ups] Trash note: teal tag " + rt.sizeDelta + (img != null ? "" : " (no Image found)"));
                    }
                }

                // Results board → panel picture, teal text, teal buttons.
                var recap = root.GetComponentInChildren<RecapBoard>(true);
                if (recap != null)
                {
                    var so = new SerializedObject(recap);
                    var board = so.FindProperty("board").objectReferenceValue as GameObject;
                    if (board != null)
                    {
                        var bg = board.GetComponent<Image>() != null ? board : FirstImage(board);
                        if (bg != null)
                        {
                            Picture(bg, "lang_panel_bg");
                            var rt = (RectTransform)bg.transform;
                            float w = Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y * 1.625f);
                            rt.sizeDelta = new Vector2(w, w / 1.625f);
                            Debug.Log("[Pop-ups] Results board: panel " + rt.sizeDelta);
                        }
                    }
                    foreach (var f in new[] { "outcomeText", "collectedText", "sortedText", "coinsText", "yearsText" })
                        if (so.FindProperty(f).objectReferenceValue is TMP_Text t)
                            Style(t, font, f == "outcomeText" ? Teal : DarkTeal, f == "outcomeText" || f == "coinsText");
                    foreach (var f in new[] { "retryButton", "continueButton" })
                        if (so.FindProperty(f).objectReferenceValue is WorldButton b) TealButton(b, font);
                }
            });
        }

        // ------------------------------------------------------------------ lake map + dashboard

        /// <summary>City cards on city-background, name tags as teal buttons (grey when locked), bigger dashboard.</summary>
        [MenuItem("Clean Waters/Kayak/Style Lake Map Cards + Bigger Dashboard")]
        static void StyleMapCards()
        {
            EditKayak(root =>
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                var map = root.GetComponentInChildren<LakeMap>(true);
                if (map != null)
                {
                    var lso = new SerializedObject(map);
                    if (lso.FindProperty("previewBackground").objectReferenceValue is Image card)
                    {
                        card.sprite = Sprite("city-background");
                        card.type = Image.Type.Simple;
                        card.color = Color.white;
                        var rt = (RectTransform)card.transform;
                        rt.sizeDelta = new Vector2(rt.sizeDelta.x, rt.sizeDelta.x * 902f / 1302f);
                        lso.FindProperty("previewLockedColor").colorValue = LockedGrey;
                        foreach (var f in new[] { "previewTitle", "previewInfo", "previewStory", "previewStatus" })
                            if (lso.FindProperty(f).objectReferenceValue is TMP_Text t)
                                Style(t, font, f == "previewTitle" ? Teal : DarkTeal, f == "previewTitle" || f == "previewInfo");
                        lso.ApplyModifiedPropertiesWithoutUndo();
                        Debug.Log("[Lake Map] City card: city-background " + rt.sizeDelta);
                    }

                    foreach (var area in root.GetComponentsInChildren<MapArea>(true))
                    {
                        var aso = new SerializedObject(area);
                        if (!(aso.FindProperty("nameBackground").objectReferenceValue is Image tag)) continue;
                        tag.sprite = Sprite("btn_bg_hover 1");
                        tag.type = Image.Type.Simple;
                        tag.color = Color.white;
                        var rt = (RectTransform)tag.transform;
                        rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y * 2.6f), rt.sizeDelta.y * 1.25f);
                        aso.FindProperty("nameLockedSprite").objectReferenceValue = Sprite("popup_btn_inuse");
                        aso.ApplyModifiedPropertiesWithoutUndo();
                        foreach (var t in tag.transform.parent.GetComponentsInChildren<TMP_Text>(true)) Style(t, font, Color.white, true);
                    }
                }

                var hud = root.transform.Find("HUD");
                if (hud != null)
                {
                    hud.localScale *= 1.25f;
                    Debug.Log("[Dashboard] HUD scale now " + hud.localScale.x.ToString("0.#####"));
                }
            });
        }

        // ------------------------------------------------------------------ level 3

        /// <summary>
        /// Level 3: scenery that sticks out of the water gets colliders, so the kayak stops at it instead of
        /// sailing through (and getting stuck inside). Water, trash, animals, boats and tiny props are left alone.
        /// </summary>
        [MenuItem("Clean Waters/Levels/Add Shore Colliders (Level 3 Como)")]
        static void Level3Colliders() => ShoreColliders(ScenesDir + "Level3_Como.unity");

        static void ShoreColliders(string path)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var skip = new[] { "water", "sky", "cloud", "trash", "bin", "seagull", "heron", "duck", "swan", "ferry", "boat",
                               "kayak", "sparkle", "treasure", "glow", "fx", "particle", "bird", "fish", "townsperson", "(e)" };
            var added = new List<string>();
            WithScene(path, scene =>
            {
                foreach (var go in scene.GetRootGameObjects())
                {
                    if (go.GetComponentInChildren<KayakMover>(true) != null && go.GetComponent<KayakMover>() != null) continue;
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var r = mf.GetComponent<MeshRenderer>();
                        if (r == null || mf.sharedMesh == null) continue;
                        if (mf.GetComponentInParent<KayakMover>(true) != null) continue;
                        if (mf.GetComponentInParent<Trash.TrashItem>(true) != null) continue;
                        if (mf.GetComponent<Collider>() != null) continue;
                        string chain = string.Join("/", mf.GetComponentsInParent<Transform>(true).Select(t => t.name)).ToLowerInvariant();
                        if (skip.Any(chain.Contains)) continue;
                        var b = r.bounds;
                        if (b.max.y < 0.15f || b.min.y > 1.2f) continue;        // under water, or high above the kayak
                        if (Mathf.Max(b.size.x, b.size.z) < 0.4f) continue;     // tiny props
                        if (b.size.y < 0.05f) continue;                         // flat: a water surface
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        added.Add(mf.name);
                    }
                }
                return added.Count;
            });
            Debug.Log("[Level 3] Shore colliders added to " + added.Count + " object(s): " + string.Join(", ", added.Take(60)));
        }

        /// <summary>Level 2: the treasure was still grey blocks; the Mary statue model replaces them, same size.</summary>
        [MenuItem("Clean Waters/Levels/Use Mary Model For Level 2 Treasure")]
        static void Level2Treasure()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/treasures/mary.fbx");
            WithScene(ScenesDir + "Level2_Varenna.unity", scene =>
            {
                var riser = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Level.TreasureRiser>(true)).FirstOrDefault();
                if (riser == null || model == null) { Debug.LogError("[Treasure] Level 2 treasure or mary.fbx not found."); return 0; }
                var treasure = (Transform)new SerializedObject(riser).FindProperty("treasure").objectReferenceValue;
                if (treasure.Find("mary") != null) { Debug.Log("[Treasure] Level 2 already uses mary."); return 0; }

                var old = treasure.GetComponentsInChildren<Renderer>(true).Where(r => !r.name.Contains("Sparkle")).ToList();
                Bounds b = old.Count > 0 ? old[0].bounds : new Bounds(treasure.position, Vector3.one);
                foreach (var r in old) b.Encapsulate(r.bounds);
                foreach (var r in old) r.gameObject.SetActive(false);

                var mary = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                mary.name = "mary";
                mary.transform.SetParent(treasure, false);
                var mr = mary.GetComponentsInChildren<Renderer>(true);
                if (mr.Length > 0)
                {
                    var mb = mr[0].bounds;
                    foreach (var r in mr) mb.Encapsulate(r.bounds);
                    if (mb.size.y < Mathf.Max(mb.size.x, mb.size.z) * 0.6f) // lying down: stand it up
                    {
                        mary.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                        mb = mr[0].bounds; foreach (var r in mr) mb.Encapsulate(r.bounds);
                    }
                    mary.transform.localScale *= b.size.y / Mathf.Max(0.0001f, mb.size.y);
                    mb = mr[0].bounds; foreach (var r in mr) mb.Encapsulate(r.bounds);
                    mary.transform.position += new Vector3(b.center.x - mb.center.x, b.min.y - mb.min.y, b.center.z - mb.center.z);
                }
                Debug.Log("[Treasure] Level 2 treasure is now the Mary statue (" + b.size.y.ToString("0.00") + " m tall).");
                return 1;
            });
        }

        /// <summary>
        /// Levels 1 and 2: the treasure model sits like in levels 3 and 4: centred on the treasure object, its bottom at
        /// the object's height (so it comes up out of the water when it rises), and a readable size.
        /// Level 1's boat was 3.67 m below the object, so it stayed under water even after rising.
        /// </summary>
        [MenuItem("Clean Waters/Levels/Fix Treasures Levels 1 and 2")]
        static void FixTreasures()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            FitTreasure(ScenesDir + "Level1_Lecco.unity", "boat", 1.6f);
            FitTreasure(ScenesDir + "Level2_Varenna.unity", "mary", 1.2f);
        }

        static void FitTreasure(string path, string modelName, float size)
        {
            WithScene(path, scene =>
            {
                var riser = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Level.TreasureRiser>(true)).FirstOrDefault();
                if (riser == null) { Debug.LogError("[Treasure] No TreasureRiser in " + path); return 0; }
                var treasure = (Transform)new SerializedObject(riser).FindProperty("treasure").objectReferenceValue;
                var model = treasure.Find(modelName);
                if (model == null) { Debug.LogError("[Treasure] No '" + modelName + "' under " + treasure.name); return 0; }
                model.gameObject.SetActive(true);
                var rs = model.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) return 0;
                Bounds B() { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
                var bb = B();
                float biggest = Mathf.Max(bb.size.x, bb.size.y, bb.size.z);
                if (biggest > 0.0001f) model.localScale *= size / biggest;
                bb = B();
                model.position += new Vector3(treasure.position.x - bb.center.x, treasure.position.y - bb.min.y, treasure.position.z - bb.center.z);
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = treasure.gameObject.layer;
                Debug.Log("[Treasure] " + System.IO.Path.GetFileNameWithoutExtension(path) + ": " + modelName + " is " + size + " m, bottom on the treasure point (" +
                          treasure.position.x.ToString("0.0") + ", " + treasure.position.z.ToString("0.0") + ").");
                return 1;
            });
        }

        /// <summary>The dashboard sat too high after it was made bigger: lower it, and log the settings screen sizes.</summary>
        [MenuItem("Clean Waters/Kayak/Lower Dashboard")]
        static void LowerDashboard()
        {
            EditKayak(root =>
            {
                var hud = root.transform.Find("HUD") as RectTransform;
                if (hud != null)
                {
                    hud.anchoredPosition = new Vector2(hud.anchoredPosition.x, 0.44f);
                    Debug.Log("[Dashboard] HUD Pos Y now 0.44");
                }
                var settings = root.transform.Find("Settings Screen/Screen") as RectTransform;
                if (settings != null)
                {
                    Debug.Log("[Settings] Screen " + settings.rect.size);
                    foreach (RectTransform c in settings)
                        Debug.Log("[Settings]   " + c.name + " size " + c.rect.size + " at " + c.anchoredPosition);
                }
            });
        }

        // ------------------------------------------------------------------ helpers

        static void EditKayak(System.Action<GameObject> change)
        {
            var root = PrefabUtility.LoadPrefabContents(KayakPath);
            try
            {
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, KayakPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(UiDir + name + ".png");

        static GameObject FirstImage(GameObject go)
        {
            var img = go.GetComponentInChildren<Image>(true);
            return img != null ? img.gameObject : null;
        }

        static Image Picture(GameObject go, string sprite)
        {
            var img = go.GetComponent<Image>();
            if (img == null) return null;
            img.sprite = Sprite(sprite);
            img.type = Image.Type.Simple;
            img.color = Color.white;
            return img;
        }

        static void Style(TMP_Text t, TMP_FontAsset font, Color color, bool bold)
        {
            if (font != null) t.font = font;
            t.color = color;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        }

        static void TealButton(WorldButton b, TMP_FontAsset font)
        {
            var img = b.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = Sprite("btn_bg_hover 1");
                img.type = Image.Type.Simple;
                img.color = Color.white;
                var rt = (RectTransform)b.transform;
                rt.sizeDelta = new Vector2(rt.sizeDelta.y * 774f / 298f, rt.sizeDelta.y) * 1.2f;
                var box = b.GetComponent<BoxCollider>();
                if (box != null) box.size = new Vector3(rt.sizeDelta.x, rt.sizeDelta.y, box.size.z);
            }
            var so = new SerializedObject(b);
            so.FindProperty("normalColor").colorValue = Color.white;
            so.FindProperty("hoverColor").colorValue = Color.white;
            so.FindProperty("hoverSprite").objectReferenceValue = Sprite("btn_bg_hover_hover");
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (var t in b.GetComponentsInChildren<TMP_Text>(true)) Style(t, font, Color.white, true);
        }
    }
}

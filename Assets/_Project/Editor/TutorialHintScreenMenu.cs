using CleanWaters.Intro;
using CleanWaters.Kayak;
using CleanWaters.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Clean Waters → Tutorial → Build Hint Screen: makes the dimmer, the hint panel and the
    /// TutorialHintScreen in the open scene, and links it to the Tutorial. Pictures are left empty.
    /// The scene is only marked changed: save it yourself (Ctrl+Z undoes it).
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string HintScreenName = "Tutorial Hint Screen";
        const string HintDimmerName = "Tutorial Hint Dimmer";
        const string OrbitronFontPath = Root + "/UI/Orbitron/Orbitron-VariableFont_wght SDF.asset";

        [MenuItem("Clean Waters/Tutorial/Build Hint Screen (open scene)")]
        static void BuildTutorialHintScreen()
        {
            var tutorial = Object.FindFirstObjectByType<Tutorial>(FindObjectsInactive.Include);
            if (tutorial == null)
            {
                EditorUtility.DisplayDialog("Build Hint Screen", "No Tutorial in the open scene. Open the Intro scene first.", "OK");
                return;
            }
            var tutorialSo = new SerializedObject(tutorial);
            var kayak = tutorialSo.FindProperty("kayak").objectReferenceValue as KayakMover;
            var head = Camera.main;
            if (head == null)
            {
                EditorUtility.DisplayDialog("Build Hint Screen", "No camera tagged MainCamera in the open scene.", "OK");
                return;
            }

            // Already built: replace it (keeps your edited pages if you say so).
            var old = Object.FindFirstObjectByType<TutorialHintScreen>(FindObjectsInactive.Include);
            string oldPagesJson = null;
            if (old != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("Build Hint Screen",
                    "A hint screen already exists. Rebuild it?", "Rebuild, keep my pages and texts", "Cancel", "Rebuild from scratch");
                if (choice == 1) return;
                if (choice == 0) oldPagesJson = EditorJsonUtility.ToJson(old);
                var oldDimmer = new SerializedObject(old).FindProperty("dimmer").objectReferenceValue as Component;
                if (oldDimmer != null) Undo.DestroyObjectImmediate(oldDimmer.GetComponentInParent<Canvas>().gameObject);
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OrbitronFontPath);

            // Dimmer: a dark square glued 15 cm in front of the eyes, under the screen fader (100).
            var dimCanvas = UiCanvas(head.transform, HintDimmerName, new Vector2(1000f, 1000f), new Vector3(0f, 0f, 0.15f), Vector3.zero);
            dimCanvas.GetComponent<Canvas>().sortingOrder = 90;
            var dark = UiPanel(dimCanvas, "Dark", Vector2.zero, new Vector2(1000f, 1000f), Color.black);
            var group = dark.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Panel: moved in front of the eyes when it opens, drawn over the dimmer.
            var canvas = UiCanvas(null, HintScreenName, new Vector2(1000f, 800f), Vector3.zero, Vector3.zero);
            canvas.GetComponent<Canvas>().sortingOrder = 95;
            if (kayak != null) canvas.position = kayak.transform.position + kayak.transform.forward * 1.3f + Vector3.up * 1.1f;
            var panel = UiPanel(canvas, "Panel", Vector2.zero, new Vector2(1000f, 800f), PanelColor);

            var title = UiText(panel, "Title", new Vector2(0f, 330f), new Vector2(900f, 90f), 56f, "Title");
            title.fontStyle = FontStyles.Bold;
            var picture = UiPanel(panel, "Picture", new Vector2(0f, 60f), new Vector2(620f, 420f), Color.white);
            var body = UiText(panel, "Text", new Vector2(0f, -220f), new Vector2(900f, 140f), 38f, "Hint text");
            var button = UiButton(panel, "Continue Button", new Vector2(0f, -335f), new Vector2(380f, 100f), null, 48f);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.text = "Continue";
            if (font != null) foreach (var t in new[] { title, body, label }) t.font = font;

            var screen = canvas.gameObject.AddComponent<TutorialHintScreen>();
            if (oldPagesJson != null) EditorJsonUtility.FromJsonOverwrite(oldPagesJson, screen);
            SetField(screen, "dimmer", group);
            SetField(screen, "panel", panel.gameObject);
            SetField(screen, "picture", picture.GetComponent<Image>());
            SetField(screen, "titleText", title);
            SetField(screen, "bodyText", body);
            SetField(screen, "continueButton", button);
            SetField(screen, "continueLabel", label);
            SetField(screen, "head", head.transform);
            if (kayak != null) SetField(screen, "kayak", kayak);

            Undo.RegisterCreatedObjectUndo(dimCanvas.gameObject, "Build Hint Screen");
            Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Build Hint Screen");
            Undo.RecordObject(tutorial, "Build Hint Screen");
            tutorialSo.Update();
            tutorialSo.FindProperty("hintScreen").objectReferenceValue = screen;
            tutorialSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(tutorial.gameObject.scene);
            Selection.activeGameObject = canvas.gameObject;
            Debug.Log("[Hint Screen] Built and linked to the Tutorial. Add the pictures in Paddle Pages / Pickup Pages, then save the scene.");
        }
    }
}

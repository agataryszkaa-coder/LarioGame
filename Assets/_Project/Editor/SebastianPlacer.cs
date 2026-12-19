using CleanWaters.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Puts Sebastian (animated model + Idle animation) on top of the selected object, turning to face the player.
    /// Same model and Animator Controller as in the Intro. Running it again moves the existing one.
    /// </summary>
    public static class SebastianPlacer
    {
        const string ModelGuid = "a1d8c96975849ea499334b8d689787d9";       // Models/characters/sebastian.fbx
        const string ControllerGuid = "a78e183f7a772f04089f04ccc288a8d0";  // his Animator Controller (Intro)
        const string RootName = "Sebastian (perched)";

        [MenuItem("Clean Waters/Sebastian/Put On Top Of Selected")]
        static void Place()
        {
            var perch = Selection.activeTransform;
            if (perch == null || perch.GetComponentInChildren<Renderer>() == null)
            {
                EditorUtility.DisplayDialog("Sebastian", "Select the object he should sit on (e.g. san-nicolo) first.", "OK");
                return;
            }

            var renderers = perch.GetComponentsInChildren<Renderer>();
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            Vector3 top = new Vector3(b.center.x, b.max.y, b.center.z);

            var root = GameObject.Find(RootName);
            if (root == null)
            {
                var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(ModelGuid));
                if (modelAsset == null) { EditorUtility.DisplayDialog("Sebastian", "Can't find sebastian.fbx.", "OK"); return; }

                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Place Sebastian");
                root.AddComponent<FacePlayer>();

                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // same as in the Intro
                var anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(ControllerGuid));
                anim.applyRootMotion = false;
            }
            else Undo.RecordObject(root.transform, "Move Sebastian");

            root.transform.position = top;
            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log($"[Sebastian] Sitting on {perch.name} at {top}. Save the scene (Ctrl+S).", root);
        }
    }
}

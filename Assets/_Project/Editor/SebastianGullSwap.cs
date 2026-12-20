using CleanWaters.Intro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CleanWaters.EditorTools
{
    /// <summary>
    /// Gives the greybox gull in the open scene (Night, Feast) the animated Sebastian model, set up
    /// exactly like in the Intro: sebastian.fbx under Body, turned 180, with his Animator Controller
    /// (Idle, Landing, TakeOff), linked to the SeagullActor. The old greybox parts are only switched
    /// off, not deleted. The actor, its perches and its flight paths are untouched, so he lands and
    /// flies away from the same spots as before. Running it again does nothing.
    /// </summary>
    public static class SebastianGullSwap
    {
        const string ModelGuid = "a1d8c96975849ea499334b8d689787d9";       // Models/characters/sebastian.fbx
        const string ControllerGuid = "a78e183f7a772f04089f04ccc288a8d0";  // Models/characters/Sebastian.controller

        [MenuItem("Clean Waters/Sebastian/Swap Greybox Gull In Open Scene")]
        static void Swap()
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(ModelGuid));
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(ControllerGuid));
            if (modelAsset == null || controller == null)
            {
                EditorUtility.DisplayDialog("Sebastian", "Can't find sebastian.fbx or Sebastian.controller.", "OK");
                return;
            }

            int swapped = 0, skipped = 0;
            var actors = Object.FindObjectsByType<SeagullActor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var actor in actors)
            {
                var so = new SerializedObject(actor);
                var animProp = so.FindProperty("animator");
                var bodyProp = so.FindProperty("body");
                if (animProp.objectReferenceValue != null) { skipped++; continue; } // already animated (Intro)

                var body = bodyProp.objectReferenceValue as Transform;
                if (body == null) body = actor.transform;

                Undo.RegisterFullObjectHierarchyUndo(actor.gameObject, "Swap gull for Sebastian");
                foreach (Transform part in body) part.gameObject.SetActive(false); // old greybox body

                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, body);
                Undo.RegisterCreatedObjectUndo(model, "Swap gull for Sebastian");
                model.name = "sebastian";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the model faces -Z
                model.transform.localScale = Vector3.one;

                var anim = model.GetComponent<Animator>();
                if (anim == null) anim = Undo.AddComponent<Animator>(model);
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;

                animProp.objectReferenceValue = anim;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(actor.gameObject.scene);
                swapped++;
                Debug.Log($"[Sebastian] {actor.name}: greybox gull switched off, animated Sebastian added.", actor);
            }

            EditorUtility.DisplayDialog("Sebastian",
                swapped > 0
                    ? $"Swapped {swapped} gull(s). Save the scene (Ctrl+S)."
                    : skipped > 0 ? "Sebastian is already animated in this scene." : "No SeagullActor in this scene.",
                "OK");
        }
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Knock.MineForgeReforged.Editor
{
    public static class MineForgeValidation
    {
        private const string Root = "Assets/Knock/MineForgeReforged";
        [MenuItem("Tools/Knock/Mine and Forge/Open Demo")]
        public static void OpenDemo()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Root + "/Demo/MineForge_Demo.unity");
        }
        [MenuItem("Tools/Knock/Mine and Forge/Validate Imported Package")]
        public static void Validate()
        {
            int failures = 0;
            string[] sheets = { "Stations_Mine", "Stations_Forge", "Inventory" };
            foreach (string sheet in sheets)
            {
                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/" + sheet + ".png").OfType<Sprite>().ToArray();
                if (sprites.Length != 16) { Debug.LogError(sheet + " must import exactly 16 sprites; found " + sprites.Length); failures++; }
                if (sprites.Any(s => s.rect.width <= 0 || s.rect.height <= 0)) { Debug.LogError(sheet + " has invalid sprite rectangles"); failures++; }
            }
            string[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs" });
            foreach (string guid in prefabs)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go == null || go.GetComponent<SpriteRenderer>() == null || go.GetComponent<SpriteRenderer>().sprite == null)
                { Debug.LogError("Prefab sprite reference missing: " + guid); failures++; }
            }
            string scenePath = Root + "/Demo/MineForge_Demo.unity";
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                foreach (GameObject go in roots)
                    foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                        { Debug.LogError("Missing script: " + child.name); failures++; }
                if (!roots.Any(g => g.GetComponent<Camera>() != null)) { Debug.LogError("Demo camera missing"); failures++; }
                if (!roots.Any(g => g.GetComponent<MineForgeDemo>() != null)) { Debug.LogError("Demo controller missing"); failures++; }
                if (roots.SelectMany(g => g.GetComponentsInChildren<Animator>(true)).Count() != 8) { Debug.LogError("Demo must contain 8 station animators"); failures++; }
            }
            finally { if (!wasLoaded) EditorSceneManager.CloseScene(scene, true); }
            if (failures > 0) throw new InvalidOperationException("Mine & Forge validation failed: " + failures);
            Debug.Log("Mine & Forge import references validated. Next: open Demo and verify Play Mode, four production stages, pause, speed, frame stepping and Console.");
        }
    }
}

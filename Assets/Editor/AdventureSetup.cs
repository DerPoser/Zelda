using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class AdventureSetup {
    static void EnsureMaterials() {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        EnsureMaterial("AdventureStandard", "Standard");
        EnsureMaterial("AdventureRain", "Sprites/Default");
        AssetDatabase.SaveAssets();
    }
    static void EnsureMaterial(string name, string shaderName) {
        string path = "Assets/Resources/" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
        var shader = Shader.Find(shaderName);
        if (!shader) throw new System.InvalidOperationException("Missing shader: " + shaderName);
        AssetDatabase.CreateAsset(new Material(shader), path);
    }
    [MenuItem("Adventure/Create playable scene")]
    public static void Create() {
        EnsureMaterials();
        const string folder = "Assets/Scenes";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        const string path = folder + "/LanternKeep.unity";
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene;
        if (File.Exists(path)) scene = EditorSceneManager.OpenScene(path);
        else {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Adventure").AddComponent<Stormbound>();
            EditorSceneManager.SaveScene(scene, path);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        Selection.activeGameObject = GameObject.Find("Adventure");
    }
}

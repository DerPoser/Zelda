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
    [MenuItem("Adventure/Build Windows prototype")]
    public static void BuildWindows() {
        Create();
        const string scene = "Assets/Scenes/LanternKeep.unity";
        if (EditorSceneManager.GetActiveScene().path != scene || !File.Exists(scene))
            throw new System.InvalidOperationException("Create and save the adventure scene first.");
        Directory.CreateDirectory("Build/Windows");
        var report = BuildPipeline.BuildPlayer(new[] { scene }, "Build/Windows/Stormbound.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.InvalidOperationException("Build result: " + report.summary.result);
        Debug.Log("Windows build: " + report.summary.outputPath);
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

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class SquishySceneMenu
{
    private const string SceneFile = "Assets/Scenes/SquishyParadise.unity";

    [MenuItem("Tools/Squishy Paradise/1. 建立或開啟遊戲場景")]
    public static void CreateOrOpen()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        if (System.IO.File.Exists(SceneFile))
        {
            EditorSceneManager.OpenScene(SceneFile, OpenSceneMode.Single);
        }
        else
        {
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("SQUISHY PARADISE - Play to generate world");
            root.AddComponent<SquishyGame>();
            EditorSceneManager.SaveScene(scene, SceneFile);
        }
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(SceneFile, true) };
        Selection.activeGameObject = GameObject.Find("SQUISHY PARADISE - Play to generate world");
        Debug.Log("Squishy Paradise is ready. Press the Play button to explore!");
    }
}
#endif

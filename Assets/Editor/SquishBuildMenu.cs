#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class SquishBuildMenu
{
    [MenuItem("Tools/Squishy Paradise/2. 建立 Windows 測試版 EXE")]
    public static void BuildWindows()
    {
        if(EditorApplication.isPlaying){EditorUtility.DisplayDialog("先停止遊戲","請先停止 Play 再建立測試版。","好");return;}
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64)){
            EditorUtility.DisplayDialog("缺少 Windows Build Support","請在 Unity Hub 安裝 Windows Build Support，再試一次。","好");return;}
        if(!SquishCloudSetup.CheckForBuild())return;
        SquishySceneMenu.CreateOrOpen();
        // Runtime-generated meshes use Shader.Find. A Resources material explicitly keeps the shader in the player build.
        string materialPath="Assets/Resources/BuildStandard.mat";
        if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null){
            Shader shader=Shader.Find("Standard");if(shader!=null)AssetDatabase.CreateAsset(new Material(shader),materialPath);
        }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Builds/Windows");
        BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/SquishyParadise.unity"},locationPathName="Builds/Windows/SquishyParadise.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result==BuildResult.Succeeded)EditorUtility.DisplayDialog("建立完成","把 Builds/Windows 整個資料夾壓縮分享給朋友。不要只傳 EXE。","好");
        else EditorUtility.DisplayDialog("建立失敗","請檢查 Unity Console 的紅色錯誤。","好");
    }
}
#endif

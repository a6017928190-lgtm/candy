#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SquishCloudSetup
{
    static SquishCloudSetup()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += OpenPending;
    }
    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += OpenPending;
    }
    static void OpenPending()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !SessionState.GetBool("Squish.OpenCloudAfterPlay",false))return;
        SessionState.EraseBool("Squish.OpenCloudAfterPlay");
        OpenServices();
    }
    [MenuItem("Tools/Squishy Paradise/3. 檢查多人連線設定")]
    public static void Check()
    {
        if(string.IsNullOrWhiteSpace(CloudProjectSettings.projectId)){
            EditorUtility.DisplayDialog("尚未連結 Unity Cloud","請在 Services 選擇 Use an existing cloud project，再選擇原本的 Squishy_Paradise_Unity6，按 Link。無須建立新的專案。","開啟設定");
            OpenServices();
        }else{
            EditorUtility.DisplayDialog("已取得 Cloud 專案 ID","目前專案已有 Cloud Project ID。請重新進入 Play 並建立房間，確認 Relay 真正可用。這項檢查不代表已通過連線測試。","好");
        }
    }
    static void OpenServices(){SettingsService.OpenProjectSettings("Project/Services");}
    public static bool CheckForBuild()
    {
        if(!string.IsNullOrWhiteSpace(CloudProjectSettings.projectId))return true;
        if(EditorUtility.DisplayDialog("尚未連結 Unity Cloud","為避免打包出無法連線的遊戲，請先連結原本的 Cloud 專案，再重新打包。","開啟 Services","取消"))OpenServices();
        return false;
    }
}
#endif

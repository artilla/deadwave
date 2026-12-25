#if UNITY_IOS
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

internal static class WeeklyGameCenter
{
    [PostProcessBuild(995)]
    internal static void Configure(BuildTarget target, string output)
    {
        if (target != BuildTarget.iOS) return;
        string path = PBXProject.GetPBXProjectPath(output);
        var pbx = new PBXProject();
        pbx.ReadFromFile(path);
        string main = pbx.GetUnityMainTargetGuid();
        pbx.AddFrameworkToProject(pbx.GetUnityFrameworkTargetGuid(),"GameKit.framework",false);
        pbx.WriteToFile(path);
        if (!EditorUserBuildSettings.development &&
            !PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.iOS)
                .Split(';').Any(x => x == "DEADWAVE_WEEKLY_LIVE" || x == "DEADWAVE_WEEKLY_TEST")) return;
        var file = pbx.GetBuildPropertyForAnyConfig(main,"CODE_SIGN_ENTITLEMENTS");
        if (string.IsNullOrEmpty(file)) file = "DeadWave.entitlements";
        var capabilities = new ProjectCapabilityManager(path, file, null, main);
        capabilities.AddGameCenter();
        capabilities.WriteToFile();
    }
}
#endif

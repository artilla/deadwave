using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.ARKit;

public static class DeadWaveBuild
{
    public static void ExportIOS()
    {
#if !UNITY_IOS || !UNITY_XR_ARKIT_LOADER_ENABLED
        throw new InvalidOperationException("Select iOS and enable ARKit before exporting.");
#else
        var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.iOS);
        if (!xr || !xr.InitManagerOnStart || !xr.Manager || !xr.Manager.activeLoaders.OfType<ARKitLoader>().Any())
            throw new InvalidOperationException("No active ARKit loader for iOS");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Debug.Log($"Exporting Dead Wave {PlayerSettings.bundleVersion} ({PlayerSettings.iOS.buildNumber}) with ARKit: {string.Join(", ", scenes)}");
        var report = BuildPipeline.BuildPlayer(scenes, "Builds/iOS", BuildTarget.iOS, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"iOS export: {report.summary.result}, {report.summary.totalErrors} errors");
        if (!System.IO.Directory.EnumerateFiles("Builds/iOS", "libUnityARKit.a", System.IO.SearchOption.AllDirectories).Any())
            throw new InvalidOperationException("Missing native ARKit plug-in in exported project");
#endif
    }
}

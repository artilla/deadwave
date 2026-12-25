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

// Also runs for Build Settings and external build scripts, not just the export menu.
[UnityEditor.Build.BuildCallbackVersion(2)]
internal sealed class AndroidARBuildCheck : UnityEditor.Build.IPreprocessBuildWithReport,
#if UNITY_ANDROID
    UnityEditor.Android.IPostGenerateGradleAndroidProject,
    UnityEditor.Build.IProcessSceneWithReport,
#endif
    UnityEditor.Build.IPostprocessBuildWithReport
{
    public int callbackOrder => 0;

#if UNITY_ANDROID
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, BuildReport report)
    {
        if (report == null || report.summary.platform != BuildTarget.Android ||
            (scene.name != "ARMainMenu" && scene.name != "LevelAR")) return;
        // Keep the scene's original GameObject (including GameManager references).
        // Only the AR session and input subsystem can travel between AR scenes.
        foreach (var root in scene.GetRootGameObjects())
            foreach (var session in root.GetComponentsInChildren<UnityEngine.XR.ARFoundation.ARSession>(true))
            {
                if (!session.enabled) continue;
                var input = session.GetComponent<UnityEngine.XR.ARFoundation.ARInputManager>();
                if (!input || !input.enabled) throw new UnityEditor.Build.BuildFailedException("Missing AR input in " + scene.name);
                var slot = session.gameObject.AddComponent<DeadWave.AndroidARScene>();
                var child = new GameObject("AR Camera Session");
                child.SetActive(false);
                child.transform.SetParent(slot.transform, false);
                child.AddComponent<UnityEngine.XR.ARFoundation.ARInputManager>();
                var copy = child.AddComponent<UnityEngine.XR.ARFoundation.ARSession>();
                EditorUtility.CopySerialized(session, copy);
                slot.local = DeadWave.AndroidCameraSession.Prepare(copy);
                UnityEngine.Object.DestroyImmediate(session);
                UnityEngine.Object.DestroyImmediate(input);
            }
    }

    // Pause Android on loss of activity priority rather than waiting until onStop.
    // Leave the editor and the other players' background settings alone.
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var java = System.IO.Path.Combine(path, "src/main/java/com/lhsg/deadwave/CameraProbe.java");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(java));
        System.IO.File.Copy("Assets/Editor/CameraProbe.java.txt", java, true);
        var rules = System.IO.Path.Combine(path, "proguard-unity.txt");
        const string keep = "-keep class com.lhsg.deadwave.CameraProbe { *; }";
        if (!System.IO.File.Exists(rules) || !System.IO.File.ReadAllText(rules).Contains(keep))
            System.IO.File.AppendAllText(rules, "\n" + keep + "\n");
        var file = System.IO.Path.Combine(path, "src/main/AndroidManifest.xml");
        var manifest = System.Xml.Linq.XDocument.Load(file);
        System.Xml.Linq.XNamespace android = "http://schemas.android.com/apk/res/android";
        var flag = manifest.Root.Element("application")?.Elements("meta-data")
            .FirstOrDefault(e => (string)e.Attribute(android + "name") == "unity.run-without-focus");
        if (flag == null) return;
        flag.SetAttributeValue(android + "value", "false");
        manifest.Save(file);
    }
#endif

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;
        ValidateLoader();
        var billing = Resources.Load<TextAsset>("BillingMode");
        if (!billing || JsonUtility.FromJson<BillingSelection>(billing.text)?.androidStore != "GooglePlay")
            throw new UnityEditor.Build.BuildFailedException("Dead Wave requires GooglePlay in Resources/BillingMode.json.");
    }

    [Serializable]
    sealed class BillingSelection
    {
        public string androidStore = null;
    }

    internal static void ValidateLoader()
    {
        var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        if (!xr || !xr.InitManagerOnStart || !xr.Manager ||
            !xr.Manager.activeLoaders.OfType<UnityEngine.XR.ARCore.ARCoreLoader>().Any())
            throw new UnityEditor.Build.BuildFailedException("Dead Wave requires the Android ARCore loader at startup.");
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android) ValidatePackage(report.summary.outputPath);
    }

    internal static void ValidatePackage(string output)
    {
        if (System.IO.Directory.Exists(output)) return; // Gradle export
        bool bundle = output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
        using var zip = System.IO.Compression.ZipFile.OpenRead(output);
        string root = bundle ? "base/" : "";
        foreach (string lib in new[] { "libUnityARCore.so", "libarcore_sdk_c.so", "libarcore_sdk_jni.so" })
            if (zip.GetEntry(root + "lib/arm64-v8a/" + lib) == null)
                throw new UnityEditor.Build.BuildFailedException("Missing Android AR library: " + lib);
        var manifest = zip.GetEntry(bundle ? "base/manifest/AndroidManifest.xml" : "AndroidManifest.xml");
        if (manifest == null) throw new UnityEditor.Build.BuildFailedException("Missing Android manifest.");
        // AAB protobuf strings use UTF-8. Binary APK XML can use UTF-8 or UTF-16LE.
        using var input = manifest.Open();
        using var bytes = new System.IO.MemoryStream();
        input.CopyTo(bytes);
        var text = System.Text.Encoding.UTF8.GetString(bytes.ToArray()).Replace("\0", "");
        if (!text.Contains("com.android.vending.BILLING") || !text.Contains("com.android.billingclient.api.ProxyBillingActivity"))
            throw new UnityEditor.Build.BuildFailedException("Missing Google Play Billing in Android package.");
        if (!text.Contains("android.permission.CAMERA"))
            throw new UnityEditor.Build.BuildFailedException("Dead Wave requires android.permission.CAMERA.");
    }
}

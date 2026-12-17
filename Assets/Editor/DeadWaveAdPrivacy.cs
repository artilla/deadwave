#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

internal static class DeadWaveAdPrivacy
{
    [PostProcessBuild(999)]
    public static void Configure(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;
        string file = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(file);
        plist.root.SetString("NSUserTrackingUsageDescription",
            "Dead Wave uses your device identifier to personalize optional rewarded ads and measure their performance.");
        plist.WriteToFile(file);
    }
}
#endif

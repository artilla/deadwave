#if UNITY_ANDROID
using UnityEditor.Android;
using UnityEditor;
using UnityEditor.Build;
using System.IO;
using System.Linq;
using System.Xml.Linq;

// Keep Play Games (including its startup provider) out of non-participating builds.
internal sealed class WeeklyPlayGames : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 995;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        bool enabled = EditorUserBuildSettings.development ||
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)
                .Split(';').Any(x => x == "DEADWAVE_WEEKLY_LIVE" || x == "DEADWAVE_WEEKLY_TEST");
        Configure(path, enabled);
    }

    internal static void Configure(string path, bool enabled)
    {
        string main = Path.Combine(path, "src/main");
        string java = Path.Combine(main, "java/com/lhsg/deadwave/WeeklyGames.java");
        string res = Path.Combine(main, "res/values/dw_weekly.xml");
        string rules = Path.Combine(path, "dw-weekly.pro");
        string gradle = Path.Combine(path, "build.gradle");
        string manifest = Path.Combine(main, "AndroidManifest.xml");
        var doc = XDocument.Load(manifest);
        var app = doc.Root.Element("application");
        XNamespace android = "http://schemas.android.com/apk/res/android";
        const string key = "com.google.android.gms.games.APP_ID";
        const string value = "@string/dw_games_project_id";
        var entry = app.Elements("meta-data").FirstOrDefault(m => (string)m.Attribute(android+"name") == key);
        const string block = "\n// Dead Wave weekly\ndependencies { implementation 'com.google.android.gms:play-services-games-v2:22.1.0' }\n" +
            "android { defaultConfig { consumerProguardFiles 'dw-weekly.pro' } }\n";
        var original = File.ReadAllText(gradle);
        if (!enabled)
        {
            // An incremental Unity export may reuse the last development directory.
            if ((string)entry?.Attribute(android+"value") == value) { entry.Remove(); doc.Save(manifest); }
            if (original.Contains(block)) File.WriteAllText(gradle,original.Replace(block,""));
            foreach (string item in new[] {java,res,rules}) if (File.Exists(item)) File.Delete(item);
            return;
        }
        if (entry == null)
        {
            app.Add(new XElement("meta-data",new XAttribute(android+"name",key),new XAttribute(android+"value",value)));
            doc.Save(manifest);
        }
        else if ((string)entry.Attribute(android+"value") != value)
            throw new BuildFailedException("Conflicting Play Games project in AndroidManifest.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(java));
        Directory.CreateDirectory(Path.GetDirectoryName(res));
        File.Copy("Assets/Editor/WeeklyGames.java.txt", java, true);
        File.WriteAllText(res, "<resources><string name=\"dw_games_project_id\" translatable=\"false\">22723104931</string></resources>");
        File.WriteAllText(rules, "-keep class com.lhsg.deadwave.WeeklyGames { *; }\n");
        if (!original.Contains(block)) File.AppendAllText(gradle, block);
    }
}
#endif

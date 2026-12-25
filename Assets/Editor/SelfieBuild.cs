#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

internal sealed class SelfieBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 998;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string main = Path.Combine(path, "src/main");
        string java = Path.Combine(main, "java/com/lhsg/deadwave/Selfie.java");
        Directory.CreateDirectory(Path.GetDirectoryName(java));
        File.Copy("Assets/Editor/Selfie.java.txt",java,true);
        string paths = Path.Combine(main,"res/xml/dw_selfie_paths.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(paths));
        File.WriteAllText(paths,"<paths><cache-path name=\"photos\" path=\"lastselfie/\"/></paths>");
        string manifest = Path.Combine(main,"AndroidManifest.xml");
        var doc = XDocument.Load(manifest);
        var app = doc.Root.Element("application");
        XNamespace a = "http://schemas.android.com/apk/res/android";
        const string authority = "${applicationId}.lastselfie";
        if(!app.Elements("provider").Any(p => (string)p.Attribute(a+"authorities")==authority))
        {
            app.Add(new XElement("provider", new XAttribute(a+"name","com.lhsg.deadwave.Selfie$Photos"),
                new XAttribute(a+"authorities",authority),new XAttribute(a+"exported","false"),
                new XAttribute(a+"grantUriPermissions","true"),
                new XElement("meta-data",new XAttribute(a+"name","android.support.FILE_PROVIDER_PATHS"),
                    new XAttribute(a+"resource","@xml/dw_selfie_paths"))));
            doc.Save(manifest);
        }
        string gradle=Path.Combine(path,"build.gradle");
        string existing=File.ReadAllText(gradle);
        foreach(string dependency in new[] { "androidx.core:core:1.13.1",
            "com.google.mlkit:segmentation-selfie:16.0.0-beta6","com.google.mlkit:face-detection:16.1.7" })
            if(!existing.Contains(dependency))
                File.AppendAllText(gradle,"\ndependencies { implementation '"+dependency+"' }\n");
        string rules=Path.Combine(path,"proguard-unity.txt");
        const string keep="-keep class com.lhsg.deadwave.Selfie** { *; }";
        if(!File.Exists(rules)||!File.ReadAllText(rules).Contains(keep))
            File.AppendAllText(rules,"\n"+keep+"\n");
    }
}
#elif UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using System.IO;

internal static class SelfieBuild
{
    [PostProcessBuild(998)]
    internal static void AddPhotoAccess(BuildTarget target,string root)
    {
        if (target != BuildTarget.iOS) return;
        string projectFile=PBXProject.GetPBXProjectPath(root);
        var project=new PBXProject();
        project.ReadFromFile(projectFile);
        var framework=project.GetUnityFrameworkTargetGuid();
        foreach(string name in new[]{"Vision.framework","Photos.framework","CoreVideo.framework"})
            project.AddFrameworkToProject(framework,name,false);
        project.WriteToFile(projectFile);
        string path=Path.Combine(root,"Info.plist");
        var plist=new PlistDocument();
        plist.ReadFromFile(path);
        plist.root.SetString("NSCameraUsageDescription","Dead Wave uses the rear camera for AR and the front camera for optional selfies with ZED.");
        plist.root.SetString("NSPhotoLibraryAddUsageDescription","Save the Dead Wave photo you select to your library.");
        plist.WriteToFile(path);
    }
}
#endif

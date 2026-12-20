#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

// Depois do build do iOS: liga o framework Vision e coloca a permissão da câmera no Info.plist.
public static class PostBuildIOS
{
    [PostProcessBuild(100)]
    public static void OnPostBuild(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;

        string projPath = PBXProject.GetPBXProjectPath(path);
        var proj = new PBXProject();
        proj.ReadFromFile(projPath);
        proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "Vision.framework", false);
        proj.AddFrameworkToProject(proj.GetUnityMainTargetGuid(), "Vision.framework", false);
        proj.WriteToFile(projPath);

        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        plist.root.SetString("NSCameraUsageDescription", "O JM VR Hub usa a câmera para o passthrough e para rastrear suas mãos.");
        plist.root.SetBoolean("UIRequiresFullScreen", true);
        plist.WriteToFile(plistPath);
    }
}
#endif

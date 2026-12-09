using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Frontline.Editor
{
    /// <summary>Komut satirindan APK uretir: Unity -batchmode -executeMethod Frontline.Editor.FrontlineAndroidBuild.Build</summary>
    public static class FrontlineAndroidBuild
    {
        public static void Build()
        {
            var t = NamedBuildTarget.Android;
            var defines = PlayerSettings.GetScriptingDefineSymbols(t);
            if (!defines.Contains("URP_COMPATIBILITY_MODE"))
                PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(defines) ? "URP_COMPATIBILITY_MODE" : defines + ";URP_COMPATIBILITY_MODE");

            // Genis cihaz uyumu: Android 6+ (API 23), yalniz ARM64 (bellek: Burst derleyicisi 8 GB makinede ARMv7 ile oluyor).
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);

            string path = "Builds/Android/Frontline_3D.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Frontline_MainMenu.unity", "Assets/Scenes/Frontline_Sandbox.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("FRONTLINE_BUILD " + report.summary.result + " " + report.summary.totalSize);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}

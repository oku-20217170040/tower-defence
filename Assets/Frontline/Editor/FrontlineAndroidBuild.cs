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
        public const string Apk = "Builds/Android/PatikaNobeti.apk";
        public const string Bundle = "Builds/Android/PatikaNobeti.aab";

        /// <summary>Komut satiri: uretir ve editoru kapatir.</summary>
        public static void Build()
        {
            EditorApplication.Exit(BuildApk() ? 0 : 1);
        }

        /// <summary>Urun kimligi: ad, dik ekran, ikon. Magaza kimligi (paket adi) DEGISMEZ.</summary>
        public static void ApplyIdentity()
        {
            PlayerSettings.productName = "Patika Nöbeti";
            PlayerSettings.companyName = "serhatsatici";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Frontline/Art3D/Textures/app_icon.png");
            if (icon == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            int n = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Any).Length;
            var all = new Texture2D[n];
            for (int i = 0; i < n; i++) all[i] = icon;
            PlayerSettings.SetIcons(NamedBuildTarget.Android, all, IconKind.Any);
        }

        /// <summary>Acik editorden de cagrilabilir (editoru kapatmaz).</summary>
        [MenuItem("Frontline/Android APK Uret")]
        public static void BuildFromMenu() { BuildApk(); }

        public static bool BuildApk() { return Run(Apk, false); }

        /// <summary>Play Store paketi. Imza anahtari oyuncunun degil yayincinin isidir: secili degilse durur.</summary>
        [MenuItem("Frontline/Android AAB Uret (magaza)")]
        public static void BuildBundle()
        {
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            {
                EditorUtility.DisplayDialog("Imza anahtari yok",
                    "Project Settings > Player > Publishing Settings icinde anahtari sec ve parolayi gir. Adimlar: docs/yayin/yayin-adimlari.md", "Tamam");
                return;
            }
            Run(Bundle, true);
        }

        private static bool Run(string path, bool bundle)
        {
            EditorUserBuildSettings.buildAppBundle = bundle;
            ApplyIdentity();
            var t = NamedBuildTarget.Android;
            var defines = PlayerSettings.GetScriptingDefineSymbols(t);
            if (!defines.Contains("URP_COMPATIBILITY_MODE"))
                PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(defines) ? "URP_COMPATIBILITY_MODE" : defines + ";URP_COMPATIBILITY_MODE");

            // Genis cihaz uyumu: Android 7.1+ (API 25, bu Unity'nin alt siniri), yalniz ARM64 (bellek: Burst derleyicisi 8 GB makinede ARMv7 ile oluyor).
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Frontline_MainMenu.unity", "Assets/Scenes/Frontline_Sandbox.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            EditorUserBuildSettings.buildAppBundle = false;
            Debug.Log("FRONTLINE_BUILD " + report.summary.result + " " + report.summary.totalSize);
            return report.summary.result == BuildResult.Succeeded;
        }
    }
}

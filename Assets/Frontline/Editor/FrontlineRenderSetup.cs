using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontline.EditorTools
{
    /// <summary>
    /// Proje 9 Aralik 2026'ya kadar HICBIR render pipeline atanmadan
    /// (Built-in) calisiyordu; URP paketi kurulu ama Graphics/Quality
    /// ayarlarinda bos kalmisti. Frontline/Toon el yazimi URP HLSL oldugu
    /// icin pipeline atanmak ZORUNDA. Spec golge ayari: tek ana isik,
    /// 1 cascade, 1024 harita, mesafe 45.
    ///
    /// Idempotent: tekrar cagrilirsa ayni varligi gunceller.
    /// </summary>
    public static class FrontlineRenderSetup
    {
        public const string AssetPath = "Assets/Frontline/Art3D/Settings/FrontlineURP.asset";
        public const string RendererPath = "Assets/Frontline/Art3D/Settings/FrontlineRenderer.asset";

        [MenuItem("Frontline/Render Hattini Kur (URP)")]
        public static void Ensure()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));

            // KRITIK: sablondaki "New Universal Render Pipeline Asset" bir
            // 2D RENDERER'a bagliydi; o renderer derinlik/3D opak mesh'i
            // dogru cizmez (3D mesh sprite'larin ARKASINDA kaliyordu).
            // Burada gercek bir Universal (forward) renderer kullanilir.
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, AssetPath);
            }

            asset.mainLightShadowmapResolution = 1024;
            asset.shadowCascadeCount = 1;
            asset.shadowDistance = 45f;
            asset.supportsHDR = false;
            asset.msaaSampleCount = 4;

            // Varlik eski bir 2D renderer'a bagliysa (ilk kurulum) duzelt.
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            var type = so.FindProperty("m_RendererType");
            if (type != null) type.intValue = 1;   // UniversalRenderer
            var soft = so.FindProperty("m_SoftShadowsSupported");
            if (soft != null) soft.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = asset;

            int original = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(original, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[FrontlineRender] URP atandi: " + AssetPath);
        }
    }
}

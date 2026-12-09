using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frontline.EditorTools
{
    /// <summary>
    /// FBX -> prefab boru hatti (3D dunya spec'i, bolum 5).
    /// Elle prefab duzenlenmez: her sey bu menuyle yeniden uretilir.
    ///
    ///   Assets/Frontline/Art3D/&lt;grup&gt;/&lt;ad&gt;.fbx
    ///     -> Assets/Frontline/Prefabs3D/&lt;grup&gt;/&lt;ad&gt;.prefab
    ///
    /// Tum prefab'lar TEK paylasilan malzemeyi (FL_Toon) kullanir; boylece
    /// SRP Batcher hepsini tek SetPass'te cizer. Gölge ayari buradan verilir.
    /// </summary>
    public static class Frontline3DPrefabBuilder
    {
        public const string ArtRoot = "Assets/Frontline/Art3D";
        public const string PrefabRoot = "Assets/Frontline/Prefabs3D";
        public const string MaterialFolder = ArtRoot + "/Materials";
        public const string ToonMaterialPath = MaterialFolder + "/FL_Toon.mat";
        public const string ToonSnowMaterialPath = MaterialFolder + "/FL_Toon_Snow.mat";
        public const string TerrainMaterialPath = MaterialFolder + "/FL_Terrain.mat";
        public const string WaterMaterialPath = MaterialFolder + "/FL_Water.mat";
        public const string PalettePath = ArtRoot + "/Textures/palette.png";
        public const string PaletteSnowPath = ArtRoot + "/Textures/palette_snow.png";

        // Golge ATMAYAN yer ortusu: yerde yatan, golgesi gorunmeyen seyler.
        private static readonly string[] NoShadowGroups = { "grass", "flowers", "craters" };

        [MenuItem("Frontline/3D Prefablarini Uret")]
        public static void BuildAll()
        {
            FrontlineRenderSetup.Ensure();
            EnsureMaterials();

            var toon = AssetDatabase.LoadAssetAtPath<Material>(ToonMaterialPath);
            int built = 0;

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ArtRoot }))
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!fbxPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;

                string rel = fbxPath.Substring(ArtRoot.Length + 1);          // grup/ad.fbx
                string group = Path.GetDirectoryName(rel).Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(rel);
                string prefabPath = PrefabRoot + "/" + group + "/" + name + ".prefab";
                Directory.CreateDirectory(Path.GetDirectoryName(prefabPath));

                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                var inst = Object.Instantiate(fbx);
                inst.name = name;

                bool shadows = System.Array.IndexOf(NoShadowGroups, group) < 0;
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.sharedMaterial = toon;
                    r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.receiveShadows = true;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                }

                PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
                Object.DestroyImmediate(inst);
                built++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Frontline3D] " + built + " prefab uretildi: " + PrefabRoot);
        }

        /// <summary>Paylasilan malzemeleri (toon, kar, arazi, su) yoksa uretir, varsa gunceller.</summary>
        public static void EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
            var paletteSnow = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteSnowPath);

            EnsureMaterial(ToonMaterialPath, "Frontline/Toon", m => m.SetTexture("_BaseMap", palette));
            EnsureMaterial(ToonSnowMaterialPath, "Frontline/Toon", m => m.SetTexture("_BaseMap", paletteSnow));
            EnsureMaterial(TerrainMaterialPath, "Frontline/Terrain", null);
            EnsureMaterial(WaterMaterialPath, "Frontline/Water", null);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureMaterial(string path, string shaderName, System.Action<Material> setup)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                throw new System.InvalidOperationException("Shader bulunamadi: " + shaderName);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.enableInstancing = false;
            setup?.Invoke(mat);
            EditorUtility.SetDirty(mat);
        }
    }
}

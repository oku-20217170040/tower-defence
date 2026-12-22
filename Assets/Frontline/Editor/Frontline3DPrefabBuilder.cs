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
        public const string FxMaterialPath = MaterialFolder + "/FL_Fx.mat";
        public const string PalettePath = ArtRoot + "/Textures/palette.png";
        public const string PaletteSnowPath = ArtRoot + "/Textures/palette_snow.png";

        // Golge ATMAYAN yer ortusu: yerde yatan, golgesi gorunmeyen seyler.
        private static readonly string[] NoShadowGroups = { "grass", "flowers", "craters" };

        /// <summary>
        /// Blender ciktisini (tools/blender/out3d_vN, yoksa out3d) Art3D'ye
        /// kopyalar, sonra prefablari uretir. Dosya adlarindan bagimsizdir:
        /// ne gelirse grup/ad.fbx olarak ayni yere gider; ArtLibrary esleme
        /// FrontlineSandboxSceneBuilder'dadir ve eksik dosyada bos kalir.
        /// </summary>
        [MenuItem("Frontline/3D Blender Ciktisini Esitle + Prefab Uret")]
        public static void SyncAndBuild()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string src = FindLatestBlenderOutput(projectRoot);
            int copied = 0;
            if (src == null)
            {
                Debug.LogWarning("[Frontline3D] tools/blender/out3d* bulunamadi; yalnizca prefab uretilecek.");
            }
            else
            {
                string dst = Path.Combine(projectRoot, ArtRoot);
                foreach (string file in Directory.GetFiles(src, "*.*", SearchOption.AllDirectories))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    string rel = file.Substring(src.Length).TrimStart('\\', '/');
                    bool isFbx = ext == ".fbx";
                    bool isPalette = ext == ".png" && !rel.Contains("\\") && !rel.Contains("/");
                    if (!isFbx && !isPalette) continue;

                    string target = Path.Combine(dst, isPalette ? Path.Combine("Textures", rel) : rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if (File.Exists(target) && FilesEqual(file, target)) continue;
                    File.Copy(file, target, true);
                    copied++;
                }
                Debug.Log("[Frontline3D] " + copied + " dosya kopyalandi: " + src);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildAll();
        }

        private static string FindLatestBlenderOutput(string projectRoot)
        {
            string blender = Path.Combine(projectRoot, "tools", "blender");
            if (!Directory.Exists(blender)) return null;
            string best = null;
            int bestVersion = -1;
            foreach (string dir in Directory.GetDirectories(blender, "out3d*"))
            {
                string name = Path.GetFileName(dir);
                int v = 1;
                int idx = name.IndexOf("_v", System.StringComparison.OrdinalIgnoreCase);
                if (idx >= 0) int.TryParse(name.Substring(idx + 2), out v);
                if (v > bestVersion) { bestVersion = v; best = dir; }
            }
            return best;
        }

        private static bool FilesEqual(string a, string b)
        {
            var fa = new FileInfo(a);
            var fb = new FileInfo(b);
            if (fa.Length != fb.Length) return false;
            byte[] x = File.ReadAllBytes(a), y = File.ReadAllBytes(b);
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
            return true;
        }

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
            EnsureMaterial(FxMaterialPath, "Frontline/Fx", null);
            EnsureMaterial(ToonAutumnMaterialPath, "Frontline/Toon", m => m.SetTexture("_BaseMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteAutumnPath)));
            EnsureMaterial(ParticleMaterialPath, "Frontline/Particle", null);
            AssetDatabase.SaveAssets();
        }

        public const string PaletteAutumnPath = ArtRoot + "/Textures/palette_autumn.png";
        public const string ToonAutumnMaterialPath = MaterialFolder + "/FL_Toon_Autumn.mat";
        public const string ParticleMaterialPath = MaterialFolder + "/FL_Particle.mat";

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
            // Ayakta ortu RenderMeshInstanced ile cizilir (SceneryView); SRP Batcher'i bozmaz.
            mat.enableInstancing = true;
            setup?.Invoke(mat);
            EditorUtility.SetDirty(mat);
        }
    }
}

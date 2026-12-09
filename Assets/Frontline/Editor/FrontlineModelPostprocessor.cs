using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Frontline.EditorTools
{
    /// <summary>
    /// Assets/Frontline/Art3D/** altindaki Blender FBX'lerini ve paleti
    /// ice aktarirken kurala sokar (3D dunya spec'i, bolum 5).
    ///
    /// EKSEN: Blender'da yukari +Z, burun/namlu -Y. FBX (forward -Z, up Y)
    /// Unity'de OLCUMLE (AxisProbe) su ham cerceveye iner:
    ///   Unity ham = (-x, z, -y)  (Blender x,y,z icin)
    /// Oyunun kurali (spec 1): zemin XY, yukari -Z, burun -Y, +X sag.
    ///   hedef = (x, y, -z)
    /// Ikisini birlestiren donusum (a,b,c) -> (-a,-c,-b): (0,1,-1) ekseni
    /// etrafinda 180 derece DONME (det +1). Dönme oldugu icin yuz yonu
    /// (winding) degismez; yine de genel kod det &lt; 0 ise cevirir.
    ///
    /// Donusum mesh kosesine ve normaline iseler, dugumlerin transform'u
    /// sifirlanir: calisma zamaninda adaptor cocugu yok, kimlik rotasyonda
    /// model dogru durur. AxisProbeImportTests bunu kilitler.
    /// </summary>
    public sealed class FrontlineModelPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/Frontline/Art3D/";
        public const string TextureFolder = "Assets/Frontline/Art3D/Textures/";

        /// <summary>Unity ham FBX cercevesinden oyun cercevesine (a,b,c)->(-a,-c,-b).</summary>
        public static readonly Matrix4x4 AxisFix = BuildAxisFix();

        private static Matrix4x4 BuildAxisFix()
        {
            var m = Matrix4x4.identity;
            m.SetRow(0, new Vector4(-1f, 0f, 0f, 0f));
            m.SetRow(1, new Vector4(0f, 0f, -1f, 0f));
            m.SetRow(2, new Vector4(0f, -1f, 0f, 0f));
            return m;
        }

        // Surum artinca Art3D FBX'leri yeniden ice aktarilir.
        public override uint GetVersion() => 2;

        private bool InArt3D => assetPath.StartsWith(Root, System.StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!InArt3D) return;
            var mi = (ModelImporter)assetImporter;

            mi.globalScale = 1f;
            mi.bakeAxisConversion = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.addCollider = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.isReadable = false;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!InArt3D) return;

            // 1) Her dugumun KOK uzayindaki matrisini, degistirmeden once kaydet.
            var nodes = new List<Transform>();
            root.GetComponentsInChildren(true, nodes);
            var rootFromNode = new Dictionary<Transform, Matrix4x4>(nodes.Count);
            Matrix4x4 worldToRoot = root.transform.worldToLocalMatrix;
            foreach (var t in nodes)
                rootFromNode[t] = worldToRoot * t.localToWorldMatrix;

            // 2) Mesh'leri kok uzayina pisirip eksen donusumunu uygula.
            var done = new HashSet<Mesh>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null || !done.Add(mesh)) continue;
                BakeMesh(mesh, AxisFix * rootFromNode[mf.transform]);
            }

            // 3) Dugum transform'larini sifirla; bos objelerin (Mount, Muzzle,
            //    Door, Head) konumunu donusturulmus kok uzayinda koru.
            foreach (var t in nodes)
            {
                if (t == root.transform) continue;

                bool hasMesh = t.GetComponent<MeshFilter>() != null;
                Vector3 p = AxisFix.MultiplyPoint3x4(rootFromNode[t].MultiplyPoint3x4(Vector3.zero));
                t.localRotation = Quaternion.identity;
                t.localScale = Vector3.one;
                t.localPosition = hasMesh ? Vector3.zero : p;
            }
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
        }

        private static void BakeMesh(Mesh mesh, Matrix4x4 m)
        {
            Matrix4x4 normalMatrix = m.inverse.transpose;
            bool flip = m.determinant < 0f;

            var v = mesh.vertices;
            var n = mesh.normals;
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = m.MultiplyPoint3x4(v[i]);
                if (n.Length == v.Length)
                    n[i] = normalMatrix.MultiplyVector(n[i]).normalized;
            }

            mesh.vertices = v;
            if (n.Length == v.Length) mesh.normals = n;

            if (flip)
            {
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var idx = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        int tmp = idx[i];
                        idx[i] = idx[i + 2];
                        idx[i + 2] = tmp;
                    }
                    mesh.SetTriangles(idx, s);
                }
            }

            mesh.RecalculateBounds();
        }

        /// <summary>
        /// Palet dokusu: Point filtre, mip yok, Clamp, sRGB, sikistirma yok.
        /// Bir renk hucresi yanindakiyle KARISMAMALI.
        /// </summary>
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TextureFolder, System.StringComparison.OrdinalIgnoreCase)) return;
            if (!assetPath.Contains("palette")) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 64;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.isReadable = false;
        }
    }
}

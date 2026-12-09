using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Frontline.Tests
{
    /// <summary>
    /// Blender -> Unity eksen sozlesmesi (3D dunya spec'i, bolum 5).
    /// AxisProbe Blender'da: direk +Z, ok -Y (burun), kucuk kup +X.
    /// FrontlineModelPostprocessor sonrasi KIMLIK rotasyonda beklenen:
    /// direk -Z (gokyuzu), ok -Y, kup +X, yuz yonleri disa. Bu test
    /// kirmiziysa hicbir 3D asset'e guvenilmez.
    /// </summary>
    public sealed class AxisProbeImportTests
    {
        private const string FbxPath = "Assets/Frontline/Art3D/probe/AxisProbe.fbx";
        private const string PalettePath = "Assets/Frontline/Art3D/Textures/palette.png";

        private Vector3[] vertices;
        private Vector3[] normals;
        private int[] triangles;

        [OneTimeSetUp]
        public void Load()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            Assert.IsNotNull(go, "AxisProbe.fbx bulunamadi");

            var mesh = go.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.IsNotNull(mesh);

            vertices = mesh.vertices;
            normals = mesh.normals;
            triangles = mesh.triangles;
        }

        private static Vector3 Centroid(System.Collections.Generic.IEnumerable<Vector3> pts)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (var p in pts) { sum += p; n++; }
            Assert.Greater(n, 0, "Beklenen kume bos");
            return sum / n;
        }

        [Test]
        public void KokDonusumuKimlik()
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(Quaternion.identity, t.localRotation, t.name + " rotasyonu kimlik olmali");
                Assert.AreEqual(Vector3.one, t.localScale, t.name + " olcegi 1 olmali");
            }
        }

        [Test]
        public void DirekGokyuzuneBakar_EksiZ()
        {
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var v in vertices) { minZ = Mathf.Min(minZ, v.z); maxZ = Mathf.Max(maxZ, v.z); }

            // Direk 1 birim, ok ucu ~1,1: model -Z'ye dogru uzanir, +Z'de yalniz kaide kalinligi yok.
            Assert.That(minZ, Is.EqualTo(-1.10f).Within(0.03f), "tepe -Z'de olmali");
            Assert.That(maxZ, Is.EqualTo(0f).Within(0.03f), "taban z=0'da olmali");
        }

        [Test]
        public void OkBurnuEksiY()
        {
            // Burun = Y'si en kucuk kose kumesi; direk ucunun yuksekliginde (z ~ -1).
            float minY = float.MaxValue;
            foreach (var v in vertices) minY = Mathf.Min(minY, v.y);
            Assert.That(minY, Is.EqualTo(-0.85f).Within(0.03f));

            var tip = new System.Collections.Generic.List<Vector3>();
            foreach (var v in vertices) if (v.y < minY + 0.05f) tip.Add(v);
            Vector3 c = Centroid(tip);
            Assert.That(c.z, Is.EqualTo(-1.0f).Within(0.05f), "ok ucu direk yuksekliginde (-Z) olmali");
            Assert.That(c.x, Is.EqualTo(0f).Within(0.05f));
        }

        [Test]
        public void KucukKupArtiX_YansimaYok()
        {
            // +X tarafindaki kup: x en buyuk kose kumesi.
            float maxX = float.MinValue;
            foreach (var v in vertices) maxX = Mathf.Max(maxX, v.x);
            Assert.That(maxX, Is.EqualTo(0.29f).Within(0.03f), "kup +X'te olmali (yansima yok)");

            var nub = new System.Collections.Generic.List<Vector3>();
            foreach (var v in vertices) if (v.x > maxX - 0.02f) nub.Add(v);
            Vector3 c = Centroid(nub);
            Assert.That(c.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(c.z, Is.EqualTo(-0.5f).Within(0.05f), "kup direk ortasinda");
        }

        [Test]
        public void YuzYonleriNormallerleUyumlu()
        {
            // Unity on yuzu = saat yonu: yuz normali Cross(b-a, c-a).
            int agree = 0, total = 0;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                Vector3 n = normals[a] + normals[b] + normals[c];
                if (face.sqrMagnitude < 1e-10f) continue;
                total++;
                if (Vector3.Dot(face, n) > 0f) agree++;
            }

            Assert.Greater(total, 20);
            Assert.AreEqual(total, agree, "yuz yonu (winding) normallere ters: yuzler icten gorunur");
        }

        [Test]
        public void ImportAyarlariSpec5()
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            Assert.AreEqual(1f, mi.globalScale);
            Assert.IsFalse(mi.importAnimation);
            Assert.AreEqual(ModelImporterAnimationType.None, mi.animationType);
            Assert.AreEqual(ModelImporterMaterialImportMode.None, mi.materialImportMode);
            Assert.IsFalse(mi.addCollider);
            Assert.AreEqual(ModelImporterMeshCompression.Medium, mi.meshCompression);
            Assert.IsFalse(mi.isReadable);
            Assert.IsFalse(mi.importBlendShapes);
            Assert.AreEqual(ModelImporterNormals.Import, mi.importNormals);
        }

        [Test]
        public void PaletteDokusuPointMipsizClamp()
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(PalettePath);
            Assert.AreEqual(FilterMode.Point, ti.filterMode);
            Assert.IsFalse(ti.mipmapEnabled);
            Assert.AreEqual(TextureWrapMode.Clamp, ti.wrapMode);
            Assert.IsTrue(ti.sRGBTexture);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression);
        }
    }
}

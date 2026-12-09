using NUnit.Framework;
using UnityEngine;
using Frontline.Runtime;

namespace Frontline.Tests
{
    /// <summary>
    /// Perspektif harita kamerasinin saf hesabi (3D dunya spec'i, bolum 2).
    /// Kademe genisligi -> mesafe, eksen kurali (gokyuzu -Z) ve odak
    /// sikistirma. Harita sandbox olcusunde: 13x30, merkez orijinde.
    /// </summary>
    public sealed class CameraRigMathTests
    {
        private const float Fov = 35f;
        private const float Aspect = 9f / 16f;
        private static readonly Rect Map = new Rect(-6.5f, -15f, 13f, 30f);

        [Test]
        public void GenislikMesafe_SpecDegerleri()
        {
            // Spec: 9:16 ekranda dar (9,5 hucre) ~26,8, genis (13 hucre) ~36,7.
            Assert.AreEqual(26.8f, CameraRigMath.DistanceForWidth(9.5f, Fov, Aspect), 0.1f);
            Assert.AreEqual(36.7f, CameraRigMath.DistanceForWidth(13f, Fov, Aspect), 0.1f);
        }

        [Test]
        public void GenislikMesafe_GercekKameraIleTutarli()
        {
            // Hesaplanan mesafede odak satirinin ekran genisligi tam W olmali.
            float d = CameraRigMath.DistanceForWidth(9.5f, Fov, Aspect);
            float tanH = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Aspect;
            Assert.AreEqual(9.5f, 2f * d * tanH, 1e-3f);
        }

        [Test]
        public void Ileri_Yaw0_KuzeyeVeZemineBakar()
        {
            Vector3 f = CameraRigMath.Forward(55f, 0f);
            Assert.AreEqual(0f, f.x, 1e-5f);
            Assert.Greater(f.y, 0f, "kuzeye (+Y) bakmali");
            Assert.Greater(f.z, 0f, "zemine (+Z) bakmali");
            Assert.AreEqual(1f, f.magnitude, 1e-5f);
        }

        [Test]
        public void Rotasyon_EkranSagi_X_Yukarisi_Gokyuzu()
        {
            Quaternion r = CameraRigMath.Rotation(55f, 0f);
            Vector3 right = r * Vector3.right;
            Vector3 up = r * Vector3.up;

            Assert.AreEqual(1f, right.x, 1e-4f, "ekranda x saga - aynalanma yok");
            Assert.Less(up.z, 0f, "ekranin yukarisi gokyuzune (-Z) egilir");
            Assert.Greater(up.y, 0f, "ekranin yukarisi kuzeye egilir");
        }

        [Test]
        public void Konum_ZeminUstunde_OdakGuneyinde()
        {
            Vector3 p = CameraRigMath.Position(new Vector2(1f, 2f), 55f, 0f, 26.8f);
            Assert.Less(p.z, 0f, "kamera gokyuzunde (z < 0)");
            Assert.Less(p.y, 2f, "kamera odagin guneyinde");
            Assert.AreEqual(1f, p.x, 1e-4f);
            Assert.AreEqual(26.8f, Vector3.Distance(p, new Vector3(1f, 2f, 0f)), 1e-3f);
        }

        [Test]
        public void Yaw_SinirlanirVeOdakEtrafindaDoner()
        {
            Assert.AreEqual(30f, CameraRigMath.ClampYaw(75f, 30f));
            Assert.AreEqual(-30f, CameraRigMath.ClampYaw(-31f, 30f));

            Vector3 f = CameraRigMath.Forward(55f, 30f);
            Vector3 f0 = CameraRigMath.Forward(55f, 0f);
            Assert.AreEqual(f0.z, f.z, 1e-5f, "yaw egimi degistirmez");
            Assert.AreNotEqual(0f, f.x);
        }

        [Test]
        public void Egim_TekillikOncesindeKesilir()
        {
            Assert.AreEqual(CameraRigMath.MaxPitch, CameraRigMath.ClampPitch(90f));
        }

        [Test]
        public void ZeminUzantisi_DarKademe_YaklasikSpec()
        {
            // Spec: dar kademede dikey ~22 hucre gorunur.
            float d = CameraRigMath.DistanceForWidth(9.5f, Fov, Aspect);
            CameraRigMath.GroundExtents(55f, Fov, d, out float near, out float far);

            Assert.Greater(far, near, "uzak taraf yakin taraftan buyuk (perspektif)");
            Assert.AreEqual(22f, near + far, 1f);
        }

        [Test]
        public void Ayakizi_Yaw0_SpecUzantilariylaAyni()
        {
            float d = CameraRigMath.DistanceForWidth(9.5f, Fov, Aspect);
            CameraRigMath.GroundExtents(55f, Fov, d, out float near, out float far);
            Rect fp = CameraRigMath.GroundFootprint(55f, 0f, d, Fov, Aspect, 90f);

            Assert.AreEqual(-near, fp.yMin, 1e-2f);
            Assert.AreEqual(far, fp.yMax, 1e-2f);
            Assert.AreEqual(0f, fp.xMin + fp.xMax, 1e-3f, "yaw 0'da simetrik");
        }

        [Test]
        public void Ayakizi_GercekKameraKoseIsinlariylaAyni()
        {
            var go = new GameObject("RigTestCamera");
            var rt = new RenderTexture(1080, 1920, 16);
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.enabled = false;
                cam.targetTexture = rt;
                cam.fieldOfView = Fov;
                float d = 30f;
                cam.transform.SetPositionAndRotation(CameraRigMath.Position(Vector2.zero, 55f, 20f, d),
                                                     CameraRigMath.Rotation(55f, 20f));

                Rect fp = CameraRigMath.GroundFootprint(55f, 20f, d, Fov, cam.aspect, 90f);

                float minX = float.MaxValue, maxX = float.MinValue;
                float minY = float.MaxValue, maxY = float.MinValue;
                foreach (var v in new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(0, 1), new Vector3(1, 1) })
                {
                    Ray ray = cam.ViewportPointToRay(v);
                    Assert.IsTrue(GridPick.IntersectHeight(ray, 0f, out Vector2 p));
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }

                Assert.AreEqual(minX, fp.xMin, 0.02f);
                Assert.AreEqual(maxX, fp.xMax, 0.02f);
                Assert.AreEqual(minY, fp.yMin, 0.02f);
                Assert.AreEqual(maxY, fp.yMax, 0.02f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        [Test]
        public void OdakSikistirma_IcerdeKalanDegismez()
        {
            Vector2 r = CameraRigMath.ClampFocus(new Vector2(0f, 0f), Map, 8f, 13f, 4.75f, 2f);
            Assert.AreEqual(0f, r.x, 1e-4f);
            Assert.AreEqual(0f, r.y, 1e-4f);
        }

        [Test]
        public void OdakSikistirma_AltKenar_YakinUzantiVeTasmaPayi()
        {
            // Alt kenar -15, tasma 2: odak en az -15 - 2 + 8 = -9.
            Vector2 r = CameraRigMath.ClampFocus(new Vector2(0f, -99f), Map, 8f, 13f, 4.75f, 2f);
            Assert.AreEqual(-9f, r.y, 1e-4f);
        }

        [Test]
        public void OdakSikistirma_UstKenar_UzakUzanti()
        {
            // Ust kenar 15, tasma 2: odak en fazla 15 + 2 - 13 = 4.
            Vector2 r = CameraRigMath.ClampFocus(new Vector2(0f, 99f), Map, 8f, 13f, 4.75f, 2f);
            Assert.AreEqual(4f, r.y, 1e-4f);
        }

        [Test]
        public void OdakSikistirma_Yatay_TasmaPayiKadar()
        {
            // Yari genislik 4,75, sag kenar 6,5 + 2: odak en fazla 3,75.
            Vector2 r = CameraRigMath.ClampFocus(new Vector2(99f, 0f), Map, 8f, 13f, 4.75f, 2f);
            Assert.AreEqual(3.75f, r.x, 1e-4f);
        }

        [Test]
        public void YawliSikistirma_Yaw0_SpecImzasiylaAyni()
        {
            var p = new Vector2(99f, -99f);
            Vector2 a = CameraRigMath.ClampFocus(p, Map, 8f, 13f, 4.75f, 2f);
            Vector2 b = CameraRigMath.ClampFocusRotated(p, Map, 0f, 8f, 13f, 4.75f, 2f);
            Assert.AreEqual(a.x, b.x, 1e-4f);
            Assert.AreEqual(a.y, b.y, 1e-4f);
        }

        [Test]
        public void YawliSikistirma_KoseyeDogruIzinVerir_AmaSinirsizDegil()
        {
            // Yaw 30: dondurulmus haritanin sinir kutusu genisler, odak
            // sol-ust koseye yaw 0'dakinden daha cok yaklasabilir.
            var corner = new Vector2(-6.5f, 15f);
            Vector2 z = CameraRigMath.ClampFocusRotated(corner, Map, 0f, 8f, 13f, 4.75f, 2f);
            Vector2 r = CameraRigMath.ClampFocusRotated(corner, Map, 30f, 8f, 13f, 4.75f, 2f);
            Assert.Less(Vector2.Distance(r, corner), Vector2.Distance(z, corner) + 1e-3f);

            Vector2 far = CameraRigMath.ClampFocusRotated(new Vector2(500f, 500f), Map, 30f, 8f, 13f, 4.75f, 2f);
            Assert.Less(far.magnitude, 20f, "uzak odak harita civarina cekilir");
        }

        [Test]
        public void OdakSikistirma_GorunumHaritadanBuyukse_Ortalanir()
        {
            // Yakin 20 + uzak 20 > 30 + 4: gorunum merkezi harita merkezine oturur.
            Vector2 r = CameraRigMath.ClampFocus(new Vector2(50f, -50f), Map, 20f, 20f, 20f, 2f);
            Assert.AreEqual(0f, r.x, 1e-4f);
            Assert.AreEqual(0f, r.y, 1e-4f);

            // Asimetrik: yakin 10, uzak 30 -> gorunum merkezi odagin 10
            // kuzeyinde; harita merkezine oturmasi icin odak -10.
            r = CameraRigMath.ClampFocus(new Vector2(0f, 50f), Map, 10f, 30f, 4f, 2f);
            Assert.AreEqual(-10f, r.y, 1e-4f);
        }
    }
}

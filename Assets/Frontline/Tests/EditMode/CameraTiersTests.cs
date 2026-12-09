using NUnit.Framework;
using UnityEngine;
using Frontline.Runtime;

namespace Frontline.Tests
{
    /// <summary>
    /// Uc kamera kademesi (11 Aralik 2026): tablo degerleri, mesafeye bagli
    /// sis/far/golge formulleri, kademe adimlama ve 18x42 haritada sinirlar.
    /// </summary>
    public sealed class CameraTiersTests
    {
        private const float Aspect = 9f / 19.5f;
        private static readonly Rect Map = new Rect(-9f, -21f, 18f, 42f);

        [Test]
        public void Tablo_ArastirmaNotuyla_Ayni()
        {
            Assert.AreEqual(30f, CameraTiers.FieldOfView);
            Assert.AreEqual(20f, CameraTiers.MaxYaw);
            Assert.AreEqual(1.5f, CameraTiers.HudMarginCells);

            Assert.AreEqual(9.5f, CameraTiers.WidthCells(CameraTier.Close));
            Assert.AreEqual(13f, CameraTiers.WidthCells(CameraTier.Game));
            Assert.AreEqual(20f, CameraTiers.WidthCells(CameraTier.Tactical));

            Assert.AreEqual(52f, CameraTiers.Pitch(CameraTier.Close));
            Assert.AreEqual(58f, CameraTiers.Pitch(CameraTier.Game));
            Assert.AreEqual(66f, CameraTiers.Pitch(CameraTier.Tactical));
        }

        [Test]
        public void Acilis_OyunKademesi_YakinDegil()
        {
            Assert.AreEqual(CameraTier.Game, CameraTiers.Opening);
            Assert.Greater(CameraTiers.WidthCells(CameraTiers.Opening),
                           CameraTiers.WidthCells(CameraTier.Close));
        }

        [Test]
        public void Kademeler_UzaklastikcaMesafeVeEgimBuyur()
        {
            float dClose = CameraRigMath.DistanceForWidth(9.5f, 30f, Aspect);
            float dGame = CameraRigMath.DistanceForWidth(13f, 30f, Aspect);
            float dTac = CameraRigMath.DistanceForWidth(20f, 30f, Aspect);
            Assert.Less(dClose, dGame);
            Assert.Less(dGame, dTac);
            Assert.Less(CameraTiers.Pitch(CameraTier.Close), CameraTiers.Pitch(CameraTier.Game));
            Assert.Less(CameraTiers.Pitch(CameraTier.Game), CameraTiers.Pitch(CameraTier.Tactical));
        }

        [Test]
        public void Adim_UclardaKalir_BirHareketBirAdim()
        {
            Assert.AreEqual(CameraTier.Game, CameraTiers.Step(CameraTier.Close, 1));
            Assert.AreEqual(CameraTier.Tactical, CameraTiers.Step(CameraTier.Game, 1));
            Assert.AreEqual(CameraTier.Tactical, CameraTiers.Step(CameraTier.Tactical, 1));
            Assert.AreEqual(CameraTier.Game, CameraTiers.Step(CameraTier.Tactical, -1));
            Assert.AreEqual(CameraTier.Close, CameraTiers.Step(CameraTier.Close, -1));
            Assert.AreEqual(CameraTier.Game, CameraTiers.Step(CameraTier.Game, 0));
        }

        [Test]
        public void SisFarGolge_MesafeFormulleri()
        {
            float d = 30f;
            Assert.AreEqual(34.5f, CameraTiers.FogStart(d), 1e-3f);
            Assert.AreEqual(63f, CameraTiers.FogEnd(d), 1e-3f);
            Assert.AreEqual(78f, CameraTiers.Far(d), 1e-3f);
            Assert.AreEqual(3f, CameraTiers.Near(d), 1e-3f);
            Assert.AreEqual(55f, CameraTiers.ShadowDistance(d), 1e-3f);

            // Yakin kesme en az 1.
            Assert.AreEqual(1f, CameraTiers.Near(4f), 1e-3f);
            // Sis baslangici her zaman bitisinden once, far sisin otesinde.
            Assert.Less(CameraTiers.FogStart(d), CameraTiers.FogEnd(d));
            Assert.Greater(CameraTiers.Far(d), CameraTiers.FogEnd(d));
        }

        [Test]
        public void Taktik_HaritaGenisligindenGenis_YatayOrtalanir()
        {
            // 20 hucrelik gorunum 18 hucrelik haritadan genis: yatay sikistirma
            // odagi ortalar (kapali sayilir).
            float d = CameraRigMath.DistanceForWidth(20f, 30f, Aspect);
            float halfWidth = d * Mathf.Tan(15f * Mathf.Deg2Rad) * Aspect;
            float near, far;
            CameraRigMath.GroundExtents(66f, 30f, d, out near, out far);

            Vector2 c = CameraRigMath.ClampFocus(new Vector2(7f, 0f), Map, near, far, halfWidth, 0f);
            Assert.AreEqual(0f, c.x, 1e-3f);
        }

        [Test]
        public void Yakin_HaritaCokDar_YatayKaydirilabilir()
        {
            float d = CameraRigMath.DistanceForWidth(9.5f, 30f, Aspect);
            float halfWidth = d * Mathf.Tan(15f * Mathf.Deg2Rad) * Aspect;
            float near, far;
            CameraRigMath.GroundExtents(52f, 30f, d, out near, out far);

            Vector2 right = CameraRigMath.ClampFocus(new Vector2(99f, 0f), Map, near, far, halfWidth, 0f);
            // En sag odak: harita kenari - yari genislik (2 hucre tasma yok).
            Assert.AreEqual(9f - halfWidth, right.x, 1e-3f);
            Assert.Greater(right.x, 0f);
        }

        [Test]
        public void YawSiniri_Yirmi()
        {
            Assert.AreEqual(20f, CameraRigMath.ClampYaw(45f, CameraTiers.MaxYaw), 1e-4f);
            Assert.AreEqual(-20f, CameraRigMath.ClampYaw(-45f, CameraTiers.MaxYaw), 1e-4f);
            Assert.AreEqual(5f, CameraRigMath.ClampYaw(5f, CameraTiers.MaxYaw), 1e-4f);
        }

        [Test]
        public void AltHudPayi_UsAltKenardanYukari_Durur()
        {
            // HUD payi: harita altindan 1,5 hucre fazla gorunebilir.
            float d = CameraRigMath.DistanceForWidth(13f, 30f, Aspect);
            float halfWidth = d * Mathf.Tan(15f * Mathf.Deg2Rad) * Aspect;
            float near, far;
            CameraRigMath.GroundExtents(58f, 30f, d, out near, out far);

            var padded = new Rect(Map.xMin, Map.yMin - 1.5f, Map.width, Map.height + 1.5f);
            Vector2 withHud = CameraRigMath.ClampFocus(new Vector2(0f, -99f), padded, near, far, halfWidth, 0f);
            Vector2 without = CameraRigMath.ClampFocus(new Vector2(0f, -99f), Map, near, far, halfWidth, 0f);

            Assert.AreEqual(without.y - 1.5f, withHud.y, 1e-3f);
        }
    }
}

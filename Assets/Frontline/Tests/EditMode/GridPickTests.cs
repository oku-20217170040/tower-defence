using NUnit.Framework;
using UnityEngine;
using Frontline.Core;
using Frontline.Runtime;

namespace Frontline.Tests
{
    /// <summary>
    /// Ekran -> hucre secimi (3D dunya spec'i, Asama 0). Kule kurma
    /// dokunusunun dogru hucreye gitmesi gorsel degil, hesap meselesidir
    /// ve kamera degisince sessizce bozulabilir. Bu yuzden GERCEK bir
    /// Camera nesnesiyle her hucre icin gidis-donus denenir:
    /// hucre merkezi -> WorldToScreenPoint -> GridPick -> ayni hucre.
    ///
    /// Harita sandbox olcusunde: 13x30, hucre 1 birim.
    /// </summary>
    public sealed class GridPickTests
    {
        private const int W = 13;
        private const int H = 30;

        private GameObject cameraGo;
        private Camera camera;
        private RenderTexture target;
        private BattleGrid grid;
        private GridSpace space;

        [SetUp]
        public void SetUp()
        {
            grid = new BattleGrid(W, H);
            space = new GridSpace(grid, 1f);

            // Hedef doku: EditMode'da ekran boyutu belirsiz; 9:16 sabitlenir.
            target = new RenderTexture(1080, 1920, 16);
            cameraGo = new GameObject("GridPickTestCamera");
            camera = cameraGo.AddComponent<Camera>();
            camera.targetTexture = target;
            camera.enabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(cameraGo);
            target.Release();
            Object.DestroyImmediate(target);
        }

        private void SetupOrthographic()
        {
            camera.orthographic = true;
            camera.orthographicSize = space.RequiredOrthographicSize(camera.aspect) + 0.5f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 100f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
        }

        /// <summary>
        /// Spec bolum 2 kamerasi: odak orijinde, egim 62 derece, FOV 35,
        /// haritanin tamami gorunecek kadar uzak. Yaw verilebilir.
        /// </summary>
        private void SetupPerspective(float pitchDeg, float yawDeg, float distance)
        {
            camera.orthographic = false;
            camera.fieldOfView = 35f;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 200f;

            float e = pitchDeg * Mathf.Deg2Rad;
            Vector3 forward = Quaternion.Euler(0f, 0f, yawDeg) *
                              new Vector3(0f, Mathf.Cos(e), Mathf.Sin(e));
            camera.transform.SetPositionAndRotation(-forward * distance,
                                                    Quaternion.LookRotation(forward, Vector3.back));
        }

        private void AssertEveryCellRoundTrips()
        {
            for (int i = 0; i < grid.CellCount; i++)
            {
                Vector2 center = space.CellToWorld(i);
                Vector3 screen = camera.WorldToScreenPoint(new Vector3(center.x, center.y, 0f));

                int picked;
                Assert.IsTrue(GridPick.ScreenToCell(camera, screen, space, null, out picked),
                              "Hucre " + i + " secilemedi.");
                Assert.AreEqual(i, picked, "Hucre " + i + " yanlis hucreye gitti.");
            }
        }

        /// <summary>Dort kose hucrenin dis koselerine 0,05 hucre iceriden dokunus.</summary>
        private void AssertCornersRoundTrip()
        {
            const float inset = 0.05f;
            Vector2 o = space.Origin;
            var corners = new[]
            {
                (cell: grid.Index(0, 0),         p: new Vector2(o.x + inset,     o.y + inset)),
                (cell: grid.Index(W - 1, 0),     p: new Vector2(o.x + W - inset, o.y + inset)),
                (cell: grid.Index(0, H - 1),     p: new Vector2(o.x + inset,     o.y + H - inset)),
                (cell: grid.Index(W - 1, H - 1), p: new Vector2(o.x + W - inset, o.y + H - inset)),
            };

            foreach (var c in corners)
            {
                Vector3 screen = camera.WorldToScreenPoint(new Vector3(c.p.x, c.p.y, 0f));
                int picked;
                Assert.IsTrue(GridPick.ScreenToCell(camera, screen, space, TerrainHeightField.Flat, out picked));
                Assert.AreEqual(c.cell, picked, "Kose " + c.p + " yanlis hucreye gitti.");
            }
        }

        [Test]
        public void Ortografik_HerHucre_GidisDonus()
        {
            SetupOrthographic();
            AssertEveryCellRoundTrips();
        }

        [Test]
        public void Ortografik_KoseHucreler_DisKoseden()
        {
            SetupOrthographic();
            AssertCornersRoundTrip();
        }

        [Test]
        public void Ortografik_ScreenToWorldPoint_IleAyni()
        {
            // Eski yol (ScreenToWorldPoint) ile yeni yol ortografikte ayni
            // noktayi vermeli: Asama 0 davranis degistirmez.
            SetupOrthographic();
            var screen = new Vector3(123f, 1456f, 0f);

            Vector3 old = camera.ScreenToWorldPoint(screen);
            Vector2 now;
            Assert.IsTrue(GridPick.ScreenToGround(camera, screen, null, out now));

            Assert.AreEqual(old.x, now.x, 1e-3f);
            Assert.AreEqual(old.y, now.y, 1e-3f);
        }

        [Test]
        public void Perspektif_HerHucre_GidisDonus()
        {
            SetupPerspective(62f, 0f, 45f);
            AssertEveryCellRoundTrips();
        }

        [Test]
        public void Perspektif_YawIle_KoseHucreler()
        {
            SetupPerspective(55f, 30f, 45f);
            AssertCornersRoundTrip();
            SetupPerspective(55f, -30f, 45f);
            AssertCornersRoundTrip();
        }

        [Test]
        public void IzgaraDisi_FalseDoner()
        {
            SetupOrthographic();
            Vector3 screen = camera.WorldToScreenPoint(new Vector3(space.Origin.x - 0.5f, 0f, 0f));

            int picked;
            Assert.IsFalse(GridPick.ScreenToCell(camera, screen, space, null, out picked));
        }

        [Test]
        public void YukseklikDuzlemi_IsiniDogruYerdeKeser()
        {
            // 45 derece inen isin: z = -1 (h = 1) duzlemine z = 0'dan bir
            // birim once degmeli.
            var ray = new Ray(new Vector3(0f, 0f, -5f), new Vector3(0f, 1f, 1f).normalized);

            Vector2 ground, raised;
            Assert.IsTrue(GridPick.IntersectHeight(ray, 0f, out ground));
            Assert.IsTrue(GridPick.IntersectHeight(ray, 1f, out raised));

            Assert.AreEqual(5f, ground.y, 1e-4f);
            Assert.AreEqual(4f, raised.y, 1e-4f);
        }

        [Test]
        public void IkiGecis_YuksekZemindeDuzeltir()
        {
            // Her yerde h = 1: ilk gecis z = 0'a, ikinci gecis z = -1'e oturur.
            var heights = new TerrainHeightField((x, y) => 1f);
            var ray = new Ray(new Vector3(0f, 0f, -5f), new Vector3(0f, 1f, 1f).normalized);

            Vector2 p;
            Assert.IsTrue(GridPick.RayToGround(ray, heights, out p));
            Assert.AreEqual(4f, p.y, 1e-4f);
        }

        [Test]
        public void ParalelVeyaGeriyeBakanIsin_FalseDoner()
        {
            Vector2 p;
            Assert.IsFalse(GridPick.IntersectHeight(new Ray(new Vector3(0f, 0f, -5f), Vector3.up), 0f, out p));
            Assert.IsFalse(GridPick.IntersectHeight(new Ray(new Vector3(0f, 0f, -5f), Vector3.back), 0f, out p));
        }

        [Test]
        public void DuzAlan_HerYerdeSifir()
        {
            Assert.IsTrue(TerrainHeightField.Flat.IsFlat);
            Assert.AreEqual(0f, TerrainHeightField.Flat.HeightAt(3.7f, -12f));
        }
    }
}

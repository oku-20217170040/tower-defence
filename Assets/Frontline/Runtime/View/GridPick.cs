using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Ekran noktasindan zemin noktasina / hucreye donusum. Fizik collider'i
    /// KULLANMAZ (3D dunya spec'i, bolum 2 "Kule yerlestirme raycast'i").
    ///
    /// Neden ScreenToWorldPoint degil: o yalnizca ortografik kamerada zemini
    /// verir. Perspektif kamerada ekran noktasi bir ISINDIR; isin zeminle
    /// kesistirilmelidir. Bu sinif iki kamerada da ayni sonucu verir, yani
    /// kamera degisiminden bagimsiz olarak tek basina dogrulanabilir.
    ///
    /// Iki gecis:
    ///   1. Isin z = 0 duzlemiyle kesisir -> (x, y).
    ///   2. O noktanin yuksekligi h ile z = -h duzlemiyle yeniden kesisir.
    /// Oynanabilir hucreler neredeyse duz oldugu icin ikinci gecis yeter.
    ///
    /// Saf statik fonksiyonlar: gercek Camera nesnesiyle EditMode'da test
    /// edilir (GridPickTests).
    /// </summary>
    public static class GridPick
    {
        private const float ParallelEpsilon = 1e-6f;

        /// <summary>
        /// Isini z = -height duzlemiyle kesistirir. Isin duzleme paralelse
        /// ya da duzlem isinin arkasindaysa false doner.
        /// </summary>
        public static bool IntersectHeight(Ray ray, float height, out Vector2 point)
        {
            float planeZ = -height;
            Vector3 d = ray.direction;

            if (Mathf.Abs(d.z) < ParallelEpsilon)
            {
                point = default;
                return false;
            }

            float t = (planeZ - ray.origin.z) / d.z;
            if (t < 0f)
            {
                point = default;
                return false;
            }

            Vector3 hit = ray.origin + d * t;
            point = new Vector2(hit.x, hit.y);
            return true;
        }

        /// <summary>
        /// Isinin araziye degdigi noktanin XY'si (iki gecis). heights null
        /// ise duz zemin (h = 0) varsayilir.
        /// </summary>
        public static bool RayToGround(Ray ray, TerrainHeightField heights, out Vector2 point)
        {
            if (!IntersectHeight(ray, 0f, out point)) return false;

            if (heights == null || heights.IsFlat) return true;

            float h = heights.HeightAt(point.x, point.y);
            if (Mathf.Abs(h) < 1e-5f) return true;

            Vector2 refined;
            if (IntersectHeight(ray, h, out refined)) point = refined;
            return true;
        }

        /// <summary>Ekran noktasinin altindaki zemin noktasi (dunya XY).</summary>
        public static bool ScreenToGround(Camera camera, Vector3 screen,
                                          TerrainHeightField heights, out Vector2 point)
        {
            if (camera == null)
            {
                point = default;
                return false;
            }

            screen.z = 0f;
            return RayToGround(camera.ScreenPointToRay(screen), heights, out point);
        }

        /// <summary>
        /// Ekranda ustune dokunulan AYAKTA ortu (ev, agac, kaya). Kamera egik
        /// oldugu icin bir evin catisina dokunan isin, zemine evin ARKASINDAKI
        /// hucrede deger; kule oraya kurulunca evin ustunde duruyor gibi olurdu.
        /// </summary>
        public static bool ScreenToScenery(Camera camera, Vector3 screen, Battlefield world, out int cell)
        {
            cell = -1;
            if (camera == null || world == null || world.Scenery == null) return false;
            screen.z = 0f;
            Ray ray = camera.ScreenPointToRay(screen);
            for (int i = 6; i >= 0; i--)
            {
                float h = i * 0.12f;
                Vector2 p;
                int c;
                if (!IntersectHeight(ray, h, out p) || !world.Space.WorldToCell(p, out c)) continue;
                if (!world.Scenery.IsStanding(c)) continue;
                float top = world.Scenery.KindAt(c) == Frontline.Core.SceneryKind.Rock ? 0.3f : 0.75f;
                Vector2 off = (p - world.Space.CellToWorld(c)) / world.Space.CellSize;
                if (h > top || (i > 0 && off.sqrMagnitude > 0.2f)) continue;   // hucre kosesi bosluktur
                cell = c;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Ekran noktasinin altindaki hucre. Zemine degmiyorsa ya da nokta
        /// izgara disindaysa false doner.
        /// </summary>
        public static bool ScreenToCell(Camera camera, Vector3 screen, GridSpace space,
                                        TerrainHeightField heights, out int cell)
        {
            Vector2 ground;
            if (space == null || !ScreenToGround(camera, screen, heights, out ground))
            {
                cell = -1;
                return false;
            }

            return space.WorldToCell(ground, out cell);
        }
    }
}

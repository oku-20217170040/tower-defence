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

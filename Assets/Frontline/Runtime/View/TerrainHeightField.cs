using System;

namespace Frontline.Runtime
{
    /// <summary>
    /// Arazinin yukseklik alani: dunya (x, y) -> yukseklik h (birim).
    ///
    /// Koordinat kurali (3D dunya spec'i, 9 Aralik 2026, bolum 1): zemin
    /// dunya XY duzlemidir, "yukari" (gokyuzu) -Z'dir. Yuksekligi h olan
    /// bir noktanin dunya z'si -h'dir. Oyun mantigi z = 0'da kalir;
    /// yukseklik yalnizca gorunumu ve dokunma secimini (GridPick) etkiler.
    ///
    /// ASAMA 0: alan DUZDUR (her yerde h = 0). Asama 3 (TerrainView)
    /// koridor cukuru, Blocked tepecikleri ve etek daglarini buraya
    /// ekleyecek; GridPick ve cagiranlar o zaman degismeden dogru calisir.
    ///
    /// Saf C# (System.Math): EditMode testinde sahnesiz kullanilabilir.
    /// </summary>
    public sealed class TerrainHeightField
    {
        /// <summary>Her yerde h = 0 olan paylasilan duz alan.</summary>
        public static readonly TerrainHeightField Flat = new TerrainHeightField(null);

        private readonly Func<float, float, float> sampler;

        /// <param name="sampler">(x, y) -> h. null ise alan duzdur.</param>
        public TerrainHeightField(Func<float, float, float> sampler)
        {
            this.sampler = sampler;
        }

        /// <summary>Bu alan her yerde h = 0 mi.</summary>
        public bool IsFlat => sampler == null;

        /// <summary>Dunya (x, y) noktasindaki yukseklik (gokyuzune dogru pozitif).</summary>
        public float HeightAt(float x, float y)
        {
            return sampler == null ? 0f : sampler(x, y);
        }
    }
}

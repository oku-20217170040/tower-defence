using System;
using Frontline.Core;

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
    /// Iki bicim:
    ///   - <see cref="Flat"/> / sampler ile: Asama 0 uyumlulugu (testler).
    ///   - <see cref="Create"/>: izgara + seed'den prosedurel vadi (Asama 3).
    ///
    /// Vadi kurallari (spec bolum 3):
    ///   Koridor        -0,08 (hafif cukur), kenarinda -0,04 sev
    ///   Serit / ortu   0,00 duz;  ortu yikilinca hucre degismez
    ///   Us cevresi     0,00 duz
    ///   Blocked        tepecik (0,4-1,6), YALNIZCA kendi hucresinin ortasinda
    ///   Izgara disi    yan 6 / kuzey-guney 8 hucre etek; 2 -> 5 birim dag duvari
    ///   Su             dere + gol, YALNIZCA oynanabilir hucreden >= 1,2 hucre uzakta
    ///
    /// Saf C# (System.Math): EditMode testinde sahnesiz kullanilabilir.
    /// Heights arayuzu (HeightAt) Asama 0'dakiyle aynidir.
    /// </summary>
    public sealed class TerrainHeightField
    {
        /// <summary>Her yerde h = 0 olan paylasilan duz alan.</summary>
        public static readonly TerrainHeightField Flat = new TerrainHeightField((Func<float, float, float>)null);

        /// <summary>Koridor zemininin cukuru.</summary>
        public const float CorridorDepth = 0.08f;

        /// <summary>Su yuzeyinin yuksekligi (h). Bunun altindaki arazi sular altindadir.</summary>
        public const float WaterLevel = -0.22f;

        /// <summary>Izgara disi etek: yanlarda hucre sayisi.</summary>
        public const int SkirtSide = 6;

        /// <summary>Izgara disi etek: kuzey ve guneyde hucre sayisi.</summary>
        public const int SkirtEnd = 8;

        /// <summary>Kafes adimi (hucre cinsinden): hucre basina 2x2 kare.</summary>
        public const float LatticeCells = 0.5f;

        /// <summary>Oynanabilir hucreye su en fazla bu kadar yaklasabilir (hucre).</summary>
        private const float WaterBuffer = 1.2f;

        private readonly Func<float, float, float> sampler;

        /// <param name="sampler">(x, y) -> h. null ise alan duzdur.</param>
        public TerrainHeightField(Func<float, float, float> sampler)
        {
            this.sampler = sampler;
        }

        private TerrainHeightField(TerrainLattice lattice) : this((Func<float, float, float>)lattice.Sample)
        {
            Lattice = lattice;
        }

        private TerrainHeightField(TerrainLattice lattice, Func<float, float, float> withDecks) : this(withDecks)
        {
            Lattice = lattice;
        }

        /// <summary>Kopru guvertesinin yuksekligi: altinda su var, birlik ustunde yurur.</summary>
        public const float DeckHeight = 0.05f;

        /// <summary>Harita ici nehir / gol yatagi.</summary>
        public const float RiverBed = -0.55f;

        /// <summary>Bu alan her yerde h = 0 mi.</summary>
        public bool IsFlat => sampler == null;

        /// <summary>Prosedurel alanin kafesi (mesh uretimi icin). Duz alanda null.</summary>
        public TerrainLattice Lattice { get; }

        /// <summary>Dunya (x, y) noktasindaki yukseklik (gokyuzune dogru pozitif).</summary>
        public float HeightAt(float x, float y)
        {
            return sampler == null ? 0f : sampler(x, y);
        }

        /// <summary>Bu nokta su altinda mi (arazi su seviyesinin altinda).</summary>
        public bool IsWater(float x, float y)
        {
            return HeightAt(x, y) < WaterLevel;
        }

        // ------------------------------------------------------------------
        // Uretim
        // ------------------------------------------------------------------

        /// <summary>
        /// Izgara ve seed'den vadiyi uretir. Ayni (izgara, seed) her zaman
        /// ayni araziyi verir.
        /// </summary>
        /// <param name="isReserved">Us cevresi (kule kurulamaz, duz) hucre testi; null olabilir.</param>
        public static TerrainHeightField Create(BattleGrid grid, GridSpace space, int seed,
                                                Func<int, bool> isReserved = null)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (space == null) throw new ArgumentNullException(nameof(space));

            int w = grid.Width, h = grid.Height;
            float cs = space.CellSize;
            int perCell = (int)Math.Round(1f / LatticeCells);          // 2
            int sideN = SkirtSide * perCell;
            int endN = SkirtEnd * perCell;
            int cols = w * perCell + 1 + 2 * sideN;
            int rows = h * perCell + 1 + 2 * endN;

            // Hucre siniflari
            var playable = new bool[grid.CellCount];
            var corridor = new bool[grid.CellCount];
            var reserved = new bool[grid.CellCount];
            var water = new bool[grid.CellCount];
            bool planned = GridWays.IsPlanned(grid), anyWater = false;
            int playableCount = 0;
            for (int c = 0; c < grid.CellCount; c++)
            {
                CellKind kind = grid.Get(c);
                reserved[c] = isReserved != null && isReserved(c);
                // Planli haritada en alt satir koyun tarlalaridir: tepe degil, duz.
                bool wet = kind == CellKind.Water || grid.IsBridge(c);
                water[c] = wet;
                anyWater |= wet;
                playable[c] = kind != CellKind.Blocked || reserved[c] || (planned && grid.Y(c) < 2);
                corridor[c] = kind == CellKind.Corridor && !reserved[c];
                if (playable[c]) playableCount++;
            }

            var px = new int[playableCount];
            var py = new int[playableCount];
            for (int c = 0, k = 0; c < grid.CellCount; c++)
            {
                if (!playable[c]) continue;
                px[k] = grid.X(c);
                py[k] = grid.Y(c);
                k++;
            }

            // Dere / gol yerlesimi (seed'e bagli, deterministik)
            int side = Noise.Hash01(1, 7, seed) < 0.5f ? -1 : 1;
            float phase1 = Noise.Hash01(2, 3, seed) * 6.283f;
            float phase2 = Noise.Hash01(5, 11, seed) * 6.283f;
            float streamBase = side > 0 ? w + 3.4f : -3.4f;                  // hucre uzayi x
            var pondX = new float[2];
            var pondY = new float[2];
            var pondR = new float[2];
            for (int p = 0; p < 2; p++)
            {
                float r1 = Noise.Hash01(10 + p, 1, seed);
                float r2 = Noise.Hash01(10 + p, 2, seed);
                float r3 = Noise.Hash01(10 + p, 3, seed);
                // Karsi yan etek; kuzey/guney ucta da olabilir.
                pondX[p] = side > 0 ? -(2.6f + r1 * 1.8f) : w + 2.6f + r1 * 1.8f;
                pondY[p] = (0.12f + 0.76f * r2) * h;
                pondR[p] = 1.3f + r3 * 0.9f;
            }

            var heights = new float[cols * rows];
            var kinds = new TerrainLattice.NodeKind[cols * rows];

            for (int j = 0; j < rows; j++)
            {
                float vy = (j - endN) / (float)perCell;                       // hucre uzayi y
                for (int i = 0; i < cols; i++)
                {
                    float ux = (i - sideN) / (float)perCell;                  // hucre uzayi x

                    // Bu dugume degen hucreler
                    int corr = 0, other = 0, res = 0;
                    TouchCells(grid, ux, vy, playable, corridor, reserved, ref corr, ref other, ref res);

                    int idx = j * cols + i;
                    int wet = 0, dry = 0;
                    if (anyWater) TouchWater(grid, ux, vy, water, ref wet, ref dry);
                    bool outside = ux < -1e-4f || vy < -1e-4f || ux > w + 1e-4f || vy > h + 1e-4f;
                    float lake = anyWater && !outside ? WetShare(grid, ux, vy, water) : 0f;
                    if (lake > 0.02f || (wet > 0 && dry == 0))
                    {
                        // Kiyi cevredeki su PAYINDAN cikar: kose yuvarlanir, kare havuz olmaz.
                        kinds[idx] = dry == 0 ? TerrainLattice.NodeKind.Wild : TerrainLattice.NodeKind.Strip;
                        float wob = 0.05f * (float)(Math.Sin(ux * 2.3f + phase1) + Math.Sin(vy * 2.1f + ux * 0.9f + phase2));
                        float low = outside ? RiverBed : RiverBed * Noise.Smooth(0.27f, 0.74f, lake + wob);
                        heights[idx] = wet == 0 ? Math.Max(low, -0.14f) : low;
                    }
                    else if (res > 0 && corr == 0)
                    {
                        kinds[idx] = TerrainLattice.NodeKind.Reserved;
                        heights[idx] = 0f;
                    }
                    else if (corr > 0 && other == 0 && res == 0)
                    {
                        kinds[idx] = TerrainLattice.NodeKind.Corridor;
                        heights[idx] = -CorridorDepth;
                    }
                    else if (corr > 0)
                    {
                        kinds[idx] = TerrainLattice.NodeKind.PathEdge;
                        heights[idx] = -CorridorDepth * 0.5f;
                    }
                    else if (other > 0)
                    {
                        kinds[idx] = TerrainLattice.NodeKind.Strip;
                        heights[idx] = 0f;
                    }
                    else
                    {
                        kinds[idx] = TerrainLattice.NodeKind.Wild;
                        heights[idx] = WildHeight(ux, vy, w, h, px, py, seed, side, streamBase,
                                                  phase1, phase2, pondX, pondY, pondR);
                        // Nehir haritanin disina da akar: iki yakasi alcak vadi.
                        if (anyWater && outside) heights[idx] = Math.Min(heights[idx], RiverSide(grid, ux, vy, water));
                        // Koyun guneyi: tarlalar duz devam eder.
                        if (planned && vy < 0f) heights[idx] = heights[idx] * Noise.Smooth(1.5f, 7f, Math.Max(-vy, Math.Max(-ux, ux - w)));
                    }
                }
            }

            var lattice = new TerrainLattice(
                space.Origin.x - SkirtSide * cs,
                space.Origin.y - SkirtEnd * cs,
                LatticeCells * cs, cols, rows, heights, kinds);
            if (!anyWater) return new TerrainHeightField(lattice);
            return new TerrainHeightField(lattice, (x, y) =>
            {
                int cell;
                return space.WorldToCell(new UnityEngine.Vector2(x, y), out cell) && grid.IsBridge(cell)
                    ? DeckHeight : lattice.Sample(x, y);
            });
        }

        /// <summary>Dugume degen hucrelerin sulu / kuru sayisi; harita disinda kenar hucresi uzar.</summary>
        private static void TouchWater(BattleGrid grid, float ux, float vy, bool[] water, ref int wet, ref int dry)
        {
            for (int k = 0; k < 4; k++)
            {
                int x = (int)Math.Floor(ux + ((k & 1) == 0 ? -0.01f : 0.01f));
                int y = (int)Math.Floor(vy + (k < 2 ? -0.01f : 0.01f));
                x = x < 0 ? 0 : x >= grid.Width ? grid.Width - 1 : x;
                y = y < 0 ? 0 : y >= grid.Height ? grid.Height - 1 : y;
                if (water[grid.Index(x, y)]) wet++; else dry++;
            }
        }

        /// <summary>1,25 hucre yaricaptaki suyun payi (0-1).</summary>
        private static float WetShare(BattleGrid grid, float ux, float vy, bool[] water)
        {
            int n = 0, all = 0;
            for (int ring = 1; ring <= 2; ring++)
                for (int k = 0; k < 12; k++)
                {
                    double a = k * Math.PI / 6 + ring * 0.26;
                    int x = (int)Math.Floor(ux + Math.Cos(a) * 0.625 * ring), y = (int)Math.Floor(vy + Math.Sin(a) * 0.625 * ring);
                    x = x < 0 ? 0 : x >= grid.Width ? grid.Width - 1 : x;
                    y = y < 0 ? 0 : y >= grid.Height ? grid.Height - 1 : y;
                    all++;
                    if (water[grid.Index(x, y)]) n++;
                }
            return (float)n / all;
        }

        private static float RiverSide(BattleGrid grid, float ux, float vy, bool[] water)
        {
            float best = 9f;
            int cx = Math.Min(grid.Width - 1, Math.Max(0, (int)Math.Floor(ux)));
            int cy = Math.Min(grid.Height - 1, Math.Max(0, (int)Math.Floor(vy)));
            bool side = ux < 0f || ux > grid.Width;
            for (int k = 0; k < (side ? grid.Height : grid.Width); k++)
            {
                if (!water[side ? grid.Index(cx, k) : grid.Index(k, cy)]) continue;
                float p = side ? vy : ux;
                best = Math.Min(best, Math.Max(0f, Math.Max(k - p, p - k - 1)));
            }
            return best >= 9f ? 99f : -0.06f + 0.55f * best;
        }

        private static void TouchCells(BattleGrid grid, float ux, float vy,
                                       bool[] playable, bool[] corridor, bool[] reserved,
                                       ref int corr, ref int other, ref int res)
        {
            int x0 = (int)Math.Floor(ux), y0 = (int)Math.Floor(vy);
            bool xOnEdge = Math.Abs(ux - x0) < 1e-4f;
            bool yOnEdge = Math.Abs(vy - y0) < 1e-4f;
            int xa = xOnEdge ? x0 - 1 : x0, xb = x0;
            int ya = yOnEdge ? y0 - 1 : y0, yb = y0;

            for (int y = ya; y <= yb; y++)
            {
                for (int x = xa; x <= xb; x++)
                {
                    if (!grid.InBounds(x, y)) continue;
                    int c = grid.Index(x, y);
                    if (!playable[c]) continue;
                    if (reserved[c]) res++;
                    else if (corridor[c]) corr++;
                    else other++;
                }
            }
        }

        private static float WildHeight(float ux, float vy, int w, int h, int[] px, int[] py,
                                        int seed, int side, float streamBase,
                                        float phase1, float phase2,
                                        float[] pondX, float[] pondY, float[] pondR)
        {
            // En yakin oynanabilir hucreye uzaklik (hucre).
            float dist = float.MaxValue;
            for (int k = 0; k < px.Length; k++)
            {
                float dx = Math.Max(Math.Max(px[k] - ux, ux - (px[k] + 1)), 0f);
                float dy = Math.Max(Math.Max(py[k] - vy, vy - (py[k] + 1)), 0f);
                float d2 = dx * dx + dy * dy;
                if (d2 < dist) dist = d2;
            }
            dist = (float)Math.Sqrt(dist);

            float ramp = Noise.Smooth(0f, 0.6f, dist);

            // Tepecik yuksekligi 0,4-1,6
            float n = 0.65f * Noise.Value(ux * 0.45f, vy * 0.45f, seed)
                    + 0.35f * Noise.Value(ux * 1.1f, vy * 1.1f, seed + 17);
            float amp = 0.4f + 1.2f * n;

            // Izgara disinda yukselen dag duvari (2 -> 5 birim)
            float ox = Math.Max(Math.Max(-ux, ux - w), 0f);
            float oy = Math.Max(Math.Max(-vy, vy - h), 0f);
            float o = Math.Min(1f, Math.Max(ox / SkirtSide, oy / SkirtEnd));
            // Kamera guneyde: guney duvari alcak kalir (4,2 -> 1,6), yoksa
            // ekranin altini kapatir ve zirve karlari beyaz pus gibi gorunur.
            float wallHeight = 1.6f + 2.6f * Noise.Smooth(-6f, 3f, vy);
            float wall = wallHeight * Noise.Smooth(0.1f, 1f, o);

            float height = (amp + wall) * ramp;

            // Dere yatagi: x'i y ile kivrilan bir serit. Cevresindeki arazi
            // alcalir ki dere kanyona degil vadiye benzesin.
            float cx = streamBase + side * (float)(Math.Sin(vy * 0.21 + phase1) * 0.9
                                                 + Math.Sin(vy * 0.53 + phase2) * 0.35);
            float ds = Math.Abs(ux - cx);
            float valley = 1f - Noise.Smooth(0.5f, 3.5f, ds);
            float carve = 1f - Noise.Smooth(0.5f, 1.5f, ds);

            for (int p = 0; p < pondX.Length; p++)
            {
                float ddx = ux - pondX[p], ddy = vy - pondY[p];
                float dp = (float)Math.Sqrt(ddx * ddx + ddy * ddy);
                float r = pondR[p];
                valley = Math.Max(valley, 1f - Noise.Smooth(0.6f * r, r + 1.4f, dp));
                carve = Math.Max(carve, 1f - Noise.Smooth(0.45f * r, r, dp));
            }

            height *= 1f - 0.85f * valley;

            // Su: oynanabilir hucreden WaterBuffer uzakta baslar.
            float buffer = Noise.Smooth(WaterBuffer, WaterBuffer + 1f, dist);
            float bed = -0.55f;
            float k2 = carve * buffer;
            return height + (bed - height) * k2;
        }

        // ------------------------------------------------------------------
        // Gurultu (deterministik, sistem rastgelesinden bagimsiz)
        // ------------------------------------------------------------------
        internal static class Noise
        {
            public static float Hash01(int ix, int iy, int seed)
            {
                unchecked
                {
                    uint hsh = (uint)(ix * 374761393 + iy * 668265263 + seed * 1442695041);
                    hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
                    hsh ^= hsh >> 16;
                    return (hsh & 0xFFFFFF) / (float)0x1000000;
                }
            }

            public static float Smooth(float a, float b, float x)
            {
                float t = (x - a) / (b - a);
                t = t < 0f ? 0f : (t > 1f ? 1f : t);
                return t * t * (3f - 2f * t);
            }

            /// <summary>[0,1] deger gurultusu (bilinear + quintic).</summary>
            public static float Value(float x, float y, int seed)
            {
                int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
                float fx = x - ix, fy = y - iy;
                float sx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
                float sy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
                float a = Hash01(ix, iy, seed), b = Hash01(ix + 1, iy, seed);
                float c = Hash01(ix, iy + 1, seed), d = Hash01(ix + 1, iy + 1, seed);
                float top = a + (b - a) * sx;
                float bottom = c + (d - c) * sx;
                return top + (bottom - top) * sy;
            }
        }
    }

    /// <summary>
    /// Yukseklik alaninin duzenli kafesi: dugum (i, j) dunya (OriginX + i*Step,
    /// OriginY + j*Step) noktasindadir. HeightAt bilinear ornekler; mesh
    /// uretimi dugumleri dogrudan okur.
    /// </summary>
    public sealed class TerrainLattice
    {
        /// <summary>Dugumun hangi tur zemine ait oldugu (renklendirme icin).</summary>
        public enum NodeKind : byte
        {
            Wild = 0,       // oynanamaz arazi (tepe, etek, su yatagi)
            Corridor = 1,   // yalniz koridor hucrelerine degiyor
            PathEdge = 2,   // koridor ile baska hucre arasinda
            Strip = 3,      // kurulum seridi / ortu
            Reserved = 4    // us cevresi
        }

        public float OriginX { get; }
        public float OriginY { get; }
        public float Step { get; }
        public int Cols { get; }
        public int Rows { get; }
        public float[] Heights { get; }
        public NodeKind[] Kinds { get; }

        public TerrainLattice(float originX, float originY, float step, int cols, int rows,
                              float[] heights, NodeKind[] kinds)
        {
            OriginX = originX;
            OriginY = originY;
            Step = step;
            Cols = cols;
            Rows = rows;
            Heights = heights;
            Kinds = kinds;
        }

        public float NodeX(int i) => OriginX + i * Step;
        public float NodeY(int j) => OriginY + j * Step;
        public float Node(int i, int j) => Heights[j * Cols + i];

        /// <summary>Bilinear yukseklik; kafes disinda kenar degerine sikisir.</summary>
        public float Sample(float x, float y)
        {
            float fx = (x - OriginX) / Step;
            float fy = (y - OriginY) / Step;
            fx = fx < 0f ? 0f : (fx > Cols - 1 ? Cols - 1 : fx);
            fy = fy < 0f ? 0f : (fy > Rows - 1 ? Rows - 1 : fy);

            int i = (int)fx, j = (int)fy;
            if (i >= Cols - 1) i = Cols - 2;
            if (j >= Rows - 1) j = Rows - 2;
            float tx = fx - i, ty = fy - j;

            float a = Heights[j * Cols + i];
            float b = Heights[j * Cols + i + 1];
            float c = Heights[(j + 1) * Cols + i];
            float d = Heights[(j + 1) * Cols + i + 1];
            float bottom = a + (b - a) * tx;
            float top = c + (d - c) * tx;
            return bottom + (top - bottom) * ty;
        }
    }
}

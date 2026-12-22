using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Patikanin yumusak kenar maskesi: koridor hucreleri bulanik + esiklenir
    /// (koseler yuvarlanir), sonra kenara isaretli uzaklik yazilir. Arazi
    /// shader'i bundan kenar, toprak, teker izi ve orta ot seridini boyar.
    /// R = 0,5 + uzaklik/4 (hucre; pozitif = yolun ici). Yalniz gorunum.
    /// </summary>
    public static class PathMask
    {
        public const int PerCell = 8;
        public const int Margin = 4;          // hucre

        public static Texture2D Build(BattleGrid grid, GridSpace space, out Vector4 rect)
        {
            int w = (grid.Width + 2 * Margin) * PerCell, h = (grid.Height + 2 * Margin) * PerCell;
            float[] d = Distance(grid, w, h);
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)Mathf.Clamp(Mathf.RoundToInt((0.5f + d[i] * 0.25f) * 255f), 0, 255);
                px[i] = new Color32(v, v, v, 255);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "FL_PathMask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float cs = space.CellSize;
            rect = new Vector4(space.Origin.x - Margin * cs, space.Origin.y - Margin * cs,
                               1f / ((grid.Width + 2 * Margin) * cs), 1f / ((grid.Height + 2 * Margin) * cs));
            return tex;
        }

        /// <summary>Kenara isaretli uzaklik (hucre), piksel basina.</summary>
        public static float[] Distance(BattleGrid grid, int w, int h)
        {
            var a = new float[w * h];
            bool planned = GridWays.IsPlanned(grid);
            float hx = grid.Width * 0.5f + (planned ? 0f : 0.5f), hy = 0.5f + BaseGateGeometry.CenterUp;
            for (int y = 0; y < h; y++)
            {
                int cy = y / PerCell - Margin;
                // Yol haritanin kuzeyinden gelir: ust kenar patikalari disari uzar.
                int row = cy >= grid.Height - 1 ? grid.Height - 2 : cy;
                for (int x = 0; x < w; x++)
                {
                    int cx = x / PerCell - Margin;
                    bool walk = grid.InBounds(cx, row) && grid.IsWalkable(grid.Index(cx, row));
                    if (cy == grid.Height - 1 && grid.InBounds(cx, cy)) walk |= grid.IsWalkable(grid.Index(cx, cy));
                    if (planned)
                    {
                        // Yol yuvaya kadar uzar ve orada biter (yan girislerde de).
                        int gx = Mathf.Clamp(cx, 0, grid.Width - 1), gy = Mathf.Clamp(cy, 0, grid.Height - 1);
                        int gap = Mathf.Abs(cx - gx) + Mathf.Abs(cy - gy);
                        int cell = grid.Index(gx, gy);
                        walk = gap == 0 ? grid.IsWalkable(cell) && gy >= 2 : gap <= 1 && grid.GateAt(cell) > 0;
                        // Koy avlusu: toprak, duvarin ici; kapidan yola akar. Tabak degil, yolun genislemesi.
                        float ex = ((x + 0.5f) / PerCell - Margin - hx) / 1.52f, ey = ((y + 0.5f) / PerCell - Margin - hy) / 1.36f;
                        float bend = 1f + 0.10f * Mathf.Sin(ex * 7f + ey * 4f);
                        // Avludan iki yandaki tarlalara ince keci yolu.
                        bool lane = Mathf.Abs(ex) < 2.1f && Mathf.Abs(ey * 1.36f + 0.55f + 0.22f * Mathf.Sin(ex * 2.1f)) < 0.30f;
                        if (ex * ex + ey * ey < bend || lane) walk = true;
                        else if (gy < 3 && gap == 0 && Mathf.Abs(ex) > 0.62f) walk = false;
                    }
                    a[y * w + x] = walk ? 1f : 0f;
                }
            }
            var b = new float[w * h];
            for (int k = 0; k < 2; k++) { Blur(a, b, w, h, 1, 3); Blur(b, a, h, w, w, 3, true); }

            // Chamfer uzaklik: iceride ve disarida ayri.
            float[] inside = Chamfer(a, w, h, true), outside = Chamfer(a, w, h, false);
            for (int i = 0; i < a.Length; i++)
                a[i] = (a[i] >= 0.5f ? inside[i] - 0.5f : 0.5f - outside[i]) / PerCell;
            Blur(a, b, w, h, 1, 1);
            Blur(b, a, h, w, w, 1, true);
            return a;
        }

        private static void Blur(float[] src, float[] dst, int len, int lines, int step, int r, bool vertical = false)
        {
            float inv = 1f / (2 * r + 1);
            for (int l = 0; l < lines; l++)
            {
                int o = vertical ? l : l * len;
                for (int i = 0; i < len; i++)
                {
                    float s = 0f;
                    for (int k = -r; k <= r; k++)
                    {
                        int q = i + k < 0 ? 0 : (i + k >= len ? len - 1 : i + k);
                        s += src[o + q * step];
                    }
                    dst[o + i * step] = s * inv;
                }
            }
        }

        private static float[] Chamfer(float[] m, int w, int h, bool insideRegion)
        {
            var d = new float[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = (m[i] >= 0.5f) == insideRegion ? 1e6f : 0f;
            const float s = 1f, g = 1.4142f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float v = d[i];
                    if (x > 0) v = Mathf.Min(v, d[i - 1] + s);
                    if (y > 0) v = Mathf.Min(v, d[i - w] + s);
                    if (x > 0 && y > 0) v = Mathf.Min(v, d[i - w - 1] + g);
                    if (x < w - 1 && y > 0) v = Mathf.Min(v, d[i - w + 1] + g);
                    d[i] = v;
                }
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x;
                    float v = d[i];
                    if (x < w - 1) v = Mathf.Min(v, d[i + 1] + s);
                    if (y < h - 1) v = Mathf.Min(v, d[i + w] + s);
                    if (x < w - 1 && y < h - 1) v = Mathf.Min(v, d[i + w + 1] + g);
                    if (x > 0 && y < h - 1) v = Mathf.Min(v, d[i + w - 1] + g);
                    d[i] = v;
                }
            return d;
        }
    }
}

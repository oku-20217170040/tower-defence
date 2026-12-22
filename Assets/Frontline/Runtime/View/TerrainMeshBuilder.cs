using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Yukseklik kafesinden arazi ve su mesh'lerini uretir (saf hesap +
    /// UnityEngine.Mesh; sahne gerektirmez, EditMode'da test edilir).
    ///
    /// Koordinat: dunya z = -h. Yuz yonu: kamera -Z tarafindan baktigi icin
    /// on yuz SAAT YONUdur (x sag, y yukari bakarken). Normal gokyuzune (-Z)
    /// bakar: n = -(hx, hy, 1) / |.|.
    /// </summary>
    public static class TerrainMeshBuilder
    {
        /// <summary>Renk paleti (sRGB). Yaz vadisi; kar temasi ayri takim.</summary>
        public sealed class Palette
        {
            public Color Grass, GrassDark, GrassLight, Dirt, DirtDark, Stone, StoneLight, StoneDark, Snow;
            public Color Water, WaterDeep, Foam;

            public static Palette Summer()
            {
                return new Palette
                {
                    Grass = Hex(0x86ab52), GrassDark = Hex(0x739a48), GrassLight = Hex(0x9dbd62),
                    Dirt = Hex(0xc09a68), DirtDark = Hex(0x8a6a45),
                    Stone = Hex(0x8b929a), StoneLight = Hex(0xb7bdc3), StoneDark = Hex(0x666d76),
                    Snow = Hex(0xf1f5f9),
                    Water = Hex(0x63b4c4), WaterDeep = Hex(0x3b8ca6), Foam = Hex(0xd9f0ee)
                };
            }

            public static Palette Winter()
            {
                return new Palette
                {
                    Grass = Hex(0xdfe9f0), GrassDark = Hex(0xb9c9d6), GrassLight = Hex(0xf4f8fb),
                    Dirt = Hex(0x9a8d7c), DirtDark = Hex(0x6d6255),
                    Stone = Hex(0x7d8794), StoneLight = Hex(0xa9b4c0), StoneDark = Hex(0x586270),
                    Snow = Hex(0xf1f5f9),
                    Water = Hex(0x6fa6c4), WaterDeep = Hex(0x4a7fa0), Foam = Hex(0xe4eef2)
                };
            }

            public static Palette Autumn()
            {
                Palette p = Summer();
                p.Grass = Hex(0xa9a650); p.GrassDark = Hex(0x8a8a40); p.GrassLight = Hex(0xc6b75f);
                p.Dirt = Hex(0xb58a5a); p.DirtDark = Hex(0x79563a);
                p.Water = Hex(0x4a8a9c); p.WaterDeep = Hex(0x2f6376);
                return p;
            }

            /// <summary>Gece: renkler biraz soguk ve doygun; karanligi gunes isigi verir (WeatherView).</summary>
            public static Palette Night()
            {
                Palette p = Summer();
                p.Grass = Hex(0x6f9a63); p.GrassDark = Hex(0x5b8459); p.GrassLight = Hex(0x86b070);
                p.Water = Hex(0x5a96b0); p.WaterDeep = Hex(0x34688a); p.Foam = Hex(0xb4cfe0);
                return p;
            }

            public static Palette For(SceneryTheme theme)
            {
                return theme == SceneryTheme.Snow ? Winter() : theme == SceneryTheme.Autumn ? Autumn()
                     : theme == SceneryTheme.Night ? Night() : Summer();
            }

            private static Color Hex(int rgb)
            {
                return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
            }
        }

        /// <summary>Arazi ucgen sayisi (kafesin tum kareleri).</summary>
        public static int TerrainTriangleCount(TerrainLattice lattice)
        {
            return (lattice.Cols - 1) * (lattice.Rows - 1) * 2;
        }

        /// <summary>
        /// Arazi mesh'i: konum (x, y, -h), yumusak normal, palet renkli vertex color.
        /// </summary>
        public static Mesh BuildTerrain(TerrainLattice lat, Palette pal, int seed, bool linearColorSpace)
        {
            int cols = lat.Cols, rows = lat.Rows;
            var verts = new Vector3[cols * rows];
            var norms = new Vector3[cols * rows];
            var colors = new Color[cols * rows];

            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < cols; i++)
                {
                    int k = j * cols + i;
                    float x = lat.NodeX(i), y = lat.NodeY(j);
                    float h = lat.Node(i, j);

                    // Merkezi fark (kafes disinda kenara sikisir).
                    int i0 = i > 0 ? i - 1 : i, i1 = i < cols - 1 ? i + 1 : i;
                    int j0 = j > 0 ? j - 1 : j, j1 = j < rows - 1 ? j + 1 : j;
                    float hx = (lat.Node(i1, j) - lat.Node(i0, j)) / ((i1 - i0) * lat.Step);
                    float hy = (lat.Node(i, j1) - lat.Node(i, j0)) / ((j1 - j0) * lat.Step);

                    verts[k] = new Vector3(x, y, -h);
                    norms[k] = new Vector3(-hx, -hy, -1f).normalized;

                    float slope = Mathf.Sqrt(hx * hx + hy * hy);
                    Color c = NodeColor(lat.Kinds[k], h, slope, x, y, seed, pal);
                    colors[k] = linearColorSpace ? c.linear : c;
                }
            }

            var tris = new int[(cols - 1) * (rows - 1) * 6];
            int t = 0;
            for (int j = 0; j < rows - 1; j++)
            {
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = j * cols + i;          // sol-alt
                    int b = a + 1;                 // sag-alt
                    int c = a + cols;              // sol-ust
                    int d = c + 1;                 // sag-ust

                    // Saat yonu (x sag, y yukari): alt-sol -> ust-sol -> ust-sag.
                    // Kosegen dönüşümlü: tek yonlu cizgilenme olmasin.
                    if (((i + j) & 1) == 0)
                    {
                        tris[t++] = a; tris[t++] = c; tris[t++] = d;
                        tris[t++] = a; tris[t++] = d; tris[t++] = b;
                    }
                    else
                    {
                        tris[t++] = a; tris[t++] = c; tris[t++] = b;
                        tris[t++] = b; tris[t++] = c; tris[t++] = d;
                    }
                }
            }

            var mesh = new Mesh { name = "FL_Terrain" };
            mesh.indexFormat = verts.Length > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Su mesh'i: arazinin su seviyesinin altina dusen her kare icin
        /// su seviyesinde duz kare. Kiyi cizgisini arazi kesisimi belirler.
        /// Kose rengi derinlige gore (sig -> derin).
        /// Su yoksa null doner.
        /// </summary>
        public static Mesh BuildWater(TerrainLattice lat, Palette pal, bool linearColorSpace)
        {
            int cols = lat.Cols, rows = lat.Rows;
            var verts = new System.Collections.Generic.List<Vector3>();
            var colors = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();
            var map = new int[cols * rows];
            for (int k = 0; k < map.Length; k++) map[k] = -1;

            float level = TerrainHeightField.WaterLevel;

            for (int j = 0; j < rows - 1; j++)
            {
                for (int i = 0; i < cols - 1; i++)
                {
                    if (lat.Node(i, j) >= level && lat.Node(i + 1, j) >= level &&
                        lat.Node(i, j + 1) >= level && lat.Node(i + 1, j + 1) >= level)
                        continue;

                    int a = Use(lat, map, verts, colors, i, j, pal, linearColorSpace);
                    int b = Use(lat, map, verts, colors, i + 1, j, pal, linearColorSpace);
                    int c = Use(lat, map, verts, colors, i, j + 1, pal, linearColorSpace);
                    int d = Use(lat, map, verts, colors, i + 1, j + 1, pal, linearColorSpace);

                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(a); tris.Add(d); tris.Add(b);
                }
            }

            if (tris.Count == 0) return null;

            var mesh = new Mesh { name = "FL_Water" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static int WaterTriangleCount(Mesh water)
        {
            return water == null ? 0 : water.triangles.Length / 3;
        }

        private static int Use(TerrainLattice lat, int[] map,
                               System.Collections.Generic.List<Vector3> verts,
                               System.Collections.Generic.List<Color> colors,
                               int i, int j, Palette pal, bool linear)
        {
            int k = j * lat.Cols + i;
            if (map[k] >= 0) return map[k];

            float depth = TerrainHeightField.WaterLevel - lat.Node(i, j);       // + = su altinda
            float t = Mathf.Clamp01(depth / 0.3f);
            Color c = Color.Lerp(pal.Foam, pal.Water, Mathf.Clamp01(depth / 0.06f + 0.0f));
            c = Color.Lerp(c, pal.WaterDeep, t);
            if (depth <= 0f) c = pal.Foam;                                      // kiyi kopugu

            verts.Add(new Vector3(lat.NodeX(i), lat.NodeY(j), -TerrainHeightField.WaterLevel));
            colors.Add(linear ? c.linear : c);
            map[k] = verts.Count - 1;
            return map[k];
        }

        // ------------------------------------------------------------------
        // Renk
        // ------------------------------------------------------------------

        private static Color NodeColor(TerrainLattice.NodeKind kind, float h, float slope,
                                       float x, float y, int seed, Palette p)
        {
            // Dusuk frekansli leke + yuksek frekansli benek.
            float patch = TerrainHeightField.Noise.Value(x * 0.55f, y * 0.55f, seed + 101);
            float fleck = TerrainHeightField.Noise.Value(x * 3.1f, y * 3.1f, seed + 211);

            switch (kind)
            {
                // Yol rengi burada DEGIL: patikayi piksel basina PathMask boyar
                // (kafes 0,5 hucre; kose kose durur). Alti cayirla ayni renk.
                case TerrainLattice.NodeKind.Corridor:
                case TerrainLattice.NodeKind.PathEdge:
                case TerrainLattice.NodeKind.Reserved:
                case TerrainLattice.NodeKind.Strip:
                {
                    // Cimen: acik/koyu lekeler.
                    Color g = Color.Lerp(p.GrassDark, p.GrassLight, patch);
                    return Color.Lerp(g, p.Grass, 0.35f + 0.35f * fleck);
                }

                default:
                    return WildColor(h, slope, patch, fleck, p);
            }
        }

        private static Color WildColor(float h, float slope, float patch, float fleck, Palette p)
        {
            // Su yatagi ve kiyi
            if (h < TerrainHeightField.WaterLevel + 0.18f)
                return Color.Lerp(p.DirtDark, p.Stone, 0.25f + 0.5f * fleck);

            // Taban: koyu cimen, yukseldikce kaya, tepede kar.
            // Gorsel yon (T6/T9): zemin sakin ve koyu kalmali; acik gri kaya
            // yalnizca gercekten yuksek/dik yerde. Aksi halde guney etegi
            // kameraya yakin bir "beyaz pus" gibi gorunur.
            Color grass = Color.Lerp(p.GrassDark, p.Grass, 0.05f + 0.30f * patch);
            Color rock = Color.Lerp(p.StoneDark, p.Stone, 0.15f + 0.5f * fleck);
            float rocky = 0.8f * Mathf.Max(
                TerrainHeightField.Noise.Smooth(2.4f, 5.0f, h),
                TerrainHeightField.Noise.Smooth(1.0f, 2.0f, slope));
            Color c = Color.Lerp(grass, rock, rocky);

            // Yuksek zirveler
            float snow = TerrainHeightField.Noise.Smooth(4.1f, 4.9f, h + 0.35f * (patch - 0.5f));
            return Color.Lerp(c, p.Snow, snow);
        }
    }
}

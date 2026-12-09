using NUnit.Framework;
using UnityEngine;
using Frontline.Core;
using Frontline.Runtime;

namespace Frontline.Tests
{
    /// <summary>
    /// Prosedurel arazi (3D dunya spec'i, Asama 3). Olcutler spec bolum 7:
    /// oynanabilir duzluk, koridor &lt; serit, deterministik seed,
    /// su oynanabilir hucrede yok, ucgen &lt;= 15k.
    ///
    /// Gercek MapGenerator haritalariyla (sandbox olcusu 13x30) denenir;
    /// us cevresi BaseGateGeometry.IsReserved'den gelir.
    /// </summary>
    public sealed class TerrainHeightFieldTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 1337, 90210, 1797639701 };

        private struct World
        {
            public BattleGrid Grid;
            public GridSpace Space;
            public TerrainHeightField Field;
            public bool[] Reserved;
        }

        private static World MakeWorld(int seed)
        {
            var template = new MapTemplate
            {
                Width = 13, Height = 30, CorridorCount = 3, CorridorWidth = 2,
                RungCount = 4, SceneryPercent = 30
            };

            var generator = new MapGenerator();
            BattleGrid grid = generator.Generate(template, seed);
            generator.BuildScenery(grid, seed, 12f, 30f);
            var space = new GridSpace(grid, 1f);

            int baseX = grid.Width / 2, baseY = 0;
            var reserved = new bool[grid.CellCount];
            for (int c = 0; c < grid.CellCount; c++)
                reserved[c] = BaseGateGeometry.IsReserved(grid.X(c) - baseX, grid.Y(c) - baseY);

            var field = TerrainHeightField.Create(grid, space, seed, c => reserved[c]);
            return new World { Grid = grid, Space = space, Field = field, Reserved = reserved };
        }

        private static bool Playable(World w, int cell)
        {
            return w.Grid.Get(cell) != CellKind.Blocked || w.Reserved[cell];
        }

        [Test]
        public void DuzAlan_HerYerdeSifir_KafesYok()
        {
            Assert.IsTrue(TerrainHeightField.Flat.IsFlat);
            Assert.IsNull(TerrainHeightField.Flat.Lattice);
            Assert.AreEqual(0f, TerrainHeightField.Flat.HeightAt(3.2f, -7.7f));
            Assert.IsFalse(TerrainHeightField.Flat.IsWater(1f, 1f));
        }

        [Test]
        public void AyniSeed_AyniArazi_FarkliSeed_FarkliArazi()
        {
            World a = MakeWorld(42);
            World b = MakeWorld(42);
            Assert.AreEqual(a.Field.Lattice.Heights.Length, b.Field.Lattice.Heights.Length);
            CollectionAssert.AreEqual(a.Field.Lattice.Heights, b.Field.Lattice.Heights,
                "ayni seed ayni araziyi vermeli");

            // Ayni izgara, baska seed: yalniz seed'e bagli kisimlar (tepe, su) degismeli.
            var other = TerrainHeightField.Create(a.Grid, a.Space, 43, c => a.Reserved[c]);
            CollectionAssert.AreNotEqual(a.Field.Lattice.Heights, other.Lattice.Heights,
                "farkli seed ayni araziyi verirse arazi seed'e bagli degil");
        }

        [Test]
        public void OynanabilirHucreler_Duz_YukseklikFarki010AsmazVeEgim010Asmaz()
        {
            foreach (int seed in Seeds)
            {
                World w = MakeWorld(seed);
                const int sub = 4;                    // hucre basina 4x4 ornek
                const float step = 1f / sub;
                int cols = w.Grid.Width * sub, rows = w.Grid.Height * sub;

                float min = float.MaxValue, max = float.MinValue;
                var samples = new float[cols * rows];
                var ok = new bool[cols * rows];

                for (int sy = 0; sy < rows; sy++)
                {
                    for (int sx = 0; sx < cols; sx++)
                    {
                        float x = w.Space.Origin.x + (sx + 0.5f) * step;
                        float y = w.Space.Origin.y + (sy + 0.5f) * step;
                        Assert.IsTrue(w.Space.WorldToCell(new Vector2(x, y), out int cell));
                        int k = sy * cols + sx;
                        samples[k] = w.Field.HeightAt(x, y);
                        ok[k] = Playable(w, cell);
                        if (ok[k])
                        {
                            min = Mathf.Min(min, samples[k]);
                            max = Mathf.Max(max, samples[k]);
                        }
                    }
                }

                Assert.LessOrEqual(max - min, 0.1f + 1e-4f,
                    "seed " + seed + ": oynanabilir hucrelerde yukseklik farki " + (max - min));

                // Komsu ornekler arasi egim (yalniz ikisi de oynanabilirse).
                float worst = 0f;
                for (int sy = 0; sy < rows; sy++)
                {
                    for (int sx = 0; sx < cols; sx++)
                    {
                        int k = sy * cols + sx;
                        if (!ok[k]) continue;
                        if (sx + 1 < cols && ok[k + 1])
                            worst = Mathf.Max(worst, Mathf.Abs(samples[k + 1] - samples[k]) / step);
                        if (sy + 1 < rows && ok[k + cols])
                            worst = Mathf.Max(worst, Mathf.Abs(samples[k + cols] - samples[k]) / step);
                    }
                }

                Assert.LessOrEqual(worst, 0.1f + 1e-4f, "seed " + seed + ": egim " + worst);
            }
        }

        [Test]
        public void KoridorSeritten_AlcakTir()
        {
            foreach (int seed in Seeds)
            {
                World w = MakeWorld(seed);
                int corridors = 0, strips = 0;
                float corridorMax = float.MinValue, stripMin = float.MaxValue;

                for (int c = 0; c < w.Grid.CellCount; c++)
                {
                    if (w.Reserved[c]) continue;
                    Vector2 p = w.Space.CellToWorld(c);
                    float h = w.Field.HeightAt(p.x, p.y);
                    CellKind kind = w.Grid.Get(c);

                    if (kind == CellKind.Corridor)
                    {
                        corridors++;
                        corridorMax = Mathf.Max(corridorMax, h);
                    }
                    else if (kind == CellKind.BuildStrip || kind == CellKind.Scenery)
                    {
                        strips++;
                        stripMin = Mathf.Min(stripMin, h);
                    }
                }

                Assert.Greater(corridors, 0);
                Assert.Greater(strips, 0);
                Assert.Less(corridorMax, stripMin,
                    "seed " + seed + ": koridor (en yuksek " + corridorMax + ") seritten (en alcak " + stripMin + ") alcak olmali");
                Assert.AreEqual(-TerrainHeightField.CorridorDepth, corridorMax, 1e-4f);
                Assert.AreEqual(0f, stripMin, 1e-4f, "serit duz (0) olmali");
            }
        }

        [Test]
        public void Su_OynanabilirHucredeYok_AmaHaritadaVar()
        {
            int seedsWithWater = 0;

            foreach (int seed in Seeds)
            {
                World w = MakeWorld(seed);

                for (int c = 0; c < w.Grid.CellCount; c++)
                {
                    if (!Playable(w, c)) continue;
                    Vector2 p = w.Space.CellToWorld(c);
                    for (int oy = -2; oy <= 2; oy++)
                    {
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            float x = p.x + ox * 0.25f, y = p.y + oy * 0.25f;
                            Assert.IsFalse(w.Field.IsWater(x, y),
                                "seed " + seed + ": oynanabilir hucrede su, hucre " + c);
                        }
                    }
                }

                // Hucre MERKEZ DEGIL tum dugumler: su dugumu oynanabilir hucreye >= 1 hucre mesafede olmali.
                TerrainLattice lat = w.Field.Lattice;
                bool anyWater = false;
                for (int j = 0; j < lat.Rows; j++)
                {
                    for (int i = 0; i < lat.Cols; i++)
                    {
                        if (lat.Node(i, j) >= TerrainHeightField.WaterLevel) continue;
                        anyWater = true;
                        Assert.AreEqual(TerrainLattice.NodeKind.Wild, lat.Kinds[j * lat.Cols + i],
                            "seed " + seed + ": su dugumu oynanabilir bolgede");
                    }
                }

                if (anyWater) seedsWithWater++;
            }

            Assert.AreEqual(Seeds.Length, seedsWithWater, "her haritada dere/gol olmali (dekor su)");
        }

        [Test]
        public void Blocked_TepecikleriVeEtekDagi_AralikIcinde()
        {
            foreach (int seed in Seeds)
            {
                World w = MakeWorld(seed);

                for (int c = 0; c < w.Grid.CellCount; c++)
                {
                    if (Playable(w, c)) continue;
                    Vector2 p = w.Space.CellToWorld(c);
                    float h = w.Field.HeightAt(p.x, p.y);
                    Assert.GreaterOrEqual(h, 0.25f, "seed " + seed + ": Blocked tepecigi cok alcak");
                    Assert.LessOrEqual(h, 1.65f, "seed " + seed + ": Blocked tepecigi cok yuksek");
                }

                // Etek: izgara disinda uzaga gidildikce 2-5 birim dag duvari.
                TerrainLattice lat = w.Field.Lattice;
                float top = w.Field.HeightAt(0f, w.Space.Origin.y + w.Space.WorldHeight + TerrainHeightField.SkirtEnd - 0.5f);
                Assert.GreaterOrEqual(top, 2f, "kuzey etek dag duvari");
                Assert.LessOrEqual(top, 6f);
                float maxAll = float.MinValue;
                foreach (float h in lat.Heights) maxAll = Mathf.Max(maxAll, h);
                Assert.LessOrEqual(maxAll, 6.2f);
            }
        }

        [Test]
        public void UcgenSayisi_15bin_Alti()
        {
            foreach (int seed in Seeds)
            {
                World w = MakeWorld(seed);
                var pal = TerrainMeshBuilder.Palette.Summer();

                Mesh terrain = TerrainMeshBuilder.BuildTerrain(w.Field.Lattice, pal, seed, false);
                Mesh water = TerrainMeshBuilder.BuildWater(w.Field.Lattice, pal, false);
                try
                {
                    int tris = terrain.triangles.Length / 3 + TerrainMeshBuilder.WaterTriangleCount(water);
                    Assert.AreEqual(TerrainMeshBuilder.TerrainTriangleCount(w.Field.Lattice),
                                    terrain.triangles.Length / 3);
                    Assert.LessOrEqual(tris, 15000, "seed " + seed + ": " + tris + " ucgen");
                    Assert.AreEqual(terrain.vertexCount, terrain.colors.Length);
                }
                finally
                {
                    Object.DestroyImmediate(terrain);
                    if (water != null) Object.DestroyImmediate(water);
                }
            }
        }

        [Test]
        public void ArazMesh_YuzYonuVeNormal_GokyuzuneBakar()
        {
            World w = MakeWorld(7);
            Mesh terrain = TerrainMeshBuilder.BuildTerrain(
                w.Field.Lattice, TerrainMeshBuilder.Palette.Summer(), 7, false);
            try
            {
                var v = terrain.vertices;
                var n = terrain.normals;
                var t = terrain.triangles;
                int bad = 0, total = 0;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    if (face.sqrMagnitude < 1e-12f) continue;
                    total++;
                    if (face.z >= 0f) bad++;                         // on yuz -Z'ye (kameraya) bakmali
                    Assert.Less(n[t[i]].z, 0f, "normal gokyuzune (-Z) bakmali");
                }
                Assert.AreEqual(0, bad, total + " ucgenden " + bad + " tanesi arkaya bakiyor");
            }
            finally
            {
                Object.DestroyImmediate(terrain);
            }
        }
    }
}

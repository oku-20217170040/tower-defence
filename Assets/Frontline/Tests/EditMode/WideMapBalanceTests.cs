using System.Collections.Generic;
using NUnit.Framework;
using Frontline.Core;

namespace Frontline.Tests
{
    /// <summary>
    /// Oyunun GERCEK haritasindaki (LevelDefinition varsayilanlari, 18x42,
    /// tam birlik bilesimi) dengeyi kilitler. 10 Aralik 2026'da uc sikayetle
    /// birlikte kuruldu: dusman cok hizli, harita kucuk, kule kapsamasi asiri.
    ///
    /// Oyuncu modeli GERCEKCI yerlesim kullanir: kuleler koridor hucresine
    /// degil (oyunda kurulamaz), iki koridor arasindaki seridin ortasina
    /// kurulur. 11x20 testlerindeki koridor-ustu yerlesim bu haritada
    /// anlamsiz olurdu.
    ///
    /// Olculen (4 harita x 10 seed, Settings.Default + UnitRoster.Default):
    ///   eski  13x30 · hiz 2,5 · menzil 4 · can 10  -> usta %60 · ortalama %0
    ///         (koridor-ustu yerlesimle usta %83 · ortalama %18)
    ///   yeni  18x42 · hiz 1,75 · menzil 3,5 · can 8,5 -> usta %83 · ortalama %70
    ///   18x42 · hiz 1,8  · menzil 3,5 · can 10   -> usta %10 · ortalama %5
    ///   18x42 · hiz 1,75 · menzil 3,5 · can 9    -> usta %55 · ortalama %70
    ///   18x42 · hiz 1,75 · menzil 3,5 · can 7    -> ikisi de %100
    /// Can keskin bir esik (projede bilinen davranis); 8,5 usta ~%85 hedefine
    /// en yakin deger.
    /// </summary>
    public class WideMapBalanceTests
    {
        private static readonly int[] MapSeeds = { 12345, 7, 42, 1337 };
        private const int RunSeeds = 10;

        private struct Outcome
        {
            public int WinPercent;
            public float HomeBaseHpLeft;
        }

        private static Outcome? skilled;
        private static Outcome? average;

        private static MapTemplate Template(int width, int height)
        {
            var level = new LevelDefinition();
            return new MapTemplate
            {
                Width = width,
                Height = height,
                CorridorCount = level.CorridorCount,
                CorridorWidth = level.CorridorWidth,
                RungCount = level.RungCount,
                SceneryPercent = level.SceneryPercent
            };
        }

        private static List<int> SpawnCells(BattleGrid grid)
        {
            var spawns = new List<int>();
            for (int x = 0; x < grid.Width; x++)
            {
                int cell = grid.Index(x, grid.Height - 1);
                if (grid.IsWalkable(cell)) spawns.Add(cell);
            }
            return spawns;
        }

        /// <summary>Iki komsu koridor arasindaki seritlerin orta sutunlari.</summary>
        private static List<int> StripMids(BattleGrid grid, int corridorCount)
        {
            var starts = new List<int>();
            var ends = new List<int>();
            int h = grid.Height;

            for (int d = 0; d < h / 2 && starts.Count != corridorCount; d++)
            {
                foreach (int y in new[] { h / 2 + d, h / 2 - d })
                {
                    if (starts.Count == corridorCount) break;
                    starts.Clear();
                    ends.Clear();
                    bool inRun = false;
                    for (int x = 0; x < grid.Width; x++)
                    {
                        bool walkable = grid.IsWalkable(grid.Index(x, y));
                        if (walkable && !inRun) { starts.Add(x); inRun = true; }
                        else if (!walkable && inRun) { ends.Add(x - 1); inRun = false; }
                    }
                    if (inRun) ends.Add(grid.Width - 1);
                }
            }

            var mids = new List<int>();
            for (int i = 0; i + 1 < starts.Count; i++)
                mids.Add((ends[i] + starts[i + 1]) / 2);
            return mids;
        }

        /// <summary>Dogum satirindan usse ortalama en kisa yol (hucre).</summary>
        private static float MeanPathLength(BattleGrid grid, int baseCell)
        {
            var dist = new int[grid.CellCount];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var queue = new Queue<int>();
            dist[baseCell] = 0;
            queue.Enqueue(baseCell);
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                for (int k = 0; k < 4; k++)
                {
                    int nx = grid.X(c) + dx[k], ny = grid.Y(c) + dy[k];
                    if (!grid.InBounds(nx, ny)) continue;
                    int n = grid.Index(nx, ny);
                    if (dist[n] >= 0 || !grid.IsWalkable(n)) continue;
                    dist[n] = dist[c] + 1;
                    queue.Enqueue(n);
                }
            }

            float sum = 0f;
            int count = 0;
            foreach (int s in SpawnCells(grid))
                if (dist[s] >= 0) { sum += dist[s]; count++; }
            return sum / count;
        }

        private static Outcome Measure(bool skilledPolicy)
        {
            var level = new LevelDefinition();
            int[] ys20 = { 10, 5, 15, 7, 13, 3, 17, 9, 11 };
            int wins = 0, runs = 0;
            float hp = 0f;

            foreach (int mapSeed in MapSeeds)
            {
                BattleGrid grid = new MapGenerator().Generate(Template(level.Width, level.Height), mapSeed);
                int baseCell = grid.Index(grid.Width / 2, 0);
                List<int> mids = StripMids(grid, level.CorridorCount);
                Assert.AreEqual(level.CorridorCount - 1, mids.Count, "Seritler bulunamadi, harita seed " + mapSeed);

                int height = grid.Height;
                System.Func<int, int, int[]> place = (index, kind) =>
                {
                    int x = mids[index % mids.Count];
                    int y = (int)System.Math.Round(ys20[(index / mids.Count) % ys20.Length] * height / 20.0);
                    if (kind == (int)TowerKind.Minefield) y += 1;
                    if (y < 2) y = 2;
                    if (y > height - 3) y = height - 3;
                    return new[] { x, y };
                };

                var sim = new RunSimulator(grid, SpawnCells(grid), baseCell);

                for (int s = 0; s < RunSeeds; s++)
                {
                    var settings = RunSimulator.Settings.Default();
                    settings.Composition = UnitRoster.Default();

                    var policy = skilledPolicy ? EconomyPlanner.Policy.Skilled() : EconomyPlanner.Policy.Default();
                    var planner = new EconomyPlanner(EconomyPlanner.Costs.Default(), policy, place, settings.TotalWaves);
                    var result = sim.Run(new List<RunSimulator.TowerSpec>(), settings, 1000 + s * 37, planner);

                    if (result.Survived) wins++;
                    hp += result.HomeBaseHpLeft;
                    runs++;
                }
            }

            return new Outcome { WinPercent = 100 * wins / runs, HomeBaseHpLeft = hp / runs };
        }

        private static Outcome Skilled()
        {
            if (!skilled.HasValue) skilled = Measure(true);
            return skilled.Value;
        }

        private static Outcome Average()
        {
            if (!average.HasValue) average = Measure(false);
            return average.Value;
        }

        [Test]
        public void SkilledPlay_WinsMostButNotAllRuns()
        {
            // Hedef usta ~%85. Olculen %83. %100 olursa harita/hiz ayari
            // oyunu doyurmus demektir; %70'in altina duserse genis haritanin
            // kapsama kaybi geri gelmistir.
            Outcome o = Skilled();
            Assert.That(o.WinPercent, Is.InRange(70, 95), "Usta kazanma bandin disinda: %" + o.WinPercent);
        }

        [Test]
        public void AveragePlay_IsComfortable()
        {
            // Olculen %70 (eski 13x30 haritada ayni yerlesimle %0). Sikayet
            // "oyuncu tepki veremiyor"du; ortalama oyuncu cogunlukla kazanmali.
            Outcome o = Average();
            Assert.GreaterOrEqual(o.WinPercent, 50, "Ortalama oyuncu artik rahat degil: %" + o.WinPercent);
        }

        [Test]
        public void Transit_GivesAboutTwiceTheReactionTime()
        {
            // Eski: 13x30, 32,4 hucre / 2,5 = 13,0 sn. Yeni: 18x42,
            // 45,5 hucre / 1,75 = 26,0 sn. Hedef bandi 1,6-2,0x (+pay).
            float oldPath = 0f, newPath = 0f;
            var level = new LevelDefinition();

            foreach (int seed in MapSeeds)
            {
                BattleGrid old = new MapGenerator().Generate(Template(13, 30), seed);
                oldPath += MeanPathLength(old, old.Index(old.Width / 2, 0));

                BattleGrid now = new MapGenerator().Generate(Template(level.Width, level.Height), seed);
                newPath += MeanPathLength(now, now.Index(now.Width / 2, 0));
            }

            float oldSeconds = oldPath / MapSeeds.Length / LegacyPace.CellsPerSecond;
            float newSeconds = newPath / MapSeeds.Length / UnitProfile.BaseCellsPerSecond;
            float ratio = newSeconds / oldSeconds;

            Assert.That(ratio, Is.InRange(1.6f, 2.1f),
                "Gecis suresi orani bandin disinda: " + ratio + " (eski " + oldSeconds + " sn, yeni " + newSeconds + " sn)");
        }

        [Test]
        public void WeaponCoverage_IsAChoice_NotTheWholeMap()
        {
            // 13 genislikte menzil-4 kule uc koridoru birden kapsiyordu.
            // Artik orta koridora bitisik serit hucresindeki silahli kule
            // uzak dis koridora yetismez; Keskin Nisanci oradan ucunu de gorur.
            var level = new LevelDefinition();
            BattleGrid grid = new MapGenerator().Generate(Template(level.Width, level.Height), 7);
            int y = grid.Height / 2;
            while (grid.IsWalkable(grid.Index(0, y)) || CountRuns(grid, y) != level.CorridorCount) y++;

            var starts = new List<int>();
            var ends = new List<int>();
            bool inRun = false;
            for (int x = 0; x < grid.Width; x++)
            {
                bool walkable = grid.IsWalkable(grid.Index(x, y));
                if (walkable && !inRun) { starts.Add(x); inRun = true; }
                else if (!walkable && inRun) { ends.Add(x - 1); inRun = false; }
            }

            int tower = starts[1] - 1;                  // orta koridorun solundaki serit hucresi
            float farGap = starts[2] - tower;           // sag koridorun en yakin hucresi
            float nearGap = tower - ends[0];            // sol koridorun en yakin hucresi

            Assert.Greater(farGap, TowerStats.WeaponRange, "Silahli kule ucuncu koridora yetisiyor.");
            Assert.GreaterOrEqual(TowerStats.For(TowerKind.Beam, 1).Range, farGap, "Keskin Nisanci uc koridoru goremiyor.");
            Assert.GreaterOrEqual(TowerStats.For(TowerKind.Beam, 1).Range, nearGap);
            Assert.Less(TowerStats.For(TowerKind.Beam, TowerStats.MaxLevel).Range, grid.Width * 0.5f,
                "Keskin Nisanci menzili haritanin yarisini gecti; sinirli kalmali.");
        }

        private static int CountRuns(BattleGrid grid, int y)
        {
            int runs = 0;
            bool inRun = false;
            for (int x = 0; x < grid.Width; x++)
            {
                bool walkable = grid.IsWalkable(grid.Index(x, y));
                if (walkable && !inRun) { runs++; inRun = true; }
                else if (!walkable) inRun = false;
            }
            return runs;
        }
    }
}

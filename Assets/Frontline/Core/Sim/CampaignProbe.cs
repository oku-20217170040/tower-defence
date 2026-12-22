using System;
using System.Collections.Generic;

namespace Frontline.Core
{
    /// <summary>
    /// Bir sefer seviyesini oyunun kullandigi harita secimiyle uretir ve
    /// uc oyuncu modeliyle simule eder. tools/balance ve CampaignTests
    /// ayni kodu kullanir; olculen sey oynanan seydir.
    /// </summary>
    public static class CampaignProbe
    {
        public struct Outcome { public int WinPercent; public float HpLeft; }

        public static MapTemplate TemplateOf(LevelDefinition level)
        {
            return new MapTemplate
            {
                Width = level.Width, Height = level.Height, CorridorCount = level.CorridorCount,
                CorridorWidth = level.CorridorWidth, RungCount = level.RungCount,
                SceneryPercent = level.SceneryPercent, Winding = level.Winding,
                Blueprint = level.Blueprint, Mirror = level.Mirror
            };
        }

        /// <summary>Battlefield.Regenerate ile ayni secim: tohumdan baslar, gecerli ilk haritayi alir.</summary>
        public static BattleGrid Map(LevelDefinition level, int maxAttempts = 50, float maxCostGap = 10f)
        {
            MapTemplate t = TemplateOf(level);
            for (int k = 0; k < maxAttempts; k++)
            {
                BattleGrid g = new MapGenerator().Generate(t, level.Seed + k);
                if (new MapValidator().Validate(g, maxCostGap, t).IsValid) return g;
            }
            return null;
        }

        /// <param name="player">0 usta, 1 ortalama, 2 zayif (parasinin bir kismini kullanmaz).</param>
        public static Outcome Measure(LevelDefinition level, int player, int runs)
        {
            BattleGrid grid = Map(level);
            if (grid == null) return new Outcome { WinPercent = -1 };

            List<List<int>> gates = GridWays.Gates(grid);
            var perWave = new List<int>[level.TotalWaves + 1];
            var nature = new NatureWave[level.TotalWaves + 1];
            for (int w = 1; w <= level.TotalWaves; w++)
            {
                perWave[w] = new List<int>();
                foreach (int g in GridWays.ActiveGates(gates.Count, w, level.TotalWaves, level.Seed)) perWave[w].AddRange(gates[g]);
                nature[w] = Nature.ForWave(level, grid, w);
            }
            var sim = new RunSimulator(grid, gates[0], grid.Index(grid.Width / 2, 0));
            int wins = 0;
            float hp = 0f;
            for (int s = 0; s < runs; s++)
            {
                RunSimulator.Settings set = RunSimulator.Settings.Default();
                set.TotalWaves = level.TotalWaves;
                set.BaseUnitsPerWave = level.BaseUnitsPerWave;
                set.UnitsAddedPerWave = level.UnitsAddedPerWave;
                set.BaseUnitHp = level.BaseUnitHp;
                set.HpGrowthPerWave = level.HpGrowthPerWave;
                set.Composition = UnitRoster.ForTier(level.EnemyTier);
                set.SpawnsForWave = w => perWave[w];
                set.NatureForWave = w => nature[w];
                set.Boss = level.Boss;

                EconomyPlanner.Policy policy = player == 0 ? EconomyPlanner.Policy.Skilled() : EconomyPlanner.Policy.Default();
                policy.BuyOrder = Array.FindAll(policy.BuyOrder, k => Campaign.IsTowerOpen(level, k));
                if (player == 2) policy.FreeTowerEveryNWaves = 2;

                List<int[]> order = Spots(grid, player, s * 7919 + 13);
                var planner = new EconomyPlanner(EconomyPlanner.Costs.Default(), policy,
                    (index, kind) => order[index % order.Count], level.TotalWaves);
                RunSimulator.RunResult result = sim.Run(new List<RunSimulator.TowerSpec>(), set, 1000 + s * 37, planner);
                if (result.Survived) wins++;
                hp += result.HomeBaseHpLeft;
            }
            return new Outcome { WinPercent = 100 * wins / runs, HpLeft = hp / runs };
        }

        /// <summary>
        /// Patika hucresinin islekligi: kac yuvanin (yaklasik) en kisa yolu buradan
        /// geciyor? Oyuncu bocegin yurudugu yolu gorur ve oraya kurar.
        /// </summary>
        private static float[] Traffic(BattleGrid grid)
        {
            int[] home = Steps(grid, GridWays.BaseCell(grid));
            List<List<int>> gates = GridWays.Gates(grid);
            var w = new float[grid.CellCount];
            for (int c = 0; c < w.Length; c++) w[c] = 0.35f;
            foreach (List<int> g in gates)
            {
                int[] d = Steps(grid, g[0]);
                int best = home[g[0]];
                for (int c = 0; c < w.Length; c++)
                    if (d[c] >= 0 && home[c] >= 0 && d[c] + home[c] <= best + 5) w[c] += 1.6f / gates.Count;
            }
            return w;
        }

        private static int[] Steps(BattleGrid grid, int from)
        {
            var d = new int[grid.CellCount];
            for (int i = 0; i < d.Length; i++) d[i] = -1;
            var queue = new Queue<int>();
            var near = new int[4];
            d[from] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue(), n = grid.GetNeighbors(c, near);
                for (int i = 0; i < n; i++)
                    if (d[near[i]] < 0 && grid.IsWalkable(near[i])) { d[near[i]] = d[c] + 1; queue.Enqueue(near[i]); }
            }
            return d;
        }

        /// <summary>
        /// Oyuncunun kule yerleri, kurulus sirasiyla: her adimda henuz az
        /// kapsanan patikayi en cok goren hucre. Usta ±%10, ortalama ±%35,
        /// zayif ±%90 sapmayla deger bicer; her kosu baska bir oyuncudur.
        /// </summary>
        public static List<int[]> Spots(BattleGrid grid, int player, int seed)
        {
            var random = new Random(seed);
            float jitter = player == 0 ? 0.10f : player == 1 ? 0.35f : 0.90f;
            int r = (int)Math.Ceiling(TowerStats.WeaponRange);
            float r2 = TowerStats.WeaponRange * TowerStats.WeaponRange;

            float shift = GridWays.IsPlanned(grid) ? 0.5f : 0f;   // Battlefield.BaseAnchor
            var cells = new List<int[]>();
            var sees = new List<List<int>>();
            for (int y = 3; y < grid.Height - 3; y++)
                for (int x = 0; x < grid.Width; x++)
                {
                    if (grid.Get(grid.Index(x, y)) != CellKind.BuildStrip) continue;
                    var list = new List<int>();
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                            if (grid.InBounds(x + dx, y + dy) && dx * dx + dy * dy <= r2
                                && grid.IsWalkable(grid.Index(x + dx, y + dy))) list.Add(grid.Index(x + dx, y + dy));
                    if (list.Count == 0) continue;
                    // Koy meydani: BaseGateGeometry ayirir, kule kurulamaz.
                    if (BaseGateGeometry.IsReserved(x - grid.Width / 2 + shift, y)) continue;
                    cells.Add(new[] { x, y });
                    sees.Add(list);
                }

            float[] traffic = Traffic(grid);
            var cover = new float[grid.CellCount];
            var used = new bool[cells.Count];
            var picked = new List<int[]>();
            while (picked.Count < 40 && picked.Count < cells.Count)
            {
                int best = -1;
                float bestValue = -1f;
                for (int i = 0; i < cells.Count; i++)
                {
                    if (used[i]) continue;
                    float v = 0f;
                    foreach (int c in sees[i]) v += traffic[c] / (1f + 0.5f * cover[c]);
                    v *= 1f + jitter * (2f * (float)random.NextDouble() - 1f);
                    if (v > bestValue) { bestValue = v; best = i; }
                }
                used[best] = true;
                foreach (int c in sees[best]) cover[c] += 1f;
                picked.Add(cells[best]);
            }
            return picked;
        }
    }
}

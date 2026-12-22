using System.Collections.Generic;
using NUnit.Framework;
using Frontline.Core;

namespace Frontline.Tests
{
    /// <summary>Yerlesik sefer: her bolum gecerli harita uretir, acilislar sirali, denge tabani tutar.</summary>
    public class CampaignTests
    {
        private static IEnumerable<string> Names()
        {
            foreach (LevelDefinition l in Campaign.Levels) yield return l.Name;
        }

        [Test]
        public void Names_AreUnique_AndTextsFilled()
        {
            var seen = new HashSet<string>();
            foreach (LevelDefinition l in Campaign.Levels)
            {
                Assert.IsTrue(seen.Add(l.Name), l.Name);
                Assert.IsNotEmpty(l.Title, l.Name);
                Assert.IsNotEmpty(l.Intro, l.Name);
            }
            Assert.AreEqual(40, Campaign.Count);
            Assert.AreEqual(Campaign.Count, Campaign.Regions.Length * Campaign.PerRegion);
        }

        [Test]
        public void TowersAndEnemies_NeverLockAgain()
        {
            for (int i = 1; i < Campaign.Count; i++)
            {
                Assert.GreaterOrEqual(Campaign.Levels[i].TowerCount, Campaign.Levels[i - 1].TowerCount);
                Assert.GreaterOrEqual(Campaign.Levels[i].EnemyTier, Campaign.Levels[i - 1].EnemyTier);
            }
            Assert.IsTrue(Campaign.IsTowerOpen(Campaign.Levels[0], TowerKind.Ambush));
            Assert.IsFalse(Campaign.IsTowerOpen(Campaign.Levels[0], TowerKind.Beam));
        }

        [TestCaseSource("Names")]
        public void Map_IsPlayable(string name)
        {
            BattleGrid grid = CampaignProbe.Map(Campaign.Find(name));
            Assert.IsNotNull(grid, name);
            Assert.Greater(CampaignProbe.Spots(grid, 0, 1).Count, 10, "yeterli kule yeri yok");
        }

        [Test]
        public void EveryRegion_EndsWithABoss()
        {
            for (int i = 0; i < Campaign.Count; i++)
                Assert.AreEqual(i % Campaign.PerRegion == Campaign.PerRegion - 1, Campaign.Levels[i].Boss != UnitType.Infantry, Campaign.Levels[i].Name);
            UnitProfile boss = UnitProfile.BossOf(UnitType.Brood);
            Assert.IsTrue(boss.IsBoss);
            Assert.AreEqual(0, boss.SplitCount);
            Assert.AreEqual(10, boss.DamageToBase);
            Assert.AreEqual(1, UnitProfile.Infantry().DamageToBase);
        }

        [TestCaseSource("Names")]
        public void EveryWave_LeavesOpenGatesARoadHome(string name)
        {
            LevelDefinition l = Campaign.Find(name);
            BattleGrid grid = CampaignProbe.Map(l);
            List<List<int>> gates = GridWays.Gates(grid);
            var used = new HashSet<int>();
            for (int wave = 1; wave <= l.TotalWaves; wave++)
            {
                NatureWave sky = Nature.ForWave(l, grid, wave);
                if (sky.Closed != null) foreach (int c in sky.Closed) grid.Set(c, CellKind.Blocked);
                bool[] seen = GridWays.Reach(grid, GridWays.BaseCell(grid));
                List<int> open = GridWays.ActiveGates(gates.Count, wave, l.TotalWaves, l.Seed);
                Assert.Greater(open.Count, 0);
                foreach (int g in open)
                {
                    used.Add(g);
                    foreach (int c in gates[g]) Assert.IsTrue(seen[c], name + " dalga " + wave + " yuva " + g);
                }
                if (sky.Closed != null) foreach (int c in sky.Closed) grid.Set(c, CellKind.Corridor);
            }
            Assert.AreEqual(gates.Count, used.Count, "her yuva en az bir kez kullanilmali");
        }

        [Test]
        public void EndlessAndDaily_AreDeterministic_AndPlayable()
        {
            for (int s = 1; s <= 25; s++)
            {
                LevelDefinition a = Campaign.Daily(20261200 + s), b = Campaign.Daily(20261200 + s);
                Assert.AreEqual(a.Blueprint + a.Mirror + a.Theme, b.Blueprint + b.Mirror + b.Theme);
                Assert.IsNotNull(CampaignProbe.Map(a), "gunluk " + s);
                Assert.IsNotNull(CampaignProbe.Map(Campaign.Endless(s * 991)), "sonsuz " + s);
            }
        }

        [Test]
        public void Scenery_IncludesDestructibleHouses()
        {
            LevelDefinition l = Campaign.Levels[4];
            BattleGrid grid = CampaignProbe.Map(l);
            SceneryMap map = new MapGenerator().BuildScenery(grid, l.Seed, 12f, 30f, 16);
            int house = -1;
            foreach (int c in map.Occupied) if (map.KindAt(c) == SceneryKind.House) house = c;
            Assert.GreaterOrEqual(house, 0, "haritada ev yok");
            Assert.AreNotEqual(CellKind.BuildStrip, grid.Get(house));
            Assert.IsTrue(map.Damage(house, 9999f));
            Assert.AreEqual(CellKind.BuildStrip, grid.Get(house));
        }

        [Test]
        public void Stars_FollowRemainingHealth()
        {
            Assert.AreEqual(3, Campaign.StarsFor(30, 30));
            Assert.AreEqual(2, Campaign.StarsFor(15, 30));
            Assert.AreEqual(1, Campaign.StarsFor(1, 30));
        }
    }
}

using System;
using System.Collections.Generic;

namespace Frontline.Core
{
    /// <summary>Bir dalga suren doga olaylari. Hepsi onceden duyurulur: plan yapilabilir.</summary>
    public enum NatureKind
    {
        None = 0, Rain = 1, Fog = 2, Storm = 3, Wind = 4, Heat = 5, Blizzard = 6, Flood = 7, Rockfall = 8
    }

    public struct NatureWave
    {
        public NatureKind Kind;

        /// <summary>Sel / heyelanda o dalga kapanan patika hucreleri.</summary>
        public List<int> Closed;

        public float UnitSpeed { get { return Pick(0.85f, 1f, 0.95f, 1.15f, 1f, 0.85f); } }
        public float TowerRange { get { return Pick(1f, 0.80f, 1f, 1f, 1f, 0.92f); } }
        public float TowerRate { get { return Pick(1f, 1f, 1f, 1f, 0.92f, 0.85f); } }
        public float BeamDamage { get { return Pick(0.6f, 0.8f, 0.6f, 1f, 1.6f, 0.8f); } }

        /// <summary>Yildirim araligi (sn); 0 = dusmez.</summary>
        public float LightningEvery { get { return Kind == NatureKind.Storm ? LightningSeconds : 0f; } }

        public const float LightningSeconds = 3.5f;
        public const float LightningRadius = 1.3f;
        /// <summary>Yildirim hasari, o dalganin karinca caninin kati.</summary>
        public const float LightningHpShare = 2.5f;

        private float Pick(float rain, float fog, float storm, float wind, float heat, float blizzard)
        {
            switch (Kind)
            {
                case NatureKind.Rain: return rain;
                case NatureKind.Fog: return fog;
                case NatureKind.Storm: return storm;
                case NatureKind.Wind: return wind;
                case NatureKind.Heat: return heat;
                case NatureKind.Blizzard: return blizzard;
                default: return 1f;
            }
        }
    }

    /// <summary>
    /// Doga plani: 3. dalgadan baslayarak her uc dalgada bir olay. Simulator ve
    /// oyun AYNI fonksiyonu cagirir; olcum ile oyun birbirinden kopmaz.
    /// </summary>
    public static class Nature
    {
        public static NatureWave ForWave(LevelDefinition level, BattleGrid grid, int wave)
        {
            var none = new NatureWave();
            if (level == null || string.IsNullOrEmpty(level.Nature) || wave < 3 || wave % 3 != 0) return none;
            var w = new NatureWave { Kind = Parse(level.Nature[(wave / 3 - 1) % level.Nature.Length]) };
            if (w.Kind == NatureKind.Flood || w.Kind == NatureKind.Rockfall)
            {
                w.Closed = PickClosed(grid, w.Kind == NatureKind.Flood, level.Seed * 31 + wave);
                if (w.Closed.Count == 0) return none;
            }
            return w;
        }

        public static NatureKind Parse(char c)
        {
            switch (c)
            {
                case 'Y': return NatureKind.Rain;
                case 'S': return NatureKind.Fog;
                case 'F': return NatureKind.Storm;
                case 'R': return NatureKind.Wind;
                case 'G': return NatureKind.Heat;
                case 'T': return NatureKind.Blizzard;
                case 'L': return NatureKind.Flood;
                case 'K': return NatureKind.Rockfall;
                default: return NatureKind.None;
            }
        }

        public static string Title(NatureKind kind)
        {
            switch (kind)
            {
                case NatureKind.Rain: return "Yağmur";
                case NatureKind.Fog: return "Sis";
                case NatureKind.Storm: return "Fırtına";
                case NatureKind.Wind: return "Rüzgâr";
                case NatureKind.Heat: return "Kavurucu Güneş";
                case NatureKind.Blizzard: return "Tipi";
                case NatureKind.Flood: return "Sel";
                case NatureKind.Rockfall: return "Heyelan";
                default: return "";
            }
        }

        public static string Effect(NatureKind kind)
        {
            switch (kind)
            {
                case NatureKind.Rain: return "Çamur böcekleri yavaşlatır, Güneş Aynası zayıflar.";
                case NatureKind.Fog: return "Kulelerin menzili kısalır.";
                case NatureKind.Storm: return "Yıldırım sürünün ortasına düşer, ağaçları devirir.";
                case NatureKind.Wind: return "Rüzgâr böceklerin arkasından esiyor: hızlı gelirler.";
                case NatureKind.Heat: return "Güneş Aynası çok güçlenir, diğer kuleler ağırlaşır.";
                case NatureKind.Blizzard: return "Hem kuleler hem böcekler ağırlaşır.";
                case NatureKind.Flood: return "Sel bir köprüyü aldı: sürü başka yoldan gelecek.";
                case NatureKind.Rockfall: return "Kayalar bir patikayı kapattı: sürü başka yoldan gelecek.";
                default: return "";
            }
        }

        /// <summary>
        /// Kapatilinca HICBIR yuvanin koye yolunu kesmeyen bir kopru (sel) ya da
        /// 2x2 patika parcasi (heyelan). Yoksa bos liste.
        /// </summary>
        public static List<int> PickClosed(BattleGrid grid, bool bridge, int seed)
        {
            var options = new List<List<int>>();
            for (int by = 0; by < grid.Height / 2; by++)
                for (int bx = 0; bx < grid.Width / 2; bx++)
                {
                    int c = grid.Index(bx * 2, by * 2);
                    if (!grid.IsWalkable(c) || grid.IsBridge(c) != bridge || grid.GateAt(c) > 0) continue;
                    if (bridge)
                    {
                        // Kopru tek parca gider: alttaki ayni koprunun devamiysa atla.
                        if (by > 0 && grid.IsBridge(grid.Index(bx * 2, by * 2 - 1))) continue;
                        var cells = new List<int>();
                        for (int y = by * 2; y < grid.Height && grid.IsBridge(grid.Index(bx * 2, y)); y++)
                            for (int x = 0; x < 2; x++) cells.Add(grid.Index(bx * 2 + x, y));
                        options.Add(cells);
                    }
                    else if (by >= 4 && by < grid.Height / 2 - 2)
                        options.Add(new List<int> { c, c + 1, c + grid.Width, c + grid.Width + 1 });
                }

            var random = new Random(seed);
            List<List<int>> gates = GridWays.Gates(grid);
            while (options.Count > 0)
            {
                int k = random.Next(options.Count);
                List<int> cells = options[k];
                options.RemoveAt(k);
                foreach (int c in cells) grid.Set(c, CellKind.Blocked);
                bool[] seen = GridWays.Reach(grid, GridWays.BaseCell(grid));
                foreach (int c in cells) grid.Set(c, CellKind.Corridor);
                bool ok = true;
                foreach (List<int> g in gates) foreach (int c in g) ok &= seen[c];
                if (ok) return cells;
            }
            return new List<int>();
        }
    }
}

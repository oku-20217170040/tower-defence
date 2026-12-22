using System;
using System.Collections.Generic;

namespace Frontline.Core
{
    /// <summary>
    /// Elle cizilmis harita planlari. Bir harf = 2x2 hucre, 9 harf = 18 hucre.
    ///   #  patika      A-F  bocek yuvasi (giris)   K  koy (hedef, alt orta)
    ///   ~  su          =    kopru                  .  kurulum yeri / ortu
    ///   t  koruluk     r    kayalik                h  evler (hepsi yikilabilir)
    /// Ilk satir haritanin kuzeyidir.
    /// </summary>
    public static class Blueprints
    {
        public const int Columns = 9;

        private static readonly Dictionary<string, string[]> maps = new Dictionary<string, string[]>
        {
            { "ikiyol", new[] {
                "..A...B..", "..#...#..", ".h#...#t.", "..##..#..", "...#..#..", "...####..", "..h#..#..",
                "..##..#..", "..#.t.#..", "..#####..", "....#....", "....#....", "....K...." } },
            { "catal", new[] {
                "....A....", ".t..#..t.", "..#####..", "..#...#..", "..#.h.#..", "..#...##.", "..##...#.", "...#.r.#.",
                "...#####.", "...#...#.", ".###.t.#.", ".#.....#.", ".#######.", "....#....", "....K...." } },
            { "yankapi", new[] {
                "....A....", "..h.#....", "....#..t.", ".####....", ".#..#....", ".#..###..", "B#....#..", ".#.rr.#..",
                ".##...##C", "..#....#.", "..#.h###.", "..####...", "....#....", "....#....", "....K...." } },
            { "nehir", new[] {
                ".A.....B.", ".#..t..#.", ".#.....#.", ".###.###.", "...#.#...", "...###...", ".###.###.", ".#..h..#.",
                "~=~~~~~=~", "~=~~~~~=~", ".#..t..#.", ".##...##.", "..#...#..", "..#####..", "....#....", "....#....", "....K...." } },
            { "golluk", new[] {
                "....A....", ".h..#..t.", "..#####..", ".##...##.", ".#.~~~.#.", ".#.~~~.#.", "B#.~~~.#C", ".#.~~~.#.",
                ".#.~~~.#.", ".##...##.", "..#####..", "....#....", ".t..#..h.", "....K...." } },
            { "kavsak", new[] {
                ".A.....B.", ".#..h..#.", ".##...##.", "..#.r.#..", "..##.##..", "...###...", "..##.##..", "..#.t.#..",
                ".##...##.", ".#.....#.", ".#..h..#.", ".###.###.", "...#.#...", "...###...", "....#....", "....K...." } },
            { "yilan", new[] {
                ".A.......", ".#.....t.", ".#######.", ".......#.", ".t.h...#.", ".#######.", ".#...#...", ".#.r.#..h",
                ".#######.", ".......#.", "..t....#.", "...#####.", "...#.....", ".###..r..", ".#.......", ".#####...", "....#....", "....K...." } },
            { "agyol", new[] {
                ".A..B..C.", ".#..#..#.", ".#######.", ".#..#..#.", ".#t.#.h#.", ".####..#.", ".#..#..#.", ".#..####.",
                ".#r.#.t#.", ".#######.", ".#..#..#.", ".#..#..#.", ".#######.", "....#....", "....K...." } },
            { "huni", new[] {
                ".A..B..C.", ".#..#..#.", ".##.#.##.", "..#####..", ".t..#..t.", "D####....", ".h..#..h.", "....####E",
                ".r..#....", "..#####..", "..#...#..", "..#.t.#..", "..#####..", "....#....", "....K...." } },
            { "adacik", new[] {
                "...A.B...", ".t.#.#.t.", ".###.###.", ".#.....#.", "~=~~~~~=~", ".#..h..#.", ".###.###.", "...###...",
                "C#####...", "...#.#.r.", "~~~=~=~~~", "...#.#...", ".###.###.", ".#..t..#.", ".###.###.", "...###...", "....#....", "....K...." } },
            { "kivrim", new[] {
                "A........", "##...t...", ".#...###B", ".#.h.#...", ".##..#.r.", "..#..##..", "..#...#..", "..#####..",
                "..#...#..", ".##.t.##.", ".#.....#.", ".#..h..#D", "C#.....#.", ".##...##.", "..##.##..", "...###...", "....#....", "....K...." } },
            { "ikigol", new[] {
                ".A....B..", ".#....#..", ".#.~~.#.t", ".#.~~.##.", ".#.....#.", ".#######.", ".#.....#.", ".#.~~~.#.",
                ".#.~~~.#.", ".##...h#.", "..#...##.", "..#####..", "..#......", "C##.~~.t.", "..#.~~...", "..###....", "....#....", "....K...." } },
            { "bogaz", new[] {
                "A..B.C..D", "#..#.#..#", "##.#.#.##", ".#######.", "tt..#..tt", "rr..#..rr", ".#######.", ".#.....#.",
                ".#..h..#.", ".###.###.", "...#.#...", ".###.###.", ".#..t..#.", ".#######.", "....#....", "....K...." } },
            { "kanal", new[] {
                ".A..~..B.", ".#..~..#.", ".#..~.h#.", ".###=###.", ".#..~..#.", ".#t.~..#.", ".#..~..#.", "C#..~..#D",
                ".#..~.r#.", ".###=###.", ".#..~..#.", ".#h.~..#.", ".#..~..#.", ".##...##.", "..#####..", "....#....", "....K...." } },
            { "sarmal", new[] {
                "....A....", ".h..#..t.", ".#######.", ".#.....#.", ".#.###.#.", ".#.#.#.#.", "B###.###C", "...#.#...",
                ".t.###.r.", "....#....", ".#######.", ".#.....#.", ".#..h..#.", ".###.###.", "...###...", "....K...." } },
            { "bostan", new[] {
                "..A....B.", "..#....#.", ".##..t.#.", ".#..####.", ".#..#....", "D####..h.", ".#..###..", ".#.t..#..",
                ".##...##C", "..#....#.", "..####.#.", ".h...#.#.", ".t...#.#.", ".....#.#.", "...#####.", ".t..#....", "....#....", "....K...." } },
            { "delta", new[] {
                "..A...B..", "..#...#..", ".t#...#t.", ".#######.", ".#..#..#.", ".#..#..#.", "~=~~=~~=~", "~=~~=~~=~",
                ".#..#..#.", "C####.h#.", ".#..####D", ".#..#..#.", ".#r.#.t#.", ".#######.", "....#....", "....#....", "....K...." } },
            { "uzunyol", new[] {
                "A........", "####..t..", "...#.....", ".h.####..", "......#..", "..#####.B", "..#...###", "..#.r.#..",
                "..###.#..", "....#.#..", "C####.#.t", ".#....#..", ".#..###..", ".####....", ".#..#..h.", ".#..###..",
                ".#....#..", ".##.t.#..", "..#####..", "....#....", "....K...." } },
            { "elmas", new[] {
                "....A....", "...###...", "..##.##..", ".##...##.", "B#.~~~.#C", ".##...##.", "h.##.##.t", "...###...",
                "t.##.##.h", ".##...##.", "D#..r..#E", ".##...##.", "..##.##..", "...###...", "....#....", "....K...." } },
            { "sonnobet", new[] {
                "A...B...C", "#...#...#", "##..#..##", ".#######.", ".#t.#.h#.", ".#..#..#.", "~=~~=~~=~", ".#..#..#.",
                ".####..#.", "D#..####E", ".#..#..#.", ".#######.", ".#.....#.", ".#.~~~.#.", ".#.~~~.#.", ".#######.", "....#....", "....K...." } },
        };

        public static IEnumerable<string> Names { get { return maps.Keys; } }
        public static bool Has(string name) { return !string.IsNullOrEmpty(name) && maps.ContainsKey(name); }
        public static string[] Rows(string name) { return maps[name]; }
        public static int Height(string name) { return maps[name].Length * 2; }

        /// <summary>Plandaki yuva sayisi (A..F harfleri).</summary>
        public static int GateCount(string name)
        {
            if (!Has(name)) return 1;
            var seen = new HashSet<char>();
            foreach (string row in maps[name]) foreach (char c in row) if (c >= 'A' && c <= 'F') seen.Add(c);
            return seen.Count;
        }

        /// <summary>Plani izgaraya doker; bos yerleri tohuma gore ortu / kurulum yeri yapar.</summary>
        public static BattleGrid Build(string name, bool mirror, int sceneryPercent, int seed)
        {
            string[] rows = maps[name];
            int h = rows.Length;
            var grid = new BattleGrid(Columns * 2, h * 2);
            var random = new Random(seed);
            for (int r = 0; r < h; r++)
            {
                if (rows[r].Length != Columns) throw new InvalidOperationException(name + " satir " + r + " 9 harf degil.");
                for (int c = 0; c < Columns; c++)
                {
                    char ch = rows[r][mirror ? Columns - 1 - c : c];
                    for (int k = 0; k < 4; k++)
                    {
                        int cell = grid.Index(c * 2 + (k & 1), (h - 1 - r) * 2 + (k >> 1));
                        bool road = ch == '#' || ch == '=' || ch == 'K' || (ch >= 'A' && ch <= 'F');
                        if (road) grid.Set(cell, CellKind.Corridor);
                        else if (ch == '~') grid.Set(cell, CellKind.Water);
                        // En alt satir koyun kendisidir: tarlalar ve evler, kurulum yeri degil.
                        else if (r == h - 1) grid.Set(cell, CellKind.Blocked);
                        else
                        {
                            int chance = ch == 't' || ch == 'r' ? 80 : ch == 'h' ? 45 : sceneryPercent;
                            bool cover = random.Next(0, 100) < chance;
                            grid.Set(cell, cover ? CellKind.Scenery : CellKind.BuildStrip);
                            if (cover) grid.SetHint(cell, ch == 't' ? SceneryKind.Tree : ch == 'r' ? SceneryKind.Rock
                                                        : ch == 'h' ? SceneryKind.House : SceneryKind.None);
                        }
                        if (ch == '=') grid.SetBridge(cell, true);
                        if (ch >= 'A' && ch <= 'F') grid.SetGate(cell, ch - 'A' + 1);
                    }
                }
            }
            return grid;
        }
    }

    /// <summary>Izgara uzerinde ulasilabilirlik ve giris yardimcilari (Unity'siz).</summary>
    public static class GridWays
    {
        public static bool[] Reach(BattleGrid grid, int from)
        {
            var seen = new bool[grid.CellCount];
            if (!grid.IsWalkable(from)) return seen;
            var queue = new Queue<int>();
            var buffer = new int[4];
            seen[from] = true;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int n = grid.GetNeighbors(queue.Dequeue(), buffer);
                for (int i = 0; i < n; i++)
                    if (!seen[buffer[i]] && grid.IsWalkable(buffer[i])) { seen[buffer[i]] = true; queue.Enqueue(buffer[i]); }
            }
            return seen;
        }

        /// <summary>Elle cizilmis plandan mi geldi (yuva isareti var mi)?</summary>
        public static bool IsPlanned(BattleGrid grid)
        {
            for (int i = 0; i < grid.CellCount; i++) if (grid.GateAt(i) > 0) return true;
            return false;
        }

        public static int BaseCell(BattleGrid grid) { return grid.Index(grid.Width / 2, 0); }

        /// <summary>
        /// Yuvalar: her biri harita kenarindaki dogum hucreleri. Planli haritada
        /// harf sirasiyla; eski uretecte ust kenarin tamami tek yuvadir.
        /// </summary>
        public static List<List<int>> Gates(BattleGrid grid)
        {
            var list = new List<List<int>>();
            for (int g = 1; g <= 6; g++)
            {
                var cells = new List<int>();
                for (int i = 0; i < grid.CellCount; i++)
                {
                    if (grid.GateAt(i) != g) continue;
                    int x = grid.X(i), y = grid.Y(i);
                    if (x == 0 || x == grid.Width - 1 || y == grid.Height - 1) cells.Add(i);
                }
                if (cells.Count > 0) list.Add(cells);
            }
            if (list.Count > 0) return list;

            var top = new List<int>();
            for (int x = 0; x < grid.Width; x++)
                if (grid.IsWalkable(grid.Index(x, grid.Height - 1))) top.Add(grid.Index(x, grid.Height - 1));
            list.Add(top);
            return list;
        }

        /// <summary>
        /// Bu dalgada hangi yuvalar acik? Yuvalar SIRAYLA uyanir: ilk dalgada bir
        /// tane, kosunun ucte ikisinde hepsi. Yeni uyanan yuva o dalga mutlaka
        /// kullanilir; sonra dalgalar yuvalar arasinda dolasir. Son dalga her yerden.
        /// </summary>
        public static List<int> ActiveGates(int gateCount, int wave, int totalWaves, int seed)
        {
            var active = new List<int>();
            if (gateCount <= 1) { active.Add(0); return active; }
            int span = Math.Max(1, (int)(Math.Min(totalWaves, 18) * 0.66f));
            int open = Math.Min(gateCount, 1 + (wave - 1) * (gateCount - 1) / span + (wave >= 2 ? 1 : 0));
            int before = wave <= 1 ? 0 : Math.Min(gateCount, 1 + (wave - 2) * (gateCount - 1) / span + (wave >= 3 ? 1 : 0));
            int start = (seed & 0x7fffffff) % gateCount;
            if (wave == totalWaves) { for (int i = 0; i < gateCount; i++) active.Add(i); return active; }
            for (int i = before; i < open; i++) active.Add((start + i) % gateCount);
            int want = open <= 1 ? 1 : wave % 3 == 0 ? 1 : wave % 5 == 0 ? Math.Min(3, open) : 2;
            for (int k = 0; active.Count < want && k < open; k++)
            {
                int g = (start + (wave * 2 + k) % open) % gateCount;
                if (!active.Contains(g)) active.Add(g);
            }
            return active;
        }
    }
}

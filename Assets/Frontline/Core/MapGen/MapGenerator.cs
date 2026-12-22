using System;
using System.Collections.Generic;

namespace Frontline.Core
{
    /// <summary>
    /// Sablondan harita uretir. Dikey tutus duzeni: koridorlar yukaridan
    /// asagi uzanir, aralarinda kurulum seritleri kalir. Ust satir giris
    /// bandi, alt satir us bandidir; ikisi koridorlari birbirine baglar.
    ///
    /// Koridorlar ayrica yol ORTASINDA yatay gecitlerle (rung) baglanir.
    /// Gecitsiz haritada birlik yalnizca girerken koridor secer ve o secim
    /// tek seferliktir; gecitler secimi her kavsakta yeniden acar.
    /// </summary>
    public sealed class MapGenerator
    {
        /// <summary>Bos hucrenin kalici engel olarak kalma olasiligi (yuzde).</summary>
        private const int BlockedChancePercent = 8;

        /// <summary>Koy yapisinin cani, kayanin kati.</summary>
        public const float HouseHealthShare = 1.5f;

        /// <summary>Kaya orani (kalani agac). Kaya dayanikli, agac ucuz hedeftir.</summary>
        private const int RockSharePercent = 40;

        /// <summary>Ayni seed her zaman ayni haritayi uretir.</summary>
        public BattleGrid Generate(MapTemplate template, int seed)
        {
            if (Blueprints.Has(template.Blueprint))
                return Blueprints.Build(template.Blueprint, template.Mirror, template.SceneryPercent, seed);

            if (template.Width <= 0 || template.Height <= 0)
                throw new ArgumentOutOfRangeException(nameof(template), "Sablon boyutlari pozitif olmali.");
            if (template.CorridorCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(template), "CorridorCount pozitif olmali.");
            if (template.CorridorWidth <= 0)
                throw new ArgumentOutOfRangeException(nameof(template), "CorridorWidth pozitif olmali.");

            var grid = new BattleGrid(template.Width, template.Height);
            var random = new Random(seed);

            if (template.Winding > 0)
            {
                CarveWinding(grid, template, random);
                FillRemainder(grid, template, random);
                return grid;
            }

            // Koridorlari dar eksende, ARALARINDA VE KENARLARINDA bosluk kalacak
            // sekilde yerlestir. Kenara yapisik koridorun tek tarafinda kurulum
            // seridi olur; bu onu digerlerinden daha zayif yapar ve koridor secimi
            // gercek bir karar olmaktan cikar (spec 9.4).
            int totalCorridorWidth = template.CorridorCount * template.CorridorWidth;
            int remaining = template.Width - totalCorridorWidth;
            if (remaining < 0) remaining = 0;

            int gapCount = template.CorridorCount + 1;
            int gapSize = remaining / gapCount;
            if (gapSize < 1) gapSize = 1;

            int leftMost = int.MaxValue;
            int rightMost = int.MinValue;

            for (int c = 0; c < template.CorridorCount; c++)
            {
                int corridorStart = gapSize * (c + 1) + c * template.CorridorWidth;
                if (corridorStart < 0) corridorStart = 0;

                for (int w = 0; w < template.CorridorWidth; w++)
                {
                    int x = corridorStart + w;
                    if (x >= template.Width) break;

                    if (x < leftMost) leftMost = x;
                    if (x > rightMost) rightMost = x;

                    for (int y = 0; y < template.Height; y++)
                        grid.Set(grid.Index(x, y), CellKind.Corridor);
                }
            }

            // Ust ve alt bantlar koridorlari birbirine baglar.
            for (int x = 0; x < template.Width; x++)
            {
                grid.Set(grid.Index(x, template.Height - 1), CellKind.Corridor);
                grid.Set(grid.Index(x, 0), CellKind.Corridor);
            }

            CarveRungs(grid, template, leftMost, rightMost, random);
            FillRemainder(grid, template, random);

            return grid;
        }

        /// <summary>
        /// Kivrilan koy patikalari: her patika satir satir asagi iner ve hedef
        /// yanina dogru birer hucre kayar (kayma satirinda iki konum birden
        /// oyulur, yani yol her zaman 4-komsu baglidir). Komsu patikalar
        /// arasinda en az iki hucre serit kalir; kenara degmez.
        /// </summary>
        private static void CarveWinding(BattleGrid grid, MapTemplate t, Random random)
        {
            int n = t.CorridorCount, cw = t.CorridorWidth, h = t.Height;
            int gap = Math.Max(1, (t.Width - n * cw) / (n + 1));
            var starts = new int[n, h];

            for (int c = 0; c < n; c++)
            {
                int home = gap * (c + 1) + c * cw;
                int offset = 0;
                int target = (random.Next(0, 2) == 0 ? -1 : 1) * random.Next(1, t.Winding + 1);
                int hold = random.Next(1, 4);

                for (int y = 0; y < h; y++)
                {
                    int next = offset;
                    if (y > 2 && y < h - 2 && --hold <= 0)
                    {
                        if (offset != target)
                        {
                            next += Math.Sign(target - offset);
                            hold = random.Next(1, 3);
                        }
                        else
                        {
                            target = -Math.Sign(target) * random.Next(1, t.Winding + 1);
                            hold = random.Next(2, 6);
                        }
                    }

                    int x = home + next;
                    int min = c == 0 ? 1 : starts[c - 1, y] + cw + 2;
                    int max = t.Width - 1 - cw - (n - 1 - c) * (cw + 2);
                    if (x < min || x > max) { x = home + offset; next = offset; }
                    // Soldaki komsu yaklastiysa zorunlu kay (en cok bir hucre).
                    if (x < min) { x++; next++; }
                    offset = next;
                    starts[c, y] = x;

                    for (int w = 0; w < cw; w++) grid.Set(grid.Index(x + w, y), CellKind.Corridor);
                    if (y > 0 && starts[c, y - 1] != x)
                        for (int w = 0; w < cw; w++) grid.Set(grid.Index(starts[c, y - 1] + w, y), CellKind.Corridor);
                }
            }

            // Ust ve alt baglanti: yalnizca patikalar arasinda (kenara tasmaz).
            foreach (int y in new[] { 0, h - 1 })
                for (int x = starts[0, y]; x < starts[n - 1, y] + cw; x++)
                    grid.Set(grid.Index(x, y), CellKind.Corridor);

            // Ara patikalar: her bosluk kendi satirinda baglanir (merdiven gibi durmasin).
            int first = 3, last = h - 4;
            int count = Math.Min(t.RungCount, Math.Max(0, (last - first + 1) / 3));
            for (int r = 0; r < count; r++)
            {
                int band = (last - first + 1) / count;
                for (int c = 0; c + 1 < n; c++)
                {
                    int y = first + r * band + random.Next(0, Math.Max(1, band - 1));
                    for (int x = starts[c, y] + cw; x < starts[c + 1, y]; x++)
                        grid.Set(grid.Index(x, y), CellKind.Corridor);
                }
            }
        }

        /// <summary>
        /// Yol ortasinda yatay gecitler acar. Gecitler yalnizca EN SOLDAKI ve
        /// EN SAGDAKI koridor arasinda uzanir; kenar sutunlarina dokunmaz,
        /// cunku kenara ulasan bir gecit kenar sutununu de koridor yapar ve
        /// "kenarda koridor olmaz" kuralini bozar.
        ///
        /// Gecit satirlari yuksekligi esit dilimlere bolerek secilir, dilim
        /// icinde seed'e gore kayar. Tamamen rastgele serpilirse iki gecit
        /// ust uste dusup haritanin yarisini catalsiz birakiyor.
        /// </summary>
        private static void CarveRungs(
            BattleGrid grid, MapTemplate template, int leftMost, int rightMost, Random random)
        {
            if (template.RungCount <= 0) return;
            if (leftMost > rightMost) return;
            if (template.Height < 7) return;

            // Ust ve alt baglanti bantlarina bitisik satirlar gecit olamaz:
            // orada zaten baglanti var, gecit bir sey eklemez.
            int firstRow = 2;
            int lastRow = template.Height - 3;
            int usable = lastRow - firstRow + 1;
            if (usable <= 0) return;

            int count = template.RungCount;
            if (count > usable) count = usable;

            int band = usable / count;
            if (band < 1) band = 1;

            for (int r = 0; r < count; r++)
            {
                int bandStart = firstRow + r * band;
                if (bandStart > lastRow) break;

                int bandEnd = (r == count - 1) ? lastRow : bandStart + band - 1;
                if (bandEnd > lastRow) bandEnd = lastRow;

                int y = bandStart + random.Next(0, bandEnd - bandStart + 1);

                for (int x = leftMost; x <= rightMost; x++)
                    grid.Set(grid.Index(x, y), CellKind.Corridor);
            }
        }

        /// <summary>
        /// Kalan bos hucreler kurulum seridi, yikilabilir ortu veya kalici
        /// engel olur. Ortu haritayi degistirilebilir yapar: bugun engel olan
        /// hucre, vurulup yikilinca yarinin mevzisidir.
        /// </summary>
        private static void FillRemainder(BattleGrid grid, MapTemplate template, Random random)
        {
            int sceneryPercent = template.SceneryPercent;
            if (sceneryPercent < 0) sceneryPercent = 0;
            if (sceneryPercent > 100 - BlockedChancePercent) sceneryPercent = 100 - BlockedChancePercent;

            for (int i = 0; i < grid.CellCount; i++)
            {
                if (grid.Get(i) != CellKind.Blocked) continue;

                int roll = random.Next(0, 100);
                if (roll < BlockedChancePercent) continue;                       // kalici engel
                if (roll < BlockedChancePercent + sceneryPercent)
                    grid.Set(i, CellKind.Scenery);
                else
                    grid.Set(i, CellKind.BuildStrip);
            }
        }

        /// <summary>
        /// Uretilen haritadaki Scenery hucrelerine can dagitir. Kaya agactan
        /// dayaniklidir; hangisinin nereye dustugu seed'e baglidir ki ayni
        /// seed ayni haritayi versin.
        /// </summary>
        public SceneryMap BuildScenery(BattleGrid grid, int seed, float treeHealth, float rockHealth,
                                       int houseSharePercent = 0)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            var scenery = new SceneryMap(grid);
            var random = new Random(seed);

            // Once topla: Place cagrisi hucre turunu degistirdigi icin
            // dolasirken degistirmek gorunurde calisir ama kirilgan olur.
            var cells = new List<int>();
            for (int i = 0; i < grid.CellCount; i++)
                if (grid.Get(i) == CellKind.Scenery) cells.Add(i);

            for (int i = 0; i < cells.Count; i++)
            {
                bool rock = random.Next(0, 100) < RockSharePercent;
                SceneryKind kind = grid.HintAt(cells[i]);
                if (kind == SceneryKind.None)
                    kind = random.Next(0, 100) < houseSharePercent ? SceneryKind.House
                         : rock ? SceneryKind.Rock : SceneryKind.Tree;
                scenery.Place(cells[i], kind,
                    kind == SceneryKind.House ? rockHealth * HouseHealthShare
                    : kind == SceneryKind.Rock ? rockHealth : treeHealth);
            }

            return scenery;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Frontline.Core;

/// Sefer seviyelerinin denge olcumu (Unity'siz, paralel).
///   dotnet run -c Release --project tools/balance -- 100        olc
///   dotnet run -c Release --project tools/balance -- ayarla 60  bocek canini hedefe gore bul
///   dotnet run -c Release --project tools/balance -- harita     planlari dogrula ve ciz
/// Sutunlar: usta / ortalama / zayif oyuncu kazanma yuzdesi, ortalama kalan us cani.
static class Program
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// Ortalama oyuncunun kosu sonunda kalan us cani: basta bol, sonda dar; testere disi (dev boceklerde dip).
    static float Target(int i)
    {
        if (i < 3) return 28f;
        float inRegion = (i % Campaign.PerRegion) / 7f;
        return 25f - 5f * (i / (float)(Campaign.Count - 1)) - 6f * inRegion;
    }

    static void Main(string[] a)
    {
        var po = new ParallelOptions { MaxDegreeOfParallelism = System.Math.Max(2, System.Environment.ProcessorCount * 2 / 3) };
        var rows = new string[Campaign.Count];
        if (a.Length > 0 && a[0] == "harita")
        {
            foreach (string name in Blueprints.Names)
            {
                var t = new MapTemplate { Blueprint = name, SceneryPercent = 26, Winding = 1 };
                BattleGrid g = new MapGenerator().Generate(t, 7);
                MapValidationResult r = new MapValidator().Validate(g, 10f, t);
                Console.WriteLine(name + " " + g.Height + " yuva " + r.CorridorCount + " " + (r.IsValid ? "TAMAM" : "HATA " + r.FaidecoyReason) +
                    " sel " + Nature.PickClosed(g, true, 3).Count + " heyelan " + Nature.PickClosed(g, false, 3).Count);
            }
            return;
        }
        if (a.Length > 0 && a[0] == "ayarla")
        {
            int n = a.Length > 1 ? int.Parse(a[1]) : 60;
            Parallel.For(0, Campaign.Count, po, i =>
            {
                LevelDefinition level = Campaign.Levels[i].Clone();
                float lo = 4f, hi = 15f;
                for (int k = 0; k < 6; k++)
                {
                    level.BaseUnitHp = (lo + hi) * 0.5f;
                    if (CampaignProbe.Measure(level, 1, n).HpLeft > Target(i)) lo = level.BaseUnitHp; else hi = level.BaseUnitHp;
                }
                rows[i] = level.Name + " " + ((lo + hi) * 0.5f).ToString("0.0", Inv);
            });
            foreach (string r in rows) Console.WriteLine(r);
            return;
        }
        int runs = a.Length > 0 ? int.Parse(a[0]) : 40;
        float hpMul = a.Length > 1 ? float.Parse(a[1], Inv) : 1f;
        Parallel.For(0, Campaign.Count, po, i =>
        {
            LevelDefinition level = Campaign.Levels[i].Clone();
            level.BaseUnitHp *= hpMul;
            var outs = Enumerable.Range(0, 3).Select(p => CampaignProbe.Measure(level, p, runs)).ToArray();
            rows[i] = level.Name + "  hp " + level.BaseUnitHp.ToString("0.0", Inv) + "  " +
                string.Join("  ", outs.Select((o, p) => new[] { "usta", "orta", "zayif" }[p] + " %" + o.WinPercent.ToString().PadLeft(3) + " us " + o.HpLeft.ToString("0.0", Inv).PadLeft(4)));
        });
        foreach (string r in rows) Console.WriteLine(r);
    }
}

using System;
using System.Text;
using Frontline.Core;
using Frontline.Core.UI;

namespace Frontline.Runtime.UI
{
    /// <summary>Bir kulenin kurulum kartinda gorunen ozeti.</summary>
    public struct TowerInfo
    {
        public TowerKind Kind;
        public string Name;
        public string Blurb;

        /// <summary>1 seviye menzili / etki yaricapi (hucre); halka onizlemesi icin.</summary>
        public float Range;

        public int BarCount;
        public string[] Labels;   // BarCount kadar
        public float[] Values;    // 0-1
    }

    /// <summary>
    /// Kurulum ve yukseltme kartlarinin metin + cubuk verisi. TEK KAYNAK
    /// <see cref="TowerStats"/>: sayilar burada elle yazilmaz, oradan
    /// turetilir; denge degisince kart kendiliginden guncellenir. Saf
    /// (Unity'siz) - TowerInfoTests dogrudan sinar.
    /// </summary>
    public static class TowerInfoBuilder
    {
        /// <summary>Surekli atesli silahin (makineli) hiz cubugu icin saniyedeki atis esdegeri.</summary>
        public const float ContinuousShotsPerSecond = 2.5f;

        private static bool ready;
        private static float maxDps, maxRate, maxRange;

        private static void Init()
        {
            if (ready) return;
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                if (!TowerStats.IsWeapon(kind)) continue;
                TowerLevelStats s = TowerStats.For(kind, 1);
                maxDps = Math.Max(maxDps, Dps(s));
                maxRate = Math.Max(maxRate, Rate(s));
                maxRange = Math.Max(maxRange, s.Range);
            }
            // Cubuk tavani seviye 3 menzili de sigsin.
            maxRange = Math.Max(maxRange, TowerStats.For(TowerKind.Beam, TowerStats.MaxLevel).Range);
            ready = true;
        }

        public static float Dps(TowerLevelStats s)
        {
            if (s.Dps > 0f) return s.Dps;
            return s.ShotInterval > 0f ? s.ShotDamage / s.ShotInterval : 0f;
        }

        public static float Rate(TowerLevelStats s)
        {
            return s.ShotInterval > 0f ? 1f / s.ShotInterval : ContinuousShotsPerSecond;
        }

        /// <summary>Bir cumlelik Turkce aciklama.</summary>
        public static string Blurb(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Ambush: return "Seri ok atar, böcekleri tek tek indirir.";
                case TowerKind.Battery: return "Ağır taşı düştüğü yerde kalabalığı ezer.";
                case TowerKind.Beam: return "Güneşi toplar, uzaktan tek hattı yakar.";
                case TowerKind.Minefield: return "Dumanı içinden geçen böcekleri yavaşlatır.";
                case TowerKind.Decoy: return "Çalınca yakındaki kuleler daha uzağa, daha hızlı atar.";
            }
            return "";
        }

        public static TowerInfo For(TowerKind kind)
        {
            Init();
            TowerLevelStats s = TowerStats.For(kind, 1);
            var info = new TowerInfo
            {
                Kind = kind,
                Name = HudFormat.TowerName(kind),
                Blurb = Blurb(kind),
            };

            if (TowerStats.IsWeapon(kind))
            {
                info.Range = s.Range;
                info.BarCount = 3;
                info.Labels = new[] { "Hasar", "Hız", "Menzil" };
                info.Values = new[]
                {
                    Norm(Dps(s), maxDps), Norm(Rate(s), maxRate), Norm(s.Range, maxRange)
                };
            }
            else if (kind == TowerKind.Minefield)
            {
                info.Range = s.AuraRadius;
                info.BarCount = 2;
                info.Labels = new[] { "Yavaşlatma", "Alan" };
                // Hiz carpani 0,6 => %40 yavaslatma; cubuk tavani %50.
                info.Values = new[] { Norm(1f - 1f / s.SlowFactor, 0.5f), Norm(s.AuraRadius, maxRange) };
            }
            else
            {
                info.Range = s.AuraRadius;
                info.BarCount = 2;
                info.Labels = new[] { "Destek", "Alan" };
                info.Values = new[] { Norm(s.RangeBonus, 0.4f), Norm(s.AuraRadius, maxRange) };
            }

            return info;
        }

        private static float Norm(float value, float max)
        {
            if (max <= 0f) return 0f;
            float v = value / max;
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        /// <summary>
        /// Bir sonraki seviyenin getirisi, TowerStats farkindan: "Hasar +%30,
        /// Menzil +1". Maksimum seviyede bos doner.
        /// </summary>
        public static string UpgradeEffect(TowerKind kind, int level)
        {
            if (level >= TowerStats.MaxLevel) return "";

            TowerLevelStats a = TowerStats.For(kind, level);
            TowerLevelStats b = TowerStats.For(kind, level + 1);
            var parts = new System.Collections.Generic.List<string>();

            if (TowerStats.IsWeapon(kind))
            {
                // Atis basina hasar varsa onu goster (hiz ayri satir; ikisini birlestirmek ayni artisi iki kez sayar).
                float da = a.ShotDamage > 0f ? a.ShotDamage : Dps(a);
                float db = b.ShotDamage > 0f ? b.ShotDamage : Dps(b);
                if (db > da * 1.01f) parts.Add("Hasar +%" + Percent(db / da));
                if (b.Range > a.Range + 0.01f) parts.Add("Menzil +" + Number(b.Range - a.Range));
                if (b.ShotInterval > 0f && a.ShotInterval > 0f && b.ShotInterval < a.ShotInterval - 0.01f)
                    parts.Add("Hız +%" + Percent(a.ShotInterval / b.ShotInterval));
                if (b.Targets > a.Targets) parts.Add("Çift hedef");
                if (b.BlastRadius > a.BlastRadius + 0.01f) parts.Add("Patlama +" + Number(b.BlastRadius - a.BlastRadius));
                if (b.BurnDps > a.BurnDps) parts.Add("Yakar");
                if (b.PierceBonus > a.PierceBonus) parts.Add("Delip geçer");
            }
            else
            {
                if (b.AuraRadius > a.AuraRadius + 0.01f) parts.Add("Alan +" + Number(b.AuraRadius - a.AuraRadius));
                if (b.SlowFactor > a.SlowFactor + 0.01f) parts.Add("Daha yavaş");
                if (b.Fragility > a.Fragility + 0.001f) parts.Add("Kırılgan yapar");
                if (b.RangeBonus > a.RangeBonus + 0.001f) parts.Add("Menzil +%" + Math.Round((b.RangeBonus - a.RangeBonus) * 100f));
                if (b.FireRateBonus > a.FireRateBonus + 0.001f) parts.Add("Hız +%" + Math.Round((b.FireRateBonus - a.FireRateBonus) * 100f));
            }

            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count && i < 3; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(parts[i]);
            }
            return sb.ToString();
        }

        private static string Percent(float ratio)
        {
            return Math.Round((ratio - 1f) * 100f).ToString();
        }

        // 0,75 / 1 / 0,5 gibi: gereksiz ",0" yok, virgul elle (bkz. HudFormat).
        private static string Number(float v)
        {
            float rounded = (float)Math.Round(v * 4f) / 4f;
            if (Math.Abs(rounded - Math.Round(rounded)) < 0.001f) return ((int)Math.Round(rounded)).ToString();
            return rounded.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }
}

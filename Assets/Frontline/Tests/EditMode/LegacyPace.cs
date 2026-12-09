using Frontline.Core;

namespace Frontline.Tests
{
    /// <summary>
    /// 11x20 test haritasinin OLCULDUGU tempo: birlik hizi 2,5 hucre/sn,
    /// taban can 10, silah menzili 4, Keskin Nisanci menzili 9.
    ///
    /// NEDEN VAR (10 Aralik 2026): oyun 18x42 haritaya gecti ve hiz 1,75,
    /// can 8,5, menzil 3,5 oldu. Mekanizma testleri (asker civilemesi,
    /// kralice unutturmasi, isin/topcu/alan karsilastirmalari) ve iki
    /// kalibrasyon testi 11x20 haritada kosuyor. O harita ESKI, SIKISIK
    /// geometridir: koridorlar 1 hucre arayla dizili, menzil-4 kule uc
    /// koridoru birden kapsiyor. Yeni (yavas, dusuk canli) tempo o
    /// geometride oyunu doyuruyor - olcum: usta oyuncu us cani 28,4/30,
    /// asker payi sizintiyi 2,4'e dusuruyor, isinli/isinsiz fark kayboluyor.
    /// Doymus bir senaryoda mekanizma GORUNMEZ; testin niyeti (mekanizma
    /// var mi) olculemez hale gelir.
    ///
    /// Bu yuzden bu testler esiklerinin olculdugu tempoyu sabitler. Kalibrasyon
    /// testleri icin bu zaten dogru olandir: 20 ve 21 Agustos run'lari bu
    /// tempoyla oynandi. Yeni tempo ve yeni harita WideMapBalanceTests'te
    /// kilitlidir.
    /// </summary>
    internal static class LegacyPace
    {
        public const float CellsPerSecond = 2.5f;
        public const float BaseUnitHp = 10f;
        public const float TowerRadius = 4f;
        public const float BeamRange = 9f;

        public static RunSimulator.Settings Settings()
        {
            return Apply(RunSimulator.Settings.Default());
        }

        public static RunSimulator.Settings Apply(RunSimulator.Settings settings)
        {
            settings.CellsPerSecond = CellsPerSecond;
            settings.BaseUnitHp = BaseUnitHp;
            return settings;
        }

        public static EconomyPlanner.Policy Apply(EconomyPlanner.Policy policy)
        {
            policy.TowerRadius = TowerRadius;
            policy.BeamRange = BeamRange;
            return policy;
        }

        public static EconomyPlanner.Policy Default()
        {
            return Apply(EconomyPlanner.Policy.Default());
        }

        public static EconomyPlanner.Policy Skilled()
        {
            return Apply(EconomyPlanner.Policy.Skilled());
        }
    }
}

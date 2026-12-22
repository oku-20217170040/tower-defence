using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Oyuncunun/seviye ureteci penceresinin secip "bununla oyna" dedigi
    /// seviyenin adi. PlayerPrefs kullanir (static alan yerine) - Unity
    /// Play moduna girerken "domain reload" acikken static alanlar sifirlanir,
    /// PlayerPrefs hem Editor Play hem gercek build'de hayatta kalir.
    /// Secim yoksa Battlefield/RunController kendi Inspector varsayilanlarini
    /// kullanmaya devam eder - bu sinif hicbir mevcut sahneyi etkilemez.
    /// </summary>
    public static class LevelSelection
    {
        private const string Key = "Frontline.SelectedLevel";

        public static string SelectedLevelName
        {
            get => PlayerPrefs.GetString(Key, string.Empty);
            set
            {
                PlayerPrefs.SetString(Key, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Secili seviye: once yerlesik sefer, sonra seviye uretecinin kaydi; yoksa null.</summary>
        public static Frontline.Core.LevelDefinition Current()
        {
            string name = SelectedLevelName;
            if (string.IsNullOrEmpty(name)) return null;
            if (name == Frontline.Core.Campaign.EndlessName) return Frontline.Core.Campaign.Endless(LevelProgress.EndlessSeed);
            if (name == Frontline.Core.Campaign.DailyName) return Frontline.Core.Campaign.Daily(LevelProgress.Today);
            return Frontline.Core.Campaign.Find(name) ?? LevelStore.Load().Find(name);
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
        }
    }
}

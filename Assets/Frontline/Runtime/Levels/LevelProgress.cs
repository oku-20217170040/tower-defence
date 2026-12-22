using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>Sefer ilerlemesi: seviye basina en iyi yildiz (PlayerPrefs).</summary>
    public static class LevelProgress
    {
        private const string Prefix = "koy.yildiz.";

        public static int Stars(string level) { return PlayerPrefs.GetInt(Prefix + level, 0); }

        public static bool IsOpen(int index)
        {
            return index == 0 || (index > 0 && index < Campaign.Count && Stars(Campaign.Levels[index - 1].Name) > 0);
        }

        /// <summary>Oynanacak siradaki seviye (hepsi bittiyse sonuncu).</summary>
        public static int NextIndex()
        {
            for (int i = 0; i < Campaign.Count; i++)
                if (Stars(Campaign.Levels[i].Name) == 0) return i;
            return Campaign.Count - 1;
        }

        public static int TotalStars()
        {
            int n = 0;
            foreach (LevelDefinition l in Campaign.Levels) n += Stars(l.Name);
            return n;
        }

        // ------------------------------------------------ ozel modlar ve sayaclar

        /// <summary>Gunun Nobeti'nin tohumu: takvim gunu (yyyymmdd).</summary>
        public static int Today
        {
            get { System.DateTime d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; }
        }

        public static int EndlessSeed
        {
            get { return PlayerPrefs.GetInt("koy.sonsuz.tohum", 7); }
            set { PlayerPrefs.SetInt("koy.sonsuz.tohum", value); }
        }

        public static int EndlessBest { get { return Stat("sonsuz.rekor"); } }

        /// <summary>Bugunku nobetin yildizi (yarin sifirlanir).</summary>
        public static int DailyStars { get { return Stat("gunluk." + Today); } }

        public static int Stat(string name) { return PlayerPrefs.GetInt("koy.sayac." + name, 0); }

        public static void AddStat(string name, int amount)
        {
            if (amount > 0) PlayerPrefs.SetInt("koy.sayac." + name, Stat(name) + amount);
        }

        /// <summary>Yalniz daha buyugu yazar. Rekor kirildiysa true.</summary>
        public static bool BestStat(string name, int value)
        {
            if (value <= Stat(name)) return false;
            PlayerPrefs.SetInt("koy.sayac." + name, value);
            return true;
        }

        /// <summary>Yalnizca daha iyi sonucu yazar.</summary>
        public static void Record(string level, int stars)
        {
            if (Campaign.IndexOf(level) < 0 || stars <= Stars(level)) return;
            PlayerPrefs.SetInt(Prefix + level, stars);
            PlayerPrefs.Save();
        }
    }
}

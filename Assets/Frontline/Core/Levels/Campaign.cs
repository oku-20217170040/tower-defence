using System.Collections.Generic;

namespace Frontline.Core
{
    /// <summary>
    /// Yerlesik sefer: koy yolu boyunca sirali seviyeler. Sayilar tahmin
    /// degil, tools/balance olcumuyle secildi (CampaignTests bandi korur).
    /// </summary>
    public static class Campaign
    {
        /// <summary>Kulelerin acilma sirasi; ilk TowerCount tanesi kullanilabilir.</summary>
        public static readonly TowerKind[] TowerOrder =
        {
            TowerKind.Ambush, TowerKind.Battery, TowerKind.Minefield, TowerKind.Decoy, TowerKind.Beam
        };

        private static LevelDefinition[] levels;

        public static IReadOnlyList<LevelDefinition> Levels
        {
            get { return levels ?? (levels = Build()); }
        }

        public static int Count { get { return Levels.Count; } }

        /// <summary>Seviye sirasi (0 tabanli); sefer seviyesi degilse -1.</summary>
        public static int IndexOf(string name)
        {
            for (int i = 0; i < Levels.Count; i++)
                if (Levels[i].Name == name) return i;
            return -1;
        }

        public static LevelDefinition Find(string name)
        {
            int i = IndexOf(name);
            return i < 0 ? null : Levels[i];
        }

        public static bool IsTowerOpen(LevelDefinition level, TowerKind kind)
        {
            if (level == null) return true;
            for (int i = 0; i < TowerOrder.Length; i++)
                if (TowerOrder[i] == kind) return i < level.TowerCount;
            return true;
        }

        /// <summary>Yildiz: us caninin %80'i kaldiysa 3, %40'i kaldiysa 2, kazandiysa 1.</summary>
        public static int StarsFor(int hpLeft, int maxHp)
        {
            if (hpLeft <= 0 || maxHp <= 0) return 0;
            if (hpLeft * 100 >= maxHp * 80) return 3;
            return hpLeft * 100 >= maxHp * 40 ? 2 : 1;
        }

        /// <summary>Bolgeler: sekizer bolum, her birinin kendi mevsimi ve sonunda dev bocek.</summary>
        public static readonly string[] Regions = { "Köy Yolu", "Nehir Boyu", "Sonbahar Korusu", "Kar Geçidi", "Gece Bozkırı" };
        public const int PerRegion = 8;

        public static int RegionOf(int index) { return index < 0 ? 0 : System.Math.Min(index / PerRegion, Regions.Length - 1); }

        public static string BossName(UnitType type)
        {
            switch (type)
            {
                case UnitType.Soldier: return "Kaya Boynuz";
                case UnitType.Blind: return "Demir Tespih";
                case UnitType.Brood: return "Ana Örümcek";
                case UnitType.Flyer: return "Eşek Arısı Beyi";
                case UnitType.Queen: return "Karınca Ana";
                default: return "Dev Böcek";
            }
        }

        private static LevelDefinition L(int no, string title, string intro, string map, bool mirror, string nature,
            int waves, int units, float hp, int towers, int tier, UnitType boss = UnitType.Infantry)
        {
            int region = RegionOf(no - 1);
            return new LevelDefinition
            {
                Name = "k" + no.ToString("00"), Title = title, Intro = intro,
                Blueprint = map, Mirror = mirror, Nature = nature, Boss = boss,
                Width = Blueprints.Columns * 2, Height = Blueprints.Height(map), CorridorCount = 3, CorridorWidth = 2, RungCount = 2,
                SceneryPercent = 26, Winding = 1, Seed = 100 + no,
                Theme = region == 2 ? LevelTheme.Autumn : region == 3 ? LevelTheme.Snow : region == 4 ? LevelTheme.Night : LevelTheme.Default,
                TotalWaves = waves, BaseUnitsPerWave = units, UnitsAddedPerWave = 1f,
                BaseUnitHp = hp, HpGrowthPerWave = no <= 4 ? .08f : no <= 10 ? .09f : .10f, TowerCount = towers, EnemyTier = tier
            };
        }

        /// <summary>Sonsuz Nobet: yenilene kadar surer. Harita ve mevsim tohumdan gelir.</summary>
        public static LevelDefinition Endless(int seed)
        {
            LevelDefinition l = Rolled(seed, EndlessName, "Sonsuz Nöbet", "Kaç dalga dayanabilirsin? Her dalga daha sert.");
            l.TotalWaves = 999;
            l.BaseUnitHp = 6.0f;
            l.HpGrowthPerWave = 0.13f;
            return l;
        }

        /// <summary>Gunun Nobeti: herkese ayni gun ayni harita (tohum = tarih).</summary>
        public static LevelDefinition Daily(int yyyymmdd)
        {
            LevelDefinition l = Rolled(yyyymmdd, DailyName, "Günün Nöbeti", "Bugünün haritası yarın değişir. Tek hedef: üç yıldız.");
            l.TotalWaves = 12;
            l.BaseUnitHp = 6.6f;
            return l;
        }

        public const string EndlessName = "sonsuz";
        public const string DailyName = "gunluk";

        private static LevelDefinition Rolled(int seed, string name, string title, string intro)
        {
            var random = new System.Random(seed);
            var maps = new List<string>(Blueprints.Names);
            string[] skies = { "YSF", "RKG", "FSR", "GRY", "SKF" };
            LevelDefinition l = L(20, title, intro, maps[4 + random.Next(maps.Count - 4)], random.Next(2) == 0,
                skies[random.Next(skies.Length)], 12, 8, 6.5f, 5, 7);
            l.Name = name;
            l.Seed = 1 + (seed & 0xffff);
            l.Theme = (LevelTheme)random.Next(4);
            if (l.Theme == LevelTheme.Snow) l.Nature = "TS" + l.Nature;
            return l;
        }

        private static LevelDefinition[] Build()
        {
            return new[]
            {
                // KOY YOLU: temel kuleler tek tek acilir
                L( 1, "İlk Nöbet",          "Karıncalar yola çıktı. Çimene dokun, Ok Kulesi kur.",                  "ikiyol",   false, "",     5, 6, 7.2f, 1, 1),
                L( 2, "Değirmen Altı",      "Mancınık açıldı: taşı kalabalığın ortasına düşer.",                    "catal",    false, "",     6, 6, 4.1f, 2, 1),
                L( 3, "Çayır Geçidi",       "Çekirgeler hızlıdır ve yeni yollar dener.",                            "kavsak",   false, "Y",    7, 7, 7.2f, 2, 2),
                L( 4, "Üç Kapı",            "Böcekler yandan da gelir. Uyanan yuvaya bak, ona göre kur.",           "yankapi",  false, "R",    8, 7, 11.8f, 3, 2),
                L( 5, "Harman Yeri",        "Gergedan böceği yavaş ama zırhlıdır. Dumanlık onu iyice ağırlaştırır.", "agyol",    false, "GY",   9, 7, 4.6f, 3, 3),
                L( 6, "Yılan Yolu",         "Uzun tek yol, ama kestirmesi var.",                                    "yilan",    false, "KY",   9, 7, 14.9f, 3, 3),
                L( 7, "Çan Tepesi",         "Çan Kulesi açıldı: yakınındaki kuleleri güçlendirir.",                 "huni",     false, "RS",  10, 7, 11.8f, 4, 3),
                L( 8, "Kaya Boynuz",        "Son dalgada dev gergedan böceği gelir. Bütün gücünü yolun başına yığma.", "kavsak", true, "FKY", 10, 7, 7.5f, 4, 3, UnitType.Soldier),
                // NEHIR BOYU: kopruler, sel, goller
                L( 9, "Eski Köprü",         "Nehri iki köprüden geçerler. Sel birini götürebilir.",                 "nehir",    false, "LY",  10, 8, 7.5f, 4, 4),
                L(10, "Kraliçe Yolu",       "Kraliçe köye girerse ordu bildiği yolu unutur.",                       "golluk",   false, "YSL", 10, 8, 8.7f, 4, 4),
                L(11, "Güneşli Kıyı",       "Güneş Aynası açıldı: uzaktan tek hattı yakar.",                        "kanal",    false, "GLR", 11, 8, 8.0f, 5, 4),
                L(12, "Adacık",             "İki nehir, dört köprü. Hangi köprüyü tutacaksın?",                     "adacik",   false, "LFY", 11, 8, 11.5f, 5, 4),
                L(13, "Delta",              "Üç köprü yan yana; sel gelince hesap değişir.",                        "delta",    false, "LSL", 12, 8, 7.0f, 5, 4),
                L(14, "İkiz Göller",        "Göllerin arasında dar geçitler var.",                                  "ikigol",   false, "YLK", 12, 8, 13.9f, 5, 5),
                L(15, "Taşkın",             "Yağmur dinmiyor. Tespih böceği iz sürmez, bildiğine gider.",           "nehir",    true,  "YLF", 12, 8, 8.2f, 5, 5),
                L(16, "Demir Tespih",       "Zırhlı dev böcek köprülere yürüyor.",                                  "delta",    true,  "FLSY", 13, 8, 5.5f, 5, 5, UnitType.Blind),
                // SONBAHAR KORUSU: sis, ruzgar, heyelan, orman
                L(17, "Yaprak Dökümü",      "Rüzgâr böceklerin arkasından esiyor.",                                 "bostan",   false, "RS",  11, 8, 9.4f, 5, 5),
                L(18, "Sisli Patika",       "Siste menzil kısalır; kuleleri yola yaklaştır.",                       "kivrim",   false, "SRS", 12, 8, 8.2f, 5, 5),
                L(19, "Dar Boğaz",          "Dört yuva, tek boğaz. Taşları orada topla.",                           "bogaz",    false, "KSR", 12, 8, 8.0f, 5, 5),
                L(20, "Arı Kovanı",         "Yaban arıları patikaya bakmaz, düz uçar.",                             "sarmal",   false, "RSK", 13, 8, 10.8f, 5, 6),
                L(21, "Elmas Bahçe",        "Beş yuva iki elmasın köşelerinde.",                                    "elmas",    false, "FRS", 13, 8, 7.4f, 5, 6),
                L(22, "Uzun Yol",           "Yol uzun, zaman senden yana.",                                         "uzunyol",  false, "SKR", 13, 8, 4.4f, 5, 6),
                L(23, "Kütük Geçidi",       "Heyelan yolları kapatır, sürü yön değiştirir.",                        "agyol",    true,  "KFK", 13, 8, 3.5f, 5, 7),
                L(24, "Ana Örümcek",        "Korunun sahibi uyandı.",                                               "bogaz",    true,  "SKFR", 14, 8, 7.4f, 5, 7, UnitType.Brood),
                // KAR GECIDI: tipi
                L(25, "Karlı Patika",       "Kış geldi. Tipide herkes ağırlaşır.",                                  "yankapi",  true,  "TS",  12, 8, 8.4f, 5, 7),
                L(26, "Donmuş Dere",        "Yolu ezberleyen orduya karşı kulelerini dağıt.",                       "adacik",   true,  "TRT", 13, 8, 8.7f, 5, 7),
                L(27, "Buzlu Göl",          "Gölün etrafı kar, yollar iki yandan.",                                 "golluk",   true,  "STR", 13, 8, 8.6f, 5, 7),
                L(28, "Çığ Altı",           "Kayalar bugün hangi yolu kapatacak?",                                  "yilan",    true,  "KTK", 13, 8, 14.9f, 5, 7),
                L(29, "Kurt Kapanı",        "Beş yuvanın yolu tek noktada birleşir.",                               "huni",     true,  "TSR", 14, 8, 10.1f, 5, 7),
                L(30, "Ak Kanal",           "Kanal donmaz; köprüler hâlâ tek yol.",                                 "kanal",    true,  "TLS", 14, 8, 9.6f, 5, 7),
                L(31, "Son Kar",            "Bütün böcekler bir arada, yollar karlı.",                              "bostan",   true,  "RTK", 14, 8, 12.7f, 5, 7),
                L(32, "Eşek Arısı Beyi",    "Kanat sesi karı titretiyor.",                                          "elmas",    true,  "TSTR", 14, 8, 6.7f, 5, 7, UnitType.Flyer),
                // GECE BOZKIRI: her sey bir arada
                L(33, "Gece Yolcusu",       "Ay ışığında böcekler sessiz gelir.",                                   "kivrim",   true,  "SFR", 13, 8, 8.2f, 5, 7),
                L(34, "Fener Işığı",        "Köyün ışıkları onları çekiyor.",                                       "sarmal",   true,  "FSK", 14, 8, 10.1f, 5, 7),
                L(35, "Kara Göller",        "Gölgede geçit ara.",                                                   "ikigol",   true,  "LFS", 14, 8, 12.5f, 5, 7),
                L(36, "Issız Yol",          "Uzun yolun sonunda köy var.",                                          "uzunyol",  true,  "RKF", 14, 8, 9.1f, 5, 7),
                L(37, "Çatal Gece",         "Tek yuva, iki yol. Hangisini seçecekler?",                             "catal",    true,  "FRK", 14, 8, 7.9f, 5, 7),
                L(38, "Fırtına Gözü",       "Yıldırım kimin tarafında?",                                            "delta",    false, "FFL", 15, 8, 7.7f, 5, 7),
                L(39, "Hasattan Önce",      "Yarın hasat var. Bu gece uyumak yok.",                                 "sonnobet", true,  "KLFS", 15, 8, 7.4f, 5, 7),
                L(40, "Köyün Son Nöbeti",   "Karınca Ana geliyor. Köyü sabaha çıkar.",                              "sonnobet", false, "FKLSR", 16, 8, 5.9f, 5, 7, UnitType.Queen),
            };
        }
    }
}

using System;

namespace Frontline.Core
{
    /// <summary>
    /// Bir seviyenin haritasini renklendirmek icin secilen tema. Gorsel
    /// karsiligi (ArtLibrary.SceneryTheme) Runtime katmaninda cozulur -
    /// Core motora Unity tipi sizdirmaz (bkz. Battlefield yorumu).
    /// </summary>
    public enum LevelTheme
    {
        Default = 0,
        Snow = 1,
        Autumn = 2,
        Night = 3
    }

    /// <summary>
    /// Seviye ureteci (Editor penceresi) ile duzenlenen, diske kaydedilen tek
    /// bir seviye tanimi. Iki grup alan tasir: harita uretim parametreleri
    /// (Battlefield'in zaten sahip oldugu MapTemplate alanlariyla birebir
    /// ayni anlam) ve dalga/zorluk parametreleri (RunController'in zaten
    /// sahip oldugu alanlarla birebir ayni anlam). Yeni bir kavram icat
    /// etmek yerine var olan iki bilesenin Inspector alanlarini disariya
    /// tasiyoruz.
    ///
    /// JsonUtility'nin sindirebilecegi sekilde yazildi: yalnizca public
    /// alanlar, ilkel tipler. [Serializable] mscorlib'tendir, Core'un
    /// noEngineReferences kuralini bozmaz (MetaSaveData ile ayni gerekce).
    /// </summary>
    [Serializable]
    public sealed class LevelDefinition
    {
        public string Name = "Yeni Seviye";

        // ── Harita (Battlefield/MapTemplate ile birebir ayni anlam) ──────
        // 10 Aralik 2026: 13x30 -> 18x42 (Battlefield ile ayni; gerekce orada).
        public int Width = 18;
        public int Height = 42;
        public int CorridorCount = 3;
        public int CorridorWidth = 2;
        public int RungCount = 4;
        public int SceneryPercent = 30;
        public float TreeHealth = 12f;
        public float RockHealth = 30f;
        public int Seed = 0;
        public LevelTheme Theme = LevelTheme.Default;

        /// <summary>Patika kivrimi (bkz. MapTemplate.Winding). 0 = duz koridor.</summary>
        public int Winding = 0;

        /// <summary>Elle cizilmis harita plani (Blueprints). Bos = eski koridor ureteci.</summary>
        public string Blueprint = "";
        public bool Mirror = false;

        /// <summary>Doga olaylari dizisi, 3. dalgadan itibaren her uc dalgada bir harf (bkz. Nature).</summary>
        public string Nature = "";

        /// <summary>Son dalgada gelen dev bocek; Infantry = yok.</summary>
        public UnitType Boss = UnitType.Infantry;

        // ── Sefer (yerlesik seviyeler, bkz. Campaign) ────────────────────
        /// <summary>Oyuncunun gordugu ad. Bos ise Name gosterilir.</summary>
        public string Title = "";

        /// <summary>Seviye baslarken gosterilen tek cumle (yeni dusman/kule).</summary>
        public string Intro = "";

        /// <summary>Acik kule sayisi (Campaign.TowerOrder sirasiyla).</summary>
        public int TowerCount = 5;

        /// <summary>Dusman bilesimi kademesi (UnitRoster.ForTier). 4 = eski varsayilan.</summary>
        public int EnemyTier = 4;

        // ── Dalgalar (RunController ile birebir ayni anlam) ──────────────
        public int TotalWaves = 15;
        public int BaseUnitsPerWave = 8;
        public float UnitsAddedPerWave = 1f;
        public float BaseUnitHp = UnitProfile.BaseHp;
        public float HpGrowthPerWave = 0.10f;

        public LevelDefinition Clone()
        {
            return new LevelDefinition
            {
                Name = Name,
                Width = Width,
                Height = Height,
                CorridorCount = CorridorCount,
                CorridorWidth = CorridorWidth,
                RungCount = RungCount,
                SceneryPercent = SceneryPercent,
                TreeHealth = TreeHealth,
                RockHealth = RockHealth,
                Seed = Seed,
                Theme = Theme,
                Winding = Winding,
                Blueprint = Blueprint,
                Mirror = Mirror,
                Nature = Nature,
                Boss = Boss,
                Title = Title,
                Intro = Intro,
                TowerCount = TowerCount,
                EnemyTier = EnemyTier,
                TotalWaves = TotalWaves,
                BaseUnitsPerWave = BaseUnitsPerWave,
                UnitsAddedPerWave = UnitsAddedPerWave,
                BaseUnitHp = BaseUnitHp,
                HpGrowthPerWave = HpGrowthPerWave
            };
        }
    }
}

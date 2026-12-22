using System;
using System.Collections.Generic;
using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Cekirdegi (Frontline.Core) sahneye baglayan tek nokta.
    /// Haritayi uretir, dogrular, alanlari ve yol bulucuyu kurar.
    ///
    /// Frontline.Core'a Unity tipi sizmamasi icin tum kopru burada durur:
    /// MonoBehaviour olan tek sey bu sinif ve gorunum katmanidir.
    /// </summary>
    public sealed class Battlefield : MonoBehaviour
    {
        [Header("Harita Sablonu")]
        [Tooltip("Dar eksen. Dikey tutusta ekranin genisligi. " +
                 "11'den 13'e cikarildi (23 Agu): OLCULEN ust sinir budur. " +
                 "13x26'da run %100 kazaniyor (oldurme 218,3 / sizinti 6,8 / " +
                 "us 23,3); 15 genislikte ayni run TAMAMEN cokuyor " +
                 "(oldurme 5,7 / sizinti 30 / kazanma %0). " +
                 "13'un uzerine cikmak isteyen ONCE olcsun. " +
                 "10 Ara 2026: 18'e cikarildi. 15'teki cokusun sebebi " +
                 "bulundu: 13 genislikte koridorlar 1 hucre arayla sikisik, " +
                 "menzil-4 bir kule UC koridoru birden kapsiyordu. 18'de " +
                 "koridorlar arasi 3 hucre; kule en fazla iki koridor " +
                 "kapsar. Denge hiz 1,75 / menzil 3,5 / can 8,5 ile " +
                 "yeniden kuruldu (docs/notes/2026-12-10-denge-olcumleri.md).")]
        public int width = 18;

        [Tooltip("Uzun eksen. 20'den 30'a cikarildi (23 Agu): harita artik " +
                 "ekrana sigmiyor, icinde geziliyor (MapCamera). " +
                 "OLCULDU - yukseklik dengeye neredeyse dokunmuyor: " +
                 "11x20'de oldurme 221 / sizinti 4,0 / us 26,0, " +
                 "11x30'da 219,8 / 5,3 / 24,8 (12 seed, usta oyuncu). " +
                 "GENISLIK ise pahali: 15x26'da run tamamen cokuyor " +
                 "(oldurme 5,7, sizinti 30). Sebebi arastirilmadi; " +
                 "genisletmek isteyen ONCE olcsun. 10 Ara 2026: 42 " +
                 "(gecis yolu 32,4 -> 45,5 hucre).")]
        public int height = 42;

        [Tooltip("Kac dikey koridor uretilecek. Spec 9.4: en az 3.")]
        public int corridorCount = 3;

        [Tooltip("Her koridorun hucre cinsinden genisligi.")]
        public int corridorWidth = 2;

        [Tooltip("Koridorlari yol ORTASINDA baglayan yatay gecit sayisi. " +
                 "0 iken koridorlar bagimsiz dikey borulardir: birlik girise " +
                 "adim attigi anda yolunu secmis olur, yani hic secmez. Her " +
                 "gecit yol ortasinda gercek bir catallanma acar. Dogrulama " +
                 "en az 4 catallanma ister.")]
        public int rungCount = 4;

        [Tooltip("Patika kivrimi (hucre). 0 = duz koridor.")]
        public int winding = 2;

        [Tooltip("Elle cizilmis harita plani (Core/MapGen/Blueprints). Bos = eski uretec.")]
        public string blueprint = "";
        public bool mirror;

        [Tooltip("Yikilabilir ortunun yuzde kaci koy yapisi olsun (kulube, kuyu, kagni...).")]
        [Range(0, 60)]
        public int housePercent = 16;

        [Header("Yikilabilir Ortu")]
        [Tooltip("Koridor disi hucrelerin yuzde kaci kaya/agac olur. Ortu " +
                 "bastan engeldir; vurulup yikilinca CUKUR birakir ve o hucreye " +
                 "mevzi kurulabilir. Mevzi sayisi sabit degil, kazanilan bir seydir.")]
        [Range(0, 60)]
        public int sceneryPercent = 30;

        [Tooltip("Agacin cani. Ucuz hedef: birkac atista devrilir.")]
        public float treeHealth = 12f;

        [Tooltip("Kayanin cani. Yatirim gerektiren hedef.")]
        public float rockHealth = 30f;

        [Tooltip("0 birakilirsa her calistirmada rastgele harita uretilir.")]
        public int seed = 0;

        [Header("Dogrulama")]
        [Tooltip("En ucuz iki koridor arasinda izin verilen azami maliyet farki. " +
                 "Buyuk fark bir koridoru bastan galip yapar ve secimi yanilsamaya cevirir.")]
        public float maxCostGap = 10f;

        [Header("Alanlar")]
        [Tooltip("Bir hucrenin tasiyabilecegi azami kesif izi.")]
        public float reconMax = 100f;

        [Tooltip("Her dalga sonunda izlerin kaybettigi oran.")]
        [Range(0f, 1f)]
        public float reconDecay = 0.15f;

        [Tooltip("Yemin ilk uygulamada ekledigi miktar. Tum yem dengesi bu sayiya bagli (spec 9.2).")]
        public float decoyStrength = 25f;

        [Tooltip("Ayni hucreye tekrar yem basmanin azalan getiri carpani.")]
        [Range(0f, 0.99f)]
        public float decoyDiminish = 0.5f;

        [Header("Rota Agirliklari")]
        public float threatWeight = 3f;

        [Tooltip("Ogrenilmis izin cekim gucu. 6 iken doymus iz bir DUVAR olur ve " +
                 "hicbir kule surusu yerinden oynatamaz; 2 iken suru cok cabuk pes " +
                 "eder. 3 olcumle secildi: suru direnir ama 5-6 dalgada teslim olur.")]
        public float attractionWeight = 3f;

        [Tooltip("TABAN kesif orani. Profili kendi sapmasini vermeyen her birlik " +
                 "bunu kullanir. 0 = tum birlikler ayni koridoru secer ve ordu " +
                 "hicbir zaman alternatif denemez. " +
                 "0,12 olcumle secildi (21 Agu 2026). Onceki deger 0,35'ti ve o " +
                 "olcum BUTUN BIRLIKLER AYNI SAPMAYI TASIRKEN yapilmisti; tur " +
                 "sistemi gelince kesif izciye yuklendi. Dalga basina koridor " +
                 "entropisi: taban 0,35'te izcisiz 0,750 / izcili 0,789 (izci " +
                 "gereksiz), taban 0,12'de izcisiz 0,428 / izcili 0,630 (izci " +
                 "TASIYICI). Yani ordu izcisiz saplanip kalir; izciyi oldurmek " +
                 "orduyu kor birakir. Karar ancak boyle gercek olur.")]
        [Range(0f, 0.9f)]
        public float explorationNoise = 0.12f;

        [Header("Gorunum")]
        [Tooltip("Bir hucrenin dunya birimi cinsinden kenar uzunlugu.")]
        public float cellSize = 1f;

        /// <summary>Dogrulamadan gecen harita bulunamazsa vazgecilecek deneme sayisi.</summary>
        private const int MaxGenerationAttempts = 50;

        public BattleGrid Grid { get; private set; }
        public ReconMap Recon { get; private set; }
        public DecoyField Decoy { get; private set; }
        public ThreatField Threat { get; private set; }
        public SlowField Slow { get; private set; }

        /// <summary>
        /// Kirilganlik alani (Zaman Bozulmasi sv3): hucredeki dusmanin
        /// aldigi hasarin carpani. SlowField ile ayni kural (en guclu kaynak
        /// gecerli, ust uste binmez), o yuzden ayni sinif kullanilir.
        /// </summary>
        public SlowField Fragile { get; private set; }
        public RouteCostModel CostModel { get; private set; }
        public RoutePathfinder Pathfinder { get; private set; }
        public GridSpace Space { get; private set; }

        /// <summary>
        /// Arazi yuksekligi (3D dunya, Asama 3: prosedurel vadi). Yalnizca
        /// gorunum ve dokunma secimi (GridPick) kullanir; oyun mantigi
        /// z = 0'da kalir. Oynanabilir hucrelerde fark <= 0,1 birimdir.
        /// </summary>
        public TerrainHeightField Heights { get; private set; } = TerrainHeightField.Flat;

        /// <summary>Arazinin uretildigi seed (renk/gurultu icin gorunum katmani da kullanir).</summary>
        public int TerrainSeed { get; private set; }

        /// <summary>Haritadaki yikilabilir kaya ve agaclar.</summary>
        public SceneryMap Scenery { get; private set; }

        /// <summary>Birliklerin hedefi: alt bandin ortasi.</summary>
        public int BaseCell { get; private set; }

        /// <summary>Birliklerin girebilecegi hucreler: ust banttaki koridor hucreleri.</summary>
        /// <summary>
        /// Koyun dunya konumu. Planli haritada yol iki hucre genistir ve koye ortadan
        /// girer; koy de iki hucrenin tam ortasina oturur (yarim hucre sola).
        /// </summary>
        public Vector2 BaseAnchor
        {
            get
            {
                Vector2 p = Space.CellToWorld(BaseCell);
                if (Planned) p.x -= 0.5f * Space.CellSize;
                return p;
            }
        }

        public bool Planned { get { return Blueprints.Has(blueprint); } }

        /// <summary>Butun yuvalar (harf sirasiyla) ve bu dalgada acik olanlar.</summary>
        public List<List<int>> Gates { get; private set; } = new List<List<int>>();
        public List<int> OpenGates { get; private set; } = new List<int>();

        /// <summary>Su anki dalganin doga olayi (Kind = None: acik hava).</summary>
        public NatureWave Nature { get; private set; }

        /// <summary>Dalga hazirlandi: yuvalar ve hava belli (geri sayim basinda).</summary>
        public event Action<int> WavePrepared;

        /// <summary>Doga olayi bitti; kapanan yollar (varsa) yeniden acildi.</summary>
        public event Action<NatureWave> NatureEnded;

        /// <summary>
        /// Gelecek dalganin yuvalarini ve doga olayini kurar. Geri sayim BASINDA
        /// cagrilir ki oyuncu nereden geleceklerini gorup hazirlansin.
        /// Haritada yuruyen bocek yokken cagrilmalidir (rota dogumda bir kez cizilir).
        /// </summary>
        public void PrepareWave(int wave, int totalWaves)
        {
            ReopenRoads();
            LevelDefinition level = LevelSelection.Current();
            Nature = Frontline.Core.Nature.ForWave(level, Grid, wave);
            if (Nature.Closed != null)
                foreach (int c in Nature.Closed) Grid.Set(c, CellKind.Blocked);

            OpenGates = GridWays.ActiveGates(Gates.Count, wave, totalWaves, level != null ? level.Seed : seed);
            spawnCells.Clear();
            foreach (int g in OpenGates) spawnCells.AddRange(Gates[g]);
            if (WavePrepared != null) WavePrepared(wave);
        }

        /// <summary>Sel cekilir, kayalar temizlenir: kapanan yollar geri acilir.</summary>
        public void ReopenRoads()
        {
            if (Nature.Closed != null)
                foreach (int c in Nature.Closed) Grid.Set(c, CellKind.Corridor);
            NatureWave old = Nature;
            Nature = new NatureWave();
            if (old.Kind != NatureKind.None && NatureEnded != null) NatureEnded(old);
        }

        public Vector2 GateWorld(int gate)
        {
            Vector2 sum = Vector2.zero;
            foreach (int c in Gates[gate]) sum += Space.CellToWorld(c);
            return sum / Gates[gate].Count;
        }

        /// <summary>Yuvanin baktigi yon (haritadan disari, birim vektor).</summary>
        public Vector2 GateOut(int gate)
        {
            int c = Gates[gate][0];
            if (Grid.Y(c) == Grid.Height - 1) return Vector2.up;
            return Grid.X(c) == 0 ? Vector2.left : Vector2.right;
        }

        public IReadOnlyList<int> SpawnCells => spawnCells;

        private readonly List<int> spawnCells = new List<int>();

        /// <summary>Dunya yeniden uretildiginde tetiklenir; gorunum katmanlari buna baglanir.</summary>
        public event Action WorldRebuilt;

        /// <summary>
        /// Bir kaya/agac yikildiginda hucre indeksi ile tetiklenir. Gorunum
        /// katmani ortuyu kaldirip cukuru cizmek icin buna baglanir.
        /// </summary>
        public event Action<int> SceneryCleared;

        /// <summary>SceneryCleared ile ayni anda, tur ve azami can bilgisiyle. Bkz. SceneryMap.ClearedDetailed.</summary>
        public event Action<int, Frontline.Core.SceneryKind, float> SceneryClearedDetailed;

        /// <summary>
        /// Bir hucredeki ortuye hasar verir. Kule mermileri, patlamalar ve
        /// ortuye yaslanan birlikler bunu cagirir; ortu yoksa zararsizdir.
        /// </summary>
        /// <returns>Bu cagri ortuyu yiktiysa true.</returns>
        public bool DamageScenery(int cell, float amount)
        {
            return Scenery != null && Scenery.Damage(cell, amount);
        }

        /// <summary>Dunya konumundaki hucreye hasar verir. Gorunum katmani icin kolaylik.</summary>
        public bool DamageSceneryAt(Vector2 worldPosition, float amount)
        {
            if (Scenery == null || Space == null) return false;

            int cell;
            if (!Space.WorldToCell(worldPosition, out cell)) return false;

            return Scenery.Damage(cell, amount);
        }

        private readonly List<Emplacement> towers = new List<Emplacement>();
        private readonly List<UnitAgent> activeUnits = new List<UnitAgent>();

        /// <summary>
        /// Sahnedeki canli birlikler. Kuleler hedef ararken bunu kullanir;
        /// her karede tum sahneyi taramak kabul edilemez.
        /// </summary>
        public IReadOnlyList<UnitAgent> ActiveUnits => activeUnits;

        public void RegisterUnit(UnitAgent unit)
        {
            if (unit != null && !activeUnits.Contains(unit)) activeUnits.Add(unit);
        }

        public void UnregisterUnit(UnitAgent unit)
        {
            if (unit != null) activeUnits.Remove(unit);
        }

        /// <summary>Sahnedeki tum kuleler. Yalnizca okuma icin.</summary>
        public IReadOnlyList<Emplacement> Towers => towers;

        /// <summary>
        /// Kule kayit olur. Batarya kuleler tehdit alanini degistirdigi icin
        /// alan bastan hesaplanir; pusu mevzisiler icin bu bedava bir islemdir.
        /// </summary>
        public void RegisterTower(Emplacement tower)
        {
            if (tower == null || towers.Contains(tower)) return;
            towers.Add(tower);
            RebuildThreat();
        }

        public void UnregisterTower(Emplacement tower)
        {
            if (tower == null) return;
            if (towers.Remove(tower)) RebuildThreat();
        }

        /// <summary>
        /// Tehdit alanini sifirdan kurar. YALNIZCA batarya kuleler yazar -
        /// pusu mevzisiler ordunin algisinda hic var olmaz (spec 3.1).
        /// </summary>
        public void RebuildThreat()
        {
            if (Threat == null) return;

            Threat.Clear();
            for (int i = 0; i < towers.Count; i++)
            {
                Emplacement tower = towers[i];
                if (tower == null || tower.kind != TowerKind.Battery) continue;

                Threat.AddSource(tower.Cell, tower.radius, tower.threatStrength);
            }

            RebuildSlow();
        }

        /// <summary>
        /// Yavaslatma alanini sifirdan kurar. YALNIZCA mayin tarlasi kuleleri yazar
        /// ve tehdit alanina HIC dokunmazlar - ordu yavaslatmayi algilamaz.
        /// Algilasaydi kacar ve mayin tarlasi olu mekanige donusurdu (olculdu).
        /// </summary>
        public void RebuildSlow()
        {
            if (Slow == null) return;

            Slow.Clear();
            for (int i = 0; i < towers.Count; i++)
            {
                Emplacement tower = towers[i];
                if (tower == null || tower.kind != TowerKind.Minefield) continue;

                Slow.AddSource(tower.Cell, tower.radius, tower.slowFactor);
            }

            if (Fragile != null)
            {
                Fragile.Clear();
                for (int i = 0; i < towers.Count; i++)
                {
                    Emplacement tower = towers[i];
                    if (tower == null || tower.kind != TowerKind.Minefield) continue;
                    if (tower.fragility <= SlowField.None) continue;

                    Fragile.AddSource(tower.Cell, tower.radius, tower.fragility);
                }
            }

            RebuildAuras();
        }

        /// <summary>
        /// Radar etkisini sifirdan kurar: her silahli kule, menzilinde oldugu
        /// radarlarin EN GUCLUSUNDEN menzil ve ates hizi eki alir. Ust uste
        /// binmez (iki radar toplanmaz) - 11 Kasim 2026 karari.
        /// </summary>
        public void RebuildAuras()
        {
            if (Grid == null) return;

            for (int i = 0; i < towers.Count; i++)
            {
                Emplacement tower = towers[i];
                if (tower == null) continue;

                TowerWeapon weapon = tower.Weapon;
                if (weapon == null) continue;

                float range = 0f;
                float rate = 0f;
                int tx = Grid.X(tower.Cell);
                int ty = Grid.Y(tower.Cell);

                for (int r = 0; r < towers.Count; r++)
                {
                    Emplacement radar = towers[r];
                    if (radar == null || radar.kind != TowerKind.Decoy) continue;

                    float dx = Grid.X(radar.Cell) - tx;
                    float dy = Grid.Y(radar.Cell) - ty;
                    if (dx * dx + dy * dy > radar.radius * radar.radius) continue;

                    range = Mathf.Max(range, TowerStats.RangeBonusFor(tower.kind, radar.rangeBonus));
                    rate = Mathf.Max(rate, TowerStats.FireRateBonusFor(tower.kind, radar.fireRateBonus));
                }

                weapon.SetAura(range, rate);
            }
        }

        /// <summary>
        /// Yem kulelerini tazeler. Her dalga basinda cagrilir cunku yemin
        /// etkisi kalici degildir: basarili tuzak kendini yer ve yem surekli
        /// beslenmek ister (spec 3.3).
        /// </summary>
        public void ApplyDecoys()
        {
            // 11 Kasim 2026: Yem kulesi kaldirildi, TowerKind.Decoy artik
            // RADAR'dir ve sahte iz basmaz. DecoyField ve bu yontem yerinde
            // duruyor (RunController her dalga cagiriyor, kor birlik
            // mekanigi Core'da hala test ediliyor) ama hicbir kule yem yazmaz.
            bool anyTowerLaysDecoy = false;
            if (Decoy == null || !anyTowerLaysDecoy) return;

            for (int i = 0; i < towers.Count; i++)
            {
                Emplacement tower = towers[i];
                if (tower == null || tower.kind != TowerKind.Decoy) continue;

                ApplyDecoyAround(tower.Cell, tower.radius);
            }
        }

        private void ApplyDecoyAround(int centerCell, float radius)
        {
            int cx = Grid.X(centerCell);
            int cy = Grid.Y(centerCell);
            int reach = (int)radius;

            for (int y = cy - reach; y <= cy + reach; y++)
            {
                for (int x = cx - reach; x <= cx + reach; x++)
                {
                    if (!Grid.InBounds(x, y)) continue;

                    int cell = Grid.Index(x, y);
                    if (!Grid.IsWalkable(cell)) continue;

                    float dx = x - cx;
                    float dy = y - cy;
                    if (dx * dx + dy * dy > radius * radius) continue;

                    Decoy.Apply(cell);
                }
            }
        }

        private void Awake()
        {
            ApplySelectedLevelIfAny();
            Regenerate(seed);
        }

        /// <summary>
        /// Seviye ureteci (LevelEditorWindow) ile secilmis bir seviye varsa
        /// bu bilesenin harita alanlarini onunla degistirir. Secim yoksa
        /// (LevelSelection.SelectedLevelName bos) davranis ONCEKIYLE
        /// BIREBIR ayni - Inspector'daki degerler kullanilir, hicbir mevcut
        /// sahne/test etkilenmez.
        /// </summary>
        private void ApplySelectedLevelIfAny()
        {
            var level = LevelSelection.Current();
            if (level == null) return;

            width = level.Width;
            height = level.Height;
            corridorCount = level.CorridorCount;
            corridorWidth = level.CorridorWidth;
            rungCount = level.RungCount;
            sceneryPercent = level.SceneryPercent;
            treeHealth = level.TreeHealth;
            rockHealth = level.RockHealth;
            seed = level.Seed;
            winding = level.Winding;
            blueprint = level.Blueprint;
            mirror = level.Mirror;

            var art = FindFirstObjectByType<ArtLibrary>();
            if (art != null)
            {
                art.theme = (SceneryTheme)(int)level.Theme;
            }
        }

        /// <summary>
        /// Haritayi uretir ve dogrular. Gecemezse yeni seed ile yeniden dener.
        /// Sessizce bozuk harita ile devam etmek en kotu sonuctur (spec 9.4),
        /// bu yuzden deneme hakki bitince istisna firlatilir.
        /// </summary>
        public void Regenerate(int requestedSeed)
        {
            var template = new MapTemplate
            {
                Width = width,
                Height = height,
                CorridorCount = corridorCount,
                CorridorWidth = corridorWidth,
                RungCount = rungCount,
                SceneryPercent = sceneryPercent,
                Winding = winding,
                Blueprint = blueprint,
                Mirror = mirror
            };

            var generator = new MapGenerator();
            var validator = new MapValidator();

            int activeSeed = requestedSeed != 0
                ? requestedSeed
                : UnityEngine.Random.Range(1, int.MaxValue);

            BattleGrid candidate = null;
            MapValidationResult result = default;
            int attempt = 0;

            while (attempt < MaxGenerationAttempts)
            {
                candidate = generator.Generate(template, activeSeed + attempt);
                result = validator.Validate(candidate, maxCostGap, template);

                if (result.IsValid) break;
                attempt++;
            }

            if (!result.IsValid)
            {
                throw new InvalidOperationException(
                    "[Battlefield] " + MaxGenerationAttempts +
                    " denemede gecerli harita uretilemedi. Son sebep: " + result.FaidecoyReason);
            }

            Grid = candidate;

            // Ortu haritadan SONRA kurulur: hangi hucrelerin ortu oldugunu
            // uretici isaretler, canlarini bu adim dagitir.
            Scenery = generator.BuildScenery(Grid, activeSeed + attempt, treeHealth, rockHealth, housePercent);
            Scenery.Cleared += OnSceneryCleared;
            Scenery.ClearedDetailed += OnSceneryClearedDetailed;

            BuildFields();
            BuildEndpoints();

            TerrainSeed = activeSeed + attempt;
            Heights = TerrainHeightField.Create(Grid, Space, TerrainSeed,
                cell => HomeBaseView.IsReservedCell(this, cell));

            Debug.Log("[Battlefield] Harita hazir. Seed=" + (activeSeed + attempt) +
                      " deneme=" + (attempt + 1) +
                      " koridor=" + result.CorridorCount +
                      " catal=" + result.JunctionCount +
                      " ortu=" + Scenery.Occupied.Count +
                      " maliyetFarki=" + result.CostGap.ToString("F2"));

            WorldRebuilt?.Invoke();
        }

        /// <summary>
        /// Ortu yikildi: hucre artik cukur ve mevzi kurulabilir. Tehdit alani
        /// bundan etkilenmez, ama gorunum katmaninin haberi olmali.
        /// </summary>
        private void OnSceneryCleared(int cell)
        {
            var handler = SceneryCleared;
            if (handler != null) handler(cell);
        }

        private void OnSceneryClearedDetailed(int cell, Frontline.Core.SceneryKind kind, float maxHp)
        {
            var handler = SceneryClearedDetailed;
            if (handler != null) handler(cell, kind, maxHp);
        }

        private void BuildFields()
        {
            Recon = new ReconMap(Grid, reconMax, reconDecay);
            Decoy = new DecoyField(Grid, decoyStrength, decoyDiminish);
            Threat = new ThreatField(Grid);
            Slow = new SlowField(Grid);
            Fragile = new SlowField(Grid);

            CostModel = new RouteCostModel(Recon, Decoy, Threat)
            {
                ThreatWeight = threatWeight,
                AttractionWeight = attractionWeight,
                ExplorationNoise = explorationNoise
            };

            Pathfinder = new RoutePathfinder(Grid, CostModel);
            Space = new GridSpace(Grid, cellSize);
        }

        private void BuildEndpoints()
        {
            BaseCell = Grid.Index(Grid.Width / 2, 0);

            Nature = new NatureWave();
            Gates = GridWays.Gates(Grid);
            OpenGates = GridWays.ActiveGates(Gates.Count, 1, 10, seed);
            spawnCells.Clear();
            foreach (int g in OpenGates) spawnCells.AddRange(Gates[g]);
        }

        /// <summary>Rastgele bir giris hucresi secer.</summary>
        public int RandomSpawnCell()
        {
            if (spawnCells.Count == 0) return BaseCell;
            return spawnCells[UnityEngine.Random.Range(0, spawnCells.Count)];
        }
    }
}

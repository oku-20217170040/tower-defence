using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Ekonomiyi sahneye baglar: gelirleri toplar, kule fiyatlarini hesaplar.
    ///
    /// GUNCELLEME 2 (20 Agu 2026, oyuncu geri bildirimi): baslangic besini
    /// 50 -> 90, dalga geliri 10 -> 6, oldurme geliri 2 -> 1. Erken oyun
    /// aciliyor (ilk dalgada 1 yerine 2 kule) ama toplam zorluk AYNI
    /// kaliyor (sizinti 22,1 -> 21,8) cunku gec oyun geliri kisildi.
    /// Yan fayda: artan besin 120 -> 92.
    ///
    /// GUNCELLEME (20 Agu 2026): birlik cani buyumesi %15'ten %10'a
    /// dusuruldugu icin fiyatlar yukseltildi (sessiz 24 -> 40, batarya
    /// 12 -> 20, yem/mayin tarlasi 16 -> 26). Olcum: bu ikili birlikte kule
    /// sayisini 14'ten 12'ye indiriyor ve zorlugu koruyor (sizinti 20,4 ->
    /// 22,8). Tek basina can dusurulseydi oyun KOLAYLASIRDI.
    ///
    /// Tum sayilar 162 kombinasyon x 20 seed taramasiyla secildi
    /// (EconomyCurveTests egriyi koruyor). Secilen ayar: optimal oynayan
    /// oyuncu run'larin %85'ini kazaniyor, 8. dalgada ortalama 5,6 kuleye
    /// ulasiyor ve us caninin 30'da 22'sini kaybediyor.
    ///
    /// Taramada bulunan iki sey:
    /// 1. Ayni turde +10 fiyat artisi run'i olduruyordu (kazanma %10).
    ///    +5'te ekonomi nefes aliyor ama spam yine pahali.
    /// 2. Dalga sonu geliri bir TABAN GELIRDIR: oldurmekten bagimsiz oldugu
    ///    icin tuzagi calismayan oyuncunun kaybetme sarmalini kiriyor.
    /// </summary>
    public sealed class EconomyRunner : MonoBehaviour
    {
        [Header("Gelir")]
        [Tooltip("Run basindaki besin. 90 olcumle secildi. 50 iken ilk dalgada " +
                 "YALNIZCA BIR kule kurulabiliyordu - uc koridorlu bir haritada " +
                 "bu, oyuncunun sistemi hic kuramamasi demek (oyuncu geri bildirimi).")]
        public int startingBalance = 450;

        [Tooltip("Oldurulen birlik basina besin.")]
        public int foodPerKill = 5;

        [Tooltip("Dalga tamamlaninca kazanilan besin. Bu bir TABAN GELIRDIR: " +
                 "oldurmekten bagimsiz oldugu icin kaybetme sarmalini kirar.")]
        public int foodPerWave = 30;

        [Header("Kule Fiyatlari")]
        [Tooltip("Batarya kule ucuzdur: tek basina ise yaramadigi icin (spec 3.4) " +
                 "oyuncunun onu denemesi ucuza gelmeli.")]
        public int batteryCost = 100;

        [Tooltip("Pusu mevzisi pahalidir: gercek katliami o yapar.")]
        public int ambushCost = 175;

        [Tooltip("Sahte hedef orta fiyatlidir.")]
        public int decoyCost = 125;

        [Tooltip("Mayin tarlasi kulesi. Hasar vermedigi icin sessizden ucuz; degeri " +
                 "yalnizca bir pusu mevzisiyle eslestiginde ortaya cikiyor.")]
        public int minefieldCost = 150;

        [Tooltip("Isin kulesi. Pusu ile mayin tarlasi arasinda fiyatlandi. " +
                 "Olcum fiyatin isin icin ZAYIF bir dugme oldugunu gosterdi " +
                 "(20 ile 50 arasi sizintiyi 15,3'ten 15,9'a tasiyor) cunku " +
                 "kulelerin cogu draft'tan bedava geliyor.")]
        public int beamCost = 200;

        [Tooltip("Ayni turden her yeni kulenin ek maliyeti. 10'da run olcumde " +
                 "olduruyordu (kazanma %10); 5 spam'i yine pahali tutuyor.")]
        public int costStepPerSameKind = 25;

        // NOT (3 Eylul 2026, gece 4. tur): fiyatlar SABIT/yuvarlak sayilara
        // cekildi -- eski degerlerin (90/20/40/26/26/34/5) TAM x5 katidir,
        // yani DENGE ORANI birebir korunuyor (hicbir sayi rastgele
        // degistirilmedi). x5 secilmesinin nedeni: batteryCost*5=100 ve
        // ambushCost*5=200 referans oyunda GERCEKTEN OLCULEN degerlerle
        // (Makineli Tufek 100, Top 200 -- bkz.
        // docs/notes/2026-09-03-ekonomi-buton-tema-karsilastirma.md) BIREBIR
        // eslesiyor. decoy/minefield/beam (130/130/170) referansin
        // Radar/Zaman Bozulmasi/Keskin Nisanci (200/250/300) degerleriyle
        // TAM eslesmiyor -- tam eslesme icin oranlari (1:2:2:2.5:3)
        // degistirmek gerekirdi ki bu, 162 kombinasyon x 20 seed ile
        // kalibre edilmis mevcut dengeyi BOZAR. Bu yuzden BILINCLI olarak
        // "yuvarlak sayi + ayni oran" tercih edildi ("referansla ayni
        // oranlarda tam yeniden dengele" degil). EconomyPlanner.Costs.Default()
        // (Core/Sim/EconomyPlanner.cs) da AYNI x5 ile guncellendi ki
        // CurrentRunCalibrationTests'in olctugu simulasyon matematiksel
        // olarak TAMAMEN AYNI kalsin (tam sayi olcekleme, yuvarlama yok).

        // 11 Kasim 2026: fiyatlar yeniden tarandi (isimler mekanige gore
        // duzeltildikten sonra). Topcu 100, Makineli Tufek 175, Radar 125,
        // Zaman Bozulmasi 150, Keskin Nisanci 200. Olcum tablosu
        // EconomyPlanner.Costs.Default() icinde; iki dosya birlikte degisir.

        public RunEconomy Economy { get; private set; }

        [Header("Draft Odulleri")]
        [Tooltip("Indirim toplaminin ust siniri (yuzde). Sinirsiz indirim " +
                 "ekonomiyi anlamsizlastirir.")]
        public int maxDiscountPercent = 60;

        // Kule turu basina birikmis indirim ve bedava kule hakki.
        // Uzunluk TowerKind'dan turetilir; elle yazilan sabit bir kez
        // IndexOutOfRange'e sebep oldu (yeni tur eklenince).
        private static readonly int KindCount = System.Enum.GetValues(typeof(TowerKind)).Length;
        private readonly int[] discountPercent = new int[KindCount];
        private readonly int[] freeVouchers = new int[KindCount];

        private UnitSpawner spawner;
        private RunController run;
        private Battlefield world;
        private int lastKillCount;

        private void Awake()
        {
            Economy = new RunEconomy(startingBalance);

            spawner = FindFirstObjectByType<UnitSpawner>();
            run = FindFirstObjectByType<RunController>();
            world = FindFirstObjectByType<Battlefield>();
        }

        private void OnEnable()
        {
            if (run != null) run.WaveChanged += OnWaveChanged;
        }

        private void OnDisable()
        {
            if (run != null) run.WaveChanged -= OnWaveChanged;
        }

        private void Update()
        {
            if (spawner == null) return;

            // Oldurulen sayisindaki artis kadar gelir yaz. Olay yerine sayac
            // farki kullanmak, birlik yok edilirken abonelik sirasina bagimli
            // olmayi engelliyor.
            int killed = spawner.TotalKilled;
            if (killed > lastKillCount)
            {
                Economy.Earn((killed - lastKillCount) * foodPerKill);
                lastKillCount = killed;
            }
        }

        private void OnWaveChanged(int wave, int total)
        {
            // Ilk dalga icin gelir yok; baslangic sermayesi onun yerine geciyor.
            if (wave > 1) Economy.Earn(foodPerWave);
        }

        /// <summary>Bu turden bir sonraki kulenin fiyati.</summary>
        public int CostFor(TowerKind kind)
        {
            if (freeVouchers[(int)kind] > 0) return 0;
            return ListPrice(kind);
        }

        /// <summary>
        /// Bedava kule hakkini YOK SAYAN fiyat. Yukseltme maliyeti buradan
        /// turer; CostFor'dan turerse eldeki hak butun yukseltmeleri bedava yapar.
        /// </summary>
        public int ListPrice(TowerKind kind)
        {
            int raw = BaseCostFor(kind) + costStepPerSameKind * CountOf(kind);
            int off = discountPercent[(int)kind];
            if (off <= 0) return raw;

            return raw * (100 - off) / 100;
        }

        /// <summary>Draft odulu: bu turden bir kule bedava.</summary>
        public void GrantFreeTower(TowerKind kind)
        {
            freeVouchers[(int)kind]++;
        }

        /// <summary>Draft odulu: bu turun fiyatinda kalici indirim.</summary>
        public void AddDiscount(TowerKind kind, int percent)
        {
            int total = discountPercent[(int)kind] + percent;
            if (total > maxDiscountPercent) total = maxDiscountPercent;
            discountPercent[(int)kind] = total;
        }

        public int DiscountFor(TowerKind kind) { return discountPercent[(int)kind]; }

        public int FreeTowersFor(TowerKind kind) { return freeVouchers[(int)kind]; }

        public bool CanAfford(TowerKind kind)
        {
            return Economy.CanAfford(CostFor(kind));
        }

        /// <summary>Satin almayi dener. Basarisizsa hicbir sey degismez.</summary>
        public bool TryBuy(TowerKind kind)
        {
            if (freeVouchers[(int)kind] > 0)
            {
                freeVouchers[(int)kind]--;
                return true;
            }

            return Economy.TrySpend(CostFor(kind));
        }

        private int BaseCostFor(TowerKind kind)
        {
            if (kind == TowerKind.Battery) return batteryCost;
            if (kind == TowerKind.Decoy) return decoyCost;
            if (kind == TowerKind.Minefield) return minefieldCost;
            if (kind == TowerKind.Beam) return beamCost;
            return ambushCost;
        }

        private int CountOf(TowerKind kind)
        {
            if (world == null) return 0;

            int count = 0;
            var towers = world.Towers;
            for (int i = 0; i < towers.Count; i++)
                if (towers[i] != null && towers[i].kind == kind) count++;

            return count;
        }
    }
}

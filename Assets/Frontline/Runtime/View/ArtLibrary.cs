using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Harita gorsel temasi. 3 Eylul 2026 gece plani FAZ 1: "en az 1 yeni
    /// harita teması" talebi - ilk somut adim olarak Kar/Buz temasi
    /// eklendi. Varsayilan (Default) mevcut davranisin AYNISI kalir,
    /// yani hicbir mevcut sahne/test bu enum eklenince kirilmaz.
    /// </summary>
    public enum SceneryTheme
    {
        // Core LevelTheme ile AYNI sira.
        Default = 0,
        Snow = 1,
        Autumn = 2,
        Night = 3
    }

    /// <summary>
    /// Birlik ve kule gorsellerinin TEK bagli noktasi.
    ///
    /// Neden var: birlikler ve kuleler bugun kod ile uretilen dairelerle
    /// ciziliyor (PrimitiveSprites). Blender asset'leri gelince her yeri
    /// tek tek degistirmek yerine buraya baglanir; sprite atanmamis her tur
    /// eski daireye duser, yani asset'ler PARCA PARCA gelebilir ve oyun
    /// hicbir anda bozulmaz.
    ///
    /// Sahnede tek bir ornegi bulunur; UnitSpawner ve TowerPlacer onu
    /// Awake'te bulur. Bulamazlarsa hicbir sey degismez - daireler devam
    /// eder. Bu bilincli: gorsel katman oyunun calismasi icin ZORUNLU
    /// olmamali.
    /// </summary>
    public sealed class ArtLibrary : MonoBehaviour
    {
        [System.Serializable]
        public struct UnitArt
        {
            public UnitType type;
            public Sprite sprite;

            [Tooltip("Sprite'in hucre boyutuna orani. 0 ise spawner'in " +
                     "varsayilani kullanilir.")]
            public float scale;

            [Tooltip("Sprite'a uygulanacak renk. Alpha 0 ise sprite kendi " +
                     "renkleriyle cizilir (Blender render'i icin dogrusu bu).")]
            public Color tint;

            [Tooltip("3D birlik prefab'i (Prefabs3D/units). Doluysa sprite yerine bu " +
                     "kullanilir; bos ise sprite yolu (yedek).")]
            public GameObject prefab;
        }

        [System.Serializable]
        public struct TowerArt
        {
            public TowerKind kind;

            [Tooltip("DONEN ust yapi: namlu / anten / tabla.")]
            public Sprite sprite;

            [Tooltip("Sprite'in namlusu hangi yone cizilmis? Derece cinsinden " +
                     "duzeltme. Hazir asset paketlerinde her sayfa baska bir " +
                     "yon kullaniyor - top namluyu YUKARI, makineli SOLA " +
                     "ciziyor - ve tek bir kural hepsine uymuyor. " +
                     "0 = namlu asagi (-Y), 180 = yukari (+Y), 90 = sola (-X).")]
            public float rotationOffset;

            [Tooltip("SABIT kaide. Donmez. Bos birakilirsa kule yalnizca " +
                     "ust yapidan ibaret olur.")]
            public Sprite platform;

            [Tooltip("3 Eylul 2026: 3 kademeli yukseltme gorseli (Level 1/2/3). " +
                     "[0]=seviye1 (yoksa yukaridaki 'sprite' alanina duser), " +
                     "[1]=seviye2, [2]=seviye3. Bos veya kisa dizi -> o seviyede " +
                     "gorsel degismez (ArtLibrary'nin genel kurali: eksik asset " +
                     "oyunu bozmaz). Kaynak: Assets/Frontline/Art/TowerVariety, " +
                     "uretici tools/blender/generate_tower_variety_set.py.")]
            public Sprite[] levelTurrets;

            [Tooltip("Sprite'in hucre boyutuna orani. 0 ise placer'in " +
                     "varsayilani kullanilir.")]
            public float scale;

            [Tooltip("Alpha 0 ise sprite kendi renkleriyle cizilir.")]
            public Color tint;

            [Tooltip("3D SABIT kaide prefab'i (icinde 'Mount' bos objesi). Doluysa " +
                     "kule 3D kurulur; bos ise sprite yolu (yedek).")]
            public GameObject basePrefab;

            [Tooltip("3D DONEN taret prefab'lari: [0]=L1, [1]=L2, [2]=L3 (icinde " +
                     "'Muzzle' bos objesi, silahsiz turlerde yok).")]
            public GameObject[] levelTurretPrefabs;
        }

        /// <summary>
        /// Kule turune gore ATIS gorselleri: ucan mermi, namlu cakmasi ve
        /// carpma patlamasi. Kule sprite'lariyla ayni kural gecerli -
        /// atanmayan her sprite daireye duser, yani fx asset'leri de
        /// parca parca gelebilir.
        /// </summary>
        [System.Serializable]
        public struct FxArt
        {
            public TowerKind kind;

            [Tooltip("Ucan mermi. Isinda bos birakilir - isinin mermisi yok.")]
            public Sprite bullet;

            [Tooltip("Namlu ucundaki cakma.")]
            public Sprite muzzle;

            [Tooltip("Hedefte patlayan carpma efekti.")]
            public Sprite impact;

            [Tooltip("3D mermi prefab'i (namlu -Y yonunde). Bos ise sprite.")]
            public GameObject bulletPrefab;

            [Tooltip("3D namlu cakmasi prefab'i. Bos ise sprite.")]
            public GameObject muzzlePrefab;

            [Tooltip("3D carpma patlamasi prefab'i. Bos ise sprite.")]
            public GameObject impactPrefab;
        }

        [Tooltip("Tur basina birlik gorseli. Listede olmayan tur daireye duser.")]
        public UnitArt[] units;

        [Tooltip("Tur basina kule gorseli. Listede olmayan tur daireye duser.")]
        public TowerArt[] towers;

        [Tooltip("Tur basina atis gorselleri (mermi / namlu cakmasi / carpma).")]
        public FxArt[] fx;

        [Header("Us")]
        [Tooltip("Us sprite'i. Bos ise us cizilmez - oyun yine calisir.")]
        public Sprite baseSprite;

        [Tooltip("Kule seviye yildizi (fx_star). Bos ise kodla cizilen yildiz kullanilir.")]
        public Sprite starSprite;

        [Tooltip("Usun zemin katmani (halka yol + kapi rampasi). Yapiyla ayni " +
                 "kamerayla render edilir, iki kat genistir.")]
        public Sprite baseGroundSprite;

        [Tooltip("Usun hucre cinsinden genisligi. Us bir KULE degil bir " +
                 "YERDIR; 1 hucrede kule gibi durur.")]
        public float baseScale = 2.2f;

        [Tooltip("Alpha 0 ise sprite kendi renkleriyle cizilir.")]
        public Color baseTint;

        [Header("3D prefab'lar (bos ise sprite yolu)")]
        [Tooltip("3D us kalesi (icinde Door / Portcullis / HitFx / FlagTop bos objeleri).")]
        public GameObject basePrefab;

        [Tooltip("Us kapi parmakligi (Portcullis noktasina baglanir, yukari kalkar).")]
        public GameObject basePortcullisPrefab;

        [Tooltip("Eski kapi kanadi (kullanilmiyor; geriye uyumluluk).")]
        public GameObject baseGateLeafPrefab;

        [Tooltip("Usun vurulma patlamasi.")]
        public GameObject hitBurstPrefab;

        [Tooltip("Usun zemin katmani (halka yol + kapi rampasi).")]
        public GameObject baseGroundPrefab;

        [Tooltip("Kule kurulum/yukseltme tozu.")]
        public GameObject dustPrefab;

        [Tooltip("Birlik olum kivilcimi.")]
        public GameObject deathPrefab;

        [Tooltip("Yari saydam efekt malzemesi (Frontline/Fx): menzil halkasi, kubbe, radar dalgasi.")]
        public Material fxMaterial;

        [Tooltip("Zemine yatan menzil halkasi (yaricap 1 birim).")]
        public GameObject rangeRingPrefab;

        [Tooltip("Zaman bozulmasi kubbesi.")]
        public GameObject slowDomePrefab;

        [Tooltip("Radar dalgasi halkasi.")]
        public GameObject radarWavePrefab;

        [Tooltip("Yanan krater alevi.")]
        public GameObject craterFlamePrefab;

        [Tooltip("Dogal ortu: agaclar (kucuk, buyuk, cam), kayalar, kraterler, daglar.")]
        public GameObject[] treePrefabs;
        public GameObject[] rockPrefabs;
        public GameObject[] craterPrefabs;
        public GameObject[] mountainPrefabs;

        [Tooltip("Birlesik (yikilmaz) dekor: calilar, cicekler, cimen tutamlari, ucurumlar.")]
        public GameObject[] bushPrefabs;
        public GameObject[] flowerPrefabs;
        public GameObject[] grassPrefabs;
        public GameObject[] cliffPrefabs;

        [Tooltip("Gecilemez hucredeki koy esyasi (kuyu, kagni, korkuluk, ambar, cesme). Bos ise dag cizilir.")]
        public GameObject[] obstaclePrefabs;

        [Tooltip("Yel degirmeni kanatlari; kalenin MillHub noktasina takilir ve doner.")]
        public GameObject baseSailsPrefab;

        [Header("Koy cevresi (Aralik 2026 ikinci tur)")]
        [Tooltip("Tarlalar: koyun iki yanini ve guneyini doldurur.")]
        public GameObject[] farmPrefabs;
        [Tooltip("Bocek yuvasi: her girise bir tane.")]
        public GameObject nestPrefab;
        [Tooltip("2x2 hucrelik tahta kopru (yol Y boyunca).")]
        public GameObject bridgePrefab;
        [Tooltip("Parcacik malzemesi (Frontline/Particle): patlama, hava olaylari.")]
        public Material particleMaterial;
        [Tooltip("Mevsim paletleri: yalnizca doga ve us modellerine uygulanir.")]
        public Material snowToon;
        public Material autumnToon;

        /// <summary>Modelin malzemesini aktif mevsimin paletiyle degistirir.</summary>
        public void ApplyTheme(GameObject model)
        {
            Material m = theme == SceneryTheme.Snow ? snowToon : theme == SceneryTheme.Autumn ? autumnToon : null;
            if (m == null || model == null) return;
            foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = m;
        }

        [Header("Harita temasi")]
        [Tooltip("Aktif harita temasi. Default = mevcut davranis (degismedi). " +
                 "Snow secilirse SceneryView/GridTileRenderer buradaki kar " +
                 "renklerini kullanir - Blender dosemesi atanana kadar bu " +
                 "tema RENK TABANLI calisir (asset'ler parca parca gelebilir " +
                 "kurali, bkz. sinif basi aciklama).")]
        public SceneryTheme theme = SceneryTheme.Default;

        [Tooltip("Kar temasinda agac (comlu/karli) tint'i.")]
        public Color snowTreeTint = new Color(0.86f, 0.92f, 0.96f);

        [Tooltip("Kar temasinda kaya (buzlu) tint'i.")]
        public Color snowRockTint = new Color(0.78f, 0.85f, 0.93f);

        [Tooltip("Kar temasinda koridor (kar ustu pist) rengi.")]
        public Color snowCorridorColor = new Color(0.80f, 0.85f, 0.92f);

        [Tooltip("Kar temasinda kule kurulabilen serit rengi.")]
        public Color snowBuildStripColor = new Color(0.68f, 0.76f, 0.86f);

        [Tooltip("Kar temasinda gecilemez engel rengi.")]
        public Color snowBlockedColor = new Color(0.42f, 0.48f, 0.58f);

        private static ArtLibrary instance;

        /// <summary>Sahnedeki ornek; yoksa null (daireye dusulur).</summary>
        public static ArtLibrary Instance
        {
            get
            {
                if (instance == null) instance = FindFirstObjectByType<ArtLibrary>();
                return instance;
            }
        }

        private void Awake()
        {
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>
        /// Bu tur icin sprite var mi. Yoksa false doner ve cagiran taraf
        /// eski daire cizimini surdurur.
        /// </summary>
        public bool TryGetUnit(UnitType type, out UnitArt art)
        {
            if (units != null)
            {
                for (int i = 0; i < units.Length; i++)
                {
                    if (units[i].type != type || (units[i].sprite == null && units[i].prefab == null)) continue;

                    art = units[i];
                    return true;
                }
            }

            art = default;
            return false;
        }

        /// <summary>Bu kule turunun atis gorselleri. Yoksa false.</summary>
        public bool TryGetFx(TowerKind kind, out FxArt art)
        {
            if (fx != null)
            {
                for (int i = 0; i < fx.Length; i++)
                {
                    if (fx[i].kind != kind) continue;

                    art = fx[i];
                    return true;
                }
            }

            art = default;
            return false;
        }

        public bool TryGetTower(TowerKind kind, out TowerArt art)
        {
            if (towers != null)
            {
                for (int i = 0; i < towers.Length; i++)
                {
                    if (towers[i].kind != kind || (towers[i].sprite == null && towers[i].basePrefab == null)) continue;

                    art = towers[i];
                    return true;
                }
            }

            art = default;
            return false;
        }
    }
}

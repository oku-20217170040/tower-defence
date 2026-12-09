using System.Collections;
using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Birlik uretir. Dalga akisini artik RunController surer; bu sinif
    /// yalnizca "su kadar birligi bu canla cikar" emrini yerine getirir.
    /// </summary>
    public sealed class UnitSpawner : MonoBehaviour
    {
        public Battlefield world;
        public HomeBaseHealth homeBase;

        [Tooltip("Birlikler arasi spawn araligi (saniye).")]
        public float spawnInterval = 0.35f;

        [Header("Bilesim")]
        [Tooltip("Dalga bilesimi kullanilsin mi. Kapaliyken herkes piyadedir; " +
                 "eski davranisla karsilastirmak icin kapatilabilir.")]
        public bool useRoster = true;

        [Header("Gorunum")]
        public Color unitColor = new Color(0.85f, 0.82f, 0.75f);

        [Tooltip("Izci rengi. Turler BAKISTA ayirt edilebilmeli; ayirt " +
                 "edilemeyen tur oyuncu icin yok demektir.")]
        public Color scoutColor = new Color(0.55f, 0.9f, 0.95f);

        [Tooltip("Asker rengi. Buyuk ve koyu: yavas, cok canli ve gectigi " +
                 "koridoru orduya civileyen birlik.")]
        public Color soldierColor = new Color(0.75f, 0.35f, 0.3f);

        [Tooltip("Kralice rengi. En buyuk ve mor: usya varirsa ordunun " +
                 "kesif izini siler, yani oyuncunun butun ogretisi gider.")]
        public Color queenColor = new Color(0.7f, 0.4f, 0.85f);

        [Tooltip("Birlik capinin hucre boyutuna orani.")]
        [Range(0.1f, 1f)]
        public float unitScale = 0.55f;

        [Tooltip("Cizim sirasi. Kesif izi katmaninin ustunde olmali.")]
        public int sortingOrder = 20;

        public int AliveCount { get; private set; }

        /// <summary>Run boyunca oldurulen toplam birlik.</summary>
        public int TotalKilled { get; private set; }

        /// <summary>Run boyunca usya ulasan toplam birlik.</summary>
        public int TotalLeaked { get; private set; }

        /// <summary>
        /// Su anki dalgada isi bitmis birlik sayisi (olen + sizan).
        /// Arayuzdeki "kalan dusman" sayaci bunu kullanir. Sahada'dan
        /// farki: heniiz uretilmemis birlikler de kalan sayilir, yoksa
        /// dalganin basinda sayac 25 yerine 3 gorunur.
        /// </summary>
        public int WaveResolved { get; private set; }

        private void Awake()
        {
            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (homeBase == null) homeBase = FindFirstObjectByType<HomeBaseHealth>();
        }

        /// <summary>Su an uretilen dalga. Bilesim dalga numarasina bakar.</summary>
        private int currentWave = 1;

        /// <summary>Tek bir dalga uretir ve spawn bitene kadar bekler.</summary>
        public IEnumerator SpawnWave(int count, float hpPerUnit)
        {
            WaveResolved = 0;

            for (int i = 0; i < count; i++)
            {
                SpawnOne(hpPerUnit, PickProfile());
                yield return new WaitForSeconds(spawnInterval);
            }

            currentWave++;
        }

        /// <summary>
        /// Dalga bilesiminden bir tur secer. Paylarin toplami 1'den kucukse
        /// kalan pay piyadeye gider - simulatordeki PickProfile ile ayni
        /// kural (ikisi ayrisirsa olculen sey oynanan sey olmaz).
        /// </summary>
        private UnitProfile PickProfile()
        {
            if (!useRoster) return UnitProfile.Infantry();

            UnitMix[] roster = UnitRoster.Default();
            float roll = Random.value;
            float cursor = 0f;

            for (int i = 0; i < roster.Length; i++)
            {
                if (currentWave < roster[i].FirstWave) continue;
                if (roster[i].Share <= 0f) continue;

                cursor += roster[i].Share;
                if (roll < cursor) return roster[i].Profile;
            }

            return UnitProfile.Infantry();
        }

        [Tooltip("3D birlik modelinin hucreye orani (modeller 1 hucre = 1 birim olculu).")]
        public float unitModelScale = 1f;

        private void SpawnOne(float hpPerUnit, UnitProfile profile)
        {
            var go = new GameObject("Unit");
            go.transform.SetParent(transform, false);

            // Turler bakista ayirt edilebilmeli; ayirt edilemeyen tur
            // oyuncu icin yok demektir.
            //   izci   -> kucuk, acik mavi (hizli, kirilgan, kesfi tasir)
            //   asker  -> buyuk, koyu kirmizi (yavas, canli, izi civiler)
            float scale = unitScale;
            Color color = unitColor;
            string label = "Unit";

            if (profile.Type == UnitType.Scout)
            {
                scale *= 0.7f;
                color = scoutColor;
                label = "Unit_Scout";
            }
            else if (profile.Type == UnitType.Soldier)
            {
                scale *= 1.35f;
                color = soldierColor;
                label = "Unit_Soldier";
            }
            else if (profile.Type == UnitType.Queen)
            {
                scale *= 1.8f;
                color = queenColor;
                label = "Unit_Queen";
            }

            // Blender asset'i varsa o kullanilir; yoksa daire cizilir.
            // Boylece asset'ler PARCA PARCA gelebilir ve oyun hicbir anda
            // bozulmaz (bkz. ArtLibrary).
            Sprite sprite = PrimitiveSprites.Circle();
            ArtLibrary art = ArtLibrary.Instance;
            ArtLibrary.UnitArt entry;

            if (art != null && art.TryGetUnit(profile.Type, out entry))
            {
                sprite = entry.sprite;
                if (entry.scale > 0f) scale = entry.scale;

                // Alpha 0 = "sprite kendi renkleriyle cizilsin".
                color = entry.tint.a > 0f ? entry.tint : Color.white;
            }

            // 3D yolu: prefab varsa sprite yerine model (modeller zaten tur
            // basina boyutlu: 1 hucre = 1 birim, sprite carpanlari gecmez).
            GameObject prefab3D = null;
            if (art != null && art.TryGetUnit(profile.Type, out entry)) prefab3D = entry.prefab;
            if (prefab3D != null) scale = unitModelScale;

            float diameter = world.Space.CellSize * scale;
            go.transform.localScale = new Vector3(diameter, diameter, prefab3D != null ? diameter : 1f);
            go.name = label;

            if (prefab3D != null)
            {
                GameObject model = View3D.Attach(prefab3D, go.transform, "Model");
                go.AddComponent<UnitView3D>().Bind(world, model.transform,
                                                   profile.Type == UnitType.Flyer);
            }
            else
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = sortingOrder;
            }

            var health = go.AddComponent<UnitHealth>();
            var agent = go.AddComponent<UnitAgent>();
            agent.profile = profile;

            health.Initialize(hpPerUnit * profile.HpMultiplier);
            health.Died += OnUnitDied;
            agent.Finished += OnUnitFinished;

            if (agent.Initialize(world, world.RandomSpawnCell(), homeBase))
                AliveCount++;
            else
                Destroy(go);
        }

        private void OnUnitDied(UnitHealth health)
        {
            health.Died -= OnUnitDied;
            TotalKilled++;
            WaveResolved++;
        }

        private void OnUnitFinished(UnitAgent agent)
        {
            agent.Finished -= OnUnitFinished;

            // Usya varan birlik can eksiltir. Hasar burada verilir cunku
            // sizinti sayaci da burada tutulur; iki sayi ayni yerde kalmazsa
            // sessizce birbirinden kopar - bu hata bir kez yasandi.
            if (agent.ReachedBase)
            {
                TotalLeaked++;
                WaveResolved++;
                if (homeBase != null) homeBase.Damage(agent.damageToBase);
            }

            AliveCount--;
            if (AliveCount < 0) AliveCount = 0;
        }
    }
}

using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Usun gorseli ve VURULMA animasyonu.
    ///
    /// Neden gerekli (20 Agu dersi): "usya varan birlik can eksiltir"
    /// zinciri 104 test yesilken sessizce kopuktu, cunku ekranda usun
    /// vurulduguna dair HICBIR sey yoktu. Sayi arayuzde kucuk bir
    /// yazidir; oyuncu ona bakmiyorsa sizinti hic olmamis gibi gecer.
    /// Bu bilesen o geri bildirimi ekrana koyar - hem oyun hissi hem de
    /// runtime zincirinin canli oldugunun gozle dogrulanmasi.
    ///
    /// Uc kanaldan birden anlatir:
    ///   1. SARSINTI - kisa, sert, hemen soner (carpmanin kendisi)
    ///   2. KIRMIZI CAKMA - tek karelik degil, 0,25 sn sonen (fark edilir)
    ///   3. KALICI RENK - kalan cana gore us yesilden kirmiziya kayar
    ///      (oyuncu HUD'a bakmadan durumu bilir)
    ///
    /// Sprite atanmamissa hicbir sey cizilmez ve oyun aynen calisir -
    /// ArtLibrary kurali burada da gecerli.
    /// </summary>
    public sealed class HomeBaseView : MonoBehaviour
    {
        public Battlefield world;
        public HomeBaseHealth homeBase;

        [Tooltip("Us sprite'i. Bos ise ArtLibrary'den alinir.")]
        public Sprite sprite;

        [Tooltip("Usun hucre cinsinden genisligi. 0 ise ArtLibrary'deki deger.")]
        public float scale;

        [Tooltip("Cizim sirasi. BIRLIKLERIN USTUNDE olmali (birlik sirasi 20): " +
                 "usse yaklasan birlik binanin ARKASINA gecmeli ki iceri " +
                 "giriyor gibi gorunsun. 8 iken birlikler kalenin catisinda " +
                 "yuruyup usten kayboluyordu.")]
        public int sortingOrder = 24;

        [Tooltip("Us hucresinden YUKARI kaydirma (hucre). Us hucresi en alt " +
                 "sirada; sprite 2 hucreden genis oldugu icin ortalanirsa " +
                 "yarisi haritanin disinda kalir.")]
        public float verticalOffset = 0.6f;

        [Tooltip("Zemin katmani: halka yol + kapi rampasi. Birliklerin ALTINDA " +
                 "cizilir (birlikler ustunde yurur). Bos ise ArtLibrary'den alinir.")]
        public Sprite groundSprite;

        [Tooltip("Zemin katmaninin cizim sirasi: kesif ortusunun ustu, " +
                 "kulelerin ve birliklerin alti.")]
        public int groundSortingOrder = 11;

        [Tooltip("Vurulunca sarsinti genligi (hucre orani).")]
        public float shakeAmplitude = 0.12f;

        [Tooltip("Sarsintinin suresi. Kisa olmali; uzun sarsinti oyunu " +
                 "sarhos gosteriyor.")]
        public float shakeSeconds = 0.18f;

        [Tooltip("Vurulma cakmasinin suresi.")]
        public float flashSeconds = 0.25f;

        private SpriteRenderer spriteRenderer;
        private Sprite impactSprite;
        private Vector2 anchor;
        private Color baseColor = Color.white;
        private SpriteRenderer groundRenderer;
        private float flashTimer;
        private float shakeTimer;
        private int lastHp = int.MinValue;
        private float worldScale = 1f;

        // 3D yolu (ArtLibrary.basePrefab): kale modeli + zemin + kapi parmakligi.
        private GameObject castle;
        private GameObject ground3D;
        private Transform portcullis;
        private Transform hitFx;
        private Transform sails;
        private Vector3 portcullisRest;
        private float gateClock = -1f;
        private ArtLibrary art3D;

        /// <summary>3D us gorseli aktif mi.</summary>
        public bool Is3D { get { return castle != null; } }

        private void Awake()
        {
            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (homeBase == null) homeBase = FindFirstObjectByType<HomeBaseHealth>();

            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

            ArtLibrary art = ArtLibrary.Instance;
            if (art != null)
            {
                if (sprite == null) sprite = art.baseSprite;
                if (groundSprite == null) groundSprite = art.baseGroundSprite;
                if (scale <= 0f) scale = art.baseScale;
                if (art.baseTint.a > 0f) baseColor = art.baseTint;

                // Usun vurulma patlamasi bataryanin carpma efektidir:
                // ikisi de "agir bir sey carpti" der, ikinci bir asset
                // uretmek gereksiz.
                ArtLibrary.FxArt fxArt;
                if (art.TryGetFx(TowerKind.Battery, out fxArt)) impactSprite = fxArt.impact;
            }

            if (scale <= 0f) scale = 2.2f;

            art3D = art;
            if (art != null && art.basePrefab != null)
            {
                Build3D(art);
                sprite = null;
            }

            spriteRenderer.sprite = sprite;
            spriteRenderer.color = baseColor;
            spriteRenderer.sortingOrder = sortingOrder;
            spriteRenderer.enabled = sprite != null;

            // Zemin katmani AYRI bir nesnedir (cocuk degil): us vurulunca
            // yapi sarsilir ama yol sarsilmamali.
            if (castle != null)
            {
                // 3D zemin Build3D'de kuruldu.
            }
            else if (groundSprite != null)
            {
                var groundGo = new GameObject("HomeBaseGround");
                groundGo.transform.SetParent(transform.parent, false);
                groundRenderer = groundGo.AddComponent<SpriteRenderer>();
                groundRenderer.sprite = groundSprite;
                groundRenderer.sortingOrder = groundSortingOrder;
            }

            if (world != null)
            {
                world.WorldRebuilt += Place;
                if (world.Grid != null) Place();
            }

            if (homeBase != null)
            {
                homeBase.Changed += OnHealthChanged;
                homeBase.Emptied += OnEmptied;
                lastHp = homeBase.CurrentHp;
            }
        }

        private void OnDestroy()
        {
            if (world != null) world.WorldRebuilt -= Place;

            if (homeBase != null)
            {
                homeBase.Changed -= OnHealthChanged;
                homeBase.Emptied -= OnEmptied;
            }
        }

        private void Build3D(ArtLibrary art)
        {
            castle = View3D.Attach(art.basePrefab, transform, "Castle");
            art.ApplyTheme(castle);

            Transform p = View3D.FindByPrefix(castle.transform, "Portcullis");
            if (p != null)
            {
                portcullis = p;
                if (art.basePortcullisPrefab != null)
                    View3D.Attach(art.basePortcullisPrefab, p, "PortcullisModel");
                portcullisRest = p.localPosition;
            }
            hitFx = View3D.FindByPrefix(castle.transform, "HitFx");

            Transform hub = View3D.FindByPrefix(castle.transform, "MillHub");
            if (hub != null && art.baseSailsPrefab != null)
            {
                sails = new GameObject("Sails").transform;
                sails.SetParent(castle.transform, false);
                sails.position = hub.position;
                View3D.Attach(art.baseSailsPrefab, sails, "SailsModel");
            }

            if (art.baseGroundPrefab != null)
            {
                ground3D = Object.Instantiate(art.baseGroundPrefab, transform.parent);
                ground3D.name = "HomeBaseGround3D";
                art.ApplyTheme(ground3D);
            }
        }

        /// <summary>
        /// Kapi parmakligini kaldirir (birlik giriyor): 0,15 sn yukari,
        /// bekle, 0,2 sn asagi. 3D disinda bir sey yapmaz.
        /// </summary>
        public void OpenGate()
        {
            if (portcullis != null) gateClock = 0f;
        }

        private void UpdateGate()
        {
            if (portcullis == null || gateClock < 0f) return;
            gateClock += Time.deltaTime;
            const float up = 0.15f, hold = 0.35f, down = 0.2f;
            float k;
            if (gateClock < up) k = gateClock / up;
            else if (gateClock < up + hold) k = 1f;
            else if (gateClock < up + hold + down) k = 1f - (gateClock - up - hold) / down;
            else { k = 0f; gateClock = -1f; }
            portcullis.localPosition = portcullisRest + new Vector3(0f, 0f, -0.42f * k);
        }

        /// <summary>Us, haritanin us hucresine oturur.</summary>
        private void Place()
        {
            if (world == null || world.Grid == null) return;

            if (castle != null)
            {
                // 3D: model merkezi us hucresinin CenterUp (1,2) hucre ustunde;
                // kapi (Door) BaseGateGeometry.Door ile ayni noktaya duser.
                float cell = world.Space.CellSize;
                anchor = world.BaseAnchor
                         + Vector2.up * (BaseGateGeometry.CenterUp * cell);
                transform.position = anchor;
                worldScale = cell;
                transform.localScale = new Vector3(cell, cell, cell);
                if (ground3D != null)
                {
                    ground3D.transform.position = anchor;
                    ground3D.transform.localScale = new Vector3(cell, cell, cell);
                }
                ClearReservedScenery();
                return;
            }

            anchor = world.Space.CellToWorld(world.BaseCell)
                     + Vector2.up * (verticalOffset * world.Space.CellSize);
            transform.position = anchor;

            worldScale = world.Space.CellSize * scale;
            transform.localScale = new Vector3(worldScale, worldScale, 1f);

            if (groundRenderer != null)
            {
                // Iki katman ayni kamerayla render edildi; ayni merkez ve
                // ayni olcekle ust uste tam oturur (zemin dosyasi 2 kat genis).
                groundRenderer.transform.position = anchor;
                groundRenderer.transform.localScale = new Vector3(worldScale, worldScale, 1f);
            }

            ClearReservedScenery();
        }

        /// <summary>
        /// Usse ait alandaki (halka yol + kapi onu) agac ve kayalari kaldirir:
        /// yolun ustunde ortu durmamali. Odul VERMEZ - oyuncu yikmadi.
        /// </summary>
        private void ClearReservedScenery()
        {
            if (world.Scenery == null) return;

            SceneryRewardRunner.Suppressed = true;
            try
            {
                for (int cell = 0; cell < world.Grid.CellCount; cell++)
                {
                    if (!world.Scenery.IsStanding(cell)) continue;
                    if (IsReservedCell(world, cell)) world.DamageScenery(cell, float.MaxValue);
                }
            }
            finally
            {
                SceneryRewardRunner.Suppressed = false;
            }
        }

        /// <summary>Bu hucre usse mi ait (kule kurulamaz, ortu durmaz).</summary>
        public static bool IsReservedCell(Battlefield world, int cell)
        {
            if (world == null || world.Grid == null) return false;

            float dx = world.Grid.X(cell) - world.Grid.X(world.BaseCell);
            float dy = world.Grid.Y(cell) - world.Grid.Y(world.BaseCell);
            if (world.Planned) dx += 0.5f;   // koy iki hucrelik yolun ortasinda (BaseAnchor)
            return BaseGateGeometry.IsReserved(dx, dy);
        }

        private void OnHealthChanged(int hp)
        {
            bool damaged = lastHp > int.MinValue && hp < lastHp;
            lastHp = hp;

            if (!damaged) return;

            flashTimer = flashSeconds;
            shakeTimer = shakeSeconds;
            ScreenShake.Kick(ScreenShake.BaseHitKick);
            Frontline.Runtime.Audio.AudioManager.Instance.PlaySfx(
                Frontline.Runtime.Audio.AudioManager.BaseHit);

            if (castle != null)
            {
                Vector3 at = hitFx != null ? hitFx.position : (Vector3)anchor;
Blast.Hit(at, worldScale * 0.9f, new Color(1f, 0.62f, 0.3f));
                return;
            }

            // Patlama usun KENARINDA dogar, tam ortasinda degil: birlik
            // cepheden carpar ve efekt cekirdegi ortmemeli.
            Vector2 hitPoint = anchor + new Vector2(
                Random.Range(-0.35f, 0.35f), Random.Range(0.15f, 0.45f)) * worldScale;

            FxBurst.Impact(impactSprite, hitPoint, worldScale * 0.45f,
                           new Color(1f, 0.55f, 0.25f, 0.95f), 0.28f, sortingOrder + 6);
        }

        /// <summary>Us dustu: buyuk, yavas, tek bir patlama.</summary>
        private void OnEmptied()
        {
            if (castle != null)
            {
Blast.Fireball(hitFx != null ? hitFx.position : (Vector3)anchor, worldScale * 1.9f, true);
                return;
            }

            FxBurst.Impact(impactSprite, anchor, worldScale * 1.4f,
                           new Color(1f, 0.35f, 0.15f, 1f), 0.9f, sortingOrder + 6);
        }

        private void Update()
        {
            if (castle != null)
            {
                UpdateGate();
                if (sails != null) sails.localRotation = Quaternion.Euler(0f, Time.time * 28f % 360f, 0f);
                if (shakeTimer > 0f)
                {
                    shakeTimer -= Time.deltaTime;
                    float k3 = Mathf.Clamp01(shakeTimer / shakeSeconds);
                    float amp3 = shakeAmplitude * worldScale * k3;
                    transform.position = anchor + new Vector2(Random.Range(-amp3, amp3), Random.Range(-amp3, amp3));
                }
                else transform.position = anchor;
                return;
            }

            if (spriteRenderer == null || sprite == null) return;
            if (world == null || world.Grid == null) return;

            // Kalan cana gore kalici renk: tam candayken kendi rengi,
            // bitmeye yakinken kirmizi. Oyuncu HUD'a bakmadan bilir.
            float healthy = 1f;
            if (homeBase != null && homeBase.maxHp > 0)
                healthy = Mathf.Clamp01(homeBase.CurrentHp / (float)homeBase.maxHp);

            Color color = Color.Lerp(new Color(0.85f, 0.25f, 0.20f), baseColor,
                                     Mathf.Sqrt(healthy));

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                float k = Mathf.Clamp01(flashTimer / flashSeconds);
                color = Color.Lerp(color, new Color(1f, 0.75f, 0.6f), k);
            }

            spriteRenderer.color = color;

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                float k = Mathf.Clamp01(shakeTimer / shakeSeconds);
                float amp = shakeAmplitude * worldScale * k;

                transform.position = anchor + new Vector2(
                    Random.Range(-amp, amp), Random.Range(-amp, amp));
            }
            else
            {
                transform.position = anchor;
            }
        }
    }
}

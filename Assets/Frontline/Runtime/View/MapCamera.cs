using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Harita icinde gezinme: surukle-kaydir ve yakinlastir.
    ///
    /// Neden gerekli: harita 20'den 30 satira cikti (23 Agu) ve artik
    /// ekrana sigmiyor. Hepsini kadraja sokmak da bir secenekti ama
    /// telefonda hucreler okunamayacak kadar kuculuyordu - dikey tutuslu
    /// bir oyunda GENISLIK ekrani belirler, yukseklik gezilir.
    ///
    /// KAYDIRMA ILE YERLESTIRME AYRIMI (bu sinifin asil zorlugu):
    /// tek parmakla suruklemek kaydirir, dokunup birakmak kule kurar.
    /// Ikisi ayni parmakla yapildigi icin esik gerekiyor - basildigi
    /// yerden `dragThreshold` pikselden fazla uzaklasan hareket
    /// KAYDIRMADIR ve TowerPlacer o dokunusu yok sayar (bkz.
    /// <see cref="DraggedSincePress"/>). Esik olmadan haritayi her
    /// kaydirisinda istemedigin yere kule kuruluyor.
    ///
    /// Kamera sinirlari haritanin disina TASMAZ: bos zemine bakmak
    /// oyuncuya nerede oldugunu unutturuyor. Bir eksende gorunum
    /// haritadan buyukse o eksende ortalanir.
    /// </summary>
    public sealed class MapCamera : MonoBehaviour
    {
        public Battlefield world;
        public Camera targetCamera;

        [Tooltip("Kadrajda en az kac hucre YUKSEKLIK gorunecek (en yakin " +
                 "zoom). Cok kucultmek oyuncuyu haritada kaybediyor.")]
        public float minVisibleCells = 10f;

        [Tooltip("Acilista kadrajin genisligi kac hucre olsun. Dikey " +
                 "tutuslu oyunda genislik sabittir; 0 ise haritanin tam " +
                 "genisligi kullanilir.")]
        public float startVisibleWidthCells;

        [Tooltip("Bir dokunusun kaydirma sayilmasi icin gereken piksel. " +
                 "Bunun altindaki hareket kule kurma dokunusudur.")]
        public float dragThreshold = 12f;

        [Tooltip("Fare tekerlegi hassasiyeti. KULLANILMIYOR: zoom artik iki " +
                 "kademeli (bkz. narrowWidthCells).")]
        public float wheelZoomSpeed = 3f;

        [Header("Iki kademeli zoom (11 Kasim 2026)")]
        [Tooltip("GENIS kademe: kadrajin genisligi kac hucre. 0 = haritanin " +
                 "tam genisligi.")]
        public float wideWidthCells;

        [Tooltip("DAR kademe: kadrajin genisligi kac hucre. Genisin biraz " +
                 "darligi - cok yakin olmamali, yoksa sikiyor.")]
        public float narrowWidthCells = 9.5f;

        [Tooltip("Kademe degisiminin yumusama suresi (saniye).")]
        public float zoomSmoothSeconds = 0.18f;

        [Tooltip("Kistirma hareketinin kademe degistirmesi icin parmak " +
                 "araliginin ne kadar degismesi gerekir (oran).")]
        public float pinchSwitchRatio = 1.15f;

        /// <summary>Su an DAR kademede mi (false = genis).</summary>
        public bool IsNarrow { get; private set; }

        private float targetSize;
        private float sizeVelocity;
        private bool pinchSwitched;

        [Tooltip("Kenarlarda birakilacak pay (dunya birimi).")]
        public float padding = 0.25f;

        /// <summary>
        /// Sahnedeki ornek. TowerPlacer bunu bulur; bulamazsa
        /// yerlestirme eskisi gibi calisir - gezinme katmani oyunun
        /// calismasi icin ZORUNLU olmamali.
        /// </summary>
        public static MapCamera Instance { get; private set; }

        /// <summary>
        /// Bu dokunus basildigindan beri esigi asti mi. TowerPlacer
        /// buna bakar: kaydirma biten parmak kule kurmamali.
        /// </summary>
        public bool DraggedSincePress { get; private set; }

        private Vector3 grabWorld;
        private Vector2 pressScreen;
        private bool dragging;
        private float pinchStartDistance;
        private float pinchStartSize;

        /// <summary>
        /// ResetView'in en son hangi en-boy oraniyla hesaplandigi.
        /// Oran degisirse kadraj yeniden kurulmali - aksi halde kamera
        /// eski orana gore hesaplanmis bir orthographicSize ile kalir ve
        /// haritanin kenarlari ekran disinda olur. Editorde Game view
        /// cozunurlugu degistirilince, cihazda ekran dondurulunce olur.
        /// </summary>
        private float fittedAspect;

        private void Awake()
        {
            Instance = this;

            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (targetCamera == null) targetCamera = Camera.main;

            if (world != null)
            {
                world.WorldRebuilt += ResetView;
                if (world.Grid != null) ResetView();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (world != null) world.WorldRebuilt -= ResetView;
        }

        /// <summary>
        /// Acilis kadraji: genislik haritayi doldurur ve kamera USUN
        /// oldugu alta oturur. Oyuncu kendi ussunu gormeden basliyorsa
        /// ilk dalgada nereye bakacagini bilemiyor.
        /// </summary>
        public void ResetView()
        {
            if (world == null || world.Grid == null || targetCamera == null) return;

            targetCamera.orthographic = true;

            // Acilis DAR kademede: objeler okunur boyutta olsun (2 Eylul
            // geri bildirimi), oyuncu isterse genise acar.
            IsNarrow = true;
            targetSize = SizeForLevel(IsNarrow);
            targetCamera.orthographicSize = targetSize;
            sizeVelocity = 0f;
            fittedAspect = Aspect();

            Vector2 bottom = new Vector2(0f, world.Space.Origin.y);
            MoveTo(bottom);
        }

        /// <summary>
        /// En-boy orani degistiyse kadraji yeniden kurar. Esik %1: kayan
        /// nokta gurultusu yuzunden her karede ResetView cagirmak
        /// oyuncunun kaydirmasini surekli geri alirdi.
        /// </summary>
        private void RefitIfAspectChanged()
        {
            float aspect = Aspect();
            if (fittedAspect <= 0f) { ResetView(); return; }

            if (Mathf.Abs(aspect - fittedAspect) > fittedAspect * 0.01f)
                ResetView();
        }

        /// <summary>
        /// Bir kademenin kamera boyutu. Dikey tutusta GENISLIK sabittir;
        /// boyut genislikten ve en-boy oranindan turetilir.
        /// </summary>
        private float SizeForLevel(bool narrow)
        {
            float wide = wideWidthCells > 0f ? wideWidthCells : world.Grid.Width;
            float cells = narrow ? Mathf.Min(narrowWidthCells, wide) : wide;
            return ClampSize(cells * world.Space.CellSize * 0.5f / Aspect());
        }

        /// <summary>Kademeyi degistirir; gecis yumusak olur.</summary>
        public void SetZoomLevel(bool narrow)
        {
            IsNarrow = narrow;
            targetSize = SizeForLevel(narrow);
        }

        private void ApplyZoomSmoothing()
        {
            if (targetSize <= 0f) return;

            float current = targetCamera.orthographicSize;
            if (Mathf.Abs(current - targetSize) < 0.001f) return;

            // Oyun hizi (x2, duraklat) kamerayi etkilememeli.
            float next = Mathf.SmoothDamp(current, targetSize, ref sizeVelocity,
                                          zoomSmoothSeconds, Mathf.Infinity, Time.unscaledDeltaTime);
            targetCamera.orthographicSize = next;
            MoveTo(transform.position);
        }

        private float Aspect()
        {
            float aspect = targetCamera.aspect;
            return aspect > 0f ? aspect : 9f / 16f;
        }

        private void Update()
        {
            if (world == null || world.Grid == null || targetCamera == null) return;

            RefitIfAspectChanged();

            if (Input.touchCount >= 2) HandlePinch();
            else HandleDragAndWheel();

            ApplyZoomSmoothing();
        }

        private void HandleDragAndWheel()
        {
            pinchStartDistance = 0f;

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f)
                SetZoomLevel(wheel > 0f);   // ileri = yaklas (dar), geri = genis

            if (Input.GetMouseButtonDown(0))
            {
                pressScreen = Input.mousePosition;
                grabWorld = ScreenToWorld(Input.mousePosition);
                dragging = true;
                DraggedSincePress = false;
                return;
            }

            if (Input.GetMouseButtonUp(0))
            {
                dragging = false;
                return;
            }

            if (!dragging || !Input.GetMouseButton(0)) return;

            if (!DraggedSincePress &&
                Vector2.Distance(pressScreen, Input.mousePosition) > dragThreshold)
                DraggedSincePress = true;

            if (!DraggedSincePress) return;

            // Kaydirma noktayi PARMAGA yapistirir: basilan dunya noktasi
            // parmagin altinda kalir. Sabit hizli kaydirma daha basit
            // olurdu ama harita parmagin altindan kayiyormus gibi durur.
            Vector3 now = ScreenToWorld(Input.mousePosition);
            MoveTo((Vector2)transform.position - (Vector2)(now - grabWorld));
        }

        private void HandlePinch()
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);

            // Iki parmak degdigi anda dokunus artik kule kurmaz.
            DraggedSincePress = true;
            dragging = false;

            float distance = Vector2.Distance(a.position, b.position);

            if (pinchStartDistance <= 0f || a.phase == TouchPhase.Began || b.phase == TouchPhase.Began)
            {
                pinchStartDistance = distance;
                pinchStartSize = targetCamera.orthographicSize;
                pinchSwitched = false;
                return;
            }

            if (distance <= 1f || pinchSwitched) return;

            // Iki kademe: parmaklar yeterince acilinca DAR, kapaninca GENIS.
            // Bir harekette en fazla bir gecis - yoksa esikte titrer.
            float ratio = distance / pinchStartDistance;
            if (ratio >= pinchSwitchRatio) { SetZoomLevel(true); pinchSwitched = true; }
            else if (ratio <= 1f / pinchSwitchRatio) { SetZoomLevel(false); pinchSwitched = true; }
        }

        private Vector3 ScreenToWorld(Vector3 screen)
        {
            // Zemin noktasi (z = 0). Perspektif kamerada da dogru: GridPick
            // ekran isinini zeminle kesistirir.
            Vector2 ground;
            if (!GridPick.ScreenToGround(targetCamera, screen, this.world.Heights, out ground))
                return grabWorld;
            return new Vector3(ground.x, ground.y, 0f);
        }

        /// <summary>Kamerayi harita sinirlari icinde kalacak sekilde tasir.</summary>
        private void MoveTo(Vector2 center)
        {
            float halfHeight = targetCamera.orthographicSize;
            float halfWidth = halfHeight * Aspect();

            Vector2 clamped = ClampCenter(center, world.Space.Origin,
                                          world.Space.WorldWidth, world.Space.WorldHeight,
                                          halfWidth - padding, halfHeight - padding);

            transform.position = new Vector3(clamped.x, clamped.y, transform.position.z);
        }

        private float ClampSize(float size)
        {
            float aspect = Aspect();

            // Ust sinir: haritanin tamami. Daha genise acmak bos zemin
            // gostermekten baska bir sey yapmaz.
            // Dikey tutusta genislik belirleyicidir: en genis kademe haritanin
            // TAM GENISLIGINI gosterir (yukseklik gezilir). RequiredOrthographicSize
            // haritanin tamamini sigdirir; ikisinden kucuk olan ust sinirdir.
            float fullWidth = world.Space.WorldWidth * 0.5f / aspect;
            float max = Mathf.Min(world.Space.RequiredOrthographicSize(aspect), fullWidth);
            if (max <= 0f) max = fullWidth;
            float min = minVisibleCells * world.Space.CellSize * 0.5f;

            if (min > max) min = max;
            return Mathf.Clamp(size, min, max);
        }

        /// <summary>
        /// Kamera merkezini harita dikdortgeninin icinde tutar.
        /// Gorunum bir eksende haritadan genisse o eksende ORTALANIR -
        /// aksi halde kamera kenara yapisip haritanin yarisini bos
        /// birakirdi.
        ///
        /// Saf fonksiyon: kamerasiz test edilebilsin diye disarida
        /// (bkz. MapCameraTests).
        /// </summary>
        public static Vector2 ClampCenter(Vector2 center, Vector2 origin,
                                          float worldWidth, float worldHeight,
                                          float halfWidth, float halfHeight)
        {
            float minX = origin.x + halfWidth;
            float maxX = origin.x + worldWidth - halfWidth;
            float minY = origin.y + halfHeight;
            float maxY = origin.y + worldHeight - halfHeight;

            float x = minX > maxX ? origin.x + worldWidth * 0.5f : Mathf.Clamp(center.x, minX, maxX);
            float y = minY > maxY ? origin.y + worldHeight * 0.5f : Mathf.Clamp(center.y, minY, maxY);

            return new Vector2(x, y);
        }
    }
}

using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Harita icinde gezinme: surukle-kaydir, iki kademeli zoom ve (perspektif
    /// modda) sinirli yaw donusu.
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
    /// PERSPEKTIF (3D dunya spec'i, 9 Aralik 2026, bolum 2): kamera zemindeki
    /// bir odak noktasi etrafinda kurulur, matematik saf
    /// <see cref="CameraRigMath"/> icindedir. Kademe = odak satirinda gorunen
    /// zemin genisligi (dar 9,5 hucre, genis haritanin tam genisligi); kademe
    /// degisince mesafe ve egim birlikte yumusar. Yaw +-maxYaw ile sinirli.
    /// <see cref="perspective"/> = false eski ortografik davranisa doner
    /// (bir surum boyunca geri donus noktasi).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class MapCamera : MonoBehaviour
    {
        public Battlefield world;
        public Camera targetCamera;

        [Tooltip("Kadrajda en az kac hucre YUKSEKLIK gorunecek (en yakin " +
                 "zoom). Cok kucultmek oyuncuyu haritada kaybediyor. " +
                 "Yalnizca ortografik mod.")]
        public float minVisibleCells = 10f;

        [Tooltip("Bir dokunusun kaydirma sayilmasi icin gereken piksel. " +
                 "Bunun altindaki hareket kule kurma dokunusudur.")]
        public float dragThreshold = 12f;

        [Header("Uc kademe (11 Aralik 2026)")]
        [Tooltip("Kademe degisiminin yumusama suresi (saniye).")]
        public float zoomSmoothSeconds = 0.18f;

        [Tooltip("Kistirma hareketinin kademe degistirmesi icin parmak " +
                 "araliginin ne kadar degismesi gerekir (oran).")]
        public float pinchSwitchRatio = 1.15f;

        [Header("Perspektif kamera (3D dunya, 9 Aralik 2026)")]
        [Tooltip("false = eski ortografik kamera (geri donus bayragi).")]
        public bool perspective = true;

        [Tooltip("Dikey gorus acisi (derece). Dar FOV = az bozulma. Kademe " +
                 "tablosu CameraTiers'ta.")]
        public float fieldOfView = CameraTiers.FieldOfView;

        [Tooltip("Yaw siniri (derece, iki yone).")]
        public float maxYaw = CameraTiers.MaxYaw;

        [Tooltip("Harita kenarindan kac hucre otesi gorunebilir.")]
        public float overshootCells = 2f;

        [Tooltip("Iki parmak bu kadar derece donerse hareket DONMEYE kilitlenir.")]
        public float rotateGestureDegrees = 8f;

        [Tooltip("Sag tikla surukleyince piksel basina yaw (derece).")]
        public float mouseYawDegreesPerPixel = 0.25f;

        [Tooltip("Cift dokunma araligi (saniye): yaw'i sifirlar.")]
        public float doubleTapSeconds = 0.3f;

        [Tooltip("Sis/far/golge kameranin mesafesine gore ayarlansin (CameraTiers formulleri).")]
        public bool fogFollowsCamera = true;

        /// <summary>Su anki kademe (Yakin / Oyun / Taktik).</summary>
        public CameraTier Tier { get; private set; } = CameraTiers.Opening;

        /// <summary>Kamera - odak mesafesi (dunya birimi).</summary>
        public float Distance => distance;

        /// <summary>Kademe degisince tetiklenir (UI ipucu, test).</summary>
        public event System.Action<CameraTier> TierChanged;

        private static System.Reflection.PropertyInfo shadowDistanceProp;
        private static bool shadowDistanceLooked;
        private static float originalShadowDistance = float.NaN;

        /// <summary>Perspektif modda zemindeki odak noktasi.</summary>
        public Vector2 Focus => focus;

        /// <summary>Perspektif modda yaw (derece).</summary>
        public float Yaw => yaw;

        // Ekran sarsintisi (ScreenShake): odak/sinir hesabi bozulmasin diye
        // ofset taban konumun USTUNE, her karenin sonunda uygulanir.
        private Vector3 basePosition;
        private Vector3 shakeApplied;

        private static readonly int NoFogId = Shader.PropertyToID("_FL_NoFog");

        private float targetSize;
        private float sizeVelocity;
        private bool pinchSwitched;

        // Perspektif durumu
        private Vector2 focus;
        private float distance, targetDistance, distanceVelocity;
        private float pitch, targetPitch, pitchVelocity;
        private float yaw;

        private enum PinchMode { None, Zoom, Rotate }
        private PinchMode pinchMode;
        private float pinchStartAngle;
        private float rotateBaseAngle;
        private float rotateBaseYaw;

        private bool rightDragging;
        private float rightDragStartX;
        private float rightDragStartYaw;

        private float lastTapTime = -10f;
        private Vector2 lastTapScreen;

        [Tooltip("Kenarlarda birakilacak pay (dunya birimi). Yalnizca ortografik.")]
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
        /// eski orana gore hesaplanmis bir boyutla kalir ve haritanin
        /// kenarlari ekran disinda olur. Editorde Game view cozunurlugu
        /// degistirilince, cihazda ekran dondurulunce olur.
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
            RestoreShadowDistance();
            if (Instance == this) Instance = null;
            if (world != null) world.WorldRebuilt -= ResetView;
        }

        /// <summary>
        /// Acilis kadraji: DAR kademe ve kamera USUN oldugu alta oturur.
        /// Oyuncu kendi ussunu gormeden basliyorsa ilk dalgada nereye
        /// bakacagini bilemiyor.
        /// </summary>
        public void ResetView()
        {
            if (world == null || world.Grid == null || targetCamera == null) return;

            // Acilis OYUN kademesinde (13 hucre, 58 derece): "kamera cok
            // yakin" geri bildirimi; Yakin kademe oyuncunun istegine kalir.
            Tier = CameraTiers.Opening;
            fittedAspect = Aspect();

            if (perspective)
            {
                targetCamera.orthographic = false;
                targetCamera.fieldOfView = fieldOfView;

                targetDistance = distance = DistanceForTier(Tier);
                targetPitch = pitch = PitchForTier(Tier);
                distanceVelocity = pitchVelocity = 0f;
                yaw = 0f;

                MoveTo(new Vector2(0f, world.Space.Origin.y));
                return;
            }

            targetCamera.orthographic = true;
            targetSize = SizeForTier(Tier);
            targetCamera.orthographicSize = targetSize;
            sizeVelocity = 0f;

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

        /// <summary>Bir kademenin odak satirinda gosterdigi genislik (hucre).</summary>
        private float WidthCellsForTier(CameraTier tier)
        {
            return CameraTiers.WidthCells(tier);
        }

        /// <summary>
        /// Bir kademenin ortografik kamera boyutu. Dikey tutusta GENISLIK
        /// sabittir; boyut genislikten ve en-boy oranindan turetilir.
        /// </summary>
        private float SizeForTier(CameraTier tier)
        {
            float cells = WidthCellsForTier(tier);
            return ClampSize(cells * world.Space.CellSize * 0.5f / Aspect());
        }

        /// <summary>Bir kademenin perspektif mesafesi.</summary>
        private float DistanceForTier(CameraTier tier)
        {
            float width = WidthCellsForTier(tier) * world.Space.CellSize;
            return CameraRigMath.DistanceForWidth(width, fieldOfView, Aspect());
        }

        private float PitchForTier(CameraTier tier)
        {
            return CameraRigMath.ClampPitch(CameraTiers.Pitch(tier));
        }

        /// <summary>Kademeyi degistirir; gecis yumusak olur.</summary>
        private Vector2 glanceTo;
        private float glanceUntil = -1f;

        /// <summary>Kamerayi yumusakca bir noktaya goturur; oyuncu dokununca birakir.</summary>
        public void Glance(Vector2 target, float seconds)
        {
            glanceTo = target;
            glanceUntil = Time.unscaledTime + seconds;
        }

        private void StepGlance()
        {
            if (glanceUntil < 0f) return;
            if (Time.unscaledTime > glanceUntil || Input.GetMouseButton(0) || Input.touchCount > 0) { glanceUntil = -1f; return; }
            MoveTo(Vector2.Lerp(focus, glanceTo, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime)));
        }

        public void SetTier(CameraTier tier)
        {
            bool changed = tier != Tier;
            Tier = tier;

            if (perspective)
            {
                targetDistance = DistanceForTier(tier);
                targetPitch = PitchForTier(tier);
            }
            else
            {
                targetSize = SizeForTier(tier);
            }

            if (changed && TierChanged != null) TierChanged(tier);
        }

        /// <summary>Bir kademe yaklas (-1) ya da uzaklas (+1).</summary>
        public void StepTier(int direction)
        {
            SetTier(CameraTiers.Step(Tier, direction));
        }

        /// <summary>Yaw'i ayarlar (+-maxYaw ile sinirli). Yalnizca perspektif.</summary>
        public void SetYaw(float degrees)
        {
            if (!perspective) return;
            yaw = CameraRigMath.ClampYaw(degrees, maxYaw);
            MoveTo(focus);
        }

        private void ApplyZoomSmoothing()
        {
            if (perspective)
            {
                if (targetDistance <= 0f) return;
                if (Mathf.Abs(distance - targetDistance) < 0.001f &&
                    Mathf.Abs(pitch - targetPitch) < 0.001f) return;

                // Oyun hizi (x2, duraklat) kamerayi etkilememeli.
                float dt = Time.unscaledDeltaTime;
                distance = Mathf.SmoothDamp(distance, targetDistance, ref distanceVelocity,
                                            zoomSmoothSeconds, Mathf.Infinity, dt);
                pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity,
                                         zoomSmoothSeconds, Mathf.Infinity, dt);
                MoveTo(focus);
                return;
            }

            if (targetSize <= 0f) return;

            float current = targetCamera.orthographicSize;
            if (Mathf.Abs(current - targetSize) < 0.001f) return;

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
            // Sis kapaliyken toon yuzeyler camgobegi cikiyordu (bkz.
            // Art3D/Shaders/FrontlineFog.hlsl): shader'lara sis durumu bildirilir.
            Shader.SetGlobalFloat(NoFogId, RenderSettings.fog ? 0f : 1f);

            if (world == null || world.Grid == null || targetCamera == null) return;

            RefitIfAspectChanged();

            if (Input.touchCount >= 2) HandlePinch();
            else
            {
                HandleDragAndWheel();
                if (perspective) HandleMouseYaw();
            }

            StepGlance();
            ApplyZoomSmoothing();
        }

        private void LateUpdate()
        {
            if (!perspective || targetCamera == null) return;

            Vector2 o = ScreenShake.Step(Time.unscaledDeltaTime, Time.unscaledTime);
            Vector3 want = transform.right * o.x + transform.up * o.y;
            if (want == Vector3.zero && shakeApplied == Vector3.zero) return;

            // Onceki sarsintiyi geri al, yenisini uygula.
            transform.position = transform.position - shakeApplied + want;
            shakeApplied = want;
        }

        private void HandleDragAndWheel()
        {
            pinchStartDistance = 0f;

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f)
                StepTier(wheel > 0f ? -1 : 1);   // ileri = bir kademe yaklas, geri = uzaklas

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
                if (perspective && !DraggedSincePress) RegisterTap(Input.mousePosition);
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
            // Perspektifte de gecerli: kamera oteleme yaptigi icin yakalanan
            // zemin noktasi bir sonraki karede yine parmagin altindadir.
            Vector3 now = ScreenToWorld(Input.mousePosition);
            Vector2 delta = (Vector2)(now - grabWorld);

            if (perspective) MoveTo(focus - delta);
            else MoveTo((Vector2)transform.position - delta);
        }

        /// <summary>
        /// Cift dokunma yaw'i sifirlar. Dokunma kule kurmayi ENGELLEMEZ;
        /// yalnizca kamerayi kuzeye cevirir.
        /// </summary>
        private void RegisterTap(Vector2 screen)
        {
            float now = Time.unscaledTime;
            if (now - lastTapTime <= doubleTapSeconds &&
                Vector2.Distance(screen, lastTapScreen) <= dragThreshold * 3f)
            {
                if (Mathf.Abs(yaw) > 0.01f) SetYaw(0f);
                lastTapTime = -10f;
                return;
            }

            lastTapTime = now;
            lastTapScreen = screen;
        }

        /// <summary>Fare: sag tikla yatay surukleme yaw'i dondurur.</summary>
        private void HandleMouseYaw()
        {
            if (Input.GetMouseButtonDown(1))
            {
                rightDragging = true;
                rightDragStartX = Input.mousePosition.x;
                rightDragStartYaw = yaw;
                return;
            }

            if (!Input.GetMouseButton(1)) { rightDragging = false; return; }
            if (!rightDragging) return;

            float dx = Input.mousePosition.x - rightDragStartX;
            SetYaw(rightDragStartYaw - dx * mouseYawDegreesPerPixel);
        }

        private void HandlePinch()
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);

            // Iki parmak degdigi anda dokunus artik kule kurmaz.
            DraggedSincePress = true;
            dragging = false;

            float distanceNow = Vector2.Distance(a.position, b.position);
            Vector2 span = b.position - a.position;
            float angle = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;

            if (pinchStartDistance <= 0f || a.phase == TouchPhase.Began || b.phase == TouchPhase.Began)
            {
                pinchStartDistance = distanceNow;
                pinchStartSize = targetCamera.orthographicSize;
                pinchStartAngle = angle;
                pinchSwitched = false;
                pinchMode = PinchMode.None;
                return;
            }

            if (distanceNow <= 1f) return;

            // Bir hareket zoom VEYA donmeye kilitlenir: ikisi birden
            // olursa parmak acilirken harita da doner ve oyuncu kaybolur.
            if (pinchMode == PinchMode.Rotate)
            {
                float turned = Mathf.DeltaAngle(rotateBaseAngle, angle);
                // Parmaklar saat yonunun tersine donunce harita da ayni
                // yone donsun: kamera ters yone doner.
                SetYaw(rotateBaseYaw - turned);
                return;
            }

            if (pinchSwitched) return;

            // Uc kademe: parmaklar acilinca bir kademe YAKIN, kapaninca bir
            // kademe UZAK. Bir harekette en fazla bir adim - yoksa esikte titrer.
            float ratio = distanceNow / pinchStartDistance;
            if (ratio >= pinchSwitchRatio)
            {
                StepTier(-1); pinchSwitched = true; pinchMode = PinchMode.Zoom;
            }
            else if (ratio <= 1f / pinchSwitchRatio)
            {
                StepTier(1); pinchSwitched = true; pinchMode = PinchMode.Zoom;
            }
            else if (perspective &&
                     Mathf.Abs(Mathf.DeltaAngle(pinchStartAngle, angle)) > rotateGestureDegrees)
            {
                pinchMode = PinchMode.Rotate;
                rotateBaseAngle = angle;
                rotateBaseYaw = yaw;
            }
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

        /// <summary>
        /// Kamerayi harita sinirlari icinde kalacak sekilde tasir.
        /// Perspektifte arguman zemindeki ODAK noktasidir; ortografikte
        /// kamera merkezi (ikisi ortografikte ayni sey).
        /// </summary>
        private void MoveTo(Vector2 center)
        {
            if (perspective)
            {
                MoveFocus(center);
                return;
            }

            float halfHeight = targetCamera.orthographicSize;
            float halfWidth = halfHeight * Aspect();

            Vector2 clamped = ClampCenter(center, world.Space.Origin,
                                          world.Space.WorldWidth, world.Space.WorldHeight,
                                          halfWidth - padding, halfHeight - padding);

            transform.position = new Vector3(clamped.x, clamped.y, transform.position.z);
        }

        private void MoveFocus(Vector2 desired)
        {
            float near, far;
            CameraRigMath.GroundExtents(pitch, fieldOfView, distance, out near, out far);
            if (far > distance * 2.6f) far = distance * 2.6f;

            // Odak satirindaki yari genislik (kademe tanimi).
            float halfWidth = distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * Aspect();

            // Alt kenarda HUD payi: us alt cubugun altinda kalmasin diye
            // harita altindan 1,5 hucre fazla gorunebilir.
            float cell = world.Space.CellSize;
            float hud = CameraTiers.HudMarginCells * cell;
            Vector2 o = world.Space.Origin;
            Rect map = new Rect(o.x, o.y - hud, world.Space.WorldWidth, world.Space.WorldHeight + hud);

            // Taktik kademe haritanin tam genisligini gosterir (20 > 18 hucre):
            // yatay eksen zaten ortalanir, yani yatay sikistirma kapali sayilir.
            focus = CameraRigMath.ClampFocusRotated(desired, map, yaw, near, far, halfWidth,
                                                    overshootCells * cell);

            basePosition = CameraRigMath.Position(focus, pitch, yaw, distance);
            transform.SetPositionAndRotation(basePosition + shakeApplied, CameraRigMath.Rotation(pitch, yaw));
            UpdateAtmosphere();
        }

        /// <summary>
        /// Sis ve far, kameranin odaga mesafesine baglanir. Sabit sis
        /// (36-78) genis kademede (mesafe ~50) tum haritayi beyaza
        /// boyuyordu ("haritanin ustunde beyaz pus"). Sis ancak odagin
        /// ONUNDE degil, oynanabilir alanin ARDINDA baslar.
        /// </summary>
        private void UpdateAtmosphere()
        {
            if (!fogFollowsCamera) return;

            targetCamera.nearClipPlane = CameraTiers.Near(distance);
            targetCamera.farClipPlane = CameraTiers.Far(distance);

            if (RenderSettings.fog)
            {
                RenderSettings.fogStartDistance = CameraTiers.FogStart(distance) * Mathf.Lerp(0.62f, 1f, NatureView.Haze);
                RenderSettings.fogEndDistance = CameraTiers.FogEnd(distance) * NatureView.Haze;
            }

            SetShadowDistance(CameraTiers.ShadowDistance(distance));
        }

        /// <summary>
        /// URP golge mesafesi pipeline asset'inde durur; Runtime derlemesi URP'ye
        /// bagli olmasin diye ozellik yansimayla bir kez bulunur.
        /// </summary>
        private static void SetShadowDistance(float meters)
        {
            var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (asset == null) return;

            if (!shadowDistanceLooked)
            {
                shadowDistanceLooked = true;
                shadowDistanceProp = asset.GetType().GetProperty("shadowDistance");
            }

            if (shadowDistanceProp != null && shadowDistanceProp.CanWrite)
            {
                if (float.IsNaN(originalShadowDistance))
                    originalShadowDistance = (float)shadowDistanceProp.GetValue(asset, null);
                shadowDistanceProp.SetValue(asset, meters, null);
            }
        }

        /// <summary>Editorde asset'in kalici olarak degismesini onler.</summary>
        private static void RestoreShadowDistance()
        {
            var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (asset == null || shadowDistanceProp == null || float.IsNaN(originalShadowDistance)) return;
            shadowDistanceProp.SetValue(asset, originalShadowDistance, null);
            originalShadowDistance = float.NaN;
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
        /// Kamera merkezini harita dikdortgeninin icinde tutar (ortografik).
        /// Gorunum bir eksende haritadan genisse o eksende ORTALANIR -
        /// aksi halde kamera kenara yapisip haritanin yarisini bos
        /// birakirdi.
        ///
        /// Saf fonksiyon: kamerasiz test edilebilsin diye disarida
        /// (bkz. MapCameraTests). Perspektif karsiligi:
        /// <see cref="CameraRigMath.ClampFocus(Vector2, Rect, Rect, float)"/>.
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

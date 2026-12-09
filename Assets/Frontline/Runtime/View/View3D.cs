using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// 3D prefab yolunun ortak yardimcilari (3D dunya spec'i, bolum 5-6).
    /// Hepsi KOZMETIKTIR; oyun mantigina dokunmaz. Prefab bos ise cagiran
    /// taraf sprite yoluna duser, bu yuzden buradaki her sey null-guvenlidir.
    /// </summary>
    public static class View3D
    {
        /// <summary>
        /// Adi 'prefix' ile baslayan ilk torunu bulur (Blender bos objeleri
        /// 'Mount.001' gibi sonek alabilir). Yoksa null.
        /// </summary>
        public static Transform FindByPrefix(Transform root, string prefix)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    return t;
            return null;
        }

        /// <summary>Prefab'i parent altinda, yerel kimlik donusle olusturur.</summary>
        public static GameObject Attach(GameObject prefab, Transform parent, string name = null)
        {
            if (prefab == null) return null;
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            if (name != null) go.name = name;
            return go;
        }

        /// <summary>Tek seferlik efekt: dunyada konumlanir, sure sonunda yok olur.</summary>
        public static FxProp SpawnFx(GameObject prefab, Vector3 worldPosition, Quaternion rotation,
                                     float scale, float seconds, FxProp.Mode mode)
        {
            if (prefab == null) return null;
            GameObject go = Object.Instantiate(prefab, worldPosition, rotation);
            go.name = prefab.name;
            var fx = go.AddComponent<FxProp>();
            fx.Begin(scale, seconds, mode);
            return fx;
        }

        /// <summary>Zeminden yukari (-Z) yukseklik: dunya z = -h.</summary>
        public static Vector3 Up(Vector2 groundXY, float height)
        {
            return new Vector3(groundXY.x, groundXY.y, -height);
        }
    }

    /// <summary>
    /// Kule kurulum / yukseltme "pop": 0,25 sn yerden olcek (spec 6).
    /// Hedef olcek, Play() cagrildigi andaki yerel olcektir.
    /// </summary>
    public sealed class PopScale : MonoBehaviour
    {
        public float seconds = 0.25f;
        public float startFraction = 0.55f;

        private Vector3 target;
        private float clock = -1f;

        public static PopScale Play(GameObject go, float seconds = 0.25f)
        {
            var pop = go.GetComponent<PopScale>();
            if (pop == null) pop = go.AddComponent<PopScale>();
            pop.seconds = seconds;
            pop.Restart();
            return pop;
        }

        public void Restart()
        {
            // Animasyon yarida kesilirse hedef olcek bozulmasin.
            if (clock < 0f) target = transform.localScale;
            clock = 0f;
            transform.localScale = target * startFraction;
        }

        private void Update()
        {
            if (clock < 0f) return;

            clock += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(clock / Mathf.Max(0.0001f, seconds));

            // Ease-out-back: hafif asip yerine oturur.
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = k - 1f;
            float eased = 1f + c3 * u * u * u + c1 * u * u;
            transform.localScale = target * Mathf.LerpUnclamped(startFraction, 1f, eased);

            if (k >= 1f)
            {
                transform.localScale = target;
                clock = -1f;
            }
        }
    }

    /// <summary>
    /// Kisa omurlu 3D efekt prefab'i (toz, kivilcim, patlama, cakma).
    /// Olcek zamanla degisir, sure bitince nesne yok edilir.
    /// </summary>
    public sealed class FxProp : MonoBehaviour
    {
        public enum Mode
        {
            /// <summary>Hizla buyur, sonda kuculerek kaybolur (toz, patlama).</summary>
            PuffAndShrink,
            /// <summary>Tam boyutta dogar, sonda kuculerek kaybolur (cakma).</summary>
            Flash,
            /// <summary>Sabit boyut, sonda yok olur (alev, halka).</summary>
            Hold
        }

        private float scale = 1f, seconds = 0.4f, clock;
        private Mode mode;
        private Vector3 baseScale = Vector3.one;

        public void Begin(float scale, float seconds, Mode mode)
        {
            this.scale = scale;
            this.seconds = Mathf.Max(0.02f, seconds);
            this.mode = mode;
            baseScale = transform.localScale;
            Apply(0f);
        }

        private void Update()
        {
            clock += Time.deltaTime;
            float k = clock / seconds;
            if (k >= 1f) { Destroy(gameObject); return; }
            Apply(k);
        }

        private void Apply(float k)
        {
            float f;
            switch (mode)
            {
                case Mode.Flash:
                    f = k < 0.3f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.3f) / 0.7f);
                    break;
                case Mode.Hold:
                    f = k < 0.85f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.85f) / 0.15f);
                    break;
                default:
                    f = k < 0.45f ? Mathf.Lerp(0.35f, 1f, k / 0.45f)
                                  : Mathf.Lerp(1f, 0f, (k - 0.45f) / 0.55f);
                    break;
            }
            transform.localScale = baseScale * (scale * f);
        }
    }

    /// <summary>
    /// Yari saydam efekt: prefab'in butun yuzeylerini paylasilan Frontline/Fx
    /// malzemesine cevirir, renk/saydamlik MaterialPropertyBlock ile degisir
    /// (her renk icin yeni malzeme uretilmez). Malzeme yoksa (ArtLibrary.fxMaterial
    /// bos) prefab kendi malzemesiyle kalir ve SetColor etkisizdir.
    /// </summary>
    public sealed class GhostFx : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private bool active;

        public static GhostFx Attach(GameObject go, Color color)
        {
            var ghost = go.GetComponent<GhostFx>();
            if (ghost == null) ghost = go.AddComponent<GhostFx>();

            ArtLibrary art = ArtLibrary.Instance;
            Material mat = art != null ? art.fxMaterial : null;
            ghost.renderers = go.GetComponentsInChildren<Renderer>(true);
            ghost.block = new MaterialPropertyBlock();
            ghost.active = mat != null;

            foreach (Renderer r in ghost.renderers)
            {
                if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            ghost.SetColor(color);
            return ghost;
        }

        public void SetColor(Color color)
        {
            if (!active || renderers == null) return;
            block.SetColor(ColorId, color);
            foreach (Renderer r in renderers)
                if (r != null) r.SetPropertyBlock(block);
        }
    }

    /// <summary>Isaretli nesneyi her karede kameraya dondurur (yildiz, lamba).</summary>
    public sealed class FaceCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }

    /// <summary>
    /// 3D birligin gorsel cocugunu arazi yuksekligine oturtur ve adim
    /// zipligi / suzulme ekler (spec 4, 6). Mantik koku (z = 0) dokunulmaz;
    /// yukseklik YALNIZCA bu cocukta (altin kural).
    /// </summary>
    public sealed class UnitView3D : MonoBehaviour
    {
        public Transform model;
        public bool flyer;

        private Battlefield world;
        private Vector3 lastPos;
        private float travelled;
        private float hover;

        public GameObject Model { get { return model != null ? model.gameObject : null; } }

        public void Bind(Battlefield world, Transform model, bool flyer)
        {
            this.world = world;
            this.model = model;
            this.flyer = flyer;
            lastPos = transform.position;
            hover = Random.value * 6.28f;

            // Ucan birlik: yere sabit blob golge (yukseklik okunur).
            if (flyer)
            {
                var go = new GameObject("BlobShadow");
                go.transform.SetParent(transform, false);
                float sc = transform.lossyScale.x;
                go.transform.localPosition = new Vector3(0f, 0f, -0.03f / Mathf.Max(0.0001f, sc));
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PrimitiveSprites.Circle();
                sr.color = new Color(0.05f, 0.07f, 0.05f, 0.32f);
                sr.sortingOrder = 3;
                float size = sr.sprite.bounds.size.x;
                float target = 0.6f / Mathf.Max(0.0001f, sc);
                go.transform.localScale = new Vector3(target / size, target / size, 1f);
            }
        }

        private void LateUpdate()
        {
            if (model == null) return;

            Vector3 pos = transform.position;
            travelled += (pos - lastPos).magnitude;
            lastPos = pos;

            float ground = world != null && world.Heights != null
                ? world.Heights.HeightAt(pos.x, pos.y) : 0f;

            // Adim zipligi: yururken her adimda hafif yukselir (yurume
            // fazi shader'inkiyle ayni sikliktadir).
            float bob = flyer
                ? 0.05f * Mathf.Sin(Time.time * 3.2f + hover)
                : 0.035f * Mathf.Abs(Mathf.Sin(travelled * 11.5f * 0.5f));

            float s = transform.lossyScale.z;
            if (s < 0.0001f) s = 1f;
            Vector3 lp = model.localPosition;
            lp.z = -(ground + bob) / s;
            model.localPosition = lp;
        }
    }
}

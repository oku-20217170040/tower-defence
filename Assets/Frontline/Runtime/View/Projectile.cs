using System.Collections.Generic;
using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Ucan mermi gorseli. TAMAMEN KOZMETIKTIR.
    ///
    /// Onemli: mermi hasar TASIMAZ. Hasar TowerWeapon icinde surekli
    /// uygulanir ve olculmus denge sayilariyla kilitlidir. Mermi ucus
    /// suresi kadar gec vursaydi butun kalibrasyon (206,7 oldurme, 18,3
    /// sizinti) kayardi. Bu yuzden mermi yalnizca "kule ates etti"
    /// bilgisini gozle tasir; vardigi yerde carpma efektini dogurur.
    ///
    /// Mermi hedefe KILITLENIR: ucus boyunca hedefin o anki konumuna
    /// yonelir, boylece patlama her zaman birligin UZERINDE olur.
    ///
    /// Once dogumda yakalanan SABIT bir noktaya uculuyordu; hizli birlikte
    /// patlama gorunur sekilde ARKADA kaliyordu (22 Agu kullanici geri
    /// bildirimi). Hasar zaten TowerWeapon icinde surekli uygulaniyor -
    /// yani gorselin hedefi kacirmasinin bilgi degeri yoktu, yalnizca
    /// oyuncuya yanlis sey soyluyordu.
    ///
    /// Hedef ucus sirasinda olur ya da havuza donerse mermi son bilinen
    /// konumuna gidip orada patlar: atisin bittigi yine gorunur.
    ///
    /// Havuzlanir; kalabalik dalgada ekranda onlarca mermi olur.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private static readonly Stack<Projectile> pool = new Stack<Projectile>();
        private static Transform root;

        private SpriteRenderer spriteRenderer;
        private Vector2 to;
        private float speed;       // dunya birimi / saniye
        private UnitHealth target;

        private GameObject model3D;       // 3D mermi modeli (varsa sprite yerine)
        private GameObject impact3D;
        private float height3D;
        private Sprite impactSprite;
        private float impactSize;
        private Color impactColor;

        private static Projectile Rent()
        {
            // Sahne degisince havuzdaki nesneler yok olur; olu kayitlar atlanir.
            while (pool.Count > 0)
            {
                Projectile reused = pool.Pop();
                if (reused == null) continue;
                reused.gameObject.SetActive(true);
                return reused;
            }

            if (root == null) root = new GameObject("Projectiles").transform;

            var go = new GameObject("Projectile");
            go.transform.SetParent(root, false);

            var shot = go.AddComponent<Projectile>();
            shot.spriteRenderer = go.AddComponent<SpriteRenderer>();
            return shot;
        }

        /// <summary>
        /// Namlu ucundan hedefe bir mermi yollar. Hiz hucre/saniye
        /// cinsindendir; dunya birimine cell boyutuyla cevrilir.
        /// </summary>
        public static void Fire(Sprite sprite, Vector2 origin, UnitHealth target,
                                float size, float speed, Color color,
                                Sprite impact, float impactScale, Color impactTint,
                                int sortingOrder = 31,
                                GameObject model = null, GameObject impactModel = null,
                                float height = 0.5f)
        {
            if (speed <= 0f || target == null) return;

            Vector2 destination = target.transform.position;

            // Cok kisa mesafede ucus animasyonu okunmaz; dogrudan carpma.
            if (Vector2.Distance(origin, destination) < 0.01f)
            {
                FxBurst.Impact(impact, destination, impactScale, impactTint);
                return;
            }

            Projectile shot = Rent();
            shot.spriteRenderer.sprite = sprite != null ? sprite : PrimitiveSprites.Circle();
            shot.spriteRenderer.color = color;
            shot.spriteRenderer.sortingOrder = sortingOrder;

            // 3D: model mermi cocugu (govdenin altinda, yukseklikte).
            if (shot.model3D != null) { Destroy(shot.model3D); shot.model3D = null; }
            shot.spriteRenderer.enabled = model == null;
            if (model != null)
            {
                shot.model3D = View3D.Attach(model, shot.transform, "Model");
                shot.model3D.transform.localPosition = new Vector3(0f, 0f, -height / Mathf.Max(0.0001f, size));
            }
            shot.impact3D = impactModel;
            shot.height3D = height;

            shot.to = destination;
            shot.speed = speed;
            shot.target = target;

            shot.impactSprite = impact;
            shot.impactSize = impactScale;
            shot.impactColor = impactTint;

            Transform t = shot.transform;
            t.position = origin;
            t.localScale = new Vector3(size, size, model != null ? size : 1f);
            shot.FaceDestination();
        }

        /// <summary>
        /// Burnu gidilen yone cevirir. Hedef kacarken mermi de donmeli;
        /// yalnizca dogumda dondurulseydi kilitlenen mermi yan yan
        /// ucuyormus gibi gorunurdu. Sprite'in burnu yerel -Y'de
        /// uretiliyor (bkz. tools/blender/fx.py), yani kule ve
        /// birliklerle AYNI kural: aci + 90 derece.
        /// </summary>
        private void FaceDestination()
        {
            Vector2 direction = to - (Vector2)transform.position;
            if (direction.sqrMagnitude < 0.000001f) return;

            transform.rotation = Quaternion.Euler(
                0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f);
        }

        private void Update()
        {
            // KILITLENME: hedef hala ayakta ve sahnedeyse varis noktasi
            // her karede guncellenir. Havuza donmus bir birligin
            // transform'u baska bir birlige ait olabilecegi icin
            // aktiflik de kontrol edilir - yoksa mermi yanlis birligi
            // kovalar.
            if (target != null && target.IsAlive && target.gameObject.activeInHierarchy)
                to = target.transform.position;
            else
                target = null;

            Vector2 position = transform.position;
            Vector2 delta = to - position;
            float step = speed * Time.deltaTime;

            if (delta.magnitude <= step)
            {
                if (impact3D != null)
                    Blast.Hit(new Vector3(to.x, to.y, -0.3f), Mathf.Max(0.3f, impactSize) * 0.7f, new Color(1f, 0.86f, 0.55f));

                // Vardi: carpma patlamasi HEDEFIN uzerinde dogar ve
                // sonene kadar onunla birlikte yol alir.
                // 3D carpma efekti dogduysa yere yatik sprite ek olarak
                // CIZILMEZ (tepeden bakinca yassi turuncu yildiz gorunuyordu).
                if (impact3D != null) { }
                else if (target != null)
                    FxBurst.ImpactOn(impactSprite, target.transform, impactSize, impactColor);
                else
                    FxBurst.Impact(impactSprite, to, impactSize, impactColor);

                target = null;
                gameObject.SetActive(false);
                pool.Push(this);
                return;
            }

            transform.position = position + delta.normalized * step;
            FaceDestination();
        }
    }
}

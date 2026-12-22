using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Yanan krater (Topcu sv3): patlama yerinde birkac saniye kalan ates
    /// alani. Icinden gecen her birlik saniyelik hasar alir.
    ///
    /// Zaman Bozulmasi ile eslesir: yavaslayan birlik ateste daha uzun kalir.
    /// </summary>
    public sealed class BurnZone : MonoBehaviour
    {
        private Battlefield world;
        private float radius;
        private float dps;
        private float life;
        private float total;
        private SpriteRenderer flame;

        private static readonly Color FlameColor = new Color(1f, 0.55f, 0.18f, 0.55f);

        public static BurnZone Spawn(Battlefield world, Vector2 center, float radius,
                                     float dps, float seconds, Sprite sprite, int sortingOrder = 13)
        {
            var go = new GameObject("BurnZone");
            go.transform.position = center;

            var zone = go.AddComponent<BurnZone>();
            zone.world = world;
            zone.radius = radius;
            zone.dps = dps;
            zone.life = seconds;
            zone.total = Mathf.Max(0.01f, seconds);

            zone.flame = go.AddComponent<SpriteRenderer>();
            zone.flame.sprite = sprite != null ? sprite : PrimitiveSprites.Circle();
            zone.flame.sortingOrder = sortingOrder;
            // 3D alevler varken yere yatik turuncu disk cizilmez.
            zone.flame.enabled = ArtLibrary.Instance == null || ArtLibrary.Instance.craterFlamePrefab == null;
            zone.flame.color = FlameColor;

            float size = zone.flame.sprite.bounds.size.x;
            float scale = size > 0.0001f ? radius * 2f / size : 1f;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            zone.BuildFlames3D(radius);
            return zone;
        }

        private GameObject flameRoot;

        private void OnDestroy()
        {
            if (flameRoot != null) Destroy(flameRoot);
        }

        private float nextPuff;
        private Transform[] flames3D;
        private float[] flamePhase;
        private float[] flameSize;

        /// <summary>
        /// 3D yolu: yanan krater prefab'i alanin icine dagitilir (sprite disk
        /// altta soluk bir isik lekesi olarak kalir). Prefab yoksa hicbir sey
        /// yapmaz.
        /// </summary>
        private void BuildFlames3D(float radius)
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || art.craterFlamePrefab == null) return;

            const int count = 6;
            flames3D = new Transform[count];
            flamePhase = new float[count];
            flameSize = new float[count];

            // Sprite disk yerel olcegi bozmasin diye alevler dunya koordinatinda
            // ayri bir kokte durur.
            var holder = new GameObject("Flames3D").transform;
            flameRoot = holder.gameObject;

            for (int i = 0; i < count; i++)
            {
                float a = i * (360f / count) * Mathf.Deg2Rad + 0.4f;
                float r = i == 0 ? 0f : radius * 0.55f;
                var flame = Object.Instantiate(art.craterFlamePrefab, holder, false).transform;
                flame.position = transform.position + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                flame.rotation = Quaternion.Euler(0f, 0f, i * 67f);
                flames3D[i] = flame;
                flamePhase[i] = i * 1.7f;
                flameSize[i] = Mathf.Clamp(radius * 1.1f, 0.5f, 1.4f) * (i == 0 ? 1.15f : 0.9f);
            }
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f || world == null)
            {
                Destroy(gameObject);
                return;
            }

            TowerWeapon.DamageInRadius(world, transform.position, radius, dps * Time.deltaTime);

            if (Time.time >= nextPuff)
            {
                nextPuff = Time.time + 0.09f;
                Blast.Ember((Vector2)transform.position + Random.insideUnitCircle * radius * 0.8f, radius);
            }

            // Alev titrer ve sonuna dogru soner: oyuncu alanin ne zaman
            // bitecegini gorsun.
            float fade = Mathf.Clamp01(life / total * 2f);
            float flicker = 0.78f + 0.22f * Mathf.Sin(Time.time * 19f);
            Color c = FlameColor;
            c.a *= fade * flicker;
            flame.color = c;
            transform.Rotate(0f, 0f, 35f * Time.deltaTime);

            if (flames3D != null)
            {
                for (int i = 0; i < flames3D.Length; i++)
                {
                    if (flames3D[i] == null) continue;
                    float f = 0.85f + 0.2f * Mathf.Sin(Time.time * 11f + flamePhase[i]);
                    float k = flameSize[i] * f * Mathf.Clamp01(life / total * 3f);
                    flames3D[i].localScale = Vector3.one * k;
                }
            }
        }
    }
}

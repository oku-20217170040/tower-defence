using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Secili kulenin menzilini gosteren SABIT, ANIMASYONSUZ disk.
    ///
    /// ThreatRingView'dan bilerek basitlestirilmis: o titreyen bir tehdit
    /// uyarisiydi, bu ise oyuncunun kendi istegiyle actigi bir bilgi
    /// katmani ("bu kuleyi sectim, alani bu"). Titremek yanlis mesaj
    /// verirdi - tehlike degil, secim gosteriyoruz.
    ///
    /// Renk NOTRDUR: hicbir kule turunun rengini taklit etmez, cunku bu
    /// katman "hangi kule" degil "ne kadar alan" sorusuna cevap verir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RangeRingView : MonoBehaviour
    {
        [Tooltip("Gercek disk gorseli (fx_range_ring, Blender'dan). Bos " +
                 "ise PrimitiveSprites.Circle() placeholder'ina duser.")]
        public Sprite ringSprite;

        [Tooltip("Diskin rengi. Notr, soluk mavi-beyaz - hicbir kule turunun " +
                 "rengiyle karismasin diye kasitli olarak notr.")]
        public Color ringColor = new Color(0.75f, 0.85f, 1f);

        [Tooltip("Diskin saydamsizligi. Silik olmali: alani gosterir ama " +
                 "altindaki sahneyi bogmaz.")]
        [Range(0f, 1f)]
        public float alpha = 0.20f;

        [Tooltip("3D halka (ArtLibrary.rangeRingPrefab) saydamligi.")]
        [Range(0f, 1f)]
        public float ring3DAlpha = 0.85f;

        private SpriteRenderer spriteRenderer;
        private GameObject ring3D;
        private GhostFx ring3DGhost;

        /// <summary>
        /// Diski verilen yaricapa (hucre cinsinden) gore olceklendirip
        /// baglar. ThreatRingView.Bind ile AYNI imza - cagiran kod
        /// tanidik kalsin diye.
        ///
        /// 3D: ArtLibrary'de menzil halkasi prefab'i varsa zemine yatan halka
        /// (yaricap 1 birim) bu yaricaptan olceklenir; alttaki soluk sprite disk
        /// ic dolguyu verir. Prefab yoksa yalniz sprite (eski davranis).
        /// </summary>
        public void Bind(float radiusInCells, float cellSize, int sortingOrder)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

            float worldDiameter = radiusInCells * cellSize * 2f;
            spriteRenderer.sprite = ringSprite != null ? ringSprite : PrimitiveSprites.Circle();
            spriteRenderer.sortingOrder = sortingOrder;

            float spriteSize = Mathf.Max(0.0001f, spriteRenderer.sprite.bounds.size.x);
            float parentScale = worldDiameter / spriteSize;
            transform.localScale = new Vector3(parentScale, parentScale, 1f);

            Color c = ringColor;
            c.a = alpha;
            spriteRenderer.color = c;

            ArtLibrary art = ArtLibrary.Instance;
            if (art != null && art.rangeRingPrefab != null)
            {
                if (ring3D == null)
                {
                    ring3D = Object.Instantiate(art.rangeRingPrefab, transform, false);
                    ring3D.name = "Ring3D";
                    ring3DGhost = GhostFx.Attach(ring3D, new Color(ringColor.r, ringColor.g, ringColor.b, ring3DAlpha));
                }

                // Halka prefab'i yaricap 1; dunya yaricapi worldDiameter / 2.
                float k = worldDiameter * 0.5f / Mathf.Max(0.0001f, parentScale);
                ring3D.transform.localPosition = new Vector3(0f, 0f, -0.04f / Mathf.Max(0.0001f, parentScale));
                ring3D.transform.localScale = new Vector3(k, k, 1f);
            }
        }

        public void Show()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.enabled = true;
            if (ring3D != null) ring3D.SetActive(true);
        }

        public void Hide()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.enabled = false;
            if (ring3D != null) ring3D.SetActive(false);
        }
    }
}

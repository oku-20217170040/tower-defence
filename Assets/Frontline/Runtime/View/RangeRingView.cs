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
        public float alpha = 0.06f;

        [Tooltip("3D halka (ArtLibrary.rangeRingPrefab) saydamligi.")]
        [Range(0f, 1f)]
        public float ring3DAlpha = 0.55f;

        [Tooltip("Halka cizgi kalinligi (hucre cinsinden). Yaricaptan BAGIMSIZ: " +
                 "eski prefab halka yaricapla birlikte kalinlasiyordu, 6,5 hucrelik " +
                 "Nisanci menzili duvar gibi gorunuyordu.")]
        public float lineWidthCells = 0.05f;

        private Mesh ringMesh;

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

                // Cizgi kalinligi sabit kalsin: mesh DUNYA birimiyle (yaricap R,
                // kalinlik w) uretilir, olcek geri alinir (ebeveyn parentScale ile olcekli).
                float inv = 1f / Mathf.Max(0.0001f, parentScale);
                var mf = ring3D.GetComponentInChildren<MeshFilter>();
                if (mf != null)
                {
                    if (ringMesh == null) { ringMesh = new Mesh { name = "RangeRingThin" }; ringMesh.MarkDynamic(); }
                    BuildRing(ringMesh, worldDiameter * 0.5f, Mathf.Max(0.01f, lineWidthCells * cellSize));
                    mf.sharedMesh = ringMesh;
                    mf.transform.localPosition = Vector3.zero;
                    mf.transform.localRotation = Quaternion.identity;
                    mf.transform.localScale = Vector3.one;
                }
                ring3D.transform.localPosition = new Vector3(0f, 0f, -0.04f * inv);
                ring3D.transform.localRotation = Quaternion.identity;
                ring3D.transform.localScale = new Vector3(inv, inv, 1f);
            }
        }

        /// <summary>XY duzleminde, merkezde, yaricap r ve kalinlik w olan duz halka.</summary>
        public static void BuildRing(Mesh mesh, float r, float w)
        {
            const int seg = 96;
            float ri = Mathf.Max(0.001f, r - w * 0.5f), ro = r + w * 0.5f;
            var v = new Vector3[seg * 2];
            var n = new Vector3[seg * 2];
            var uv = new Vector2[seg * 2];
            var t = new int[seg * 12];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                v[i * 2] = new Vector3(c * ri, sn * ri, 0f);
                v[i * 2 + 1] = new Vector3(c * ro, sn * ro, 0f);
                n[i * 2] = n[i * 2 + 1] = Vector3.back;
                uv[i * 2] = new Vector2(0f, 0f); uv[i * 2 + 1] = new Vector2(1f, 1f);
                int j = (i + 1) % seg, k = i * 12;
                // Cift yuzlu: kamera hangi yandan bakarsa baksin gorunur.
                t[k] = i * 2; t[k + 1] = i * 2 + 1; t[k + 2] = j * 2;
                t[k + 3] = i * 2 + 1; t[k + 4] = j * 2 + 1; t[k + 5] = j * 2;
                t[k + 6] = i * 2; t[k + 7] = j * 2; t[k + 8] = i * 2 + 1;
                t[k + 9] = i * 2 + 1; t[k + 10] = j * 2; t[k + 11] = j * 2 + 1;
            }
            mesh.Clear();
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.triangles = t;
            mesh.RecalculateBounds();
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

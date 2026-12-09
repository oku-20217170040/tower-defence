using UnityEngine;
using Frontline.Core;

namespace Frontline.Runtime
{
    /// <summary>
    /// Destek kulelerinin (Radar, Zaman Bozulmasi) gorsel geri bildirimi.
    /// Bu kuleler ates etmez; calistiklarini oyuncuya baska yolla soylemeleri
    /// gerekir:
    ///
    ///   * Ust yapi yavasca doner (canak tarar, yayici kollar calisir).
    ///   * Zaman Bozulmasi: etki alani zeminde LOS KIRMIZI, nabiz gibi atan
    ///     bir disk olarak gorunur - yavaslayan dusmana dusen isikla ayni renk.
    ///   * Radar: merkezden etki yaricapina dogru genisleyip sonen soluk bir
    ///     halka ("ping").
    ///
    /// Alan her karede kulenin guncel yaricapindan okunur; yukseltmede
    /// kendiliginden buyur.
    /// </summary>
    public sealed class SupportFeedback : MonoBehaviour
    {
        private Emplacement tower;
        private Transform top;
        private SpriteRenderer field;
        private float cellSize = 1f;
        private float clock;

        private static readonly Color SlowColor = new Color(0.86f, 0.12f, 0.14f, 1f);
        private static readonly Color PingColor = new Color(1f, 0.92f, 0.55f, 1f);

        public static SupportFeedback Attach(GameObject go, Emplacement tower, Transform top,
                                             float cellSize, int groundOrder,
                                             bool model3D = false)
        {
            var fb = go.AddComponent<SupportFeedback>();
            fb.tower = tower;
            fb.top = top;
            fb.cellSize = cellSize;

            var fieldGo = new GameObject("AuraField");
            fieldGo.transform.SetParent(go.transform, false);
            fb.field = fieldGo.AddComponent<SpriteRenderer>();
            fb.field.sprite = PrimitiveSprites.Circle();
            fb.field.sortingOrder = groundOrder;
            fb.field.color = Color.clear;
            // 3D: alan zeminin hemen ustunde (z-fight olmasin). Sprite disk
            // zemine yatik cizilir, ebeveyn olcegi LateUpdate'te dengelenir.
            if (model3D)
            {
                float s = go.transform.lossyScale.z;
                fieldGo.transform.localPosition = new Vector3(0f, 0f, s > 0.0001f ? -0.04f / s : -0.04f);

                // 3D yolu: yavaslatma kubbesi / radar dalgasi prefab'i. Efekt
                // malzemesi yoksa sprite disk kalir (eski davranis).
                ArtLibrary art = ArtLibrary.Instance;
                GameObject prefab = art == null ? null
                    : (tower.kind == TowerKind.Decoy ? art.radarWavePrefab : art.slowDomePrefab);
                if (prefab != null && art.fxMaterial != null)
                {
                    fb.fx3D = Object.Instantiate(prefab, go.transform, false);
                    fb.fx3D.name = tower.kind == TowerKind.Decoy ? "RadarWave3D" : "SlowDome3D";
                    fb.ghost = GhostFx.Attach(fb.fx3D, Color.clear);
                    fb.field.enabled = false;
                }
            }
            return fb;
        }

        private GameObject fx3D;
        private GhostFx ghost;

        private void LateUpdate()
        {
            if (tower == null) return;

            bool radar = tower.kind == TowerKind.Decoy;
            clock += Time.deltaTime;

            if (top != null)
                top.Rotate(0f, 0f, (radar ? 45f : 22f + 9f * tower.Level) * Time.deltaTime);

            if (field == null) return;

            float radius = tower.radius * cellSize;
            float diameter;
            Color c;

            if (radar)
            {
                // Ping: 2,2 saniyede merkezden yaricapa genisler ve soner.
                float k = (clock % 2.2f) / 2.2f;
                diameter = radius * 2f * k;
                c = PingColor;
                c.a = 0.22f * (1f - k);
            }
            else
            {
                diameter = radius * 2f;
                c = SlowColor;
                c.a = 0.13f + 0.045f * Mathf.Sin(clock * 2.4f);
            }

            if (fx3D != null)
            {
                // Prefab yaricap 1 (kubbe de yukseklik 1). Dunya yaricapina
                // oturtulur; kubbe yassi tutulur ki birlikleri ortmesin.
                float p = Mathf.Max(0.0001f, transform.lossyScale.x);
                float pz = Mathf.Max(0.0001f, transform.lossyScale.z);
                float rWorld = diameter * 0.5f;
                bool dome = tower.kind != TowerKind.Decoy;
                float zScale = dome ? rWorld * 0.35f / pz : 1f;
                fx3D.transform.localScale = new Vector3(rWorld / p, rWorld / p, zScale);
                fx3D.transform.localPosition = new Vector3(0f, 0f, -0.04f / pz);
                c.a = dome ? c.a * 1.1f : Mathf.Clamp01(c.a * 3f);
                ghost.SetColor(c);
                return;
            }

            field.color = c;

            // Ebeveyn kule olceklidir; disk DUNYA boyutunda olmali.
            float sprite = field.sprite.bounds.size.x;
            float parent = transform.lossyScale.x;
            float scale = (sprite > 0.0001f && parent > 0.0001f) ? diameter / (sprite * parent) : 0f;
            field.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

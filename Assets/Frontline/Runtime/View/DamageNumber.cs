using System.Collections.Generic;
using UnityEngine;
using Frontline.Runtime.UI;

namespace Frontline.Runtime
{
    /// <summary>
    /// Vurus aninda birligin ustunde yukselen hasar sayisi (TextMesh, dunya
    /// uzayi, kameraya donuk). Havuzlu: tekrar tekrar Instantiate/Destroy yok.
    /// Sayiyi UnitHealth uretir (hedef basina ~0,35 sn'de bir, biriken hasar).
    /// </summary>
    public sealed class DamageNumber : MonoBehaviour
    {
        private const float Life = 0.8f;
        private const float Rise = 1.1f;          // dunya birimi
        private const float Lift = 0.9f;          // baslangic yuksekligi (hucre)

        private static readonly Stack<DamageNumber> Pool = new Stack<DamageNumber>();
        private static Transform poolRoot;

        private TextMesh text, shadow;
        private float age;
        private Vector3 start;
        private bool kill;

        public static void Spawn(Vector3 groundPosition, int amount, bool kill)
        {
            if (amount <= 0) return;
            if (poolRoot == null)
            {
                poolRoot = new GameObject("DamageNumbers").transform;
                Pool.Clear();
            }

            DamageNumber n = Pool.Count > 0 ? Pool.Pop() : Create();
            n.Begin(groundPosition, amount, kill);
        }

        private static DamageNumber Create()
        {
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(poolRoot, false);
            var n = go.AddComponent<DamageNumber>();

            n.shadow = MakeText("Golge", go.transform, new Color(0f, 0f, 0f, 0.8f), 0.02f);
            n.text = MakeText("Sayi", go.transform, Color.white, 0f);
            return n;
        }

        private static TextMesh MakeText(string name, Transform parent, Color color, float zBack)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = zBack > 0f ? new Vector3(0.04f, -0.04f, zBack) : Vector3.zero;

            var t = go.AddComponent<TextMesh>();
            t.font = UiKit.DefaultFont();
            t.fontSize = 64;
            t.characterSize = 0.085f;
            t.fontStyle = FontStyle.Bold;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = color;

            var mr = go.GetComponent<MeshRenderer>();
            if (t.font != null) mr.sharedMaterial = t.font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return t;
        }

        private void Begin(Vector3 groundPosition, int amount, bool isKill)
        {
            kill = isKill;
            age = 0f;
            start = new Vector3(groundPosition.x + Random.Range(-0.2f, 0.2f), groundPosition.y, -Lift);

            string s = amount.ToString();
            text.text = s;
            shadow.text = s;
            text.color = kill ? new Color(1f, 0.85f, 0.3f) : Color.white;

            gameObject.SetActive(true);
            Apply();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life)
            {
                gameObject.SetActive(false);
                Pool.Push(this);
                return;
            }
            Apply();
        }

        private void Apply()
        {
            float k = age / Life;
            Camera cam = Camera.main;
            Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;

            // Cikista kisa bir "pop" (1,3 -> 1), sonra kuculmeden solar.
            float pop = 1f + 0.3f * Mathf.Clamp01(1f - k * 5f);
            float size = (kill ? 1.35f : 1f) * pop;

            transform.SetPositionAndRotation(start + up * (Rise * EaseOut(k)), face);
            transform.localScale = Vector3.one * size;

            float a = k < 0.55f ? 1f : Mathf.Clamp01(1f - (k - 0.55f) / 0.45f);
            Color c = text.color; c.a = a; text.color = c;
            Color d = shadow.color; d.a = 0.8f * a; shadow.color = d;
        }

        private static float EaseOut(float t) { return 1f - (1f - t) * (1f - t); }
    }
}

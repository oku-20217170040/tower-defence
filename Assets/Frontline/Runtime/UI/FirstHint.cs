using UnityEngine;
using UnityEngine.UI;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// Ilk 30 saniyenin ipucu (11 Aralik 2026): yeni oyuncu ne yapacagini
    /// bilmiyor. Once "Bir bosluga dokun, kule kur"; ilk kule kurulunca
    /// "Kuleye dokun: yukselt ya da sat"; 30 sn sonra (ya da ikincisi
    /// gosterildikten 8 sn sonra) kendiliginden kaybolur. Dokunmayi YUTMAZ.
    /// </summary>
    public sealed class FirstHint : MonoBehaviour
    {
        public const float TotalSeconds = 30f;
        public const string BuildText = "Bir bosluga dokun, kule kur";
        public const string UpgradeText = "Kuleye dokun: yukselt ya da sat";

        private Battlefield world;
        private Text label;
        private GameObject pill;
        private float born;
        private float upgradeShownAt = -1f;

        public static FirstHint Create(RectTransform canvasRoot)
        {
            var go = new GameObject("IlkIpucu", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            var hint = go.AddComponent<FirstHint>();
            hint.Build((RectTransform)go.transform);
            return hint;
        }

        /// <summary>Saf secim: gecen sureye ve kule varligina gore gosterilecek metin ("" = gizle).</summary>
        public static string TextFor(float elapsed, bool hasTower, float upgradeAge)
        {
            if (elapsed >= TotalSeconds) return "";
            if (!hasTower) return BuildText;
            if (upgradeAge > 8f) return "";
            return UpgradeText;
        }

        private void Build(RectTransform rect)
        {
            UiKit.SetAnchors(rect, 0.06f, 0.335f, 0.94f, 0.395f);
            born = Time.unscaledTime;
            world = FindFirstObjectByType<Battlefield>();

            var bg = UiKit.Panel("Zemin", rect, new Color(0.05f, 0.06f, 0.05f, 0.78f));
            UiKit.Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = false;
            pill = bg.gameObject;

            label = UiKit.Label("Metin", rect, 44, TextAnchor.MiddleCenter, new Color(0.97f, 0.93f, 0.72f));
        }

        private void Update()
        {
            bool hasTower = world != null && world.Towers != null && world.Towers.Count > 0;
            if (hasTower && upgradeShownAt < 0f) upgradeShownAt = Time.unscaledTime;
            float upgradeAge = upgradeShownAt < 0f ? 0f : Time.unscaledTime - upgradeShownAt;

            string text = TextFor(Time.unscaledTime - born, hasTower, upgradeAge);
            if (text.Length == 0) { Destroy(gameObject); return; }

            label.text = text;
        }
    }
}

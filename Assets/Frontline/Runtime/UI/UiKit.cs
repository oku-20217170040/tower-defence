using UnityEngine;
using UnityEngine.UI;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// uGUI parcalarini KOD ile kuran kucuk fabrika. Koy temasi burada:
    /// ahsap levha, parsomen kart, tombul dugme, tek yazi tipi (Oswald, OFL;
    /// Turkce tam). Renkler ve olculer yalniz buradan degisir.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Wood = Rgb(0x6b4527);
        public static readonly Color WoodDark = Rgb(0x4a2e1a);
        public static readonly Color Paper = Rgb(0xf4e6c6);
        public static readonly Color Ink = Rgb(0x4a2e1a);
        public static readonly Color Cream = Rgb(0xfff4d9);
        public static readonly Color Gold = Rgb(0xffd257);
        public static readonly Color Green = Rgb(0x6fa036);
        public static readonly Color Brick = Rgb(0xbd4f33);
        public static readonly Color Sky = Rgb(0x4f86a0);
        public static readonly Color Dim = Rgb(0x9a8a70);

        private static Font cachedFont;
        private static Sprite round;

        public static Color Rgb(int hex, float a = 1f)
        {
            return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);
        }

        public static Font DefaultFont()
        {
            if (cachedFont == null) cachedFont = Resources.Load<Font>("UI/Oswald-Bold");
            if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
        }

        public static Sprite Icon(string name) { return Resources.Load<Sprite>("UI/Icons/" + name); }

        /// <summary>Kule turunun menu ikonu (Frontline/Ikonlari Uret ciktisi).</summary>
        public static Sprite TowerIcon(Frontline.Core.TowerKind kind)
        {
            return Icon("tower_" + kind.ToString().ToLowerInvariant());
        }

        /// <summary>
        /// Ekran tuvali: 1080x2340 referans her oranda sigar (Expand), donen
        /// kok guvenli alana (centik, cubuk) uyar. Arka plan icin canvas'in
        /// kendisi kullanilir.
        /// </summary>
        public static RectTransform Screen(string name, Transform parent, int order, out Canvas canvas)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform root = Container("Guvenli", go.transform);
            root.gameObject.AddComponent<SafeArea>();
            return root;
        }

        /// <summary>
        /// Boyanabilir tombul levha (9 dilim, gri tonlu): koyu kontur, ust
        /// isik, alt kalinlik. Dosya degil kod: her renkte tek sprite.
        /// </summary>
        public static Sprite Round()
        {
            if (round != null) return round;
            const int n = 96;
            const float r = 30f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "UiRound", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Sd(x + 0.5f, y + 0.5f, n, r, 0f);          // dis kenar
                    float face = Sd(x + 0.5f, y + 0.5f - 5f, n, r - 5f, 6f);  // yuz (altta kalinlik)
                    float a = Mathf.Clamp01(0.5f - d);
                    float shade = 0.38f;                                    // kontur
                    float rim = Sd(x + 0.5f, y + 0.5f, n, r - 5f, 5f);
                    shade = Mathf.Lerp(shade, 0.70f, Mathf.Clamp01(0.5f - rim));
                    float light = y > n - 14 ? 1f : 0.93f;
                    shade = Mathf.Lerp(shade, light, Mathf.Clamp01(0.5f - face) * Mathf.Clamp01(0.5f - rim));
                    byte v = (byte)(shade * 255f);
                    px[y * n + x] = new Color32(v, v, v, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            round = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                                  SpriteMeshType.FullRect, new Vector4(38, 38, 38, 38));
            return round;
        }

        private static float Sd(float x, float y, float n, float r, float inset)
        {
            float h = n * 0.5f - inset;
            float qx = Mathf.Abs(x - n * 0.5f) - h + r, qy = Mathf.Abs(y - n * 0.5f) - h + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Duz renkli dikdortgen (karartma, zemin).</summary>
        public static RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            // Saydam panel dokunusu YINE de yutmali: bosluga basmak kule kurmasin.
            image.raycastTarget = true;
            return rect;
        }

        /// <summary>Tombul levha (kart, seri, rozet).</summary>
        public static RectTransform Card(string name, Transform parent, Color color)
        {
            RectTransform rect = Panel(name, parent, color);
            var image = rect.GetComponent<Image>();
            image.sprite = Round();
            image.type = Image.Type.Sliced;
            return rect;
        }

        public static RectTransform Container(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            return rect;
        }

        public static Text Label(string name, Transform parent, int fontSize, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            var text = go.GetComponent<Text>();
            text.font = DefaultFont();
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            // Etiket dokunusu yutmaz; yutan altindaki paneldir.
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Oran dikdortgeninde, sigmazsa kuculen metin.</summary>
        public static Text TextAt(Transform parent, string value, int size, Color color,
                                  float x0, float y0, float x1, float y1,
                                  TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Text t = Label("Metin", parent, size, anchor, color);
            SetAnchors(t.rectTransform, x0, y0, x1, y1);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 20;
            t.resizeTextMaxSize = size;
            t.text = value;
            return t;
        }

        /// <summary>Harita ustunde okunan metin: koyu kontur.</summary>
        public static Text Outlined(Text t, float px = 3f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = WoodDark;
            o.effectDistance = new Vector2(px, -px);
            return t;
        }

        public static Image IconAt(Transform parent, Sprite sprite, float x0, float y0, float x1, float y1)
        {
            var go = new GameObject("Ikon", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            SetAnchors(rect, x0, y0, x1, y1);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        public static Button Button(string name, Transform parent, Color color)
        {
            RectTransform rect = color.a > 0.01f ? Card(name, parent, color) : Panel(name, parent, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            ColorBlock cb = button.colors;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.disabledColor = new Color(0.62f, 0.6f, 0.58f, 0.85f);
            cb.fadeDuration = 0.05f;
            button.colors = cb;
            button.onClick.AddListener(() =>
                Frontline.Runtime.Audio.AudioManager.Instance.PlaySfx(
                    Frontline.Runtime.Audio.AudioManager.UiClick));
            return button;
        }

        public static Button TextButton(Transform parent, string label, int size, Color color,
                                        float x0, float y0, float x1, float y1, UnityEngine.Events.UnityAction onClick,
                                        string icon = null)
        {
            Button b = Button(label, parent, color);
            SetAnchors((RectTransform)b.transform, x0, y0, x1, y1);
            if (icon != null) IconAt(b.transform, Icon(icon), 0.05f, 0.2f, 0.25f, 0.84f);
            Outlined(TextAt(b.transform, label, size, Cream, icon != null ? 0.26f : 0.06f, 0.14f, 0.95f, 0.9f), 2f);
            b.onClick.AddListener(onClick);
            return b;
        }

        public static Button IconButton(Transform parent, string icon, Color color, UnityEngine.Events.UnityAction onClick)
        {
            Button b = Button(icon, parent, color);
            IconAt(b.transform, Icon(icon), 0.2f, 0.24f, 0.8f, 0.84f);
            b.onClick.AddListener(onClick);
            return b;
        }

        public static void Stars(Transform parent, int count, float x0, float y0, float x1, float y1)
        {
            float w = (x1 - x0) / 3f;
            for (int i = 0; i < 3; i++)
            {
                Image s = IconAt(parent, Icon("star"), x0 + w * i, y0, x0 + w * (i + 1), y1);
                if (i >= count) s.color = new Color(0.25f, 0.17f, 0.1f, 0.55f);
            }
        }

        /// <summary>Karartma + ortada parsomen kart + baslik levhasi. Kart doner.</summary>
        public static RectTransform Dialog(RectTransform root, string title, float x0, float y0, float x1, float y1)
        {
            Stretch(root);
            Stretch(Panel("Karartma", root, new Color(0.12f, 0.08f, 0.04f, 0.72f)));
            RectTransform frame = Card("Cerceve", root, Wood);
            SetAnchors(frame, x0, y0, x1, y1);
            RectTransform paper = Card("Kagit", frame, Paper);
            Stretch(paper);
            Inset(paper, 20f, 24f, 20f, 20f);
            RectTransform sign = Card("Baslik", frame, Brick);
            sign.anchorMin = new Vector2(0.12f, 1f);
            sign.anchorMax = new Vector2(0.88f, 1f);
            sign.sizeDelta = new Vector2(0f, 150f);
            sign.anchoredPosition = Vector2.zero;
            Outlined(TextAt(sign, title, 68, Cream, 0.05f, 0.12f, 0.95f, 0.92f));
            return paper;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void SetAnchors(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Koseye/kenara sabit boyutla oturtur (referans piksel).</summary>
        public static void Pin(RectTransform rect, float ax, float ay, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(ax, ay);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }

        public static void Inset(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }

    /// <summary>RectTransform'u her zaman guvenli alana oturtur (donme, boyut degisimi dahil).</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect applied = new Rect(-1f, 0f, 0f, 0f);
        private int w, h;

        private void OnEnable() { Apply(); }
        private void Update() { Apply(); }

        private void Apply()
        {
            Rect s = UnityEngine.Screen.safeArea;
            if (s == applied && w == UnityEngine.Screen.width && h == UnityEngine.Screen.height) return;
            applied = s; w = UnityEngine.Screen.width; h = UnityEngine.Screen.height;
            if (w <= 0 || h <= 0) return;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(Mathf.Clamp01(s.xMin / w), Mathf.Clamp01(s.yMin / h));
            rect.anchorMax = new Vector2(Mathf.Clamp01(s.xMax / w), Mathf.Clamp01(s.yMax / h));
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

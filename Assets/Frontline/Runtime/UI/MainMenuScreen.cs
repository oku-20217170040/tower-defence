using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Frontline.Core;
using Frontline.Runtime.Audio;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// Ana menu ve bolum haritasi. Harita bir koy yoludur: bolum 1 asagida,
    /// koyun kapisinda; yol yukari kivrilir. Tamami kodla kurulur.
    /// </summary>
    public sealed class MainMenuScreen : MonoBehaviour
    {
        public const string MainMenuSceneName = "Frontline_MainMenu";
        public const string RunSceneName = "Frontline_Sandbox";
        public const string GameTitle = "PATİKA NÖBETİ";

        private const float Step = 330f;       // iki bolum arasi (referans piksel)
        private const float MapWidth = 1080f;
        private const float FirstY = 860f;

        /// <summary>Sahne acilinca dogrudan harita gosterilsin mi (oyundan donus).</summary>
        private static bool openMap;

        private Canvas canvas;
        private RectTransform root, home, map, dialog;
        private Texture2D roadTexture;

        private void Awake()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            root = UiKit.Screen("AnaMenu_Canvas", transform, 0, out canvas);

            // Zemin guvenli alanin disina da tasar (centik arkasi bos kalmasin).
            var bg = new GameObject("Arka", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            bg.transform.SetParent(canvas.transform, false);
            bg.transform.SetAsFirstSibling();
            var img = bg.GetComponent<RawImage>();
            img.texture = Resources.Load<Texture2D>("UI/menu_bg");
            img.color = img.texture != null ? Color.white : UiKit.Rgb(0x86ab52);
            img.raycastTarget = false;
            var fit = bg.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = img.texture != null ? (float)img.texture.width / img.texture.height : 0.46f;

            BuildHome();
            if (openMap) ShowMap();
            openMap = false;
        }

        private void Start() { AudioManager.Instance.PlayMusic(AudioManager.Music); }

        private void OnDestroy() { if (roadTexture != null) Destroy(roadTexture); }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            var up = root.GetComponentInChildren<UpgradeOverlay>();
            var set = root.GetComponentInChildren<SettingsOverlay>();
            var book = root.GetComponentInChildren<BookOverlay>();
            if (up != null) Destroy(up.gameObject);
            else if (book != null) Destroy(book.gameObject);
            else if (set != null) Destroy(set.gameObject);
            else if (dialog != null) Destroy(dialog.gameObject);
            else if (map != null) ShowHome();
            else Application.Quit();
        }

        private void BuildHome()
        {
            home = UiKit.Container("AnaSayfa", root);

            RectTransform sign = UiKit.Card("Tabela", home, UiKit.Wood);
            UiKit.SetAnchors(sign, 0.08f, 0.765f, 0.92f, 0.905f);
            RectTransform face = UiKit.Card("Yuz", sign, UiKit.Rgb(0x9a6a3c));
            UiKit.Stretch(face);
            UiKit.Inset(face, 18f, 22f, 18f, 18f);
            UiKit.Outlined(UiKit.TextAt(face, GameTitle, 130, UiKit.Cream, 0.05f, 0.34f, 0.95f, 0.95f), 5f);
            UiKit.Outlined(UiKit.TextAt(face, "Köyün yolunu böceklere bırakma", 46, UiKit.Gold, 0.05f, 0.08f, 0.95f, 0.36f), 2f);

            int next = LevelProgress.NextIndex();
            UiKit.TextButton(home, LevelProgress.TotalStars() == 0 ? "BAŞLA" : "BÖLÜM " + (next + 1), 84, UiKit.Green,
                0.12f, 0.325f, 0.88f, 0.41f, () => RunScreen.Play(next), "play");
            UiKit.TextButton(home, "HARİTA", 58, UiKit.Brick, 0.12f, 0.25f, 0.88f, 0.315f, ShowMap, "map");
            // Ek modlar ilk bolgenin yarisinda acilir: once oyunu ogren.
            bool modes = next >= ModesOpenAt;
            int best = LevelProgress.EndlessBest, today = LevelProgress.DailyStars;
            Mode("SONSUZ NÖBET", !modes ? ModesOpenAt + ". bölümden sonra" : best > 0 ? "Rekor: " + best + ". dalga" : "Kaç dalga dayanırsın?",
                modes, UiKit.Rgb(0x6a4f86), 0.12f, 0.495f, modes ? "eye" : "lock", () =>
                {
                    LevelProgress.EndlessSeed = Random.Range(1, 1000000);
                    PlayMode(Campaign.EndlessName);
                });
            Mode("GÜNÜN NÖBETİ", !modes ? ModesOpenAt + ". bölümden sonra" : today > 0 ? "Bugün " + today + " yıldız" : "Bugüne özel harita",
                modes, UiKit.Rgb(0xb5752b), 0.505f, 0.88f, modes ? "star" : "lock", () => PlayMode(Campaign.DailyName));
            UiKit.TextButton(home, "ATÖLYE", 44, UiKit.Wood, 0.12f, 0.085f, 0.367f, 0.145f, () => UpgradeOverlay.Open(root));
            UiKit.TextButton(home, "DEFTER", 44, UiKit.Wood, 0.377f, 0.085f, 0.623f, 0.145f, () => BookOverlay.Open(root));
            UiKit.TextButton(home, "AYARLAR", 44, UiKit.Sky, 0.633f, 0.085f, 0.88f, 0.145f, () => SettingsOverlay.Open(root));
        }

        private const int ModesOpenAt = 4;

        private void Mode(string title, string sub, bool open, Color color, float x0, float x1, string icon, UnityEngine.Events.UnityAction go)
        {
            Button b = UiKit.Button(title, home, open ? color : UiKit.Dim);
            UiKit.SetAnchors((RectTransform)b.transform, x0, 0.155f, x1, 0.24f);
            UiKit.IconAt(b.transform, UiKit.Icon(icon), 0.04f, 0.28f, 0.24f, 0.82f);
            UiKit.Outlined(UiKit.TextAt(b.transform, title, 40, UiKit.Cream, 0.26f, 0.50f, 0.97f, 0.88f), 2f);
            UiKit.TextAt(b.transform, sub, 30, UiKit.Cream, 0.26f, 0.18f, 0.97f, 0.50f);
            b.interactable = open;
            b.onClick.AddListener(go);
        }

        private static void PlayMode(string name)
        {
            LevelSelection.SelectedLevelName = name;
            Time.timeScale = 1f;
            SceneManager.LoadScene(RunSceneName);
        }

        private void ShowHome()
        {
            if (map != null) Destroy(map.gameObject);
            map = null;
            home.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------ bolum haritasi

        private static float RoadX(float y)
        {
            float t = (y - FirstY) / Step;
            return MapWidth * 0.5f + 270f * Mathf.Sin(t * 1.35f + 0.4f) + 60f * Mathf.Sin(t * 0.53f + 2f);
        }

        private void ShowMap()
        {
            home.gameObject.SetActive(false);
            map = UiKit.Container("Harita", root);

            RectTransform view = UiKit.Panel("Gorunum", map, UiKit.Rgb(0x86ab52));
            UiKit.Stretch(view);
            // Centik ve gezinme cubugunun arkasina da uzansin.
            view.offsetMin = new Vector2(-400f, -300f);
            view.offsetMax = new Vector2(400f, 300f);
            view.gameObject.AddComponent<RectMask2D>();

            float height = FirstY + Step * (Campaign.Count - 1) + 900f;
            RectTransform content = UiKit.Container("Icerik", view);
            content.anchorMin = new Vector2(0.5f, 0f);
            content.anchorMax = new Vector2(0.5f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.sizeDelta = new Vector2(1900f, height);

            var road = new GameObject("Yol", typeof(RectTransform), typeof(RawImage));
            road.transform.SetParent(content, false);
            UiKit.Stretch((RectTransform)road.transform);
            var raw = road.GetComponent<RawImage>();
            if (roadTexture == null) roadTexture = BuildRoad(1900f, height);
            raw.texture = roadTexture;
            raw.raycastTarget = false;

            Scatter(content, height);
            Image village = MapIcon(content, "base", RoadX(FirstY - 280f), FirstY - 250f, 400f);
            village.transform.SetAsLastSibling();

            int current = LevelProgress.NextIndex();
            for (int i = 0; i < Campaign.Regions.Length; i++) RegionSign(content, i);
            for (int i = 0; i < Campaign.Count; i++) Node(content, i, i == current);

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;
            Canvas.ForceUpdateCanvases();
            float room = height - view.rect.height;
            float want = FirstY + Step * current - view.rect.height * 0.45f;
            content.anchoredPosition = new Vector2(0f, -Mathf.Clamp(want, 0f, Mathf.Max(0f, room)));

            RectTransform bar = UiKit.Card("Ust", map, UiKit.Wood);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.offsetMin = new Vector2(16f, -166f);
            bar.offsetMax = new Vector2(-16f, -12f);
            Button back = UiKit.IconButton(bar, "back", UiKit.Brick, ShowHome);
            UiKit.SetAnchors((RectTransform)back.transform, 0.02f, 0.12f, 0.15f, 0.92f);
            Text where = UiKit.Outlined(UiKit.TextAt(bar, Campaign.Regions[Campaign.RegionOf(current)], 58, UiKit.Cream, 0.17f, 0.12f, 0.60f, 0.92f), 3f);
            scroll.onValueChanged.AddListener(_ =>
            {
                float mid = -content.anchoredPosition.y + view.rect.height * 0.5f;
                where.text = Campaign.Regions[Campaign.RegionOf(Mathf.Clamp(Mathf.RoundToInt((mid - FirstY) / Step), 0, Campaign.Count - 1))];
            });
            UiKit.IconAt(bar, UiKit.Icon("star"), 0.62f, 0.22f, 0.71f, 0.86f);
            UiKit.Outlined(UiKit.TextAt(bar, LevelProgress.TotalStars() + "/" + Campaign.Count * 3, 52, UiKit.Gold, 0.72f, 0.12f, 0.97f, 0.92f, TextAnchor.MiddleLeft), 2f);

            Button shop = UiKit.IconButton(map, "hammer", UiKit.Wood, () => UpgradeOverlay.Open(root));
            UiKit.Pin((RectTransform)shop.transform, 1f, 0f, -28f, 36f, 170f, 170f);
        }

        /// <summary>Bolgenin giris tabelasi: adi ve sonundaki dev.</summary>
        private void RegionSign(RectTransform content, int region)
        {
            int first = region * Campaign.PerRegion;
            float y = FirstY + Step * first - Step * 0.5f;
            if (region == 0) return;               // ilk bolgenin tabelasi koyun kendisi
            RectTransform sign = UiKit.Card("BolgeTabelasi", content, UiKit.Wood);
            UiKit.Pin(sign, 0f, 0f, 0f, 0f, 620f, 120f);
            sign.pivot = new Vector2(0.5f, 0.5f);
            sign.anchoredPosition = new Vector2(410f + MapWidth * 0.5f, y);
            sign.GetComponent<Image>().raycastTarget = false;
            UiKit.Outlined(UiKit.TextAt(sign, Campaign.Regions[region].ToUpper(new System.Globalization.CultureInfo("tr-TR")), 56, UiKit.Gold, 0.05f, 0.14f, 0.95f, 0.92f), 3f);
        }

        private void Node(RectTransform content, int index, bool current)
        {
            LevelDefinition level = Campaign.Levels[index];
            bool open = LevelProgress.IsOpen(index);
            int stars = LevelProgress.Stars(level.Name);
            float y = FirstY + Step * index;

            Button b = UiKit.Button("Bolum_" + level.Name, content, !open ? UiKit.Dim : current ? UiKit.Gold : UiKit.Brick);
            var r = (RectTransform)b.transform;
            bool boss = level.Boss != UnitType.Infantry;
            float size = current ? 186f : boss ? 180f : 160f;
            UiKit.Pin(r, 0f, 0f, 0f, 0f, size, size);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(410f + RoadX(y), y);
            if (open) UiKit.Outlined(UiKit.TextAt(b.transform, (index + 1).ToString(), 84, UiKit.Cream, 0.08f, 0.16f, 0.92f, 0.92f), 4f);
            else UiKit.IconAt(b.transform, UiKit.Icon("lock"), 0.24f, 0.26f, 0.76f, 0.82f);
            if (boss) UiKit.IconAt(b.transform, UiKit.Icon("enemy_" + level.Boss.ToString().ToLowerInvariant()), 0.55f, 0.62f, 1.2f, 1.28f);
            b.interactable = open;
            b.onClick.AddListener(() => OpenLevel(index));
            if (current) b.gameObject.AddComponent<Pulse>();

            if (stars > 0)
            {
                RectTransform row = UiKit.Card("Yildizlar", content, UiKit.WoodDark);
                UiKit.Pin(row, 0f, 0f, 0f, 0f, 190f, 74f);
                row.pivot = new Vector2(0.5f, 0.5f);
                row.anchoredPosition = new Vector2(410f + RoadX(y), y - size * 0.5f - 22f);
                row.GetComponent<Image>().raycastTarget = false;
                UiKit.Stars(row, stars, 0.08f, 0.2f, 0.92f, 0.9f);
            }
        }

        private void OpenLevel(int index)
        {
            LevelDefinition level = Campaign.Levels[index];
            var go = new GameObject("BolumKarti", typeof(RectTransform));
            go.transform.SetParent(root, false);
            dialog = (RectTransform)go.transform;
            RectTransform card = UiKit.Dialog(dialog, "BÖLÜM " + (index + 1), 0.08f, 0.27f, 0.92f, 0.72f);
            UiKit.TextAt(card, level.Title, 66, UiKit.Brick, 0.06f, 0.80f, 0.94f, 0.91f);
            UiKit.Stars(card, LevelProgress.Stars(level.Name), 0.24f, 0.66f, 0.76f, 0.80f);
            UiKit.TextAt(card, level.Intro, 42, UiKit.Ink, 0.07f, 0.53f, 0.93f, 0.66f);
            UiKit.TextAt(card, Facts(level), 38, UiKit.Rgb(0x7a5a3a), 0.07f, 0.47f, 0.93f, 0.53f);

            UnitMix[] mix = UnitRoster.ForTier(level.EnemyTier);
            int n = mix.Length + 1;
            float w = Mathf.Min(0.86f / n, 0.2f), x0 = 0.5f - w * n * 0.5f;
            for (int i = 0; i < n; i++)
            {
                UnitType type = i == 0 ? UnitType.Infantry : mix[i - 1].Profile.Type;
                UiKit.IconAt(card, UiKit.Icon("enemy_" + type.ToString().ToLowerInvariant()), x0 + w * i, 0.32f, x0 + w * (i + 1), 0.47f);
            }
            UiKit.TextButton(card, "SAVUN", 64, UiKit.Green, 0.08f, 0.14f, 0.92f, 0.30f, () => RunScreen.Play(index), "play");
            UiKit.TextButton(card, "VAZGEÇ", 40, UiKit.Wood, 0.28f, 0.03f, 0.72f, 0.13f, () => Destroy(go));
        }

        /// <summary>Bolumun kisa kunyesi: dalga, yuva sayisi, beklenen hava, dev.</summary>
        private static string Facts(LevelDefinition level)
        {
            string s = level.TotalWaves + " dalga  ·  " + Blueprints.GateCount(level.Blueprint) + " yuva";
            var seen = new System.Collections.Generic.HashSet<char>();
            for (int i = 0; i < level.Nature.Length && i < level.TotalWaves / 3; i++)
                if (seen.Add(level.Nature[i])) s += "  ·  " + Frontline.Core.Nature.Title(Frontline.Core.Nature.Parse(level.Nature[i]));
            return level.Boss != UnitType.Infantry ? s + "  ·  " + Campaign.BossName(level.Boss) : s;
        }

        private static Image MapIcon(RectTransform content, string icon, float x, float y, float size)
        {
            Image i = UiKit.IconAt(content, UiKit.Icon(icon), 0f, 0f, 0f, 0f);
            i.rectTransform.sizeDelta = new Vector2(size, size);
            i.rectTransform.anchoredPosition = new Vector2(410f + x, y);
            return i;
        }

        private static void Scatter(RectTransform content, float height)
        {
            string[] names = { "deco_tree", "deco_pine", "deco_hay", "deco_scarecrow", "deco_well", "deco_tree", "deco_bush", "deco_cart" };
            var rnd = new System.Random(4);
            for (float y = height - 80f; y > 260f; y -= 78f)
            {
                float x = -330f + (float)rnd.NextDouble() * 1740f;
                if (Mathf.Abs(x - RoadX(y)) < 220f || Mathf.Abs(y - FirstY + 250f) < 260f && Mathf.Abs(x - RoadX(FirstY - 280f)) < 330f) continue;
                MapIcon(content, names[rnd.Next(names.Length)], x, y, 150f + 50f * (float)rnd.NextDouble());
            }
        }

        /// <summary>Oyundaki patikanin ayni dili: cayir, koyu kenar, toprak, teker izi, orta ot.</summary>
        private static Texture2D BuildRoad(float width, float height)
        {
            const float px = 5f;                    // referans piksel / doku pikseli
            int w = Mathf.CeilToInt(width / px), h = Mathf.CeilToInt(height / px);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { name = "KoyYolu", wrapMode = TextureWrapMode.Clamp };
            var data = new Color32[w * h];
            Color32 grass = UiKit.Rgb(0x86ab52), light = UiKit.Rgb(0x94b65b), edge = UiKit.Rgb(0x8f6b45),
                    dirt = UiKit.Rgb(0xcca670), rut = UiKit.Rgb(0xad8759), tuft = UiKit.Rgb(0x9eb35e),
                    fallen = UiKit.Rgb(0xc29a4a), fallLight = UiKit.Rgb(0xd2ad5b), dark = UiKit.Rgb(0x47685f), nightLight = UiKit.Rgb(0x537a6c),
                    water = UiKit.Rgb(0x5fb0c6), sand = UiKit.Rgb(0xd9c48b), snow = UiKit.Rgb(0xe4ecf0), snowLight = UiKit.Rgb(0xf3f7f9);
            for (int j = 0; j < h; j++)
            {
                float y = (j + 0.5f) * px;
                float cx = RoadX(y);
                float slope = (RoadX(y + 4f) - RoadX(y - 4f)) / 8f;
                float cos = 1f / Mathf.Sqrt(1f + slope * slope);
                int lv = Mathf.Clamp(Mathf.RoundToInt((y - FirstY) / Step), 0, Campaign.Count - 1);
                LevelTheme theme = Campaign.Levels[lv].Theme;
                bool winter = theme == LevelTheme.Snow, fall = theme == LevelTheme.Autumn, night = theme == LevelTheme.Night;
                bool river = Campaign.RegionOf(lv) == 1;
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) * px - 410f;
                    float wob = Mathf.Sin(x * 0.021f + Mathf.Sin(y * 0.017f) * 1.7f) * Mathf.Sin(y * 0.026f + Mathf.Sin(x * 0.013f) * 1.9f);
                    float d = Mathf.Abs(x - cx) * cos + wob * 9f;
                    Color32 c = wob > 0.35f ? (winter ? snowLight : fall ? fallLight : night ? nightLight : light)
                                            : (winter ? snow : fall ? fallen : night ? dark : grass);
                    // Nehir Boyu: yolun yaninda kivrilan dere.
                    if (river) { float bank = Mathf.Abs(x - cx - 330f * Mathf.Sin(y * 0.0021f + 1f) - 40f * wob); if (bank < 62f) c = sand; if (bank < 50f) c = water; }
                    if (d < 98f) c = edge;
                    if (d < 88f) c = dirt;
                    if (d > 38f && d < 56f) c = rut;
                    if (d < 15f && Mathf.Sin(y * 0.03f) + wob > -0.2f) c = winter ? snow : tuft;
                    data[j * w + i] = c;
                }
            }
            tex.SetPixels32(data);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Oyundan bolum haritasina doner; menu sahnesi yoksa uygulamadan cikar.</summary>
        public static void OpenMap()
        {
            Time.timeScale = 1f;
            openMap = true;
            if (Application.CanStreamedLevelBeLoaded(MainMenuSceneName)) SceneManager.LoadScene(MainMenuSceneName);
            else Application.Quit();
        }
    }

    /// <summary>Siradaki bolum dugmesi hafifce nefes alir.</summary>
    public sealed class Pulse : MonoBehaviour
    {
        private void Update()
        {
            transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f));
        }
    }
}

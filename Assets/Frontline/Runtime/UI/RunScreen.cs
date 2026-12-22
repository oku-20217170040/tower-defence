using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Frontline.Core;
using Frontline.Core.UI;
using Frontline.Runtime.Audio;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// Oyun ici ekran: ustte ahsap levha (can, besin, dalga), sag altta basparmak
    /// menzilinde hiz + dalgayi cagir, sol altta duraklat. Harita ortada bos
    /// kalir. Bittiginde yildizli sonuc karti ve sonraki seviye.
    /// </summary>
    public sealed class RunScreen : MonoBehaviour
    {
        public RunController run;
        public HomeBaseHealth homeBase;
        public UnitSpawner spawner;
        public EconomyRunner economy;
        public GameSpeedControl speed;
        public TowerPlacer placer;
        public DraftView draft;

        private Canvas canvas;
        private RectTransform root;
        private Text healthText, foodText, waveText, remainingText, speedText, callText;
        private RectTransform waveFill;
        private GameObject callButton;
        private PauseOverlay pause;
        private RunState shown = RunState.Running;
        private int lastHp = -1, lastFood = -1;

        private void Awake()
        {
            if (run == null) run = FindFirstObjectByType<RunController>();
            if (homeBase == null) homeBase = FindFirstObjectByType<HomeBaseHealth>();
            if (spawner == null) spawner = FindFirstObjectByType<UnitSpawner>();
            if (economy == null) economy = FindFirstObjectByType<EconomyRunner>();
            if (speed == null) speed = FindFirstObjectByType<GameSpeedControl>();
            if (placer == null) placer = FindFirstObjectByType<TowerPlacer>();
            if (draft == null) draft = FindFirstObjectByType<DraftView>();
        }

        // Start: baskalarinin Awake'te kurdugu veriyi okur.
        private void Start()
        {
            UiTouchGuard.Clear();
            root = UiKit.Screen("RunScreen_Canvas", transform, 100, out canvas);
            BuildTop();
            BuildBottom();

            LevelDefinition level = LevelSelection.Current();
            if (level != null && !string.IsNullOrEmpty(level.Intro)) LevelBanner.Show(root, level);
            if (level == null || Campaign.IndexOf(level.Name) <= 0) FirstHint.Create(root);
            AudioManager.Instance.PlayMusic(AudioManager.Music);

            world = run != null ? run.world : null;
            if (world != null) { world.WavePrepared += OnPrepared; world.SceneryClearedDetailed += OnFelled; }
            if (placer != null) placer.Refused += Toast;
            if (world != null && world.Grid != null) OnPrepared(Mathf.Max(1, run.CurrentWave + 1));
        }

        private void OnDestroy()
        {
            if (world != null) { world.WavePrepared -= OnPrepared; world.SceneryClearedDetailed -= OnFelled; }
            if (placer != null) placer.Refused -= Toast;
        }

        // ---------------------------------------------- dalga habercisi, yuva oklari, dev cani

        private Battlefield world;
        private RectTransform notice, bossBar, bossFill;
        private Text bossName, toast;
        private RectTransform toastCard;
        private float noticeUntil, toastUntil, dustAt;
        private readonly System.Collections.Generic.List<RectTransform> arrows = new System.Collections.Generic.List<RectTransform>();
        private int felled;

        private void OnFelled(int cell, SceneryKind kind, float hp) { if (!SceneryRewardRunner.Suppressed) felled++; }

        private void OnPrepared(int wave)
        {
            if (notice != null) Destroy(notice.gameObject);
            NatureKind sky = world.Nature.Kind;
            UnitType boss = run.BossFor(wave);
            if (sky == NatureKind.None && boss == UnitType.Infantry) return;
            bool dev = boss != UnitType.Infantry;
            notice = UiKit.Card("Haberci", root, dev ? UiKit.Brick : UiKit.Paper);
            UiKit.SetAnchors(notice, 0.08f, 0.76f, 0.92f, 0.86f);
            notice.GetComponent<Image>().raycastTarget = false;
            Color ink = dev ? UiKit.Cream : UiKit.Ink;
            UiKit.TextAt(notice, dev ? Campaign.BossName(boss) + " geliyor!" : Frontline.Core.Nature.Title(sky), 58, dev ? UiKit.Gold : UiKit.Brick, 0.05f, 0.48f, 0.95f, 0.94f);
            UiKit.TextAt(notice, dev ? (sky != NatureKind.None ? Frontline.Core.Nature.Title(sky) + ". " : "") + "Dalganın sonunda. Kapıya varırsa 10 can götürür." : Frontline.Core.Nature.Effect(sky),
                38, ink, 0.05f, 0.10f, 0.95f, 0.50f);
            PopScale.Play(notice.gameObject);
            noticeUntil = Time.unscaledTime + 7f;
        }

        /// <summary>Alt orta kisa not (engele dokunma gibi).</summary>
        public void Toast(string text)
        {
            if (toastCard == null)
            {
                toastCard = UiKit.Card("Not", root, UiKit.WoodDark);
                UiKit.Pin(toastCard, 0.5f, 0f, 0f, 214f, 900f, 96f);
                toastCard.GetComponent<Image>().raycastTarget = false;
                toast = UiKit.TextAt(toastCard, "", 38, UiKit.Cream, 0.04f, 0.1f, 0.96f, 0.95f);
            }
            toastCard.gameObject.SetActive(true);
            toast.text = text;
            toastUntil = Time.unscaledTime + 2.6f;
        }

        /// <summary>Beklerken acik yuvalari gosterir: ekrandaysa ustunde, degilse kenarda ok. Dokununca oraya bakar.</summary>
        private void Gates(bool waiting)
        {
            int n = waiting && world != null && world.Space != null && pause == null ? world.OpenGates.Count : 0;
            while (arrows.Count < n)
            {
                int slot = arrows.Count;
                Button b = UiKit.Button("YuvaOku", root, UiKit.Brick);
                Image i = UiKit.IconAt(b.transform, UiKit.Icon("back"), 0.2f, 0.2f, 0.8f, 0.8f);
                i.name = "Ok";
                UiKit.Pin((RectTransform)b.transform, 0.5f, 0.5f, 0f, 0f, 118f, 118f);
                b.transform.SetSiblingIndex(0);
                b.onClick.AddListener(() => { if (slot < world.OpenGates.Count) MapCamera.Instance.Glance(world.GateWorld(world.OpenGates[slot]), 2f); });
                arrows.Add((RectTransform)b.transform);
            }
            Camera cam = Camera.main;
            Rect full = root.rect;
            for (int i = 0; i < arrows.Count; i++)
            {
                arrows[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                int gate = world.OpenGates[i];
                Vector3 v = cam.WorldToViewportPoint(world.GateWorld(gate));
                if (v.z < 0f) v = new Vector3(1f - v.x, 1.5f, 1f);
                float x = Mathf.Clamp(v.x, 0.08f, 0.92f), y = Mathf.Clamp(v.y, 0.20f, 0.83f);
                bool off = Mathf.Abs(v.x - x) > 0.001f || Mathf.Abs(v.y - y) > 0.001f;
                Vector2 dir;
                if (off) dir = new Vector2((v.x - x) * full.width, (v.y - y) * full.height);
                else
                {
                    Vector3 a = cam.WorldToViewportPoint(world.GateWorld(gate) - world.GateOut(gate));
                    dir = new Vector2((a.x - v.x) * full.width, (a.y - v.y) * full.height);
                }
                float bob = 10f * Mathf.Sin(Time.unscaledTime * 5f + i);
                arrows[i].anchoredPosition = new Vector2((x - 0.5f) * full.width, (y - 0.5f) * full.height) + dir.normalized * bob;
                arrows[i].GetChild(0).localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 180f);
            }
            if (n > 0 && Time.time > dustAt)
            {
                dustAt = Time.time + 0.55f;
                foreach (int g in world.OpenGates) Blast.Burrow(world.GateWorld(g) + world.GateOut(g) * 0.7f);
            }
        }

        private void BossBar()
        {
            UnitAgent b = spawner != null ? spawner.Boss : null;
            bool on = b != null && b.Health != null && b.Health.IsAlive;
            if (on && bossBar == null)
            {
                bossBar = UiKit.Card("DevCani", root, UiKit.WoodDark);
                bossBar.anchorMin = new Vector2(0.1f, 1f);
                bossBar.anchorMax = new Vector2(0.9f, 1f);
                bossBar.pivot = new Vector2(0.5f, 1f);
                bossBar.sizeDelta = new Vector2(0f, 92f);
                bossBar.anchoredPosition = new Vector2(0f, -180f);
                bossBar.GetComponent<Image>().raycastTarget = false;
                RectTransform track = UiKit.Panel("Yatak", bossBar, UiKit.Rgb(0x2c1a0e));
                UiKit.SetAnchors(track, 0.03f, 0.20f, 0.97f, 0.84f);
                track.GetComponent<Image>().raycastTarget = false;
                bossFill = UiKit.Panel("Can", track, UiKit.Brick);
                bossFill.GetComponent<Image>().raycastTarget = false;
                bossName = UiKit.Outlined(UiKit.TextAt(bossBar, "", 46, UiKit.Cream, 0.05f, 0.14f, 0.95f, 0.92f), 2f);
                Haptic.Pulse();
            }
            if (bossBar == null) return;
            if (bossBar.gameObject.activeSelf != on) bossBar.gameObject.SetActive(on);
            if (!on) return;
            UiKit.SetAnchors(bossFill, 0f, 0f, Mathf.Clamp01(b.Health.CurrentHp / b.Health.MaxHp), 1f);
            bossName.text = Campaign.BossName(b.profile.Type);
        }

        private void BuildTop()
        {
            RectTransform bar = UiKit.Card("UstLevha", root, UiKit.Wood);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(16f, -166f);
            bar.offsetMax = new Vector2(-16f, -12f);

            UiKit.IconAt(bar, UiKit.Icon("heart"), 0.025f, 0.24f, 0.105f, 0.84f);
            healthText = UiKit.Outlined(UiKit.TextAt(bar, "", 58, UiKit.Cream, 0.115f, 0.14f, 0.29f, 0.92f, TextAnchor.MiddleLeft), 2f);
            UiKit.IconAt(bar, UiKit.Icon("coin"), 0.30f, 0.24f, 0.38f, 0.84f);
            foodText = UiKit.Outlined(UiKit.TextAt(bar, "", 58, UiKit.Gold, 0.39f, 0.14f, 0.57f, 0.92f, TextAnchor.MiddleLeft), 2f);

            waveText = UiKit.Outlined(UiKit.TextAt(bar, "", 48, UiKit.Cream, 0.58f, 0.44f, 0.80f, 0.92f, TextAnchor.MiddleLeft), 2f);
            remainingText = UiKit.TextAt(bar, "", 36, UiKit.Rgb(0xe8cf9c), 0.80f, 0.44f, 0.97f, 0.90f, TextAnchor.MiddleRight);
            RectTransform track = UiKit.Panel("Cubuk", bar, UiKit.WoodDark);
            UiKit.SetAnchors(track, 0.58f, 0.26f, 0.97f, 0.40f);
            waveFill = UiKit.Panel("Dolgu", track, UiKit.Gold);
            UiKit.SetAnchors(waveFill, 0f, 0f, 0f, 1f);
        }

        private void BuildBottom()
        {
            Button p = UiKit.IconButton(root, "pause", UiKit.Wood, OnPauseClicked);
            UiKit.Pin((RectTransform)p.transform, 0f, 0f, 28f, 36f, 150f, 150f);

            Button s = UiKit.Button("Hiz", root, UiKit.Wood);
            UiKit.Pin((RectTransform)s.transform, 1f, 0f, -28f, 36f, 170f, 150f);
            speedText = UiKit.Outlined(UiKit.TextAt(s.transform, "", 62, UiKit.Gold, 0.08f, 0.14f, 0.92f, 0.92f), 2f);
            s.onClick.AddListener(() => { if (speed != null) speed.Cycle(); });

            Button c = UiKit.Button("DalgayiCagir", root, UiKit.Green);
            UiKit.Pin((RectTransform)c.transform, 0.5f, 0f, 0f, 36f, 500f, 150f);
            callText = UiKit.Outlined(UiKit.TextAt(c.transform, "", 50, UiKit.Cream, 0.06f, 0.14f, 0.94f, 0.9f), 2f);
            c.onClick.AddListener(() => { if (run != null) run.CallWaveNow(); });
            callButton = c.gameObject;
        }

        private void Update()
        {
            if (healthText == null) return;

            if (homeBase != null && homeBase.CurrentHp != lastHp)
            {
                if (lastHp >= 0 && homeBase.CurrentHp < lastHp) { PopScale.Play(healthText.gameObject); Haptic.Pulse(); }
                lastHp = homeBase.CurrentHp;
                healthText.text = HudFormat.Health(homeBase.CurrentHp, homeBase.maxHp);
                healthText.color = homeBase.CurrentHp * 3 <= homeBase.maxHp ? UiKit.Rgb(0xff8a70) : UiKit.Cream;
            }
            if (economy != null && economy.Economy != null && economy.Economy.Balance != lastFood)
            {
                lastFood = economy.Economy.Balance;
                foodText.text = lastFood < 10000 ? lastFood.ToString() : HudFormat.Compact(lastFood);
            }
            if (run == null) return;

            waveText.text = HudFormat.Wave(run.CurrentWave, run.Endless ? 0 : run.totalWaves);
            float done = 0f;
            if (run.CurrentWave > 0 && spawner != null)
            {
                int total = run.CountForWave(run.CurrentWave);
                int left = Mathf.Clamp(total - spawner.WaveResolved, 0, total);
                remainingText.text = left > 0 ? left + " böcek" : "";
                done = total > 0 ? 1f - (float)left / total : 0f;
            }
            else remainingText.text = "";
            waveFill.anchorMax = new Vector2(Mathf.Clamp01(done), 1f);

            if (speed != null) speedText.text = speed.Label;

            bool waiting = run.State == RunState.Running && run.WaitLeft > 0f;
            if (callButton.activeSelf != waiting) callButton.SetActive(waiting);
            if (waiting) callText.text = "DALGAYI ÇAĞIR  " + Mathf.CeilToInt(run.WaitLeft);

            Gates(waiting);
            BossBar();
            if (notice != null && Time.unscaledTime > noticeUntil) Destroy(notice.gameObject);
            if (toastCard != null && toastCard.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastCard.gameObject.SetActive(false);

            if (run.State != shown)
            {
                shown = run.State;
                ShowResult(shown == RunState.Won);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (run.State != RunState.Running) MainMenuScreen.OpenMap();
                else if (pause != null) pause.Resume();
                else if (RadialBuildMenu.Instance != null && RadialBuildMenu.Instance.IsOpen) RadialBuildMenu.Instance.Close();
                else OnPauseClicked();
            }
        }

        private void OnPauseClicked()
        {
            if (pause != null || run == null || run.State != RunState.Running) return;
            pause = PauseOverlay.Open(root, speed != null ? speed.Current : 1f);
        }

        private void OnApplicationPause(bool paused)
        {
            // Telefon cagrisi / ana ekran: donuste oyun kendi basina akmasin.
            if (paused && root != null) OnPauseClicked();
        }

        private void ShowResult(bool won)
        {
            if (RadialBuildMenu.Instance != null) RadialBuildMenu.Instance.Close();
            LevelDefinition level = LevelSelection.Current();
            int index = level != null ? Campaign.IndexOf(level.Name) : -1;
            int stars = won ? Campaign.StarsFor(homeBase.CurrentHp, homeBase.maxHp) : 0;
            if (index >= 0) LevelProgress.Record(level.Name, stars);
            bool endless = run.Endless, daily = level != null && level.Name == Campaign.DailyName, record = false;
            if (endless) record = LevelProgress.BestStat("sonsuz.rekor", run.CurrentWave);
            if (daily && won) LevelProgress.BestStat("gunluk." + LevelProgress.Today, stars);
            if (daily && won && stars > 0 && LevelProgress.BestStat("gunluk.son", LevelProgress.Today)) LevelProgress.AddStat("gunluk.sayi", 1);
            LevelProgress.AddStat("bocek", spawner.TotalKilled);
            LevelProgress.AddStat("yikim", felled);
            if (won && level != null && level.Boss != UnitType.Infantry) LevelProgress.AddStat("dev", 1);
            if (won && homeBase.CurrentHp == homeBase.maxHp) LevelProgress.AddStat("kusursuz", 1);
            PlayerPrefs.Save();

            var go = new GameObject("Sonuc", typeof(RectTransform));
            go.transform.SetParent(root, false);
            RectTransform card = UiKit.Dialog((RectTransform)go.transform, won ? "KÖY KURTULDU" : endless ? "NÖBET BİTTİ" : "KÖY DÜŞTÜ",
                0.07f, 0.27f, 0.93f, 0.72f);

            if (won) UiKit.Stars(card, stars, 0.14f, 0.60f, 0.86f, 0.90f);
            else UiKit.IconAt(card, UiKit.Icon("enemy_infantry"), 0.3f, 0.60f, 0.7f, 0.90f);

            string line = endless ? run.CurrentWave + ". dalgaya kadar dayandın." + (record ? " Yeni rekor!" : " Rekorun: " + LevelProgress.EndlessBest) : won
                ? (stars == 3 ? "Köy neredeyse hiç zarar görmedi." : "Üç yıldız için daha az böcek kaçır.")
                : run.CurrentWave + ". dalgaya kadar dayandın. Kulelerini yolun başına yay.";
            UiKit.TextAt(card, line, 44, UiKit.Ink, 0.07f, 0.46f, 0.93f, 0.60f);

            var meta = FindFirstObjectByType<MetaProgressRunner>();
            RectTransform prize = UiKit.Card("Odul", card, UiKit.Rgb(0xe2c993));
            UiKit.SetAnchors(prize, 0.12f, 0.33f, 0.88f, 0.46f);
            UiKit.IconAt(prize, UiKit.Icon("seed"), 0.06f, 0.2f, 0.2f, 0.86f);
            UiKit.TextAt(prize, "+" + (meta != null ? meta.LastEarned : 0) + " tohum   ·   " + spawner.TotalKilled + " böcek", 44,
                UiKit.Ink, 0.21f, 0.12f, 0.96f, 0.92f);

            bool next = won && index >= 0 && index + 1 < Campaign.Count;
            if (next) UiKit.TextButton(card, "SONRAKİ BÖLÜM", 56, UiKit.Green, 0.08f, 0.17f, 0.92f, 0.32f, () => Play(index + 1));
            else UiKit.TextButton(card, "TEKRAR DENE", 56, UiKit.Green, 0.08f, 0.17f, 0.92f, 0.32f, Restart);
            if (next)
            {
                UiKit.TextButton(card, "TEKRAR", 44, UiKit.Sky, 0.08f, 0.03f, 0.49f, 0.16f, Restart);
                UiKit.TextButton(card, "HARİTA", 44, UiKit.Wood, 0.51f, 0.03f, 0.92f, 0.16f, MainMenuScreen.OpenMap);
            }
            else UiKit.TextButton(card, "HARİTA", 44, UiKit.Wood, 0.08f, 0.03f, 0.92f, 0.16f, MainMenuScreen.OpenMap);
        }

        public static void Play(int index)
        {
            LevelSelection.SelectedLevelName = Campaign.Levels[index].Name;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuScreen.RunSceneName);
        }

        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    /// <summary>Seviye basinda ad + tek cumle; birkac saniyede kaybolur, dokunmayi yutmaz.</summary>
    public sealed class LevelBanner : MonoBehaviour
    {
        private CanvasGroup group;
        private float born;

        public static void Show(RectTransform root, LevelDefinition level)
        {
            RectTransform card = UiKit.Card("BolumLevhasi", root, UiKit.Paper);
            UiKit.SetAnchors(card, 0.08f, 0.74f, 0.92f, 0.86f);
            int no = Campaign.IndexOf(level.Name) + 1;
            UiKit.TextAt(card, (no > 0 ? no + ". " : "") + level.Title, 60, UiKit.Brick, 0.05f, 0.50f, 0.95f, 0.92f);
            UiKit.TextAt(card, level.Intro, 40, UiKit.Ink, 0.05f, 0.12f, 0.95f, 0.52f);
            card.GetComponent<Image>().raycastTarget = false;
            var b = card.gameObject.AddComponent<LevelBanner>();
            b.group = card.gameObject.AddComponent<CanvasGroup>();
            b.group.blocksRaycasts = false;
            b.born = Time.unscaledTime;
        }

        private void Update()
        {
            float t = Time.unscaledTime - born;
            group.alpha = Mathf.Min(Mathf.Clamp01(t * 4f), Mathf.Clamp01((7f - t) * 2f));
            if (t > 7f) Destroy(gameObject);
        }
    }
}

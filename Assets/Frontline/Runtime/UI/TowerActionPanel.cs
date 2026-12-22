using UnityEngine;
using UnityEngine.UI;
using Frontline.Core;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// Secili kulenin uzerinde/altinda beliren dokunmatik YUKSELT/SAT
    /// butonlari (3 Eylul 2026, kullanici talimati: yukseltme sistemi
    /// klavye 'U' ile calisiyordu ama telefonda dokunmatik bir buton
    /// yoktu - "biten bir sistem olacak" talimatini karsilamiyordu).
    ///
    /// Duzen referans oyunla teyit edildi (docs/notes/2026-09-03-referans-
    /// oyun-tam-analiz.md): YUKSELT ustte, SAT altta.
    ///
    /// TowerSelection'in Selected'ini her karede okur (event yok - proje
    /// genelinde RunScreen/RadialBuildMenu da polling kullaniyor, ayni
    /// desen). Butonlar EventSystem/GraphicRaycaster'a dayanan bir Canvas
    /// altinda oldugu icin UiTouchGuard.IsPointerOverUi() bunlari otomatik
    /// yakalar - TowerSelection/TowerPlacer'in kendi Update()'lerindeki
    /// IsPointerOverUi() kontrolu, harita dokunuslarinin bu butonlarla
    /// CAKISMAMASINI zaten saglar (3 Eylul'de EventSystem eksikliginden
    /// kaynaklanan hata TEKRARLANMASIN diye FrontlineSandboxSceneBuilder'da
    /// EventSystem'in var oldugu dogrulandi).
    /// </summary>
    public sealed class TowerActionPanel : MonoBehaviour
    {
        public TowerSelection selection;
        public TowerPlacer placer;
        public EconomyRunner economy;
        public Battlefield world;
        public Camera targetCamera;

        // Olculer referans piksel (1080 genislik); 2,77 piksel = 1dp.
        private const float CardWidth = 980f;
        private const float CardHeight = 400f;
        private const float ButtonHeight = 124f;   // ~45dp+

        private static readonly Color Gold = new Color(0.95f, 0.85f, 0.45f);

        private RectTransform root;
        private RectTransform card;
        private Text title, effect;

        private Button upgradeButtonComponent;
        private Image upgradeImage;
        private Text upgradeLabel;

        private Button sellButtonComponent;
        private Text sellLabel;

        private Emplacement lastBound;

        private void Awake()
        {
            if (selection == null) selection = FindFirstObjectByType<TowerSelection>();
            if (placer == null) placer = FindFirstObjectByType<TowerPlacer>();
            if (economy == null) economy = FindFirstObjectByType<EconomyRunner>();
            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (targetCamera == null) targetCamera = Camera.main;
            draft = FindFirstObjectByType<DraftView>();
            run = FindFirstObjectByType<RunController>();

            Build();
        }

        private DraftView draft;
        private RunController run;

        private void Build()
        {
            Canvas canvas;
            // Kok TUM ekrandir (guvenli alan degil): konumlar ekran pikselinden cevrilir.
            RectTransform safe = UiKit.Screen("TowerActionPanel_Canvas", transform, 120, out canvas);
            root = UiKit.Container("Root", canvas.transform);

            // 11 Aralik 2026: iki yuzen dugme yerine TEK kart - ad, seviye,
            // siradaki seviyenin getirisi, YUKSELT ve SAT yan yana (dokunma
            // hedefi 45dp+). Kart secilen kulenin karsi yarisinda durur.
            card = UiKit.Card("Kart", root, UiKit.Paper);
            card.sizeDelta = new Vector2(CardWidth, CardHeight);

            title = CardLabel("Ad", 0f, 16f, CardWidth, 76f, 50, TextAnchor.MiddleLeft, UiKit.Brick);
            effect = CardLabel("Getiri", 0f, 96f, CardWidth, 76f, 38, TextAnchor.MiddleLeft,
                UiKit.Ink);
            effect.horizontalOverflow = HorizontalWrapMode.Wrap;

            float y = CardHeight - ButtonHeight - 18f;
            float half = (CardWidth - 3f * 18f) * 0.5f;

            upgradeButtonComponent = UiKit.Button("Yukselt", card, UiKit.Green);
            upgradeImage = upgradeButtonComponent.GetComponent<Image>();
            SetTopLeft(upgradeButtonComponent.GetComponent<RectTransform>(), 18f, y, half, ButtonHeight);
            upgradeLabel = UiKit.Label("Metin", upgradeButtonComponent.transform, 46, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.97f, 0.93f));

            sellButtonComponent = UiKit.Button("Sat", card, UiKit.Brick);
            SetTopLeft(sellButtonComponent.GetComponent<RectTransform>(), 18f * 2f + half, y, half, ButtonHeight);
            sellLabel = UiKit.Label("Metin", sellButtonComponent.transform, 46, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.97f, 0.93f));

            upgradeButtonComponent.onClick.AddListener(OnUpgradeClicked);
            sellButtonComponent.onClick.AddListener(OnSellClicked);

            SetVisible(false);
        }

        private Text CardLabel(string name, float x, float y, float w, float h, int size,
                               TextAnchor anchor, Color color)
        {
            var holder = UiKit.Container(name, card);
            SetTopLeft(holder, x + 40f, y, w - 80f, h);
            return UiKit.Label("Metin", holder, size, anchor, color);
        }

        private static void SetTopLeft(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private void Update()
        {
            Emplacement tower = selection != null ? selection.Selected : null;

            // Hediye, mola ya da sonuc penceresi acikken kart onlarin ustune cikmasin.
            bool dialogOpen = Time.timeScale <= 0f || (draft != null && draft.IsOpen)
                              || (run != null && run.State != RunState.Running);

            if (tower == null || dialogOpen)
            {
                SetVisible(false);
                lastBound = null;
                return;
            }

            SetVisible(true);
            lastBound = tower;

            PositionCard(tower);
            Refresh(tower);
        }

        /// <summary>Kart kulenin karsi yarisinda: kuleyi ve menzil halkasini ortmez.</summary>
        private void PositionCard(Emplacement tower)
        {
            if (targetCamera == null || world == null || world.Space == null) return;

            Vector3 worldPos = world.Space.CellToWorld(tower.Cell);
            Vector2 screenPos = targetCamera.WorldToScreenPoint(worldPos);
            bool towerInUpperHalf = screenPos.y > Screen.height * 0.5f;

            card.anchorMin = new Vector2(0.5f, towerInUpperHalf ? 0f : 1f);
            card.anchorMax = card.anchorMin;
            card.pivot = new Vector2(0.5f, towerInUpperHalf ? 0f : 1f);
            card.anchoredPosition = new Vector2(0f, towerInUpperHalf ? 260f : -230f);
        }

        private void Refresh(Emplacement tower)
        {
            title.text = Frontline.Core.UI.HudFormat.TowerName(tower.kind)
                         + "  ·  Seviye " + tower.Level;

            bool maxed = tower.Level >= Emplacement.MaxLevel;
            upgradeButtonComponent.gameObject.SetActive(!maxed);

            if (maxed)
            {
                effect.text = "En yüksek seviyede.";
            }
            else
            {
                int baseCost = economy != null ? economy.ListPrice(tower.kind) : 0;
                int cost = Emplacement.UpgradeCost(baseCost, tower.Level);
                bool affordable = economy != null && economy.Economy.CanAfford(cost);

                string gain = TowerInfoBuilder.UpgradeEffect(tower.kind, tower.Level);
                effect.text = "Seviye " + (tower.Level + 1) + ": " + (gain.Length > 0 ? gain : "daha güçlü");

                upgradeLabel.text = "YÜKSELT  " + cost;
                upgradeButtonComponent.interactable = affordable;
                upgradeImage.color = affordable ? UiKit.Green : UiKit.Dim;
            }

            sellLabel.text = "SAT  +" + tower.SellValue();
        }

        private void SetVisible(bool visible)
        {
            if (root != null) root.gameObject.SetActive(visible);
        }

        private void OnUpgradeClicked()
        {
            if (selection == null) return;
            selection.TryUpgradeSelected();
        }

        private void OnSellClicked()
        {
            if (selection == null) return;
            selection.TrySellSelected();
        }
    }
}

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

            Build();
        }

        private void Build()
        {
            var canvasGo = new GameObject("TowerActionPanel_Canvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // RunScreen (100) UZERINDE, RadialBuildMenu (150) ALTINDA; ikisi
            // ayni anda acik olmaz.
            canvas.sortingOrder = 120;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            root = UiKit.Container("Root", canvasGo.transform);
            UiKit.Stretch(root);

            // 11 Aralik 2026: iki yuzen dugme yerine TEK kart - ad, seviye,
            // siradaki seviyenin getirisi, YUKSELT ve SAT yan yana (dokunma
            // hedefi 45dp+). Kart secilen kulenin karsi yarisinda durur.
            card = UiKit.Panel("Kart", root, new Color(0.1f, 0.12f, 0.13f, 0.95f));
            card.sizeDelta = new Vector2(CardWidth, CardHeight);

            title = CardLabel("Ad", 0f, 16f, CardWidth, 76f, 44, TextAnchor.MiddleLeft, Color.white);
            effect = CardLabel("Getiri", 0f, 96f, CardWidth, 76f, 32, TextAnchor.MiddleLeft,
                new Color(0.82f, 0.9f, 0.8f));
            effect.horizontalOverflow = HorizontalWrapMode.Wrap;

            float y = CardHeight - ButtonHeight - 18f;
            float half = (CardWidth - 3f * 18f) * 0.5f;

            upgradeButtonComponent = UiKit.Button("Yukselt", card, new Color(0.25f, 0.55f, 0.3f, 0.95f));
            upgradeImage = upgradeButtonComponent.GetComponent<Image>();
            SetTopLeft(upgradeButtonComponent.GetComponent<RectTransform>(), 18f, y, half, ButtonHeight);
            upgradeLabel = UiKit.Label("Metin", upgradeButtonComponent.transform, 38, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.97f, 0.93f));

            sellButtonComponent = UiKit.Button("Sat", card, new Color(0.55f, 0.3f, 0.25f, 0.95f));
            SetTopLeft(sellButtonComponent.GetComponent<RectTransform>(), 18f * 2f + half, y, half, ButtonHeight);
            sellLabel = UiKit.Label("Metin", sellButtonComponent.transform, 38, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.97f, 0.93f));

            upgradeButtonComponent.onClick.AddListener(OnUpgradeClicked);
            sellButtonComponent.onClick.AddListener(OnSellClicked);

            SetVisible(false);
        }

        private Text CardLabel(string name, float x, float y, float w, float h, int size,
                               TextAnchor anchor, Color color)
        {
            var holder = UiKit.Container(name, card);
            SetTopLeft(holder, x + 20f, y, w - 40f, h);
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

            if (tower == null)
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
                         + "   Sv " + tower.Level + "/" + Emplacement.MaxLevel;

            bool maxed = tower.Level >= Emplacement.MaxLevel;
            upgradeButtonComponent.gameObject.SetActive(!maxed);

            if (maxed)
            {
                effect.text = "En yuksek seviye.";
            }
            else
            {
                int baseCost = economy != null ? economy.CostFor(tower.kind) : 0;
                int cost = Emplacement.UpgradeCost(baseCost, tower.Level);
                bool affordable = economy != null && economy.Economy.CanAfford(cost);

                string gain = TowerInfoBuilder.UpgradeEffect(tower.kind, tower.Level);
                effect.text = "Sv " + (tower.Level + 1) + ": " + (gain.Length > 0 ? gain : "daha guclu");

                upgradeLabel.text = "YUKSELT  " + cost;
                upgradeButtonComponent.interactable = affordable;
                Color c = upgradeImage.color;
                c.a = affordable ? 0.95f : 0.45f;
                upgradeImage.color = c;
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

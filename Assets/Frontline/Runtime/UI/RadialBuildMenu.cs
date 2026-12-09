using UnityEngine;
using UnityEngine.UI;
using Frontline.Core;
using Frontline.Core.UI;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// Bos kurulum hucresine dokununca acilan kule menusu.
    ///
    /// 11 Aralik 2026 yeniden tasarimi (docs/notes/2026-12-10-kamera-ve-ui-
    /// arastirmasi.md bolum 5):
    ///  - Hucrenin ustunde YARIM YAY: bes ikon (64dp ~ 180 referans piksel,
    ///    yay yaricapi 96dp), uzerlerinde kisa ad + fiyat.
    ///  - IKI ADIMLI ONAY: ilk dokunus secer (ikon vurgulanir, menzil halkasi
    ///    HUCREDE onizlenir, bilgi karti acilir), ikinci dokunus kurar.
    ///    Yanlis kule kurmak parayi geri vermez; bu yuzden onay var.
    ///  - Bilgi karti: ad, fiyat, tek cumle aciklama, hasar/hiz/menzil cubuklari
    ///    (hepsi TowerStats'tan, bkz. TowerInfoBuilder), KUR dugmesi.
    ///  - Alinamayan secenek soluk; yine de secilip bilgisi okunabilir.
    ///
    /// TowerPlacer BOS hucreye dokununca DOGRUDAN kurmaz - bu menuyu acar.
    /// Ekonomi kontrolu (CanAfford/TryBuy) ve gercek Place() burada yapilir.
    /// </summary>
    public sealed class RadialBuildMenu : MonoBehaviour
    {
        public TowerPlacer placer;
        public EconomyRunner economy;
        public MetaProgressRunner meta;
        public Camera targetCamera;

        // Olculer referans piksel (1080 genislik). ~2,77 piksel = 1dp (390dp'lik telefon).
        private const float IconSize = 180f;     // 64dp
        private const float ArcRadius = 300f;    // 108dp: 180px ikon + 22px aralik icin komsu merkezleri >= 202 px
        private const float ArcStartDegrees = 174f;
        private const float ArcStepDegrees = 42f;
        private const float CardWidth = 980f;
        private const float CardHeight = 500f;
        private const float ConfirmHeight = 124f; // 45dp+ ; kart dugmesi

        private static readonly TowerKind[] Order =
        {
            TowerKind.Battery, TowerKind.Ambush, TowerKind.Decoy,
            TowerKind.Minefield, TowerKind.Beam
        };

        private static readonly Color Gold = new Color(0.95f, 0.85f, 0.45f);
        private static readonly Color Red = new Color(0.9f, 0.45f, 0.4f);
        private static readonly Color SlotNormal = new Color(0.16f, 0.18f, 0.2f, 0.96f);
        private static readonly Color SlotSelected = new Color(0.32f, 0.5f, 0.34f, 1f);

        private Canvas canvas;
        private RectTransform root;
        private readonly Button[] slotButtons = new Button[5];
        private readonly Image[] slotBackgrounds = new Image[5];
        private readonly Image[] slotChips = new Image[5];
        private readonly bool[] slotHasRealSprite = new bool[5];
        private readonly Text[] slotPrices = new Text[5];

        // Bilgi karti
        private RectTransform card;
        private Text cardTitle, cardPrice, cardBlurb;
        private readonly Text[] barLabels = new Text[3];
        private readonly RectTransform[] barRows = new RectTransform[3];
        private readonly RectTransform[] barFills = new RectTransform[3];
        private Button confirmButton;
        private Image confirmImage;
        private Text confirmLabel;

        private RangeRingView previewRing;

        /// <summary>Menu su an acik mi. TowerPlacer bunu okuyup ayni karede
        /// ikinci bir acilis/kurma denemesini engeller.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Ilk dokunusla secilen dilim (-1 = secim yok). Test icin acik.</summary>
        public int SelectedIndex { get; private set; } = -1;

        /// <summary>
        /// Sahnedeki tek ornek. MapCamera.Instance ile ayni desen: baska
        /// dokunma bilesenleri (TowerSelection, SceneryFocusController)
        /// referans tasimadan "menu su an acik mi" diye sorabilsin.
        /// </summary>
        public static RadialBuildMenu Instance { get; private set; }

        private int targetCell = -1;

        private void Awake()
        {
            Instance = this;

            if (placer == null) placer = FindFirstObjectByType<TowerPlacer>();
            if (economy == null) economy = FindFirstObjectByType<EconomyRunner>();
            if (meta == null) meta = FindFirstObjectByType<MetaProgressRunner>();
            if (targetCamera == null) targetCamera = Camera.main;

            Build();
            BuildPreviewRing();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildPreviewRing()
        {
            var go = new GameObject("BuildRangePreview");
            go.transform.SetParent(null, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            previewRing = go.AddComponent<RangeRingView>();
        }

        private void Build()
        {
            var canvasGo = new GameObject("RadialBuildMenu_Canvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // RunScreen'in (100) UZERINDE dursun: menu her seyin ustune
            // acilmali, alt bar dahil.
            canvas.sortingOrder = 150;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2340f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            root = UiKit.Container("Root", canvasGo.transform);
            UiKit.Stretch(root);

            // GORUNMEZ dokunma yakalayici: BOSLUGA dokununca iptal eder.
            // Sahne KARARTILMAZ (2 Eylul geri bildirimi: "oyunun parcasi gibi").
            var backdropButton = UiKit.Button("Backdrop", root, new Color(0f, 0f, 0f, 0f));
            UiKit.Stretch(backdropButton.GetComponent<RectTransform>());
            backdropButton.onClick.AddListener(Close);

            BuildCard();

            for (int i = 0; i < Order.Length; i++)
            {
                TowerKind kind = Order[i];
                int index = i;

                var slot = UiKit.Button("Dilim_" + kind, root, SlotNormal);
                slotButtons[i] = slot;
                slotBackgrounds[i] = slot.GetComponent<Image>();

                // Kulenin gercek gorseli ArtLibrary'den; yoksa renkli daire.
                var chipGo = UiKit.Container("Suret", slot.transform);
                UiKit.SetAnchors(chipGo, 0.14f, 0.38f, 0.86f, 0.96f);
                var chip = chipGo.gameObject.AddComponent<Image>();
                chip.raycastTarget = false;
                chip.preserveAspect = true;
                slotChips[i] = chip;
                slotHasRealSprite[i] = ApplyTowerSprite(chip, kind);

                var nameHolder = UiKit.Container("Ad", slot.transform);
                UiKit.SetAnchors(nameHolder, 0f, 0.2f, 1f, 0.4f);
                var nameText = UiKit.Label("Metin", nameHolder, 26, TextAnchor.MiddleCenter,
                    new Color(0.92f, 0.93f, 0.9f));
                nameText.text = HudFormat.TowerShortName(kind);

                var priceHolder = UiKit.Container("Fiyat", slot.transform);
                UiKit.SetAnchors(priceHolder, 0f, 0.0f, 1f, 0.22f);
                slotPrices[i] = UiKit.Label("Metin", priceHolder, 28, TextAnchor.MiddleCenter, Gold);

                slot.onClick.AddListener(delegate { OnSlotClicked(index); });
            }

            gameObject.SetActive(false);
        }

        private void BuildCard()
        {
            card = UiKit.Panel("Kart", root, new Color(0.1f, 0.12f, 0.13f, 0.95f));
            card.sizeDelta = new Vector2(CardWidth, CardHeight);

            cardTitle = CardLabel("Ad", 0f, 18f, 620f, 70f, 44, TextAnchor.MiddleLeft, Color.white);
            cardPrice = CardLabel("Fiyat", 640f, 18f, 320f, 70f, 44, TextAnchor.MiddleRight, Gold);

            cardBlurb = CardLabel("Aciklama", 0f, 92f, CardWidth, 70f, 30, TextAnchor.MiddleLeft,
                new Color(0.82f, 0.85f, 0.82f));
            cardBlurb.horizontalOverflow = HorizontalWrapMode.Wrap;

            for (int i = 0; i < 3; i++)
            {
                float y = 176f + i * 60f;
                barLabels[i] = CardLabel("EtiketBar" + i, 0f, y, 230f, 48f, 30, TextAnchor.MiddleLeft,
                    new Color(0.8f, 0.83f, 0.8f));

                var track = UiKit.Panel("Cubuk" + i, card, new Color(0.25f, 0.28f, 0.3f, 1f));
                track.GetComponent<Image>().raycastTarget = false;
                SetTopLeft(track, 250f, y + 10f, CardWidth - 270f, 28f);
                barRows[i] = track;

                var fill = UiKit.Panel("Dolgu", track, new Color(0.55f, 0.82f, 0.45f, 1f));
                fill.GetComponent<Image>().raycastTarget = false;
                fill.anchorMin = new Vector2(0f, 0f);
                fill.anchorMax = new Vector2(1f, 1f);
                fill.pivot = new Vector2(0f, 0.5f);
                fill.offsetMin = Vector2.zero;
                fill.offsetMax = Vector2.zero;
                barFills[i] = fill;
            }

            confirmButton = UiKit.Button("Kur", card, new Color(0.25f, 0.55f, 0.3f, 1f));
            confirmImage = confirmButton.GetComponent<Image>();
            SetTopLeft(confirmButton.GetComponent<RectTransform>(), 0f, CardHeight - ConfirmHeight - 14f,
                       CardWidth, ConfirmHeight);
            confirmLabel = UiKit.Label("Metin", confirmButton.transform, 46, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.97f, 0.93f));
            confirmButton.onClick.AddListener(BuildSelected);

            card.gameObject.SetActive(false);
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

        /// <summary>Verilen hucrenin uzerinde menuyu acar.</summary>
        public void Open(int cell)
        {
            if (placer == null || placer.world == null || targetCamera == null) return;

            targetCell = cell;
            IsOpen = true;
            SelectedIndex = -1;
            gameObject.SetActive(true);
            card.gameObject.SetActive(false);
            if (previewRing != null) previewRing.Hide();

            Vector3 worldPos = placer.world.Space.CellToWorld(cell);
            Vector2 screenPos = targetCamera.WorldToScreenPoint(worldPos);

            PositionAt(screenPos);
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            targetCell = -1;
            SelectedIndex = -1;
            if (previewRing != null) previewRing.Hide();
            gameObject.SetActive(false);
        }

        private void PositionAt(Vector2 screenPoint)
        {
            float scale = root.rect.width / Screen.width;
            Vector2 localCenter = new Vector2(
                (screenPoint.x - Screen.width * 0.5f) * scale,
                (screenPoint.y - Screen.height * 0.5f) * scale);

            float halfW = root.rect.width * 0.5f;
            float halfH = root.rect.height * 0.5f;

            // Yay ekrandan tasmasin: yatayda icerde tut; hucre ust kenara
            // yakinsa yay ASAGI acilir.
            float reachX = ArcRadius * Mathf.Cos(ArcStartDegrees * Mathf.Deg2Rad);
            reachX = Mathf.Abs(reachX) + IconSize * 0.5f + 12f;
            float arcX = Mathf.Clamp(localCenter.x, -halfW + reachX, halfW - reachX);

            bool flip = localCenter.y + ArcRadius + IconSize * 0.5f > halfH - 180f;
            float sign = flip ? -1f : 1f;

            for (int i = 0; i < Order.Length; i++)
            {
                float rad = (ArcStartDegrees - i * ArcStepDegrees) * Mathf.Deg2Rad;
                Vector2 offset = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad) * sign) * ArcRadius;
                SetSlot((RectTransform)slotButtons[i].transform,
                        new Vector2(arcX, localCenter.y) + offset, IconSize);
            }

            // Kart: hucre ust yarida ise altta, alt yarida ise ustte -
            // secilen hucreyi ve yayi ortmesin.
            bool cardAtBottom = localCenter.y > 0f;
            card.anchorMin = new Vector2(0.5f, cardAtBottom ? 0f : 1f);
            card.anchorMax = card.anchorMin;
            card.pivot = new Vector2(0.5f, cardAtBottom ? 0f : 1f);
            card.anchoredPosition = new Vector2(0f, cardAtBottom ? 260f : -230f);
        }

        private static void SetSlot(RectTransform rect, Vector2 localPosition, float diameter)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = localPosition;
            rect.sizeDelta = new Vector2(diameter, diameter);
        }

        private bool IsUnlocked(TowerKind kind)
        {
            return meta == null || meta.State == null || meta.State.IsUnlocked(kind);
        }

        private bool IsAffordable(TowerKind kind)
        {
            return IsUnlocked(kind) && (economy == null || economy.CanAfford(kind));
        }

        private void Refresh()
        {
            for (int i = 0; i < Order.Length; i++)
            {
                TowerKind kind = Order[i];

                bool unlocked = IsUnlocked(kind);
                bool affordable = IsAffordable(kind);
                int cost = economy != null ? economy.CostFor(kind) : 0;

                slotPrices[i].text = unlocked ? HudFormat.Price(cost, affordable) : "Kilitli";
                slotPrices[i].color = affordable ? Gold : Red;

                float alpha = affordable ? 1f : 0.4f;

                // Gercek sprite varsa RENGINI BOZMADAN yalniz saydamlik;
                // placeholder daire icin tur rengi gerekli.
                Color c = slotHasRealSprite[i] ? Color.white : ColorFor(kind);
                c.a = alpha;
                slotChips[i].color = c;

                bool selected = i == SelectedIndex;
                Color bg = selected ? SlotSelected : SlotNormal;
                bg.a = affordable || selected ? bg.a : 0.55f;
                slotBackgrounds[i].color = bg;
                slotButtons[i].transform.localScale = selected ? Vector3.one * 1.12f : Vector3.one;

                // Alinamayan da secilebilir (bilgisi okunsun); yalniz kilitli degil.
                slotButtons[i].interactable = unlocked;
            }

            RefreshCard();
        }

        private void RefreshCard()
        {
            if (SelectedIndex < 0)
            {
                card.gameObject.SetActive(false);
                return;
            }

            TowerKind kind = Order[SelectedIndex];
            TowerInfo info = TowerInfoBuilder.For(kind);
            int cost = economy != null ? economy.CostFor(kind) : 0;
            bool affordable = IsAffordable(kind);

            card.gameObject.SetActive(true);
            cardTitle.text = info.Name;
            cardPrice.text = HudFormat.Price(cost);
            cardPrice.color = affordable ? Gold : Red;
            cardBlurb.text = info.Blurb;

            for (int i = 0; i < 3; i++)
            {
                bool used = i < info.BarCount;
                barLabels[i].gameObject.SetActive(used);
                barRows[i].gameObject.SetActive(used);
                if (!used) continue;

                barLabels[i].text = info.Labels[i];
                // Cok kisa cubuk gorunmez olur: en az %5.
                float v = Mathf.Max(0.05f, info.Values[i]);
                barFills[i].anchorMax = new Vector2(v, 1f);
            }

            confirmButton.interactable = affordable;
            confirmLabel.text = affordable ? "KUR" : "ALTIN YETMIYOR";
            Color cc = affordable ? new Color(0.25f, 0.55f, 0.3f, 1f) : new Color(0.35f, 0.3f, 0.3f, 0.8f);
            confirmImage.color = cc;
        }

        /// <summary>
        /// Birinci dokunus secer (menzil halkasi + kart), AYNI ikona ikinci
        /// dokunus kurar. Test icin acik.
        /// </summary>
        public void OnSlotClicked(int index)
        {
            if (index < 0 || index >= Order.Length) return;
            if (!IsUnlocked(Order[index])) return;

            if (SelectedIndex == index)
            {
                BuildSelected();
                return;
            }

            SelectedIndex = index;
            ShowPreviewRing(Order[index]);
            Refresh();
        }

        private void ShowPreviewRing(TowerKind kind)
        {
            if (previewRing == null || placer == null || placer.world == null || targetCell < 0) return;

            TowerInfo info = TowerInfoBuilder.For(kind);
            previewRing.transform.position = placer.world.Space.CellToWorld(targetCell);
            previewRing.Bind(info.Range, placer.world.Space.CellSize, 12);
            previewRing.Show();
        }

        private void BuildSelected()
        {
            if (SelectedIndex < 0) return;
            ChooseTower(Order[SelectedIndex]);
        }

        /// <summary>
        /// ArtLibrary'den kulenin gercek sprite'ini okuyup chip'e uygular.
        /// Bulunamazsa placeholder daireye duser.
        /// </summary>
        private static bool ApplyTowerSprite(Image chip, TowerKind kind)
        {
            ArtLibrary art = ArtLibrary.Instance;
            ArtLibrary.TowerArt entry;

            if (art != null && art.TryGetTower(kind, out entry))
            {
                // Seviye 1 gorseli (TowerPlacer.Place ile ayni kural).
                Sprite s = (entry.levelTurrets != null && entry.levelTurrets.Length > 0)
                    ? entry.levelTurrets[0] : null;
                if (s == null) s = entry.sprite;

                if (s != null)
                {
                    chip.sprite = s;
                    return true;
                }
            }

            chip.sprite = PrimitiveSprites.Circle();
            return false;
        }

        public void ChooseTower(TowerKind kind)
        {
            if (placer == null || economy == null || targetCell < 0) return;

            if (!IsUnlocked(kind)) return;
            if (!economy.CanAfford(kind)) return;

            int cost = economy.CostFor(kind);
            if (!economy.TryBuy(kind)) return;

            placer.Place(kind, targetCell, cost);
            Frontline.Runtime.Audio.AudioManager.Instance.PlaySfx(
                Frontline.Runtime.Audio.AudioManager.TowerBuild);
            Close();
        }

        private Color ColorFor(TowerKind kind)
        {
            if (placer == null) return Color.gray;

            if (kind == TowerKind.Battery) return placer.batteryColor;
            if (kind == TowerKind.Decoy) return placer.decoyColor;
            if (kind == TowerKind.Minefield) return placer.minefieldColor;
            if (kind == TowerKind.Beam) return placer.beamColor;
            return placer.ambushColor;
        }
    }
}

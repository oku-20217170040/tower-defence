using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Frontline.Core;
using Frontline.Core.UI;
using Frontline.Runtime.UI;

namespace Frontline.Runtime
{
    /// <summary>
    /// Dalga sonu odulu: uc karttan biri. Secenekler ordunin o anki izine gore
    /// agirliklidir (spec 2.2); bu bolumde kapali kule sunulmaz. Acikken run bekler.
    /// </summary>
    public sealed class DraftView : MonoBehaviour
    {
        public Battlefield world;
        public EconomyRunner economy;
        public TowerPlacer placer;
        public bool logChoice = false;

        public bool IsOpen { get; private set; }

        private readonly List<DraftOption> options = new List<DraftOption>();
        private RectTransform root;
        private GameObject dialog;

        private void Awake()
        {
            if (world == null) world = FindFirstObjectByType<Battlefield>();
            if (economy == null) economy = FindFirstObjectByType<EconomyRunner>();
            if (placer == null) placer = FindFirstObjectByType<TowerPlacer>();
        }

        /// <summary>Odul ekranini acar. Kapanana kadar RunController bekler.</summary>
        public void Open(int nextWave)
        {
            var context = new DraftContext { Wave = nextWave, CorridorShares = MeasureShares() };
            LevelDefinition level = LevelSelection.Current();

            options.Clear();
            var ids = new HashSet<string>();
            for (int tries = 0; tries < 20 && options.Count < DraftGenerator.OptionCount; tries++)
                foreach (DraftOption o in DraftGenerator.Generate(context, Random.Range(0, int.MaxValue)))
                {
                    bool needsTower = o.Kind == DraftOptionKind.FreeTower || o.Kind == DraftOptionKind.Discount;
                    if (needsTower && !Campaign.IsTowerOpen(level, o.Tower)) continue;
                    if (options.Count < DraftGenerator.OptionCount && ids.Add(TitleOf(o))) options.Add(o);
                }

            if (RadialBuildMenu.Instance != null) RadialBuildMenu.Instance.Close();
            IsOpen = true;
            Build();
        }

        private float[] MeasureShares()
        {
            if (world == null || world.Grid == null || world.Recon == null) return null;
            return CorridorPressure.Measure(world.Grid, world.Recon, new MapTemplate
            {
                Width = world.width,
                Height = world.height,
                CorridorCount = world.corridorCount,
                CorridorWidth = world.corridorWidth,
                Winding = world.winding
            });
        }

        private void Build()
        {
            if (root == null)
            {
                Canvas canvas;
                root = UiKit.Screen("DraftView_Canvas", transform, 90, out canvas);
            }
            dialog = new GameObject("Odul", typeof(RectTransform));
            dialog.transform.SetParent(root, false);
            RectTransform card = UiKit.Dialog((RectTransform)dialog.transform, "KÖYLÜDEN HEDİYE", 0.06f, 0.24f, 0.94f, 0.70f);
            UiKit.TextAt(card, "Birini seç", 42, UiKit.Ink, 0.1f, 0.84f, 0.9f, 0.91f);

            for (int i = 0; i < options.Count; i++)
            {
                DraftOption o = options[i];
                float y1 = 0.83f - i * 0.265f;
                Button b = UiKit.Button("Secenek" + i, card, UiKit.Rgb(0xe9d3a2));
                UiKit.SetAnchors((RectTransform)b.transform, 0.05f, y1 - 0.25f, 0.95f, y1);
                UiKit.IconAt(b.transform, IconOf(o), 0.03f, 0.12f, 0.23f, 0.92f);
                UiKit.TextAt(b.transform, TitleOf(o), 48, UiKit.Brick, 0.26f, 0.50f, 0.97f, 0.90f, TextAnchor.MiddleLeft);
                UiKit.TextAt(b.transform, DetailOf(o), 36, UiKit.Ink, 0.26f, 0.12f, 0.97f, 0.52f, TextAnchor.MiddleLeft);
                b.onClick.AddListener(() => Choose(o));
            }
        }

        /// <summary>Acik odul secenekleri (oynatici ve test icin).</summary>
        public IReadOnlyList<DraftOption> Options { get { return options; } }

        /// <summary>Test icin de acik: i. secenegi alir.</summary>
        public void ChooseIndex(int i) { if (IsOpen && i >= 0 && i < options.Count) Choose(options[i]); }

        private void Choose(DraftOption option)
        {
            if (!IsOpen) return;
            Apply(option);
            IsOpen = false;
            Destroy(dialog);
        }

        /// <summary>Odulu uygular. Test ve script'ten de cagrilabilir.</summary>
        public void Apply(DraftOption option)
        {
            if (logChoice) Debug.Log("[DraftView] Secilen odul: " + TitleOf(option));

            switch (option.Kind)
            {
                case DraftOptionKind.FreeTower:
                    if (economy != null) economy.GrantFreeTower(option.Tower);
                    break;
                case DraftOptionKind.Discount:
                    if (economy != null) economy.AddDiscount(option.Tower, option.Amount);
                    break;
                case DraftOptionKind.Food:
                    if (economy != null) economy.Economy.Earn(option.Amount);
                    break;
                case DraftOptionKind.Passive:
                    if (placer == null) break;
                    if (option.Passive == PassiveKind.Damage) placer.damageMultiplier *= 1f + option.Amount / 100f;
                    else placer.rangeMultiplier *= 1f + option.Amount / 100f;
                    break;
            }
        }

        private static Sprite IconOf(DraftOption o)
        {
            if (o.Kind == DraftOptionKind.Food) return UiKit.Icon("coin");
            if (o.Kind == DraftOptionKind.Passive) return UiKit.Icon(o.Passive == PassiveKind.Damage ? "sword" : "eye");
            return UiKit.TowerIcon(o.Tower);
        }

        private static string TitleOf(DraftOption o)
        {
            switch (o.Kind)
            {
                case DraftOptionKind.FreeTower: return "Bedava " + HudFormat.TowerName(o.Tower);
                case DraftOptionKind.Discount: return HudFormat.TowerName(o.Tower) + " %" + o.Amount + " ucuz";
                case DraftOptionKind.Food: return "+" + o.Amount + " altın";
                default: return o.Passive == PassiveKind.Damage ? "%" + o.Amount + " fazla hasar" : "%" + o.Amount + " geniş menzil";
            }
        }

        private string DetailOf(DraftOption o)
        {
            switch (o.Kind)
            {
                case DraftOptionKind.FreeTower:
                    int last = (world != null ? world.corridorCount : 3) - 1;
                    return "Böcekler " + (o.Corridor <= 0 ? "sol" : o.Corridor >= last ? "sağ" : "orta") + " patikaya alıştı.";
                case DraftOptionKind.Discount: return "Bu bölüm boyunca geçerli.";
                case DraftOptionKind.Food: return "Hemen harcayabilirsin.";
                default: return "Bundan sonra kurduğun bütün kuleler.";
            }
        }
    }
}

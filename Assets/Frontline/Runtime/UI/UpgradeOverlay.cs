using UnityEngine;
using UnityEngine.UI;
using Frontline.Core;
using Frontline.Core.UI;

namespace Frontline.Runtime.UI
{
    /// <summary>
    /// Atolye: tohumla KALICI kule yukseltmesi. Alinan kademe her yeni oyunda
    /// gecerlidir (TowerPlacer.permanentMeta); hemen diske yazilir.
    /// </summary>
    public sealed class UpgradeOverlay : MonoBehaviour
    {
        private MetaState state;
        private RectTransform rows;
        private Text wallet;
        private System.Action closed;

        public static UpgradeOverlay Open(RectTransform parent, System.Action onClosed = null)
        {
            var go = new GameObject("AtolyeOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<UpgradeOverlay>();
            o.closed = onClosed;
            o.state = MetaProgressStore.Load();
            RectTransform card = UiKit.Dialog((RectTransform)go.transform, "ATÖLYE", 0.04f, 0.08f, 0.96f, 0.90f);

            UiKit.IconAt(card, UiKit.Icon("seed"), 0.29f, 0.875f, 0.40f, 0.935f);
            o.wallet = UiKit.TextAt(card, "", 56, UiKit.Ink, 0.42f, 0.87f, 0.90f, 0.94f, TextAnchor.MiddleLeft);
            UiKit.TextAt(card, "Tohum her savaştan gelir. Yükseltme kalıcıdır.", 36, UiKit.Rgb(0x7a5a3a), 0.05f, 0.83f, 0.95f, 0.875f);
            o.rows = UiKit.Container("Satirlar", card);
            UiKit.TextButton(card, "KAPAT", 52, UiKit.Brick, 0.25f, 0.02f, 0.75f, 0.095f, () =>
            {
                Destroy(go);
                if (o.closed != null) o.closed();
            });
            o.Refresh();
            return o;
        }

        private void Refresh()
        {
            wallet.text = state.Biomass + " tohum";
            for (int i = rows.childCount - 1; i >= 0; i--) Destroy(rows.GetChild(i).gameObject);

            const float top = 0.82f, h = 0.142f;
            for (int i = 0; i < Campaign.TowerOrder.Length; i++)
            {
                TowerKind kind = Campaign.TowerOrder[i];
                float y1 = top - h * i, y0 = y1 - h + 0.012f;
                RectTransform row = UiKit.Card("Satir_" + kind, rows, UiKit.Rgb(0xe2c993));
                UiKit.SetAnchors(row, 0.04f, y0, 0.96f, y1);
                UiKit.IconAt(row, UiKit.TowerIcon(kind), 0.02f, 0.1f, 0.2f, 0.95f);

                int step = state.PermanentStepOf(kind);
                bool max = step >= PermanentUpgradeCatalog.MaxPermanentSteps;
                UiKit.TextAt(row, HudFormat.TowerName(kind), 48, UiKit.Ink, 0.22f, 0.52f, 0.66f, 0.92f, TextAnchor.MiddleLeft);
                UiKit.TextAt(row, max ? "En yüksek seviyede başlar" : "Seviye " + (step + 2) + " başlar: " + TowerInfoBuilder.UpgradeEffect(kind, step + 1),
                    34, UiKit.Rgb(0x7a5a3a), 0.22f, 0.12f, 0.67f, 0.52f, TextAnchor.MiddleLeft);
                if (max)
                {
                    UiKit.IconAt(row, UiKit.Icon("star"), 0.75f, 0.2f, 0.9f, 0.85f);
                    continue;
                }

                int cost = PermanentUpgradeCatalog.CostFor(kind, step);
                bool can = state.CanAfford(cost);
                Button b = UiKit.TextButton(row, cost.ToString(), 46, can ? UiKit.Green : UiKit.Dim, 0.68f, 0.2f, 0.97f, 0.85f,
                    () => { if (state.TryUpgradeTowerPermanent(kind)) MetaProgressStore.Save(state); Refresh(); }, "seed");
                b.interactable = can;
            }
        }
    }
}

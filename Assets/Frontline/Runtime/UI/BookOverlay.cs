using UnityEngine;
using UnityEngine.UI;
using Frontline.Core;

namespace Frontline.Runtime.UI
{
    /// <summary>Bocek Defteri ve Rozetler: tek kart, iki sayfa. Gorulmeyen bocek siluet kalir.</summary>
    public sealed class BookOverlay : MonoBehaviour
    {
        private RectTransform page;
        private RectTransform card;

        private struct Bug
        {
            public UnitType Type; public string Name, Text; public int Seen;
            public Bug(UnitType t, string n, string x, int s) { Type = t; Name = n; Text = x; Seen = s; }
        }

        // Seen: ilk cikti bolumun sirasi (UnitRoster kademeleri).
        private static Bug[] Bugs()
        {
            return new[]
            {
                new Bug(UnitType.Infantry, "Karınca", "Sürünün çoğu. Önünden gidenin izini sürer.", 1),
                new Bug(UnitType.Scout, "Çekirge", "Hızlı ve narin. Yeni yolları ilk o dener.", First(UnitType.Scout)),
                new Bug(UnitType.Soldier, "Gergedan Böceği", "Yavaş, zırhlı. Geçtiği yolu sürüye ezberletir.", First(UnitType.Soldier)),
                new Bug(UnitType.Blind, "Tespih Böceği", "İze bakmaz, en kısa yoldan yuvarlanır.", First(UnitType.Blind)),
                new Bug(UnitType.Brood, "Yumurtalı Örümcek", "Ezilince iki yavru çıkar. Alan hasarı sever.", First(UnitType.Brood)),
                new Bug(UnitType.Flyer, "Yaban Arısı", "Yolu umursamaz, dümdüz köye uçar.", First(UnitType.Flyer)),
                new Bug(UnitType.Queen, "Kraliçe", "Kapıya varırsa sürü bildiği her şeyi baştan öğrenir.", First(UnitType.Queen)),
            };
        }

        private static int First(UnitType type)
        {
            for (int i = 0; i < Campaign.Count; i++)
                foreach (UnitMix m in UnitRoster.ForTier(Campaign.Levels[i].EnemyTier))
                    if (m.Profile.Type == type) return i + 1;
            return Campaign.Count + 1;
        }

        public static BookOverlay Open(RectTransform parent)
        {
            var go = new GameObject("DefterOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<BookOverlay>();
            o.card = UiKit.Dialog((RectTransform)go.transform, "DEFTER", 0.05f, 0.09f, 0.95f, 0.88f);
            UiKit.TextButton(o.card, "BÖCEKLER", 46, UiKit.Green, 0.05f, 0.86f, 0.49f, 0.94f, o.ShowBugs);
            UiKit.TextButton(o.card, "ROZETLER", 46, UiKit.Sky, 0.51f, 0.86f, 0.95f, 0.94f, o.ShowBadges);
            UiKit.TextButton(o.card, "KAPAT", 50, UiKit.Wood, 0.25f, 0.015f, 0.75f, 0.085f, () => Destroy(go));
            o.ShowBugs();
            return o;
        }

        private void Fresh()
        {
            if (page != null) Destroy(page.gameObject);
            page = UiKit.Container("Sayfa", card);
            UiKit.SetAnchors(page, 0.05f, 0.10f, 0.95f, 0.85f);
        }

        private void ShowBugs()
        {
            Fresh();
            Bug[] bugs = Bugs();
            int reached = LevelProgress.NextIndex() + 1;
            float h = 1f / bugs.Length;
            for (int i = 0; i < bugs.Length; i++)
            {
                bool seen = reached >= bugs[i].Seen;
                RectTransform row = UiKit.Card("Bocek", page, UiKit.Rgb(0xe2c993));
                UiKit.SetAnchors(row, 0f, 1f - h * (i + 1) + 0.006f, 1f, 1f - h * i - 0.006f);
                Image icon = UiKit.IconAt(row, UiKit.Icon("enemy_" + bugs[i].Type.ToString().ToLowerInvariant()), 0.02f, 0.06f, 0.22f, 0.96f);
                if (!seen) icon.color = new Color(0.16f, 0.10f, 0.06f, 0.8f);
                UiKit.TextAt(row, seen ? bugs[i].Name : "???", 46, UiKit.Brick, 0.25f, 0.54f, 0.97f, 0.94f, TextAnchor.MiddleLeft);
                UiKit.TextAt(row, seen ? bugs[i].Text : bugs[i].Seen + ". bölümde karşına çıkacak.", 36, UiKit.Ink, 0.25f, 0.10f, 0.97f, 0.56f, TextAnchor.UpperLeft);
            }
        }

        private void ShowBadges()
        {
            Fresh();
            int won = 0, three = 0;
            for (int i = 0; i < Campaign.Count; i++)
            {
                int s = LevelProgress.Stars(Campaign.Levels[i].Name);
                if (s > 0) won++;
                if (s == 3) three++;
            }
            int bugs = LevelProgress.Stat("bocek"), best = LevelProgress.EndlessBest;
            Badge(0, "İlk Nöbet", "Bir bölüm kazan", won, 1, "sword");
            Badge(1, "Yol Bekçisi", "Köy Yolu'nu bitir", won, 8, "map");
            Badge(2, "Beş Mevsim", "40 bölümü bitir", won, 40, "map");
            Badge(3, "Yıldız Avcısı", "10 bölümde üç yıldız", three, 10, "star");
            Badge(4, "Kusursuz Köy", "Can kaybetmeden 5 zafer", LevelProgress.Stat("kusursuz"), 5, "heart");
            Badge(5, "Böcek Savar", "1.000 böcek ez", bugs, 1000, "enemy_infantry");
            Badge(6, "Sürü Kıran", "10.000 böcek ez", bugs, 10000, "enemy_brood");
            Badge(7, "Dev Avcısı", "5 dev böcek devir", LevelProgress.Stat("dev"), 5, "enemy_queen");
            Badge(8, "Yıkım Ustası", "300 engel yık", LevelProgress.Stat("yikim"), 300, "hammer");
            Badge(9, "Uzun Gece", "Sonsuz'da 15. dalga", best, 15, "tower_beam");
            Badge(10, "Uyumayan", "Sonsuz'da 30. dalga", best, 30, "eye");
            Badge(11, "Her Gün Nöbet", "7 günlük nöbet kazan", LevelProgress.Stat("gunluk.sayi"), 7, "coin");
        }

        private void Badge(int i, string title, string text, int have, int need, string icon)
        {
            bool done = have >= need;
            float w = 0.5f, h = 1f / 6f;
            int x = i % 2, y = i / 2;
            RectTransform c = UiKit.Card("Rozet", page, done ? UiKit.Gold : UiKit.Rgb(0xd6bd8b));
            UiKit.SetAnchors(c, x * w + 0.008f, 1f - h * (y + 1) + 0.006f, (x + 1) * w - 0.008f, 1f - h * y - 0.006f);
            Image im = UiKit.IconAt(c, UiKit.Icon(icon), 0.03f, 0.30f, 0.30f, 0.90f);
            if (!done) im.color = new Color(0.30f, 0.21f, 0.13f, 0.55f);
            UiKit.TextAt(c, title, 38, UiKit.Brick, 0.32f, 0.58f, 0.97f, 0.92f, TextAnchor.MiddleLeft);
            UiKit.TextAt(c, text, 30, UiKit.Ink, 0.32f, 0.27f, 0.97f, 0.60f, TextAnchor.UpperLeft);
            RectTransform track = UiKit.Panel("Yatak", c, UiKit.Rgb(0x9c7f55));
            UiKit.SetAnchors(track, 0.05f, 0.12f, 0.68f, 0.20f);
            RectTransform fill = UiKit.Panel("Dolgu", track, UiKit.Green);
            UiKit.SetAnchors(fill, 0f, 0f, Mathf.Clamp01((float)have / need), 1f);
            UiKit.TextAt(c, done ? "Tamam" : have + "/" + need, 28, UiKit.Ink, 0.70f, 0.07f, 0.98f, 0.26f);
        }
    }
}

using System;
using NUnit.Framework;
using Frontline.Core;
using Frontline.Runtime.UI;

namespace Frontline.Tests
{
    /// <summary>
    /// Kurulum/yukseltme kartinin verisi TowerStats'tan turetilir; denge
    /// degisince kart kendiliginden uyar. Burada bicim ve aralik kilitlenir.
    /// </summary>
    public sealed class TowerInfoTests
    {
        [Test]
        public void HerKule_AdAciklamaVeCubuklari_Dolu()
        {
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                TowerInfo info = TowerInfoBuilder.For(kind);
                Assert.IsNotEmpty(info.Name, kind + " adi");
                Assert.IsNotEmpty(info.Blurb, kind + " aciklamasi");
                Assert.Greater(info.Range, 0f, kind + " menzili");
                Assert.That(info.BarCount, Is.InRange(2, 3));
                Assert.AreEqual(info.BarCount, info.Labels.Length);
                Assert.AreEqual(info.BarCount, info.Values.Length);
                foreach (float v in info.Values) Assert.That(v, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Aciklama_TekKisaCumle()
        {
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                string b = TowerInfoBuilder.Blurb(kind);
                Assert.LessOrEqual(b.Length, 60, kind + " cok uzun");
                Assert.IsTrue(b.EndsWith("."), kind + " nokta ile bitmeli");
            }
        }

        [Test]
        public void Menzil_TowerStatsIleAyni()
        {
            Assert.AreEqual(TowerStats.For(TowerKind.Beam, 1).Range, TowerInfoBuilder.For(TowerKind.Beam).Range);
            Assert.AreEqual(TowerStats.For(TowerKind.Battery, 1).Range, TowerInfoBuilder.For(TowerKind.Battery).Range);
            Assert.AreEqual(TowerStats.For(TowerKind.Minefield, 1).AuraRadius, TowerInfoBuilder.For(TowerKind.Minefield).Range);
        }

        [Test]
        public void KeskinNisanci_EnUzunMenzilCubugu()
        {
            float sniper = TowerInfoBuilder.For(TowerKind.Beam).Values[2];
            float mg = TowerInfoBuilder.For(TowerKind.Ambush).Values[2];
            Assert.Greater(sniper, mg);
        }

        [Test]
        public void Makineli_EnHizliVeEnYuksekHasar()
        {
            TowerInfo mg = TowerInfoBuilder.For(TowerKind.Ambush);
            TowerInfo cannon = TowerInfoBuilder.For(TowerKind.Battery);
            Assert.AreEqual(1f, mg.Values[0], 1e-4f);   // Hasar
            Assert.AreEqual(1f, mg.Values[1], 1e-4f);   // Hiz
            Assert.Less(cannon.Values[1], mg.Values[1]);
        }

        [Test]
        public void YukseltmeGetirisi_BosDegilVeMaksimumdaBos()
        {
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                Assert.IsNotEmpty(TowerInfoBuilder.UpgradeEffect(kind, 1), kind + " sv1->2");
                Assert.IsNotEmpty(TowerInfoBuilder.UpgradeEffect(kind, 2), kind + " sv2->3");
                Assert.AreEqual("", TowerInfoBuilder.UpgradeEffect(kind, TowerStats.MaxLevel));
            }
        }

        [Test]
        public void YukseltmeGetirisi_Sayilardan_Turer()
        {
            // Keskin nisanci sv1->2: menzil +1 (SniperRangePerLevel).
            StringAssert.Contains("Menzil +1", TowerInfoBuilder.UpgradeEffect(TowerKind.Beam, 1));
            // Makineli sv2->3: cift namlu.
            StringAssert.Contains("Cift hedef", TowerInfoBuilder.UpgradeEffect(TowerKind.Ambush, 2));
        }
    }
}

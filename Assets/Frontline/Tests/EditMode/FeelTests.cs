using NUnit.Framework;
using UnityEngine;
using Frontline.Runtime;
using Frontline.Runtime.UI;

namespace Frontline.Tests
{
    /// <summary>Vurus hissi (11 Aralik 2026): ekran sarsintisi ve ilk ipucu mantigi.</summary>
    public sealed class FeelTests
    {
        private bool savedEnabled;

        [SetUp]
        public void SetUp()
        {
            savedEnabled = ScreenShake.Enabled;
            ScreenShake.Enabled = true;
            ScreenShake.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            ScreenShake.Reset();
            ScreenShake.Enabled = savedEnabled;
        }

        [Test]
        public void Kick_Birikir_VeTavandaKalir()
        {
            ScreenShake.Kick(0.6f);
            ScreenShake.Kick(0.6f);
            Assert.AreEqual(ScreenShake.MaxTrauma, ScreenShake.Trauma, 1e-5f);
        }

        [Test]
        public void Kapaliyken_Kick_EtkisizVeOfsetSifir()
        {
            ScreenShake.Enabled = false;
            ScreenShake.Kick(1f);
            Assert.AreEqual(0f, ScreenShake.Trauma);
            Assert.AreEqual(Vector2.zero, ScreenShake.Step(0.016f, 1f));
        }

        [Test]
        public void Sonumlenir_VeSifirinAltinaInmez()
        {
            Assert.AreEqual(0.78f, ScreenShake.Decay(1f, 0.1f), 1e-4f);
            Assert.AreEqual(0f, ScreenShake.Decay(0.1f, 5f));
        }

        [Test]
        public void Ofset_TraumaIleOrantili_VeSinirIcinde()
        {
            for (float t = 0f; t < 5f; t += 0.37f)
            {
                Vector2 big = ScreenShake.Offset(1f, t);
                Vector2 small = ScreenShake.Offset(0.1f, t);
                Assert.LessOrEqual(Mathf.Abs(big.x), ScreenShake.MaxOffset + 1e-4f);
                Assert.LessOrEqual(Mathf.Abs(big.y), ScreenShake.MaxOffset + 1e-4f);
                Assert.LessOrEqual(small.magnitude, big.magnitude * 0.1f + big.magnitude * 1e-3f + 1e-4f);
            }
            Assert.AreEqual(Vector2.zero, ScreenShake.Offset(0f, 3f));
        }

        [Test]
        public void VurusSarsintisi_UsVurusundanKucuk()
        {
            Assert.Less(ScreenShake.HitKick, ScreenShake.KillKick);
            Assert.Less(ScreenShake.KillKick, ScreenShake.ExplosionKick);
            Assert.Less(ScreenShake.ExplosionKick, ScreenShake.BaseHitKick);
            Assert.Less(ScreenShake.HitKick * ScreenShake.MaxOffset, 0.05f, "vurus sarsintisi 'kucuk' kalmali");
        }

        [Test]
        public void Ipucu_AkisiVeSure()
        {
            Assert.AreEqual(FirstHint.BuildText, FirstHint.TextFor(2f, false, 0f));
            Assert.AreEqual(FirstHint.UpgradeText, FirstHint.TextFor(12f, true, 1f));
            Assert.AreEqual("", FirstHint.TextFor(12f, true, 9f), "ikinci ipucu 8 sn sonra kaybolur");
            Assert.AreEqual("", FirstHint.TextFor(30f, false, 0f), "30 sn sonra hicbiri gorunmez");
        }

        [Test]
        public void Ipucu_KisaTurkceMetin()
        {
            Assert.LessOrEqual(FirstHint.BuildText.Length, 32);
            Assert.LessOrEqual(FirstHint.UpgradeText.Length, 36);
        }
    }
}

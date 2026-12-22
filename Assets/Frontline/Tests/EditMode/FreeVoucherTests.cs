using NUnit.Framework;
using UnityEngine;
using Frontline.Core;
using Frontline.Runtime;

namespace Frontline.Tests
{
    /// <summary>Bedava kule hakki yalnizca KURMAYI bedava yapar, yukseltmeyi degil.</summary>
    public class FreeVoucherTests
    {
        [Test]
        public void Voucher_MakesBuildFree_ButNotTheUpgradeBase()
        {
            var go = new GameObject("eco");
            try
            {
                var eco = go.AddComponent<EconomyRunner>();
                eco.GrantFreeTower(TowerKind.Ambush);
                Assert.AreEqual(0, eco.CostFor(TowerKind.Ambush));
                Assert.AreEqual(eco.ambushCost, eco.ListPrice(TowerKind.Ambush));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

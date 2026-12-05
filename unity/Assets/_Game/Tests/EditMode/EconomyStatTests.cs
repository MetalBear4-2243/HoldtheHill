using System.Reflection;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>Costs, refund and starting honeydew read through the stat book.</summary>
    public class EconomyStatTests
    {
        [TearDown]
        public void ClearSources()
        {
            Stats.Remove(Stats.SourceTree);
        }

        [Test]
        public void BuildCost_FivePercentOff_Rounds()
        {
            var fireAnt = UnityEditor.AssetDatabase.LoadAssetAtPath<TowerData>(
                "Assets/_Game/Features/Towers/Data/FireAnt.asset");
            Assert.IsNotNull(fireAnt);
            Assert.AreEqual(200, TowerPlacer.BuildCost(fireAnt));

            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerBuildCost, ModOp.Percent, -5f) });

            Assert.AreEqual(190, TowerPlacer.BuildCost(fireAnt));
        }

        [Test]
        public void BuildCost_NoData_IsZero()
        {
            Assert.AreEqual(0, TowerPlacer.BuildCost(null));
        }

        [Test]
        public void UpgradeCost_AtMaxLevel_StaysZero()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerUpgradeCost, ModOp.Percent, -5f) });
            var go = new GameObject("Tower");
            try
            {
                var tower = go.AddComponent<Tower>();
                Assert.AreEqual(tower.MaxLevel, tower.Level);
                Assert.AreEqual(0, tower.NextUpgradeCost);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RefundFraction_PlusTenPoints()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.SellRefund, ModOp.Add, 0.10f) });
            Assert.AreEqual(0.85f, TowerPlacer.RefundFraction(0.75f), 1e-4f);
        }

        [Test]
        public void RefundFraction_ClampsAtOne()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.SellRefund, ModOp.Add, 0.50f) });
            Assert.AreEqual(1f, TowerPlacer.RefundFraction(0.75f));
        }

        [Test]
        public void StartingHoneydew_PlusTwentyFive()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.StartingHoneydew, ModOp.Add, 25f) });
            var go = new GameObject("Wallet");
            try
            {
                var wallet = go.AddComponent<HoneydewWallet>();
                // Awake does not run on AddComponent in EditMode tests.
                typeof(HoneydewWallet).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(wallet, null);
                Assert.AreEqual(325, wallet.Honeydew.Amount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

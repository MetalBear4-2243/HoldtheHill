using System.Reflection;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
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
            Assert.AreEqual(150, TowerPlacer.BuildCost(fireAnt));

            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerBuildCost, ModOp.Percent, -5f) });

            // 150 x 0.95 = 142.5, rounded away from zero.
            Assert.AreEqual(143, TowerPlacer.BuildCost(fireAnt));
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
        public void UpgradeCost_AtMaxLevel_StaysZeroWithAddModifier()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerUpgradeCost, ModOp.Add, 10f) });
            var go = new GameObject("Tower");
            try
            {
                Assert.AreEqual(0, go.AddComponent<Tower>().NextUpgradeCost);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void QueenMaxHealth_NoModifier_KeepsExactDouble()
        {
            var go = new GameObject("Queen");
            try
            {
                var queen = go.AddComponent<Queen>();
                Field(typeof(Queen), "_maxHealth").SetValue(queen, 1000000.1);
                Invoke(queen, "Awake");
                Assert.AreEqual(1000000.1, queen.MaxHealth);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void QueenMaxHealth_PlusTwentyPercent()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.QueenMaxHealth, ModOp.Percent, 20f) });
            var go = new GameObject("Queen");
            try
            {
                var queen = go.AddComponent<Queen>();
                Invoke(queen, "Awake");
                Assert.AreEqual(120.0, queen.MaxHealth, 1e-3);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Bounty_PlusTenPercent_RoundsHalfUp()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.Bounty, ModOp.Percent, 10f) });
            var go = new GameObject("Enemy");
            try
            {
                Assert.AreEqual(6, go.AddComponent<Bounty>().Amount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static FieldInfo Field(System.Type type, string name)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name + " field not found; renamed?");
            return field;
        }

        private static void Invoke(object target, string method)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, method + " method not found; renamed?");
            info.Invoke(target, null);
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
                Invoke(wallet, "Awake");
                Assert.AreEqual(325, wallet.Honeydew.Amount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

using HoldTheHill.Core.Stats;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class StatBookTests
    {
        [Test]
        public void Get_NoModifiers_ReturnsBase()
        {
            var book = new StatBook();
            Assert.AreEqual(2.5f, book.Get(StatId.TowerRange, 2.5f), 1e-6f);
        }

        [Test]
        public void Get_OrderIsAddThenPercentThenMultiply()
        {
            var book = new StatBook();
            book.Set("a", new[]
            {
                new StatModifier(StatId.TowerDamage, ModOp.Multiply, 2f),
                new StatModifier(StatId.TowerDamage, ModOp.Percent, 10f),
                new StatModifier(StatId.TowerDamage, ModOp.Add, 2f),
            });
            // (10 + 2) * 1.10 * 2
            Assert.AreEqual(26.4f, book.Get(StatId.TowerDamage, 10f), 1e-4f);
        }

        [Test]
        public void Get_FilterAppliesOnlyToMatchingTower()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.TowerDamage, ModOp.Percent, 10f, "FireAnt") });
            Assert.AreEqual(11f, book.Get(StatId.TowerDamage, 10f, "FireAnt"), 1e-5f);
            Assert.AreEqual(10f, book.Get(StatId.TowerDamage, 10f, "Ant"), 1e-5f);
            Assert.AreEqual(10f, book.Get(StatId.TowerDamage, 10f), 1e-5f);
        }

        [Test]
        public void Get_ModifierWithNoTowerFilterAppliesToEveryTower()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.TowerDamage, ModOp.Add, 1f) });
            Assert.AreEqual(11f, book.Get(StatId.TowerDamage, 10f, "FireAnt"), 1e-5f);
            Assert.AreEqual(11f, book.Get(StatId.TowerDamage, 10f), 1e-5f);
        }

        [Test]
        public void Get_OtherStatsAreUntouched()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.TowerDamage, ModOp.Add, 5f) });
            Assert.AreEqual(10f, book.Get(StatId.TowerRange, 10f), 1e-6f);
        }

        [Test]
        public void GetInt_RoundsHalfUp()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.Bounty, ModOp.Percent, -5f) });
            Assert.AreEqual(71, book.GetInt(StatId.Bounty, 75)); // 71.25

            book.Set("a", new[] { new StatModifier(StatId.Bounty, ModOp.Percent, 5f) });
            Assert.AreEqual(53, book.GetInt(StatId.Bounty, 50)); // 52.5
        }

        [Test]
        public void GetInt_NeverBelowZero()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.Bounty, ModOp.Add, -100f) });
            Assert.AreEqual(0, book.GetInt(StatId.Bounty, 10));
        }

        [Test]
        public void GetInt_CostFloorOfOneOnlyWhenBasePositive()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.TowerBuildCost, ModOp.Percent, -90f) });
            Assert.AreEqual(1, book.GetInt(StatId.TowerBuildCost, 1));
            Assert.AreEqual(0, book.GetInt(StatId.TowerBuildCost, 0));
        }

        [Test]
        public void Remove_DropsOnlyThatSource()
        {
            var book = new StatBook();
            book.Set("a", new[] { new StatModifier(StatId.TowerDamage, ModOp.Add, 1f) });
            book.Set("b", new[] { new StatModifier(StatId.TowerDamage, ModOp.Add, 10f) });
            book.Remove("a");
            Assert.AreEqual(20f, book.Get(StatId.TowerDamage, 10f), 1e-5f);
        }

        [Test]
        public void Set_ReplacesSourceAndRaisesChanged()
        {
            var book = new StatBook();
            int raised = 0;
            book.Changed += () => raised++;
            book.Set("a", new[] { new StatModifier(StatId.TowerDamage, ModOp.Add, 1f) });
            book.Set("a", new[] { new StatModifier(StatId.TowerDamage, ModOp.Add, 3f) });
            Assert.AreEqual(2, raised);
            Assert.AreEqual(13f, book.Get(StatId.TowerDamage, 10f), 1e-5f);
        }
    }
}

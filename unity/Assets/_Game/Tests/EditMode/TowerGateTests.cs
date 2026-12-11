using HoldTheHill.Features.Towers;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>The gate a run keeps closed (towers not banked, upgrade levels not open) and the upgrade verdict that reads it.</summary>
    public class TowerGateTests
    {
        [SetUp]
        public void SetUp() => TowerGate.Clear();

        [TearDown]
        public void TearDown() => TowerGate.Clear();

        [Test]
        public void Empty_MeansEverythingIsOpen()
        {
            Assert.IsTrue(TowerGate.IsEmpty);
            Assert.IsTrue(TowerGate.NoLevelLocked);
            Assert.IsFalse(TowerGate.IsTowerLocked("Ant", out _));
            Assert.IsFalse(TowerGate.IsLevelLocked("Ant", 3, out _));
            Assert.AreEqual(int.MaxValue, TowerGate.OpenLevel("Ant"));
            Assert.AreEqual(int.MaxValue, TowerGate.OpenLevel(null));
        }

        [Test]
        public void ALockedTower_SaysHowToOpenIt_AndOthersStayOpen()
        {
            TowerGate.LockTower("CrazyAnt", "Win Boot Camp lesson 1 to unlock");

            Assert.IsFalse(TowerGate.IsEmpty);
            Assert.IsTrue(TowerGate.NoLevelLocked, "a locked tower closes no upgrade level");
            Assert.IsTrue(TowerGate.IsTowerLocked("CrazyAnt", out string hint));
            Assert.AreEqual("Win Boot Camp lesson 1 to unlock", hint);
            Assert.IsFalse(TowerGate.IsTowerLocked("Ant", out _));
            Assert.IsFalse(TowerGate.IsTowerLocked(null, out _));
        }

        [Test]
        public void ALockedLevel_ClosesThatLevelAndAbove_ForThatTowerOnly()
        {
            TowerGate.LockLevel("Ant", 3, "Take a tower land or a boss land to unlock");

            Assert.IsFalse(TowerGate.NoLevelLocked);
            Assert.IsFalse(TowerGate.IsLevelLocked("Ant", 2, out _), "every tower reaches level 2 from the start");
            Assert.IsTrue(TowerGate.IsLevelLocked("Ant", 3, out string hint));
            Assert.AreEqual("Take a tower land or a boss land to unlock", hint);
            Assert.IsTrue(TowerGate.IsLevelLocked("Ant", 4, out _));
            Assert.AreEqual(2, TowerGate.OpenLevel("Ant"));
            Assert.IsFalse(TowerGate.IsLevelLocked("BulletAnt", 3, out _));
            Assert.AreEqual(int.MaxValue, TowerGate.OpenLevel("BulletAnt"));
        }

        [Test]
        public void ClearLevels_KeepsLockedTowers_AndClearOpensEverything()
        {
            TowerGate.LockTower("CrazyAnt", "later");
            TowerGate.LockLevel("Ant", 3, "tile");

            TowerGate.ClearLevels();
            Assert.IsTrue(TowerGate.NoLevelLocked);
            Assert.IsFalse(TowerGate.IsLevelLocked("Ant", 3, out _));
            Assert.IsTrue(TowerGate.IsTowerLocked("CrazyAnt", out _));

            TowerGate.Clear();
            Assert.IsTrue(TowerGate.IsEmpty);
        }

        // ---- The upgrade verdict ----

        [Test]
        public void LevelLocked_WhenTheNextLevelIsAboveTheOpenLevel()
        {
            Assert.AreEqual(TowerUpgradeRule.Verdict.LevelLocked,
                TowerUpgradeRule.Check(level: 2, maxLevel: 3, cost: 80, honeydew: 999, openLevel: 2));
        }

        [Test]
        public void LevelLocked_BeatsThePriceCheck_SoALockedLevelNeverReadsAsTooDear()
        {
            Assert.AreEqual(TowerUpgradeRule.Verdict.LevelLocked,
                TowerUpgradeRule.Check(level: 2, maxLevel: 3, cost: 80, honeydew: 0, openLevel: 2));
        }

        [Test]
        public void LevelTwo_IsNeverGated_ByALevelThreeLock()
        {
            Assert.AreEqual(TowerUpgradeRule.Verdict.Ready,
                TowerUpgradeRule.Check(level: 1, maxLevel: 3, cost: 50, honeydew: 50, openLevel: 2));
            Assert.AreEqual(TowerUpgradeRule.Verdict.CannotAfford,
                TowerUpgradeRule.Check(level: 1, maxLevel: 3, cost: 50, honeydew: 49, openLevel: 2));
        }

        [Test]
        public void AtMaxLevel_BeatsTheLock()
        {
            Assert.AreEqual(TowerUpgradeRule.Verdict.AtMaxLevel,
                TowerUpgradeRule.Check(level: 3, maxLevel: 3, cost: 0, honeydew: 999, openLevel: 2));
            Assert.AreEqual(TowerUpgradeRule.Verdict.AtMaxLevel,
                TowerUpgradeRule.Check(level: 2, maxLevel: 2, cost: 0, honeydew: 999, openLevel: 2), "a tower with two levels has nothing locked");
        }

        [Test]
        public void WithTheGateOpen_TheVerdictIsAsBefore()
        {
            Assert.AreEqual(TowerUpgradeRule.Verdict.Ready, TowerUpgradeRule.Check(2, 3, 80, 80));
            Assert.AreEqual(TowerUpgradeRule.Verdict.Ready, TowerUpgradeRule.Check(2, 3, 80, 80, openLevel: 3));
            Assert.AreEqual(TowerUpgradeRule.Verdict.Ready, TowerUpgradeRule.Check(2, 3, 80, 80, TowerGate.OpenLevel("Ant")));
        }

        [Test]
        public void TheUpgradeButton_SaysLevelThreeLocked_AndARoyalGiftOpensNoLockedLevel()
        {
            Assert.AreEqual("Level 3: locked", HoldTheHill.Features.UI.TowerCardPanel.UpgradeLabelFor(TowerUpgradeRule.Verdict.LevelLocked, 2, 80));
            Assert.AreEqual("Max level", HoldTheHill.Features.UI.TowerCardPanel.UpgradeLabelFor(TowerUpgradeRule.Verdict.AtMaxLevel, 3, 0));
            Assert.AreEqual("Upgrade  80", HoldTheHill.Features.UI.TowerCardPanel.UpgradeLabelFor(TowerUpgradeRule.Verdict.Ready, 2, 80));
            Assert.AreEqual("Upgrade  80", HoldTheHill.Features.UI.TowerCardPanel.UpgradeLabelFor(TowerUpgradeRule.Verdict.CannotAfford, 2, 80));

            Assert.IsTrue(HoldTheHill.Features.PowerUps.PowerUpRule.CanGift(2, 3));
            Assert.IsFalse(HoldTheHill.Features.PowerUps.PowerUpRule.CanGift(2, 3, openLevel: 2), "a gift opens no locked level");
            Assert.IsTrue(HoldTheHill.Features.PowerUps.PowerUpRule.CanGift(1, 3, openLevel: 2));
        }

        [Test]
        public void TheGateFeedsTheVerdict()
        {
            TowerGate.LockLevel("Ant", 3, "tile");
            Assert.AreEqual(TowerUpgradeRule.Verdict.LevelLocked, TowerUpgradeRule.Check(2, 3, 80, 500, TowerGate.OpenLevel("Ant")));
            Assert.AreEqual(TowerUpgradeRule.Verdict.Ready, TowerUpgradeRule.Check(2, 3, 80, 500, TowerGate.OpenLevel("BulletAnt")));
        }
    }
}

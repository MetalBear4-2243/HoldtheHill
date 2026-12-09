using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Progression;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>LevelProgressRecorder.Settle: what a finished run writes into the save and pays in amber.</summary>
    public class LevelSettleTests
    {
        private static SaveData Fresh() => SaveData.CreateNew();

        [Test]
        public void FirstWin_PaysEveryBonus_AndRecordsTheLevel()
        {
            SaveData data = Fresh();

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, "L00_TutorialHill", true, 6, false, 0.5f,
                out bool firstWin, out bool changed);

            Assert.IsTrue(firstWin);
            Assert.IsTrue(changed);
            Assert.AreEqual(3, pay.Waves);
            Assert.AreEqual(AmberPayout.WinBonus, pay.Win);
            Assert.AreEqual(AmberPayout.FirstWinBonus, pay.FirstWin);
            Assert.AreEqual(0, pay.Boss);
            Assert.AreEqual(pay.Total, data.amber);
            Assert.IsTrue(data.FindLevel("L00_TutorialHill").completed);
            Assert.AreEqual(0.5f, data.FindLevel("L00_TutorialHill").bestHillHealth);
        }

        // Rule changed 2026-12-08 (owner): the +2 win bonus is paid once per level, ever. It was paid on
        // every win, which made a First Dig replay the best amber farm (reports\RF-review-fixes.md).
        [Test]
        public void ReplayWin_PaysNoWinFirstWinOrBossBonus()
        {
            SaveData data = Fresh();
            data.levels = new List<LevelRecord> { new LevelRecord { id = "L01_Meadow", completed = true, bestHillHealth = 1f } };
            data.amber = 4;

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, "L01_Meadow", true, 10, true, 0.3f,
                out bool firstWin, out bool changed);

            Assert.IsFalse(firstWin);
            Assert.IsTrue(changed, "amber was paid");
            Assert.AreEqual(5, pay.Waves);
            Assert.AreEqual(0, pay.Win, "an old save that already won the level gets no second win bonus");
            Assert.AreEqual(0, pay.FirstWin);
            Assert.AreEqual(0, pay.Boss);
            Assert.AreEqual(4 + 5, data.amber);
            Assert.AreEqual(1f, data.FindLevel("L01_Meadow").bestHillHealth, "a worse run keeps the best");
        }

        [Test]
        public void SecondWin_OfTheSameLevel_PaysTheWavesOnly()
        {
            SaveData data = Fresh();

            AmberBreakdown first = LevelProgressRecorder.Settle(data, "L00_TutorialHill", true, 3, false, 1f, out bool firstWin, out _);
            Assert.IsTrue(firstWin);
            Assert.AreEqual(AmberPayout.WinBonus, first.Win, "the first win pays the win bonus");
            Assert.AreEqual(1 + AmberPayout.WinBonus + AmberPayout.FirstWinBonus, first.Total);

            AmberBreakdown second = LevelProgressRecorder.Settle(data, "L00_TutorialHill", true, 3, false, 1f, out firstWin, out _);
            Assert.IsFalse(firstWin);
            Assert.AreEqual(0, second.Win, "the win bonus is paid once per level");
            Assert.AreEqual(1, second.Total, "a First Dig replay (3 waves) pays 1");
            Assert.AreEqual(first.Total + 1, data.amber);
        }

        [Test]
        public void LossThenFirstWin_StillPaysTheWinBonus_AndALossNeverDoes()
        {
            SaveData data = Fresh();

            AmberBreakdown loss = LevelProgressRecorder.Settle(data, "L01_Meadow", false, 6, true, 0f, out _, out _);
            Assert.AreEqual(0, loss.Win + loss.FirstWin + loss.Boss);

            AmberBreakdown win = LevelProgressRecorder.Settle(data, "L01_Meadow", true, 10, true, 1f, out bool firstWin, out _);
            Assert.IsTrue(firstWin, "a loss does not use up the first win");
            Assert.AreEqual(AmberPayout.WinBonus, win.Win);
            Assert.AreEqual(17, win.Total);
        }

        [Test]
        public void MeadowReplayWin_TenWaves_PaysFive()
        {
            SaveData data = Fresh();
            data.levels = new List<LevelRecord> { new LevelRecord { id = "L01_Meadow", completed = true, bestHillHealth = 0.2f } };

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, "L01_Meadow", true, 10, true, 1f, out _, out _);

            Assert.AreEqual(5, pay.Total);
        }

        [Test]
        public void Loss_PaysWavesOnly_AndRecordsNoWin()
        {
            SaveData data = Fresh();

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, "L01_Meadow", false, 5, false, 0f,
                out bool firstWin, out bool changed);

            Assert.IsFalse(firstWin);
            Assert.IsTrue(changed);
            Assert.AreEqual(2, pay.Total);
            Assert.AreEqual(2, pay.Waves);
            Assert.AreEqual(2, data.amber);
            Assert.IsNull(data.FindLevel("L01_Meadow"));
        }

        [Test]
        public void BossFirstWin_PaysTheBossBonus()
        {
            SaveData data = Fresh();

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, "L01_Meadow", true, 10, true, 1f,
                out bool firstWin, out bool changed);

            Assert.IsTrue(firstWin);
            Assert.IsTrue(changed);
            Assert.AreEqual(AmberPayout.BossBonus, pay.Boss);
            Assert.AreEqual(17, pay.Total);
            Assert.AreEqual(17, data.amber);
        }

        [Test]
        public void WinWithNoLevelId_PaysNothing()
        {
            SaveData data = Fresh();

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, null, true, 10, false, 1f,
                out bool firstWin, out bool changed);

            Assert.AreEqual(0, pay.Total);
            Assert.IsFalse(firstWin);
            Assert.IsFalse(changed);
            Assert.AreEqual(0, data.amber);
            Assert.IsEmpty(data.levels);
        }

        [Test]
        public void LossWithNoLevelId_StillPaysWaves()
        {
            SaveData data = Fresh();

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, null, false, 4, false, 0f,
                out bool firstWin, out bool changed);

            Assert.AreEqual(2, pay.Total);
            Assert.IsTrue(changed);
            Assert.AreEqual(2, data.amber);
        }

        [Test]
        public void LossWithNoWavesCleared_ChangesNothing()
        {
            SaveData data = Fresh();

            AmberBreakdown pay = LevelProgressRecorder.Settle(data, "L01_Meadow", false, 1, false, 0f,
                out _, out bool changed);

            Assert.AreEqual(0, pay.Total);
            Assert.IsFalse(changed);
        }
    }
}

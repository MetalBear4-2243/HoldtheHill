using HoldTheHill.Core.Save;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class AmberPayoutTests
    {
        [Test]
        public void Loss_WithFiveWaves_PaysTwo()
        {
            Assert.AreEqual(2, AmberPayout.For(5, false, false, false).Total);
        }

        [Test]
        public void LossNeverPaysWinBonuses()
        {
            AmberBreakdown pay = AmberPayout.For(5, false, true, true);
            Assert.AreEqual(0, pay.Win + pay.FirstWin + pay.Boss);
        }

        [Test]
        public void MeadowFirstWin_TenWaves_Pays17()
        {
            AmberBreakdown pay = AmberPayout.For(10, true, true, true);
            Assert.AreEqual(5, pay.Waves);
            Assert.AreEqual(2, pay.Win);
            Assert.AreEqual(5, pay.FirstWin);
            Assert.AreEqual(5, pay.Boss);
            Assert.AreEqual(17, pay.Total);
        }

        [Test]
        public void ReplayWin_TenWaves_Pays7()
        {
            Assert.AreEqual(7, AmberPayout.For(10, true, false, true).Total);
        }

        [Test]
        public void TutorialFirstWin_SixWaves_Pays10()
        {
            Assert.AreEqual(10, AmberPayout.For(6, true, true, false).Total);
        }

        [Test]
        public void Balance_TrunkFillsIn15To20Runs()
        {
            const int trunkCost = 88;
            int total = 0;
            int runs = 0;

            void Run(AmberBreakdown pay)
            {
                total += pay.Total;
                runs++;
            }

            // "Loss at wave N" means N waves cleared: the first argument of For is waves cleared.
            Run(AmberPayout.For(6, true, true, false));   // Tutorial first win
            Run(AmberPayout.For(5, false, false, true));  // Meadow loss at wave 5
            Run(AmberPayout.For(10, true, true, true));   // Meadow first win
            bool win = true;
            while (total < trunkCost && runs < 100)
            {
                Run(win ? AmberPayout.For(10, true, false, true) : AmberPayout.For(6, false, false, true));
                win = !win;
            }

            Assert.That(runs, Is.InRange(15, 20), $"trunk filled after {runs} runs");
        }
    }
}

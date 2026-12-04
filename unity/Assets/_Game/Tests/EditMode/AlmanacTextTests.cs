using HoldTheHill.Features.Almanac;
using HoldTheHill.Features.GameFlow;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class AlmanacTextTests
    {
        [Test]
        public void Shows_OnlyWhileARunIsPlayedAndNotPaused()
        {
            Assert.IsTrue(AlmanacText.Shows(RunOutcome.Playing, paused: false));
            Assert.IsFalse(AlmanacText.Shows(RunOutcome.Playing, paused: true));
            Assert.IsFalse(AlmanacText.Shows(RunOutcome.Won, paused: false));
            Assert.IsFalse(AlmanacText.Shows(RunOutcome.Lost, paused: false));
        }

        [Test]
        public void Stats_ReadTheSameOnEveryMachine()
        {
            Assert.AreEqual("Cost 75 Honeydew", AlmanacText.TowerStats(75));
            Assert.AreEqual("Health 30 / Damage 10 / Speed 1.5", AlmanacText.EnemyStats(30.0, 10, 1.5f));
        }

        [Test]
        public void EntryText_TagsABoss_AndLeavesOutEmptyParts()
        {
            string boss = AlmanacText.EntryText("Queen Mantis", isBoss: true, "Health 300", "Prays.", personality: "  ");
            StringAssert.Contains(AlmanacText.BossTag, boss);
            StringAssert.DoesNotContain("<i>", boss);

            string tower = AlmanacText.EntryText("Ant", isBoss: false, stats: "", "Bites.", "Loyal to a fault.");
            StringAssert.DoesNotContain(AlmanacText.BossTag, tower);
            StringAssert.Contains("<i>Loyal to a fault.</i>", tower);
            StringAssert.DoesNotContain("<size", tower);
        }
    }
}

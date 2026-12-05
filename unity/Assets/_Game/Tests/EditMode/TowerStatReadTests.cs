using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Towers;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>Towers read their numbers through the stat book; Swarm Frenzy is one source in it.</summary>
    public class TowerStatReadTests
    {
        [TearDown]
        public void ClearSources()
        {
            Stats.Remove(Stats.SourceFrenzy);
            Stats.Remove(Stats.SourceTree);
        }

        [Test]
        public void TowerTempo_FrenzySetThenReset_LeavesTreeFireRate()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerFireRate, ModOp.Percent, 10f) });

            TowerTempo.FireRateFactor = 2f;
            Assert.AreEqual(2.2f, TowerTempo.FireRateFactor, 1e-4f);

            TowerTempo.FireRateFactor = 1f;
            Assert.AreEqual(1.1f, TowerTempo.FireRateFactor, 1e-4f);
        }

        [Test]
        public void TowerTempo_SetBelowOne_ClampsToOne()
        {
            TowerTempo.FireRateFactor = 0.5f;
            Assert.AreEqual(1f, TowerTempo.FireRateFactor);
        }

        [Test]
        public void TowerTempo_NoModifiers_IsOne()
        {
            Assert.AreEqual(1f, TowerTempo.FireRateFactor);
        }
    }
}

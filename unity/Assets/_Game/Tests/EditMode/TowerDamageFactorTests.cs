using HoldTheHill.Features.Towers;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class TowerDamageFactorTests
    {
        [SetUp]
        public void SetUp() => Tower.DamageFactor = 1f;

        [TearDown]
        public void TearDown()
        {
            Tower.DamageFactor = 1f;
            TowerTempo.CampaignFactor = 1f;
            TowerTempo.FrenzyFactor = 1f;
        }

        [Test]
        public void ScaledDamage_UsesDamageFactor()
        {
            Tower.DamageFactor = 1.06f;
            Assert.AreEqual(10.6f, Tower.ScaledDamage(10f), 0.0001f);
        }

        [Test]
        public void DamageFactor_DefaultsToOne_AfterReset()
        {
            Tower.DamageFactor = 1.5f;
            Tower.DamageFactor = 1f;
            Assert.AreEqual(1f, Tower.DamageFactor);
            Assert.AreEqual(10f, Tower.ScaledDamage(10f), 0.0001f);
        }

        [Test]
        public void DamageFactor_ClampsBelowOne()
        {
            Tower.DamageFactor = 0.5f;
            Assert.AreEqual(1f, Tower.DamageFactor);
        }
    }
}

using HoldTheHill.Features.Towers;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class AbilityStatMathTests
    {
        [Test]
        public void ScaledMultiplier_Neutral_Unchanged()
        {
            Assert.That(SlowAura.ScaledMultiplier(0.5f, 1f), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void ScaledMultiplier_TenPercentStronger()
        {
            Assert.That(SlowAura.ScaledMultiplier(0.5f, 1.1f), Is.EqualTo(0.45f).Within(1e-5f));
        }

        [Test]
        public void ScaledMultiplier_ClampsAtFloor()
        {
            Assert.That(SlowAura.ScaledMultiplier(0.1f, 3f), Is.EqualTo(0.05f).Within(1e-5f));
        }
    }
}

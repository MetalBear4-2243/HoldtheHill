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
        public void ScaledMultiplier_FactorOne_ReturnsBaseExactly()
        {
            // 1 - (1 - x) need not give x back in float, so the neutral factor must short-circuit.
            foreach (float b in new[] { 0.05f, 0.35f, 0.5f, 0.7f, 0.93f, 1f })
            {
                Assert.AreEqual(b, SlowAura.ScaledMultiplier(b, 1f), 0f, b.ToString());
            }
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

using System;
using HoldTheHill.Features.PowerUps;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class PowerUpRuleTests
    {
        [Test]
        public void RollDrop_DropsOnlyBelowTheChance()
        {
            Assert.IsTrue(PowerUpRule.RollDrop(0.0, 0.1f, out _));
            Assert.IsTrue(PowerUpRule.RollDrop(0.0999, 0.1f, out _));
            Assert.IsFalse(PowerUpRule.RollDrop(0.1, 0.1f, out _), "the chance itself is not under the chance");
            Assert.IsFalse(PowerUpRule.RollDrop(0.9, 0.1f, out _));
        }

        [Test]
        public void RollDrop_SplitsTheDroppingRange_EvenlyBetweenTheKinds()
        {
            Assert.AreEqual(6, PowerUpRule.KindCount, "the Beta has six power-ups");

            // Six equal shares of a 0.6 chance: each kind owns 0.1 of the roll.
            for (int i = 0; i < 6; i++)
            {
                PowerUpRule.RollDrop(i * 0.1 + 0.001, 0.6f, out PowerUpKind low);
                PowerUpRule.RollDrop(i * 0.1 + 0.099, 0.6f, out PowerUpKind high);
                Assert.AreEqual((PowerUpKind)i, low);
                Assert.AreEqual((PowerUpKind)i, high);
            }
        }

        [Test]
        public void RollDrop_Weighted_GivesEachKindAShareAsWideAsItsWeight()
        {
            // Frenzy 3, Gift 1, the rest 0: Frenzy owns the first three quarters of the dropping range.
            float[] weights = { 3f, 1f, 0f, 0f, 0f, 0f };

            PowerUpRule.RollDrop(0.0, 0.4f, weights, null, out PowerUpKind first);
            PowerUpRule.RollDrop(0.299, 0.4f, weights, null, out PowerUpKind stillFirst);
            PowerUpRule.RollDrop(0.301, 0.4f, weights, null, out PowerUpKind second);
            PowerUpRule.RollDrop(0.3999, 0.4f, weights, null, out PowerUpKind stillSecond);

            Assert.AreEqual(PowerUpKind.SwarmFrenzy, first);
            Assert.AreEqual(PowerUpKind.SwarmFrenzy, stillFirst);
            Assert.AreEqual(PowerUpKind.RoyalGift, second);
            Assert.AreEqual(PowerUpKind.RoyalGift, stillSecond);
        }

        [Test]
        public void RollDrop_OnlyDropsWhatIsAllowed()
        {
            // Only Royal Jelly has been taught: every dropping roll gives Royal Jelly.
            Func<PowerUpKind, bool> onlyJelly = kind => kind == PowerUpKind.RoyalJelly;
            var random = new Random(20261208);
            int drops = 0;
            for (int i = 0; i < 2000; i++)
            {
                if (PowerUpRule.RollDrop(random.NextDouble(), 0.5f, null, onlyJelly, out PowerUpKind kind))
                {
                    drops++;
                    Assert.AreEqual(PowerUpKind.RoyalJelly, kind);
                }
            }

            Assert.That(drops, Is.InRange(900, 1100), "the chance itself does not shrink when kinds are locked");
        }

        [Test]
        public void RollDrop_DropsNothing_WhenNothingIsAllowed()
        {
            Assert.IsFalse(PowerUpRule.RollDrop(0.0, 1f, null, kind => false, out _));
            Assert.IsFalse(PowerUpRule.RollDrop(0.0, 1f, new float[6], null, out _), "all weights zero");
        }

        [Test]
        public void RollDrop_SeededRandom_FollowsTheBetaWeights()
        {
            float[] weights = { 1f, 1f, 1f, 1f, 0.8f, 0.8f };
            var counts = new int[PowerUpRule.KindCount];
            var random = new Random(20261208);
            int drops = 0;
            for (int i = 0; i < 56000; i++)
            {
                if (PowerUpRule.RollDrop(random.NextDouble(), 1f, weights, null, out PowerUpKind kind))
                {
                    drops++;
                    counts[(int)kind]++;
                }
            }

            Assert.AreEqual(56000, drops);
            // 5.6 weight in all: 10000 expected for a weight of 1, 8000 for 0.8.
            for (int i = 0; i < 4; i++)
            {
                Assert.That(counts[i], Is.InRange(9500, 10500), ((PowerUpKind)i).ToString());
            }
            Assert.That(counts[4], Is.InRange(7600, 8400), "Acid Rain");
            Assert.That(counts[5], Is.InRange(7600, 8400), "Hard Shell");
        }

        [Test]
        public void RollDrop_NeverDrops_WithNoChance_OrABadRoll()
        {
            Assert.IsFalse(PowerUpRule.RollDrop(0.0, 0f, out _));
            Assert.IsFalse(PowerUpRule.RollDrop(-0.5, 1f, out _));
            Assert.IsFalse(PowerUpRule.RollDrop(1.0, 1f, out _));
        }

        [Test]
        public void RollDrop_SeededRandom_DropsAboutTheChance()
        {
            // Seeded, so the count is the same every run.
            var random = new Random(20261016);
            int drops = 0;
            for (int i = 0; i < 10000; i++)
            {
                if (PowerUpRule.RollDrop(random.NextDouble(), 0.08f, out _))
                {
                    drops++;
                }
            }

            Assert.That(drops, Is.InRange(700, 900), "about 8 in 100 kills drop something");
        }

        [Test]
        public void JellyGain_IsNeverMoreThanTheQueenIsMissing()
        {
            Assert.AreEqual(20.0, PowerUpRule.JellyGain(50, 100, 20));
            Assert.AreEqual(5.0, PowerUpRule.JellyGain(95, 100, 20));
            Assert.AreEqual(0.0, PowerUpRule.JellyGain(100, 100, 20), "a Queen at full health gains nothing");
            Assert.AreEqual(0.0, PowerUpRule.JellyGain(50, 100, 0));
        }

        [Test]
        public void FloodEffect_IsASlowAndNothingElse()
        {
            var effect = PowerUpRule.FloodEffect(0.5f, 6f);

            Assert.IsTrue(effect.IsValid);
            Assert.AreEqual(0.5f, effect.SlowMultiplier);
            Assert.AreEqual(6f, effect.Duration);
            Assert.AreEqual(0f, effect.DamagePerTick);
            Assert.AreEqual(PowerUpRule.FloodEffectName, effect.EffectName);
        }

        [Test]
        public void ShellUntil_ASecondShell_NeverCutsTheFirstShort()
        {
            Assert.AreEqual(15f, PowerUpRule.ShellUntil(now: 5f, currentUntil: 0f, seconds: 10f));
            Assert.AreEqual(20f, PowerUpRule.ShellUntil(now: 5f, currentUntil: 20f, seconds: 10f));
            Assert.AreEqual(18f, PowerUpRule.ShellUntil(now: 8f, currentUntil: 15f, seconds: 10f));
        }

        [Test]
        public void CanGift_OnlyBelowTheLastLevel()
        {
            Assert.IsTrue(PowerUpRule.CanGift(1, 3));
            Assert.IsTrue(PowerUpRule.CanGift(2, 3));
            Assert.IsFalse(PowerUpRule.CanGift(3, 3));
            Assert.IsFalse(PowerUpRule.CanGift(1, 1), "a tower with no upgrades has nothing to gain");
        }
    }
}

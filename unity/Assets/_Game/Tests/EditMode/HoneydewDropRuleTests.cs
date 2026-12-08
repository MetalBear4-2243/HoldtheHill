using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.HoneydewDrops;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class HoneydewDropRuleTests
    {
        private const float OneInFifteen = 1f / 15f;

        [Test]
        public void Drops_WhenTheRollIsUnderTheChance()
        {
            Assert.IsTrue(HoneydewDropRule.Drops(0.0, OneInFifteen));
            Assert.IsTrue(HoneydewDropRule.Drops(0.066, OneInFifteen));
        }

        [Test]
        public void DoesNotDrop_AtOrAboveTheChance()
        {
            Assert.IsFalse(HoneydewDropRule.Drops(OneInFifteen, OneInFifteen));
            Assert.IsFalse(HoneydewDropRule.Drops(0.5, OneInFifteen));
            Assert.IsFalse(HoneydewDropRule.Drops(0.0, 0f));
        }

        [Test]
        public void AcceptsClicks_OnlyWhilePlayedAndNotPaused()
        {
            Assert.IsTrue(HoneydewDropRule.AcceptsClicks(RunOutcome.Playing, paused: false));
            Assert.IsFalse(HoneydewDropRule.AcceptsClicks(RunOutcome.Playing, paused: true));
            Assert.IsFalse(HoneydewDropRule.AcceptsClicks(RunOutcome.Won, paused: false));
            Assert.IsFalse(HoneydewDropRule.AcceptsClicks(RunOutcome.Lost, paused: false));
        }

        [Test]
        public void PopupText_ShowsTheAmount()
        {
            Assert.AreEqual("+25 Honeydew", HoneydewDropRule.PopupText(25));
        }

        [Test]
        public void Rotten_AndPoison_FollowTheirChances()
        {
            Assert.IsTrue(HoneydewDropRule.IsRotten(0.2, 0.25f));
            Assert.IsFalse(HoneydewDropRule.IsRotten(0.25, 0.25f));
            Assert.IsTrue(HoneydewDropRule.Poisons(0.3, 1f / 3f));
            Assert.IsFalse(HoneydewDropRule.Poisons(0.34, 1f / 3f));
        }

        [Test]
        public void PoisonLoss_TakesUpToTheMax_AndNeverBelowZero()
        {
            Assert.AreEqual(100, HoneydewDropRule.PoisonLoss(held: 300, maxLoss: 100));
            Assert.AreEqual(40, HoneydewDropRule.PoisonLoss(held: 40, maxLoss: 100));
            Assert.AreEqual(0, HoneydewDropRule.PoisonLoss(held: 0, maxLoss: 100));
            Assert.AreEqual(0, HoneydewDropRule.PoisonLoss(held: -5, maxLoss: 100));
        }

        [Test]
        public void PoisonText_ShowsTheLoss_OrJustPoisonedWhenNothingWasHeld()
        {
            Assert.AreEqual("Poisoned! -100 Honeydew", HoneydewDropRule.PoisonText(100));
            Assert.AreEqual("Poisoned!", HoneydewDropRule.PoisonText(0));
        }
    }
}

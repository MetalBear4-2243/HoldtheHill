using HoldTheHill.Features.Audio;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The rule that keeps a sound from nagging: a second play inside the cooldown window is dropped,
    /// a play after it goes through, and each sound keeps its own clock.
    /// </summary>
    public class SfxCooldownsTests
    {
        [Test]
        public void SecondPlay_InsideTheWindow_IsStopped()
        {
            var cooldowns = new SfxCooldowns(SfxCatalog.EventCount);
            int hit = (int)SfxEvent.FeelEnemyHit;

            Assert.That(cooldowns.TryStart(hit, 10f, 0.5f), Is.True, "The first play should go through.");
            Assert.That(cooldowns.TryStart(hit, 10.2f, 0.5f), Is.False, "A second play 0.2 s later is inside a 0.5 s window.");
            Assert.That(cooldowns.TryStart(hit, 10.49f, 0.5f), Is.False, "Still inside the window.");
        }

        [Test]
        public void PlayAfterTheWindow_GoesThrough_AndRestartsTheClock()
        {
            var cooldowns = new SfxCooldowns(SfxCatalog.EventCount);
            int hit = (int)SfxEvent.FeelEnemyHit;

            Assert.That(cooldowns.TryStart(hit, 10f, 0.5f), Is.True);
            Assert.That(cooldowns.TryStart(hit, 10.5f, 0.5f), Is.True, "A play exactly one window later goes through.");
            Assert.That(cooldowns.TryStart(hit, 10.8f, 0.5f), Is.False, "The clock restarted at 10.5.");
        }

        [Test]
        public void DroppedPlay_DoesNotRestartTheClock()
        {
            var cooldowns = new SfxCooldowns(SfxCatalog.EventCount);
            int hit = (int)SfxEvent.FeelEnemyHit;

            cooldowns.TryStart(hit, 10f, 0.5f);
            cooldowns.TryStart(hit, 10.4f, 0.5f);
            Assert.That(cooldowns.TryStart(hit, 10.5f, 0.5f), Is.True,
                "A dropped play at 10.4 must not push the window out, or a steady crowd would silence the sound for good.");
        }

        [Test]
        public void EachSound_KeepsItsOwnClock()
        {
            var cooldowns = new SfxCooldowns(SfxCatalog.EventCount);

            Assert.That(cooldowns.TryStart((int)SfxEvent.FeelEnemyHit, 10f, 1f), Is.True);
            Assert.That(cooldowns.TryStart((int)SfxEvent.HazardWindGustWarn, 10f, 1f), Is.True,
                "A crowd of hits must never block a hazard warning.");
        }

        [Test]
        public void ZeroCooldown_NeverStops_AndResetForgetsEveryStart()
        {
            var cooldowns = new SfxCooldowns(SfxCatalog.EventCount);
            int refuse = (int)SfxEvent.UiRefuse;

            Assert.That(cooldowns.TryStart(refuse, 3f, 0f), Is.True);
            Assert.That(cooldowns.TryStart(refuse, 3f, 0f), Is.True);

            Assert.That(cooldowns.TryStart(refuse, 3f, 5f), Is.False);
            cooldowns.Reset();
            Assert.That(cooldowns.TryStart(refuse, 3f, 5f), Is.True, "After Reset the sound may play at once.");
        }

        [Test]
        public void IndexOutOfRange_IsNeverAllowed()
        {
            var cooldowns = new SfxCooldowns(3);
            Assert.That(cooldowns.TryStart(-1, 0f, 0f), Is.False);
            Assert.That(cooldowns.TryStart(3, 0f, 0f), Is.False);
        }
    }
}

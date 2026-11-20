using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class UiTweenTests
    {
        [Test]
        public void New_RestsAtZero_NotRunning()
        {
            var tween = new UiTween();

            Assert.AreEqual(0f, tween.Value);
            Assert.AreEqual(0f, tween.Target);
            Assert.IsFalse(tween.Running);
        }

        [Test]
        public void MoveTo_ThenTick_AdvancesByDeltaOverSeconds()
        {
            var tween = new UiTween();
            tween.MoveTo(1f, 0.2f);

            tween.Tick(0.05f);

            Assert.AreEqual(0.25f, tween.Value, 1e-5f);
            Assert.IsTrue(tween.Running);
        }

        [Test]
        public void Tick_ArrivingReturnsTrueOnce_AndNeverOvershoots()
        {
            var tween = new UiTween();
            tween.MoveTo(1f, 0.1f);

            Assert.IsFalse(tween.Tick(0.05f));
            Assert.IsTrue(tween.Tick(5f));
            Assert.AreEqual(1f, tween.Value);
            Assert.IsFalse(tween.Running);
            Assert.IsFalse(tween.Tick(1f), "once at rest it reports nothing");
        }

        [Test]
        public void MoveTo_Immediate_JumpsAtOnce()
        {
            var tween = new UiTween();

            tween.MoveTo(1f, 0.2f, immediate: true);

            Assert.AreEqual(1f, tween.Value);
            Assert.IsFalse(tween.Running);
        }

        [Test]
        public void MoveTo_ZeroSeconds_JumpsAtOnce()
        {
            var tween = new UiTween();

            tween.MoveTo(1f, 0f);

            Assert.AreEqual(1f, tween.Value);
            Assert.IsFalse(tween.Running);
        }

        [Test]
        public void MoveTo_Back_TurnsRoundFromWhereItIs()
        {
            var tween = new UiTween();
            tween.MoveTo(1f, 0.2f);
            tween.Tick(0.1f); // half way
            tween.MoveTo(0f, 0.1f);

            tween.Tick(0.05f);

            Assert.AreEqual(0f, tween.Value, 1e-5f);
        }

        [Test]
        public void Tick_UsesTheSecondsOfTheLatestMoveTo()
        {
            var tween = new UiTween();
            tween.MoveTo(1f, 1f);
            tween.MoveTo(1f, 0.1f);

            tween.Tick(0.05f);

            Assert.AreEqual(0.5f, tween.Value, 1e-5f);
        }

        [Test]
        public void Tick_AtRest_ChangesNothing()
        {
            var tween = new UiTween();

            Assert.IsFalse(tween.Tick(1f));
            Assert.AreEqual(0f, tween.Value);
        }

        [Test]
        public void Eased_RunsFastThenSlow_FromZeroToOne()
        {
            Assert.AreEqual(0f, UiTween.EaseOut(0f));
            Assert.AreEqual(1f, UiTween.EaseOut(1f));
            Assert.AreEqual(0.875f, UiTween.EaseOut(0.5f), 1e-5f);
        }

        [Test]
        public void Eased_ClampsOutsideZeroToOne()
        {
            Assert.AreEqual(0f, UiTween.EaseOut(-1f));
            Assert.AreEqual(1f, UiTween.EaseOut(2f));
        }

        [Test]
        public void EasedProperty_IsTheCurveOfValue()
        {
            var tween = new UiTween();
            tween.MoveTo(1f, 1f);
            tween.Tick(0.5f);

            Assert.AreEqual(UiTween.EaseOut(0.5f), tween.Eased, 1e-6f);
        }
    }
}

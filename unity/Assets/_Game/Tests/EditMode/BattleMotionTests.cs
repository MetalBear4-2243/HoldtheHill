using HoldTheHill.Features.GameFeel;
using HoldTheHill.Features.Siege;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Tests
{
    /// <summary>Polish pass (12-08): Reduce Motion in the battle, the vignette's rate cap, and muster cards that still take clicks.</summary>
    public class BattleMotionTests
    {
        [TearDown]
        public void ClearForced()
        {
            MotionSetting.Forced = null;
        }

        [Test]
        public void Vignette_PeaksAtMostOncePerGap()
        {
            Assert.IsTrue(QueenHitVignette.MayPeak(0f, float.NegativeInfinity, 0.5f), "the first leak flashes");
            Assert.IsFalse(QueenHitVignette.MayPeak(1.0f, 0.7f, 0.5f), "0.3 s after a peak: no new flash");
            Assert.IsTrue(QueenHitVignette.MayPeak(1.2f, 0.7f, 0.5f), "0.5 s after a peak: may flash again");
        }

        [Test]
        public void MotionSetting_ForcedAnswerWins_AndIsOffWithoutSettings()
        {
            MotionSetting.Forced = true;
            Assert.IsTrue(MotionSetting.Reduced);
            MotionSetting.Forced = false;
            Assert.IsFalse(MotionSetting.Reduced);
            MotionSetting.Forced = null;
            Assert.IsFalse(MotionSetting.Reduced, "no Bootstrap settings in an EditMode test: full motion");
        }

        [Test]
        public void MusterCard_NotReady_StaysClickableSoTheHudCanSayWhy()
        {
            var go = new GameObject("Muster Card", typeof(RectTransform));
            try
            {
                Button button = go.AddComponent<Button>();
                MusterCardUI card = go.AddComponent<MusterCardUI>();
                card.SetReady(false);
                Assert.IsTrue(button.interactable, "a click must still reach SiegeHud.Muster for the queue-full / no-brood hint");
                Assert.IsFalse(card.Ready);
                card.SetReady(true);
                Assert.IsTrue(card.Ready);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

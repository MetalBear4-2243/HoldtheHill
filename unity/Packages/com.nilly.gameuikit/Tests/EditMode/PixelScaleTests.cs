using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class PixelScaleTests
    {
        // The table in docs/bakeoff/SPEC.md, "Scale".
        [TestCase(1280, 720, 0, 2)]
        [TestCase(1920, 1080, 0, 3)]
        [TestCase(2560, 1440, 0, 4)]
        [TestCase(1024, 768, 0, 1)]
        [TestCase(2400, 1080, 0, 3)]
        [TestCase(660, 380, 0, 1)]
        [TestCase(3840, 2160, 0, 6)]
        public void Normal_IsTheLargestWholeScaleThatFits640By360(int width, int height, int offset, int expected)
        {
            Assert.AreEqual(expected, PixelScale.Compute(width, height, offset));
        }

        [TestCase(1920, 1080, 4)]
        [TestCase(2560, 1440, 5)]
        [TestCase(1024, 768, 2)]
        [TestCase(2400, 1080, 4)]
        [TestCase(3840, 2160, 7)]
        public void Large_IsOneStepUp_WhenAtLeast480By270IsLeft(int width, int height, int expected)
        {
            Assert.AreEqual(expected, PixelScale.Compute(width, height, 1));
        }

        [TestCase(1280, 720, 2)]
        [TestCase(660, 380, 1)]
        public void Large_StaysAtNormal_WhenOneStepUpWouldLeaveLessThan480By270(int width, int height, int expected)
        {
            Assert.AreEqual(expected, PixelScale.Compute(width, height, 1));
        }

        [TestCase(1920, 1080, 2)]
        [TestCase(1280, 720, 1)]
        public void Small_IsOneStepDown(int width, int height, int expected)
        {
            Assert.AreEqual(expected, PixelScale.Compute(width, height, -1));
        }

        [TestCase(640, 360, -1)]
        [TestCase(400, 200, 0)]
        [TestCase(400, 200, -1)]
        [TestCase(0, 0, 0)]
        public void Scale_IsNeverBelowOne(int width, int height, int offset)
        {
            Assert.AreEqual(1, PixelScale.Compute(width, height, offset));
        }
    }
}

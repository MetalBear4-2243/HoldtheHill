using HoldTheHill.Features.Home;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The glide's path: eased in and out, from the nest view to the room's framing, on whole pixels.</summary>
    public class NestCameraGlideTests
    {
        private static readonly Vector2Int MapRoom = new Vector2Int(-198, -11);

        [Test]
        public void GlideOffset_StartsAtTheNestAndEndsOnTheFraming()
        {
            Assert.AreEqual(Vector2Int.zero, NestCamera.GlideOffset(MapRoom, 0f));
            Assert.AreEqual(MapRoom, NestCamera.GlideOffset(MapRoom, 1f));
            Assert.AreEqual(MapRoom, NestCamera.GlideOffset(MapRoom, 1.5f), "Past the end stays on the framing.");
            Assert.AreEqual(Vector2Int.zero, NestCamera.GlideOffset(MapRoom, -0.5f), "Before the start stays on the nest.");
        }

        [Test]
        public void GlideOffset_EasesInAndOut()
        {
            // Smoothstep: slow at both ends, half way at half time.
            Assert.AreEqual(-99, NestCamera.GlideOffset(MapRoom, 0.5f).x);
            int early = Mathf.Abs(NestCamera.GlideOffset(MapRoom, 0.1f).x);
            int middle = Mathf.Abs(NestCamera.GlideOffset(MapRoom, 0.5f).x - NestCamera.GlideOffset(MapRoom, 0.4f).x);
            int late = Mathf.Abs(MapRoom.x - NestCamera.GlideOffset(MapRoom, 0.9f).x);
            Assert.Less(early, middle, "The first tenth moves less than a tenth in the middle (ease in).");
            Assert.Less(late, middle, "The last tenth moves less than a tenth in the middle (ease out).");
        }

        [Test]
        public void GlideOffset_NeverGoesBackOrPastTheFraming()
        {
            int previous = 0;
            for (int frame = 0; frame <= 30; frame++)
            {
                int x = NestCamera.GlideOffset(MapRoom, frame / 30f).x;
                Assert.LessOrEqual(x, previous, "Frame " + frame + " moved back.");
                Assert.GreaterOrEqual(x, MapRoom.x, "Frame " + frame + " overshot.");
                previous = x;
            }
        }
    }
}

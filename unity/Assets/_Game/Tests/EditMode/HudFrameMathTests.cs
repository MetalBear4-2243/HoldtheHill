using HoldTheHill.Core;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The frame's rectangles: the map window, the two bars and the two rails.</summary>
    public class HudFrameMathTests
    {
        private static readonly int[][] Screens =
        {
            new[] { 1920, 1080 }, // 16:9
            new[] { 1280, 720 },  // 16:9
            new[] { 1920, 1200 }, // 16:10
            new[] { 2560, 1080 }, // 21:9
            new[] { 1280, 1024 }, // 5:4
        };

        [Test]
        public void At1920By1080_TheWindowIsTheDesignRectangle()
        {
            Rect window = HudFrameMath.WindowPixels(1920, 1080);

            Assert.AreEqual(200f, window.x, 1e-3f);
            Assert.AreEqual(216f, window.y, 1e-3f);
            Assert.AreEqual(1520f, window.width, 1e-3f);
            Assert.AreEqual(760f, window.height, 1e-3f);
            Assert.AreEqual(2f, HudFrameMath.WindowAspect(1920, 1080), 1e-4f);

            Rect normalised = HudFrameMath.Window(1920, 1080);
            Assert.AreEqual(0.1042f, normalised.x, 1e-4f);
            Assert.AreEqual(0.2f, normalised.y, 1e-4f);
            Assert.AreEqual(0.7917f, normalised.width, 1e-4f);
            Assert.AreEqual(0.7037f, normalised.height, 1e-4f);
        }

        [Test]
        public void TheWindowLiesInsideTheScreen_AtEveryAspect()
        {
            foreach (int[] screen in Screens)
            {
                Rect window = HudFrameMath.Window(screen[0], screen[1]);
                string at = $"at {screen[0]}x{screen[1]}";

                Assert.GreaterOrEqual(window.xMin, 0f, at);
                Assert.GreaterOrEqual(window.yMin, 0f, at);
                Assert.LessOrEqual(window.xMax, 1f + 1e-5f, at);
                Assert.LessOrEqual(window.yMax, 1f + 1e-5f, at);
                Assert.Greater(window.width, 0.5f, at);
                Assert.Greater(window.height, 0.5f, at);
            }
        }

        [Test]
        public void BarsRailsAndWindowTileTheScreen_WithNoGapAndNoOverlap()
        {
            foreach (int[] screen in Screens)
            {
                int w = screen[0];
                int h = screen[1];
                string at = $"at {w}x{h}";
                Rect window = HudFrameMath.WindowPixels(w, h);
                Rect top = HudFrameMath.TopBarPixels(w, h);
                Rect bottom = HudFrameMath.BottomBarPixels(w, h);
                Rect left = HudFrameMath.RailPixels(w, h, left: true);
                Rect right = HudFrameMath.RailPixels(w, h, left: false);

                // The bars span the screen; rails and window fill the band between them edge to edge.
                Assert.AreEqual(0f, bottom.yMin, 1e-3f, at);
                Assert.AreEqual(bottom.yMax, window.yMin, 1e-3f, at);
                Assert.AreEqual(window.yMax, top.yMin, 1e-3f, at);
                Assert.AreEqual(h, top.yMax, 1e-3f, at);
                Assert.AreEqual(w, top.width, 1e-3f, at);
                Assert.AreEqual(w, bottom.width, 1e-3f, at);

                Assert.AreEqual(0f, left.xMin, 1e-3f, at);
                Assert.AreEqual(left.xMax, window.xMin, 1e-3f, at);
                Assert.AreEqual(window.xMax, right.xMin, 1e-3f, at);
                Assert.AreEqual(w, right.xMax, 1e-3f, at);
                foreach (Rect rail in new[] { left, right })
                {
                    Assert.AreEqual(window.yMin, rail.yMin, 1e-3f, at);
                    Assert.AreEqual(window.yMax, rail.yMax, 1e-3f, at);
                }

                float area = Area(window) + Area(top) + Area(bottom) + Area(left) + Area(right);
                Assert.AreEqual((float)w * h, area, w * h * 1e-5f, at);
            }
        }

        [Test]
        public void TheBarsKeepTheirReferenceSize_InCanvasUnits()
        {
            foreach (int[] screen in Screens)
            {
                float scale = HudFrameMath.Scale(screen[0], screen[1]);
                Vector2 canvas = HudFrameMath.CanvasSize(screen[0], screen[1]);
                string at = $"at {screen[0]}x{screen[1]}";

                Assert.AreEqual(HudFrameMath.TopBarHeight, HudFrameMath.TopBarPixels(screen[0], screen[1]).height / scale, 1e-3f, at);
                Assert.AreEqual(HudFrameMath.BottomBarHeight, HudFrameMath.BottomBarPixels(screen[0], screen[1]).height / scale, 1e-3f, at);
                Assert.AreEqual(HudFrameMath.RailWidth, HudFrameMath.RailPixels(screen[0], screen[1], true).width / scale, 1e-3f, at);
                // Expand: the canvas is never smaller than the reference on either axis.
                Assert.GreaterOrEqual(canvas.x, HudFrameMath.ReferenceWidth - 1e-3f, at);
                Assert.GreaterOrEqual(canvas.y, HudFrameMath.ReferenceHeight - 1e-3f, at);
            }
        }

        [Test]
        public void WithNoScreen_TheWindowIsTheWholeScreen()
        {
            Assert.AreEqual(new Rect(0f, 0f, 1f, 1f), HudFrameMath.Window(0, 0));
        }

        [Test]
        public void TheCameraSize_ShowsTheWholeMap_InTheWindow()
        {
            foreach (int[] screen in Screens)
            {
                float aspect = HudFrameMath.WindowAspect(screen[0], screen[1]);
                float size = HudFrameMath.OrthographicSize(aspect, halfWidth: 10f, halfHeight: 5f);
                string at = $"at {screen[0]}x{screen[1]}";

                Assert.GreaterOrEqual(size, 5f - 1e-4f, at);
                Assert.GreaterOrEqual(size * aspect, 10f - 1e-4f, at);
                // No more margin than one axis needs.
                Assert.IsTrue(Mathf.Abs(size - 5f) < 1e-4f || Mathf.Abs(size * aspect - 10f) < 1e-4f, at);
            }

            // 16:9: the 2:1 window matches the 20 x 10 map exactly.
            Assert.AreEqual(5f, HudFrameMath.OrthographicSize(HudFrameMath.WindowAspect(1920, 1080), 10f, 5f), 1e-4f);
        }

        private static float Area(Rect rect)
        {
            return rect.width * rect.height;
        }
    }
}

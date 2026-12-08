using HoldTheHill.Core;
using HoldTheHill.Features.Levels;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    public class LevelCameraFitTests
    {
        [Test]
        public void At16By9_TheHeightWithItsHudBands_SetsTheSize()
        {
            float size = LevelCameraFit.OrthographicSize(16f / 9f, halfWidth: 10f, halfHeight: 5f, bottomBand: 0.09f, topBand: 0.07f);

            Assert.AreEqual(5f / 0.84f, size, 1e-4f);
            Assert.GreaterOrEqual(size * 16f / 9f, 10f, "the spawn and the Queen stay on screen");
        }

        [Test]
        public void At4By3_TheWidthSetsTheSize()
        {
            float size = LevelCameraFit.OrthographicSize(4f / 3f, halfWidth: 10f, halfHeight: 5f, bottomBand: 0.09f, topBand: 0.07f);

            Assert.AreEqual(7.5f, size, 1e-4f);
        }

        [Test]
        public void WithTheListBand_TheWholeMapSitsLeftOfIt_AtEveryAspect()
        {
            foreach (float aspect in new[] { 16f / 9f, 16f / 10f, 4f / 3f, 21f / 9f })
            {
                float size = LevelCameraFit.OrthographicSize(aspect, halfWidth: 10f, halfHeight: 5f, bottomBand: 0.09f, topBand: 0.15f, rightBand: 0.3f);
                float x = LevelCameraFit.CameraX(size, aspect, rightBand: 0.3f);
                float viewWidth = 2f * size * aspect;

                // Share of the screen width, from the left, of the map's two ends.
                float spawnEnd = 0.5f + (-10f - x) / viewWidth;
                float queenEnd = 0.5f + (10f - x) / viewWidth;
                Assert.GreaterOrEqual(spawnEnd, -1e-4f, $"the spawn is on screen at aspect {aspect}");
                Assert.LessOrEqual(queenEnd, 0.7f + 1e-4f, $"the Queen clears the list at aspect {aspect}");
            }
        }

        [Test]
        public void WithNoRightBand_TheCameraStaysCentred()
        {
            Assert.AreEqual(0f, LevelCameraFit.CameraX(6f, 16f / 9f, rightBand: 0f), 1e-6f);
        }

        [Test]
        public void ABiggerBottomBand_LowersTheCamera_SoTheMapSitsHigher()
        {
            Assert.Less(LevelCameraFit.CameraHeight(6f, bottomBand: 0.09f, topBand: 0.07f), 0f);
            Assert.AreEqual(0f, LevelCameraFit.CameraHeight(6f, bottomBand: 0.08f, topBand: 0.08f), 1e-6f);
        }

        [Test]
        public void InTheFrame_TheCameraDrawsOnlyInTheMapWindow_AndShowsTheWholeMap()
        {
            var go = new GameObject("Camera", typeof(Camera), typeof(LevelCameraFit));
            try
            {
                var camera = go.GetComponent<Camera>();
                camera.orthographic = true;
                go.transform.position = new Vector3(3f, -2f, -10f);
                var fit = go.GetComponent<LevelCameraFit>();

                foreach (int[] screen in new[] { new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 1920, 1200 }, new[] { 2560, 1080 }, new[] { 1280, 1024 } })
                {
                    fit.FitWindow(screen[0], screen[1]);
                    string at = $"at {screen[0]}x{screen[1]}";

                    Assert.AreEqual(HudFrameMath.Window(screen[0], screen[1]), camera.rect, at);
                    float aspect = HudFrameMath.WindowAspect(screen[0], screen[1]);
                    Assert.GreaterOrEqual(camera.orthographicSize, 5f - 1e-4f, at);
                    Assert.GreaterOrEqual(camera.orthographicSize * aspect, 10f - 1e-4f, $"the spawn and the Queen stay in the window {at}");
                    Assert.AreEqual(0f, go.transform.position.x, 1e-6f, at);
                    Assert.AreEqual(0f, go.transform.position.y, 1e-6f, at);
                    Assert.AreEqual(-10f, go.transform.position.z, 1e-6f, at);
                }

                // 16:9: the window is 2:1, the map's own shape, so nothing is wasted.
                fit.FitWindow(1920, 1080);
                Assert.AreEqual(5f, camera.orthographicSize, 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

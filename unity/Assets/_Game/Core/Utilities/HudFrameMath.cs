using UnityEngine;

namespace HoldTheHill.Core
{
    /// <summary>
    /// The battle screen's frame: a top bar, a bottom bar and two side rails around a window the map is
    /// seen through. Sizes are in units of the 1920x1080 reference canvas, whose scaler is set to Expand,
    /// so one unit is <c>min(width / 1920, height / 1080)</c> screen pixels. Plain maths, no scene access:
    /// the level camera, the HUD builder and the tests all read the same numbers from here.
    /// </summary>
    public static class HudFrameMath
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        public const float TopBarHeight = 104f;
        public const float BottomBarHeight = 216f;

        /// <summary>200 leaves a 1520 x 760 window at 16:9: exactly the 20 x 10 map's shape.</summary>
        public const float RailWidth = 200f;

        /// <summary>Screen pixels per canvas unit.</summary>
        public static float Scale(int screenWidth, int screenHeight)
        {
            return Mathf.Min(screenWidth / ReferenceWidth, screenHeight / ReferenceHeight);
        }

        /// <summary>The canvas size in canvas units for this screen (never smaller than the reference).</summary>
        public static Vector2 CanvasSize(int screenWidth, int screenHeight)
        {
            float scale = Scale(screenWidth, screenHeight);
            return scale > 0f ? new Vector2(screenWidth / scale, screenHeight / scale) : new Vector2(ReferenceWidth, ReferenceHeight);
        }

        /// <summary>The map window in screen pixels, measured from the bottom left.</summary>
        public static Rect WindowPixels(int screenWidth, int screenHeight)
        {
            float scale = Scale(screenWidth, screenHeight);
            float rail = RailWidth * scale;
            float bottom = BottomBarHeight * scale;
            float top = TopBarHeight * scale;
            return new Rect(rail, bottom, Mathf.Max(1f, screenWidth - 2f * rail), Mathf.Max(1f, screenHeight - bottom - top));
        }

        /// <summary>
        /// The map window as shares of the screen (what <see cref="Camera.rect"/> takes).
        /// At 16:9 this is (0.1042, 0.2000, 0.7917, 0.7037).
        /// </summary>
        public static Rect Window(int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            Rect pixels = WindowPixels(screenWidth, screenHeight);
            return new Rect(pixels.x / screenWidth, pixels.y / screenHeight, pixels.width / screenWidth, pixels.height / screenHeight);
        }

        /// <summary>The window's width over its height on this screen; 2 at 16:9.</summary>
        public static float WindowAspect(int screenWidth, int screenHeight)
        {
            Rect pixels = WindowPixels(screenWidth, screenHeight);
            return pixels.width / pixels.height;
        }

        /// <summary>The top bar in screen pixels.</summary>
        public static Rect TopBarPixels(int screenWidth, int screenHeight)
        {
            float top = TopBarHeight * Scale(screenWidth, screenHeight);
            return new Rect(0f, screenHeight - top, screenWidth, top);
        }

        /// <summary>The bottom bar in screen pixels.</summary>
        public static Rect BottomBarPixels(int screenWidth, int screenHeight)
        {
            return new Rect(0f, 0f, screenWidth, BottomBarHeight * Scale(screenWidth, screenHeight));
        }

        /// <summary>The left or right rail in screen pixels: between the bars, against the screen's side.</summary>
        public static Rect RailPixels(int screenWidth, int screenHeight, bool left)
        {
            Rect window = WindowPixels(screenWidth, screenHeight);
            float rail = RailWidth * Scale(screenWidth, screenHeight);
            return new Rect(left ? 0f : screenWidth - rail, window.y, rail, window.height);
        }

        /// <summary>
        /// The orthographic size that shows a map of these half sizes whole inside a window of this shape:
        /// the height sets it on a wide window, the width on a narrow one.
        /// </summary>
        public static float OrthographicSize(float windowAspect, float halfWidth, float halfHeight)
        {
            return Mathf.Max(halfHeight, halfWidth / Mathf.Max(0.1f, windowAspect));
        }
    }
}

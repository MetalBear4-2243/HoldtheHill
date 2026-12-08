using System;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// The whole-number scale the UI is shown at, so pixel art and the pixel font stay square.
    /// </summary>
    /// <remarks>
    /// Screens are drawn for 640x360 and must still work in 480x270. Normal is the largest scale at
    /// which 640x360 fits the window. The UI size setting moves that one step either way, but never
    /// so far up that less than 480x270 is left: 3x at 1080p, 4x with UI size Large.
    /// </remarks>
    public static class PixelScale
    {
        /// <summary>The layout size screens are drawn for.</summary>
        public const int ReferenceWidth = 640;
        public const int ReferenceHeight = 360;

        /// <summary>The smallest layout size every screen must still work in.</summary>
        public const int MinimumWidth = 480;
        public const int MinimumHeight = 270;

        /// <param name="width">Window width in screen pixels.</param>
        /// <param name="height">Window height in screen pixels.</param>
        /// <param name="offset">The UI size setting: -1 smaller, 0 normal, +1 larger.</param>
        public static int Compute(int width, int height, int offset = 0)
        {
            int fit = Math.Max(1, Math.Min(width / ReferenceWidth, height / ReferenceHeight));
            int largest = Math.Max(1, Math.Min(width / MinimumWidth, height / MinimumHeight));
            return Math.Clamp(fit + offset, 1, largest);
        }
    }
}

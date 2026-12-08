using System;

namespace Nilly.GameUiKit
{
    /// <summary>The kinds of input the kit tells apart.</summary>
    public enum InputDeviceKind
    {
        Keyboard,
        Gamepad,
        Mouse,
        Touch,
    }

    /// <summary>
    /// Which kind of input the player used last, so a screen can show the right highlight now and the right
    /// button glyphs later. Plain C#: the caller reports presses and pointer reports; this decides what counts.
    /// </summary>
    /// <remarks>
    /// Any press counts: a key, a gamepad button, a mouse click, a touch. A pointer report counts only when it
    /// is inside the window, the game has focus and the pointer really moved (ruling 53). A real mouse reports
    /// where it is when the game starts, when the window gets focus back, and while it moves anywhere on the
    /// desktop; none of that is the player using it. A touch report counts wherever it is in the window, with
    /// or without movement: a finger only reports while it is down.
    /// </remarks>
    public sealed class InputDeviceTracker
    {
        /// <summary>The device used last. Keyboard until something else is used, so screens open with brackets.</summary>
        public InputDeviceKind Last { get; private set; } = InputDeviceKind.Keyboard;

        /// <summary>Raised when <see cref="Last"/> changes.</summary>
        public event Action Changed;

        /// <summary>A key, a gamepad button, a mouse click or a touch.</summary>
        public void Pressed(InputDeviceKind device) => Use(device);

        /// <summary>
        /// A pointer said where it is. Positions and the window size are in screen pixels from the bottom left;
        /// the delta is how far it moved since the last report.
        /// </summary>
        public void PointerReported(InputDeviceKind device, float x, float y, float deltaX, float deltaY,
            int windowWidth, int windowHeight, bool focused)
        {
            bool inside = x >= 0f && y >= 0f && x < windowWidth && y < windowHeight;
            if (!inside) return;

            if (device == InputDeviceKind.Touch)
            {
                Use(device);
                return;
            }

            bool moved = deltaX != 0f || deltaY != 0f;
            if (focused && moved) Use(device);
        }

        private void Use(InputDeviceKind device)
        {
            if (device == Last) return;

            Last = device;
            Changed?.Invoke();
        }
    }
}

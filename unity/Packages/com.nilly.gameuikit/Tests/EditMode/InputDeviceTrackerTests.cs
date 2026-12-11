using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// The input device used last (milestone 2, step 3). A pointer report counts only inside the window, with
    /// the game focused, after real movement (ruling 53): a real mouse reports where it is at start-up, when
    /// the window gets focus back and from anywhere on the desktop, and none of that is the player using it.
    /// </summary>
    public class InputDeviceTrackerTests
    {
        private const int Width = 1280;
        private const int Height = 720;

        private InputDeviceTracker _tracker;
        private int _changes;

        [SetUp]
        public void Make()
        {
            _tracker = new InputDeviceTracker();
            _changes = 0;
            _tracker.Changed += () => _changes++;
        }

        private void MouseAt(float x, float y, float dx, float dy, bool focused = true) =>
            _tracker.PointerReported(InputDeviceKind.Mouse, x, y, dx, dy, Width, Height, focused);

        [Test]
        public void StartsOnTheKeyboard_SoAScreenOpensWithTheBrackets()
        {
            Assert.AreEqual(InputDeviceKind.Keyboard, _tracker.Last);
        }

        [Test]
        public void APress_IsThatDeviceUsed()
        {
            _tracker.Pressed(InputDeviceKind.Gamepad);
            Assert.AreEqual(InputDeviceKind.Gamepad, _tracker.Last);

            _tracker.Pressed(InputDeviceKind.Keyboard);
            Assert.AreEqual(InputDeviceKind.Keyboard, _tracker.Last);
            Assert.AreEqual(2, _changes);
        }

        [Test]
        public void Changed_IsRaisedOnlyWhenTheDeviceChanges()
        {
            _tracker.Pressed(InputDeviceKind.Gamepad);
            _tracker.Pressed(InputDeviceKind.Gamepad);
            _tracker.Pressed(InputDeviceKind.Keyboard);
            _tracker.Pressed(InputDeviceKind.Keyboard);

            Assert.AreEqual(2, _changes);
        }

        [Test]
        public void AMouseThatMovesInsideTheWindow_IsTheMouseUsed()
        {
            MouseAt(640f, 360f, 3f, -2f);

            Assert.AreEqual(InputDeviceKind.Mouse, _tracker.Last);
            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void AMouseRestingInsideTheWindow_IsNotTheMouseUsed()
        {
            // What a resting mouse sends at start-up and when the window gets focus back: where it is, no movement.
            MouseAt(640f, 360f, 0f, 0f);
            MouseAt(640f, 360f, 0f, 0f);

            Assert.AreEqual(InputDeviceKind.Keyboard, _tracker.Last);
            Assert.AreEqual(0, _changes);
        }

        [TestCase(-1f, 360f)]
        [TestCase(Width, 360f)]
        [TestCase(640f, -1f)]
        [TestCase(640f, Height)]
        [TestCase(-300f, 2000f)]
        public void AMouseThatMovesOutsideTheWindow_IsNotTheMouseUsed(float x, float y)
        {
            MouseAt(x, y, 5f, 5f);

            Assert.AreEqual(InputDeviceKind.Keyboard, _tracker.Last);
        }

        [Test]
        public void TheWindowsEdges_CountAsInside()
        {
            MouseAt(0f, 0f, 1f, 1f);
            Assert.AreEqual(InputDeviceKind.Mouse, _tracker.Last, "bottom left pixel");

            _tracker.Pressed(InputDeviceKind.Keyboard);
            MouseAt(Width - 0.5f, Height - 0.5f, 1f, 1f);
            Assert.AreEqual(InputDeviceKind.Mouse, _tracker.Last, "top right pixel");
        }

        [Test]
        public void AMouseThatMovesWhileTheGameHasNoFocus_IsNotTheMouseUsed()
        {
            MouseAt(640f, 360f, 4f, 0f, focused: false);

            Assert.AreEqual(InputDeviceKind.Keyboard, _tracker.Last);
        }

        [Test]
        public void AClick_IsTheMouseUsed_WithoutMovement()
        {
            _tracker.Pressed(InputDeviceKind.Mouse);

            Assert.AreEqual(InputDeviceKind.Mouse, _tracker.Last);
        }

        [Test]
        public void ATouchInsideTheWindow_IsTouchUsed_EvenWhereItBegan()
        {
            // A finger going down reports its position with no movement yet.
            _tracker.PointerReported(InputDeviceKind.Touch, 100f, 100f, 0f, 0f, Width, Height, true);

            Assert.AreEqual(InputDeviceKind.Touch, _tracker.Last);
        }

        [Test]
        public void ATouchOutsideTheWindow_IsNotTouchUsed()
        {
            _tracker.PointerReported(InputDeviceKind.Touch, -10f, 100f, 0f, 0f, Width, Height, true);

            Assert.AreEqual(InputDeviceKind.Keyboard, _tracker.Last);
        }

        [Test]
        public void AfterTheMouse_AGamepadPressIsTheGamepadAgain()
        {
            MouseAt(640f, 360f, 2f, 0f);
            _tracker.Pressed(InputDeviceKind.Gamepad);

            Assert.AreEqual(InputDeviceKind.Gamepad, _tracker.Last);
        }

        [Test]
        public void AfterTheGamepad_ARestingMouseReport_KeepsTheGamepad()
        {
            MouseAt(640f, 360f, 2f, 0f);
            _tracker.Pressed(InputDeviceKind.Gamepad);
            MouseAt(642f, 360f, 0f, 0f);

            Assert.AreEqual(InputDeviceKind.Gamepad, _tracker.Last);
        }
    }
}

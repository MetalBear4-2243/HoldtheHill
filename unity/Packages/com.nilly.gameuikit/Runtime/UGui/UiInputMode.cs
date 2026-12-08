using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>The highlight a control shows, from the kind of input the player used last.</summary>
    public enum UiInputKind
    {
        /// <summary>Keyboard or gamepad: the focus brackets show.</summary>
        Keys,

        /// <summary>Mouse: hover sprites show.</summary>
        Mouse,

        /// <summary>Touch: no highlight at all.</summary>
        Touch,
    }

    /// <summary>
    /// The controls under it show one highlight at most: brackets after keys or a gamepad, a hover sprite under
    /// the mouse, nothing after a touch. Which device was used last is decided by an
    /// <see cref="InputDeviceTracker"/>, fed from the same actions the EventSystem's UI module uses.
    /// </summary>
    /// <remarks>
    /// How far a pointer moved is read after the input update that reported it, not in the action callback:
    /// a pointer's position and its movement can arrive as two events, and the callback runs on the first.
    /// </remarks>
    [AddComponentMenu("Game UI Kit/uGUI/Input Mode")]
    public class UiInputMode : MonoBehaviour
    {
        [SerializeField] private InputActionReference _navigate;
        [SerializeField] private InputActionReference _submit;
        [SerializeField] private InputActionReference _cancel;
        [SerializeField] private InputActionReference _previousTab;
        [SerializeField] private InputActionReference _nextTab;
        [SerializeField] private InputActionReference _point;
        [SerializeField] private InputActionReference _click;

        private readonly InputDeviceTracker _tracker = new InputDeviceTracker();
        private Pointer _reported;
        private Vector2 _reportedAt;
        private bool _focused = true;

        /// <summary>The device used last.</summary>
        public InputDeviceKind Device => _tracker.Last;

        /// <summary>The highlight that device gets.</summary>
        public UiInputKind Kind => _tracker.Last switch
        {
            InputDeviceKind.Mouse => UiInputKind.Mouse,
            InputDeviceKind.Touch => UiInputKind.Touch,
            _ => UiInputKind.Keys,
        };

        /// <summary>Raised when <see cref="Device"/> changes.</summary>
        public event Action Changed
        {
            add => _tracker.Changed += value;
            remove => _tracker.Changed -= value;
        }

        private void OnEnable()
        {
            _navigate.action.performed += OnNavigate;
            _submit.action.performed += OnPress;
            _cancel.action.performed += OnPress;
            _previousTab.action.performed += OnPress;
            _nextTab.action.performed += OnPress;
            _point.action.performed += OnPoint;
            _click.action.performed += OnPress;
            InputSystem.onAfterUpdate += OnAfterInputUpdate;
        }

        private void OnDisable()
        {
            _navigate.action.performed -= OnNavigate;
            _submit.action.performed -= OnPress;
            _cancel.action.performed -= OnPress;
            _previousTab.action.performed -= OnPress;
            _nextTab.action.performed -= OnPress;
            _point.action.performed -= OnPoint;
            _click.action.performed -= OnPress;
            InputSystem.onAfterUpdate -= OnAfterInputUpdate;
            _reported = null;
        }

        private void OnApplicationFocus(bool focused) => _focused = focused;

        private void OnNavigate(InputAction.CallbackContext context)
        {
            // A stick coming back to rest also reports a value; only a real push counts.
            if (context.ReadValue<Vector2>().sqrMagnitude > 0.25f) OnPress(context);
        }

        private void OnPress(InputAction.CallbackContext context) => _tracker.Pressed(KindOf(context.control.device));

        private void OnPoint(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Pointer pointer)) return;

            _reported = pointer;
            _reportedAt = context.ReadValue<Vector2>();
        }

        private void OnAfterInputUpdate()
        {
            if (_reported == null) return;

            Pointer pointer = _reported;
            _reported = null;
            Vector2 moved = pointer.delta.ReadValue();
            _tracker.PointerReported(KindOf(pointer), _reportedAt.x, _reportedAt.y, moved.x, moved.y,
                Screen.width, Screen.height, _focused);
        }

        private static InputDeviceKind KindOf(InputDevice device) => device switch
        {
            Keyboard _ => InputDeviceKind.Keyboard,
            Touchscreen _ => InputDeviceKind.Touch,
            Pointer _ => InputDeviceKind.Mouse, // a mouse or a pen
            _ => InputDeviceKind.Gamepad,       // a gamepad, or a joystick driving the menu like one
        };
    }
}

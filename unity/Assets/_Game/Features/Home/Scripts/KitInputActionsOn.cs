using UnityEngine;
using UnityEngine.InputSystem;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// Switches on the kit input actions that the kit's <c>UiInputMode</c> listens to (Navigate, Submit, Point,
    /// Click), and RightClick, which <c>NestHome</c> reads as Back, while this object is enabled. The kit's screen host switches on its own actions (Cancel and the tab
    /// keys, kit ruling 112), but <c>UiInputMode</c> does not, and Hold the Hill's EventSystem (in UI.unity) runs
    /// Unity's default UI actions, not the kit's. Without this the kit never learns the mouse is in use: the input
    /// mode stays on keys, so focus brackets show under the mouse and hover captions never do.
    /// </summary>
    /// <remarks>Only actions this object switched on are switched off again.</remarks>
    public class KitInputActionsOn : MonoBehaviour
    {
        [Tooltip("The kit actions UiInputMode reads (from the kit's KitUi.inputactions).")]
        [SerializeField] private InputActionReference[] _actions = new InputActionReference[0];

        private bool[] _switchedOn = new bool[0];

        private void OnEnable()
        {
            if (_switchedOn.Length != _actions.Length)
            {
                _switchedOn = new bool[_actions.Length];
            }

            for (int i = 0; i < _actions.Length; i++)
            {
                InputAction action = _actions[i] != null ? _actions[i].action : null;
                _switchedOn[i] = action != null && !action.enabled;
                if (_switchedOn[i])
                {
                    action.Enable();
                }
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < _actions.Length; i++)
            {
                if (_switchedOn[i] && _actions[i] != null && _actions[i].action != null)
                {
                    _actions[i].action.Disable();
                }
                _switchedOn[i] = false;
            }
        }
    }
}

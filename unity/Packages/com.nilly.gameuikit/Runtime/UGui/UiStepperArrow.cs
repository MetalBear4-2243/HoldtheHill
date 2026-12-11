using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// Goes on a stepper arrow's hit area and gives the arrow its hover look: the hover sprite while the mouse
    /// is over the hit area and the last input was the mouse (ruling 30, changed in milestone 2, step 14). The
    /// arrow stays a hit area of its stepper; this only draws.
    /// </summary>
    /// <remarks>
    /// Like <see cref="UiFocusable"/>, it shows nothing after keys, a gamepad or a touch, so a control never
    /// shows two highlights. It does not take clicks: <see cref="UiStepper"/> reads those.
    /// </remarks>
    [AddComponentMenu("Game UI Kit/uGUI/Stepper Arrow")]
    public class UiStepperArrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("The image that draws the arrow. It takes the hover sprite while the mouse is over the hit area.")]
        [SerializeField] private Image _arrow;

        [SerializeField] private Sprite _hoverSprite;

        private UiInputMode _mode;
        private bool _inside;

        /// <summary>The image that draws the arrow.</summary>
        public Image Arrow => _arrow;

        /// <summary>Forgets that the pointer is over the arrow. Called when another screen covers it.</summary>
        public void ForgetPointer()
        {
            _inside = false;
            Refresh();
        }

        private void OnEnable()
        {
            if (_mode == null) _mode = GetComponentInParent<UiInputMode>(true);
            if (_mode != null) _mode.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_mode != null) _mode.Changed -= Refresh;
            _inside = false;
            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _inside = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _inside = false;
            Refresh();
        }

        private void Refresh()
        {
            if (_arrow == null) return;

            UiInputKind kind = _mode != null ? _mode.Kind : UiInputKind.Keys;
            _arrow.overrideSprite = _inside && kind == UiInputKind.Mouse ? _hoverSprite : null;
        }
    }
}

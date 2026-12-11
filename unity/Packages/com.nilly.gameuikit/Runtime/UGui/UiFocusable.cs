using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// Goes on every selectable kit control and draws its one highlight: the focus brackets while it is
    /// selected and the last input was keys or a gamepad, or its hover sprite while the mouse is over it
    /// and the last input was the mouse. A button also shows its pressed sprite, with its label one unit
    /// lower, while it is held. Carried from the earlier kit's UiFocusable, which showed brackets and hover
    /// together and left the pressed look to Unity's sprite swap.
    /// </summary>
    /// <remarks>
    /// Unity's own sprite-swap transition cannot do this: it keeps the hover sprite for as long as the
    /// pointer rests on a control, whatever is used next, so the Selectable's transition is None.
    /// </remarks>
    [RequireComponent(typeof(Selectable))]
    [AddComponentMenu("Game UI Kit/uGUI/Focusable")]
    public class UiFocusable : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        // How long a press from Enter, Space or the South button shows, since those have no "held" to follow.
        private const float SubmitPressSeconds = 0.1f;

        [Tooltip("Shown while this control has focus and the last input was keys or a gamepad.")]
        [SerializeField] private GameObject _focusRing;

        [Tooltip("The image that takes the hover and pressed sprites. Optional.")]
        [SerializeField] private Image _image;

        [SerializeField] private Sprite _hoverSprite;

        [Tooltip("Shown while the control is held down. Optional: a control without one has no pressed look.")]
        [SerializeField] private Sprite _pressedSprite;

        [Tooltip("Moves down one unit while the pressed sprite shows. Optional.")]
        [SerializeField] private RectTransform _label;

        [SerializeField] private UnityEvent _navigated = new UnityEvent();

        private UiInputMode _mode;
        private Vector2 _labelRest;
        private bool _labelRestKnown;
        private bool _inside;
        private bool _held;
        private bool _submitted;
        private bool _hoverEnabled = true;

        public bool HasFocus { get; private set; }

        /// <summary>Raised when the d-pad, a stick or the arrow keys bring focus here.</summary>
        public UnityEvent Navigated => _navigated;

        /// <summary>False for a control that must keep its own sprite under the mouse (the tab that is showing).</summary>
        public bool HoverEnabled
        {
            set
            {
                _hoverEnabled = value;
                Refresh();
            }
        }

        /// <summary>Forgets that the pointer is over this control. Called when another screen covers it.</summary>
        public void ForgetPointer()
        {
            _inside = false;
            _held = false;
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
            HasFocus = false;
            _inside = false;
            _held = false;
            _submitted = false; // Unity stops the coroutine that would have cleared it
            Refresh();
        }

        public void OnSelect(BaseEventData eventData)
        {
            HasFocus = true;
            Refresh();
            if (eventData is AxisEventData)
            {
                UiFeedback.Raise(UiCue.Focus);
                _navigated.Invoke();
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            HasFocus = false;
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

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;

            _held = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _held = false;
            Refresh();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            // The button's own click ran first and may have closed this screen.
            if (_pressedSprite == null || !isActiveAndEnabled) return;

            StopAllCoroutines();
            StartCoroutine(ShowSubmitPress());
        }

        private IEnumerator ShowSubmitPress()
        {
            _submitted = true;
            Refresh();
            yield return new WaitForSecondsRealtime(SubmitPressSeconds);
            _submitted = false;
            Refresh();
        }

        private void Refresh()
        {
            UiInputKind kind = _mode != null ? _mode.Kind : UiInputKind.Keys;
            if (_focusRing != null) _focusRing.SetActive(HasFocus && kind == UiInputKind.Keys);

            // Pressed means held with the pointer still on it, whatever the pointer is.
            bool pressed = _pressedSprite != null && ((_held && _inside) || _submitted);
            bool hover = _inside && _hoverEnabled && kind == UiInputKind.Mouse;
            if (_image != null) _image.overrideSprite = pressed ? _pressedSprite : hover ? _hoverSprite : null;
            if (_label == null) return;

            // Learnt on first use, not in Awake: a covered screen refreshes controls that never woke.
            if (!_labelRestKnown)
            {
                _labelRest = _label.anchoredPosition;
                _labelRestKnown = true;
            }

            _label.anchoredPosition = pressed ? _labelRest + Vector2.down : _labelRest;
        }
    }
}

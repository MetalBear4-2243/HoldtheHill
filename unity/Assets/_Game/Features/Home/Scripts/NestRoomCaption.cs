using Nilly.GameUiKit.UGui;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// Shows a room object's name caption by the kit's one-highlight rule: with keys or a gamepad while the object
    /// has focus (beside the kit's focus brackets), with the mouse or touch while the pointer is over it. So a
    /// mouse player can read what the music box or the throne does before clicking.
    /// </summary>
    /// <remarks>
    /// Reads the kit's own state rather than keeping a parallel one: <see cref="UiFocusable.HasFocus"/> on the same
    /// object, <see cref="UiInputMode.Kind"/> and its <c>Changed</c> event on the kit canvas, and the host's
    /// <c>TopChanged</c> (a covered room gets no pointer-exit, the same reason the kit's screen calls
    /// <c>ForgetPointer</c>). Event-driven: nothing runs per frame. The caption simply appears and disappears.
    /// </remarks>
    [RequireComponent(typeof(UiFocusable))]
    public class NestRoomCaption : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("The name panel beside the object. Off until shown.")]
        [SerializeField] private GameObject _caption;

        private UiFocusable _focusable;
        private UiInputMode _mode;
        private UiScreen _screen;
        private UiScreenHost _host;
        private bool _inside;

        /// <summary>The caption shows.</summary>
        public bool Shown => _caption != null && _caption.activeSelf;

        private void OnEnable()
        {
            if (_focusable == null) _focusable = GetComponent<UiFocusable>();
            if (_mode == null) _mode = GetComponentInParent<UiInputMode>(true);
            if (_screen == null) _screen = GetComponentInParent<UiScreen>(true);
            if (_host == null && _screen != null) _host = _screen.Host;

            if (_mode != null) _mode.Changed += Refresh;
            if (_host != null) _host.TopChanged += OnTopChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (_mode != null) _mode.Changed -= Refresh;
            if (_host != null) _host.TopChanged -= OnTopChanged;
            _inside = false;
            Refresh();
        }

        // Focus changes reach UiFocusable on this object in the same event; HasFocus is read when refreshing.
        public void OnSelect(BaseEventData eventData) => Refresh(true);

        public void OnDeselect(BaseEventData eventData) => Refresh(false);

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

        private void OnTopChanged(UiScreen top)
        {
            if (_screen != null && top != _screen)
            {
                _inside = false;
            }
            Refresh();
        }

        private void Refresh() => Refresh(_focusable != null && _focusable.HasFocus);

        private void Refresh(bool focused)
        {
            if (_caption == null)
            {
                return;
            }

            UiInputKind kind = _mode != null ? _mode.Kind : UiInputKind.Keys;
            bool show = isActiveAndEnabled
                && (kind == UiInputKind.Keys ? focused : _inside && (_screen == null || _screen.IsTop));
            if (_caption.activeSelf != show)
            {
                _caption.SetActive(show);
            }
        }
    }
}

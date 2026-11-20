using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// A labelled choice from a short list ("UI size   &lt; Normal &gt;"). Left and right change the
    /// choice and stop at the ends; Enter, Space and South step forward and stop at the last value (ruling 29,
    /// changed in milestone 2, step 14); up and down move on to the next control.
    /// Carried from the earlier kit's UiStepper.
    /// </summary>
    /// <remarks>
    /// Used instead of a dropdown, which needs a pointer to be comfortable. The arrows are hit areas
    /// for the mouse and for touch, not controls of their own, so a keyboard or gamepad never lands
    /// on them and a click on one leaves focus on the stepper.
    /// </remarks>
    [AddComponentMenu("Game UI Kit/uGUI/Stepper")]
    public class UiStepper : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] private UiCentredText _valueText;
        [SerializeField] private RectTransform _previous;
        [SerializeField] private RectTransform _next;
        [SerializeField] private List<string> _options = new List<string>();
        [SerializeField] private int _index;
        [SerializeField] private UnityEvent<int> _indexChanged = new UnityEvent<int>();

        /// <summary>Raised when the player changes the choice, not when code sets it.</summary>
        public UnityEvent<int> IndexChanged => _indexChanged;

        /// <summary>Setting it does not raise <see cref="IndexChanged"/>.</summary>
        public int Index
        {
            get => _index;
            set
            {
                _index = _options.Count == 0 ? 0 : Mathf.Clamp(value, 0, _options.Count - 1);
                Refresh();
            }
        }

        public void SetOptions(IEnumerable<string> options, int index = 0)
        {
            _options.Clear();
            _options.AddRange(options);
            Index = index;
        }

        /// <summary>Moves the choice by one, as the player would. Returns false at either end.</summary>
        public bool Step(int direction)
        {
            int next = _index + (direction < 0 ? -1 : 1);
            if (next < 0 || next >= _options.Count) return false;

            _index = next;
            Refresh();
            UiFeedback.Raise(UiCue.Change);
            _indexChanged.Invoke(_index);
            return true;
        }

        public override void OnMove(AxisEventData eventData)
        {
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Step(-1);
                    eventData.Use();
                    break;
                case MoveDirection.Right:
                    Step(1);
                    eventData.Use();
                    break;
                default:
                    base.OnMove(eventData);
                    break;
            }
        }

        /// <summary>Enter, Space and South step forward. At the last value nothing happens and no cue is raised.</summary>
        public void OnSubmit(BaseEventData eventData)
        {
            Step(1);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;

            if (Holds(_previous, eventData)) Step(-1);
            else if (Holds(_next, eventData)) Step(1);
        }

        private static bool Holds(RectTransform area, PointerEventData eventData)
        {
            return area != null && RectTransformUtility.RectangleContainsScreenPoint(area, eventData.position, eventData.pressEventCamera);
        }

        private void Refresh()
        {
            if (_valueText != null) _valueText.Text = _index >= 0 && _index < _options.Count ? _options[_index] : string.Empty;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// A labelled slider row from 0 to 1 with its value written beside it ("Music volume  [====  ]  60%").
    /// Carried from the earlier kit's UiSliderField.
    /// </summary>
    /// <remarks>
    /// The slider moves in whole steps rather than freely. That gives a keyboard or gamepad a
    /// sensible amount per press (Unity's own step is a tenth of the range) and stops a mouse
    /// drag from landing on values like 63.7%.
    /// Unity's Slider puts its handle between pixels, so the Slider only does the input (its own
    /// handle is an invisible thumb) and this script places the fill and the handle that are drawn,
    /// on whole canvas units.
    /// </remarks>
    [AddComponentMenu("Game UI Kit/uGUI/Slider Field")]
    public class UiSliderField : MonoBehaviour
    {
        // Canvas units: the track is 140 wide with a 3-unit rim, the handle 8 wide.
        private const int FillRange = 134;
        private const int HandleRange = 126;
        private const int Rim = 3;

        [SerializeField] private Slider _slider;
        [SerializeField] private TMP_Text _valueText;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private RectTransform _handle;
        [SerializeField] private UnityEvent<float> _valueChanged = new UnityEvent<float>();

        private bool _ready;

        /// <summary>Raised when the player changes the value, not when code sets it.</summary>
        public UnityEvent<float> ValueChanged => _valueChanged;

        public Slider Slider => _slider;

        /// <summary>0 to 1. Setting it does not raise <see cref="ValueChanged"/>.</summary>
        public float Value
        {
            get => _slider.value / _slider.maxValue;
            set
            {
                Prepare();
                _slider.SetValueWithoutNotify(Mathf.Round(Mathf.Clamp01(value) * _slider.maxValue));
                Refresh();
            }
        }

        private void Awake() => Prepare();

        private void Prepare()
        {
            if (_ready || _slider == null) return;

            _ready = true;
            _slider.onValueChanged.AddListener(OnSliderChanged);
            Refresh();
        }

        private void OnSliderChanged(float raw)
        {
            Refresh();
            UiFeedback.Raise(UiCue.Change);
            _valueChanged.Invoke(Value);
        }

        private void Refresh()
        {
            float value = Value;
            _fill.sizeDelta = new Vector2(Mathf.Max(2, Mathf.RoundToInt(FillRange * value)), _fill.sizeDelta.y);
            _handle.anchoredPosition = new Vector2(Rim + Mathf.RoundToInt(HandleRange * value), _handle.anchoredPosition.y);
            _valueText.text = Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}

using HoldTheHill.Features.GameFlow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// A bar that follows the Queen's health through her health-changed event. With a label it reads
    /// "Queen 14 / 20" on a dark plate sized to the words, and at low health it adds a mark and the plate
    /// pulses, so the warning is not carried by the fill colour alone (AX 2).
    /// </summary>
    public class QueenHealthBar : LevelRunListener
    {
        [Tooltip("A filled Image; its fill amount is health divided by max health.")]
        [SerializeField] private Image _fill;

        [Tooltip("Optional: the label on the bar. It shows the title and the numbers.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Optional: the dark plate behind the label; sized to the words and pulsed at low health.")]
        [SerializeField] private RectTransform _plate;

        [Tooltip("Width added around the words on the plate, in canvas units.")]
        [SerializeField] private float _platePadding = 28f;

        [Tooltip("At or under this share of max health the low-health mark shows and the plate pulses.")]
        [SerializeField, Range(0f, 1f)] private float _lowShare = 0.3f;

        [Tooltip("Seconds for one pulse of the plate at low health (real time, so it pulses while paused).")]
        [SerializeField] private float _pulseSeconds = 0.9f;

        [Tooltip("How much bigger the plate grows at the top of a pulse.")]
        [SerializeField] private float _pulseScale = 0.08f;

        private Queen _queen;
        private string _title = UiStrings.QueenHealth;
        private double _current;
        private double _max;
        private bool _low;

        /// <summary>What the bar is called ("Queen"; a siege calls it "Enemy hill").</summary>
        public string Title => _title;

        /// <summary>True while the health is at or under the low share.</summary>
        public bool IsLow => _low;

        /// <summary>Renames the bar; null or empty puts "Queen" back.</summary>
        public void SetTitle(string title)
        {
            _title = string.IsNullOrEmpty(title) ? UiStrings.QueenHealth : title;
            Write();
        }

        protected override void Bind(LevelRun run)
        {
            _queen = run.Queen;
            if (_queen == null)
            {
                return;
            }

            _queen.OnHealthChanged += Show;
            Show(_queen.CurrentHealth, _queen.MaxHealth);
        }

        protected override void Unbind(LevelRun run)
        {
            if (_queen != null)
            {
                _queen.OnHealthChanged -= Show;
                _queen = null;
            }
        }

        private void Show(double current, double max)
        {
            _current = current;
            _max = max;
            if (_fill != null)
            {
                _fill.fillAmount = max > 0.0 ? (float)(current / max) : 0f;
            }

            _low = max > 0.0 && current > 0.0 && current / max <= _lowShare;
            Write();
        }

        private void Write()
        {
            if (_label == null)
            {
                return;
            }

            string text = _max > 0.0
                ? string.Format(UiStrings.QueenHealthFormat, _title, Shown(_current), Shown(_max))
                : _title;
            if (_low)
            {
                text += UiStrings.QueenHealthLowMark;
            }

            _label.text = text;
            if (_plate != null)
            {
                Vector2 size = _plate.sizeDelta;
                _plate.sizeDelta = new Vector2(_label.GetPreferredValues(text).x + _platePadding, size.y);
            }

            if (!_low && _plate != null)
            {
                _plate.localScale = Vector3.one;
            }
        }

        // Rounded up, so a Queen with a sliver of health never reads 0.
        private static int Shown(double health)
        {
            return health <= 0.0 ? 0 : (int)System.Math.Ceiling(health - 1e-6);
        }

        private void Update()
        {
            if (!_low || _plate == null || _pulseSeconds <= 0f)
            {
                return;
            }

            float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / _pulseSeconds);
            _plate.localScale = Vector3.one * (1f + _pulseScale * wave);
        }
    }
}

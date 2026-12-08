using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// "Wave 3 of 5" on a banner across the top of the map window for a moment when a wave starts.
    /// It never catches clicks, and it fades on unscaled time so a pause does not leave it stuck.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveBanner : LevelRunListener
    {
        /// <summary>The banner's words: wave number, total waves.</summary>
        public const string Format = "Wave {0} of {1}";

        /// <summary>The words for the last wave.</summary>
        public const string LastFormat = "Last wave!";

        [Tooltip("The banner and its text; shown and faded as one.")]
        [SerializeField] private CanvasGroup _group;

        [SerializeField] private TMP_Text _text;

        [Tooltip("Seconds the banner stays fully shown.")]
        [SerializeField, Min(0.1f)] private float _holdSeconds = 1.4f;

        [Tooltip("Seconds it takes to fade out after that.")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.5f;

        private float _age = -1f;

        /// <summary>The words on the banner.</summary>
        public string Text => _text != null ? _text.text : null;

        /// <summary>True while the banner shows.</summary>
        public bool Showing => _age >= 0f;

        /// <summary>The banner's words for a wave.</summary>
        public static string Line(int wave, int total)
        {
            return total > 1 && wave >= total ? LastFormat : string.Format(Format, wave, total);
        }

        private void Awake()
        {
            Hide();
        }

        protected override void Bind(LevelRun run)
        {
            if (run.Spawner != null)
            {
                run.Spawner.onWaveStarted.AddListener(HandleWaveStarted);
            }
        }

        protected override void Unbind(LevelRun run)
        {
            if (run.Spawner != null)
            {
                run.Spawner.onWaveStarted.RemoveListener(HandleWaveStarted);
            }

            Hide();
        }

        private void HandleWaveStarted(int wave, int total)
        {
            if (_text != null)
            {
                _text.text = Line(wave, total);
            }

            _age = 0f;
            if (_group != null)
            {
                _group.alpha = 1f;
                _group.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (_age < 0f)
            {
                return;
            }

            _age += Time.unscaledDeltaTime;
            if (_age >= _holdSeconds + _fadeSeconds)
            {
                Hide();
            }
            else if (_group != null && _age > _holdSeconds)
            {
                _group.alpha = 1f - (_age - _holdSeconds) / _fadeSeconds;
            }
        }

        private void Hide()
        {
            _age = -1f;
            if (_group != null)
            {
                _group.alpha = 0f;
            }
        }
    }
}

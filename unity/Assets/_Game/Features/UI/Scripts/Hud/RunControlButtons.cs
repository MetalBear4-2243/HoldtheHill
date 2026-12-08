using HoldTheHill.Features.GameFlow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The top bar's right-hand buttons: speed (the same as T; its label says 1x or 2x), help (the
    /// same as F1) and pause (the same as Esc). Also the right rail's Burrow All button (the same as B
    /// with no tower selected).
    /// </summary>
    public class RunControlButtons : LevelRunListener
    {
        [SerializeField] private Button _speed;
        [SerializeField] private TMP_Text _speedLabel;
        [SerializeField] private Button _help;
        [SerializeField] private ControlsOverlay _helpBox;
        [SerializeField] private Button _pause;

        [Tooltip("Optional: burrows every tower, or brings them all back up.")]
        [SerializeField] private Button _burrowAll;

        private void Awake()
        {
            if (_help != null && _helpBox != null)
            {
                _help.onClick.AddListener(_helpBox.Toggle);
            }

            SetInteractable(false);
            ShowSpeed(false, 2f);
        }

        protected override void Bind(LevelRun run)
        {
            _speed.onClick.AddListener(run.ToggleSpeed);
            _pause.onClick.AddListener(run.TogglePause);
            if (_burrowAll != null)
            {
                _burrowAll.onClick.AddListener(run.ToggleBurrowAll);
            }

            run.Clock.Changed += Refresh;
            SetInteractable(true);
            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
            _speed.onClick.RemoveListener(run.ToggleSpeed);
            _pause.onClick.RemoveListener(run.TogglePause);
            if (_burrowAll != null)
            {
                _burrowAll.onClick.RemoveListener(run.ToggleBurrowAll);
            }

            if (run.Clock != null)
            {
                run.Clock.Changed -= Refresh;
            }

            SetInteractable(false);
        }

        private void Refresh()
        {
            if (Run != null && Run.Clock != null)
            {
                ShowSpeed(Run.Clock.Fast, Run.Clock.FastScale);
            }
        }

        private void ShowSpeed(bool fast, float fastScale)
        {
            if (_speedLabel != null)
            {
                _speedLabel.text = string.Format(UiStrings.SpeedFormat, fast ? fastScale.ToString("0.#") : "1");
            }
        }

        private void SetInteractable(bool on)
        {
            _speed.interactable = on;
            _pause.interactable = on;
            if (_burrowAll != null)
            {
                _burrowAll.interactable = on;
            }
        }
    }
}

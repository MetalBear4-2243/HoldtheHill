using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.WorldMap;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The pause panel: shown while the run's clock is paused and the run is still going.
    /// Its buttons work at time scale zero because uGUI buttons ignore <c>Time.timeScale</c>.
    /// </summary>
    public class PauseMenu : LevelRunListener
    {
        [Tooltip("The panel to show while paused. Inactive when the game starts.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private Button _resume;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _settings;
        [SerializeField] private Button _home;

        [Tooltip("The volume sliders, opened over the pause panel by Settings. A child of the panel, so it hides with it.")]
        [SerializeField] private VolumeSettingsPanel _settingsPanel;

        protected override void OnEnable()
        {
            _resume.onClick.AddListener(Resume);
            _restart.onClick.AddListener(Restart);
            _settings.onClick.AddListener(OpenSettings);
            _home.onClick.AddListener(Home);
            _settingsPanel.Closed += HandleSettingsClosed;
            Hide();
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _resume.onClick.RemoveListener(Resume);
            _restart.onClick.RemoveListener(Restart);
            _settings.onClick.RemoveListener(OpenSettings);
            _home.onClick.RemoveListener(Home);
            _settingsPanel.Closed -= HandleSettingsClosed;
        }

        protected override void Bind(LevelRun run)
        {
            run.Clock.Changed += Refresh;
            run.Finished += HandleFinished;
            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
            run.Clock.Changed -= Refresh;
            run.Finished -= HandleFinished;
            Hide();
        }

        private void Refresh()
        {
            bool paused = Run != null && Run.Clock.Paused && Run.Outcome == RunOutcome.Playing;
            bool opening = paused && !_panel.activeSelf;
            _panel.SetActive(paused);
            if (opening)
            {
                // Each pause starts on the buttons, not where the last one left off.
                _settingsPanel.gameObject.SetActive(false);
            }

            // Take the keyboard focus from whatever HUD button had it, so Enter means Resume, not Upgrade.
            if (opening && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_resume.gameObject);
            }
        }

        private void HandleFinished(RunOutcome outcome)
        {
            // The result panel takes over.
            Hide();
        }

        private void Hide()
        {
            _panel.SetActive(false);
        }

        private void OpenSettings()
        {
            _settingsPanel.Open();
        }

        // Back from the sliders: focus returns to the pause buttons.
        private void HandleSettingsClosed()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_settings.gameObject);
            }
        }

        private void Resume()
        {
            if (Run != null)
            {
                Run.Resume();
            }
        }

        private void Restart()
        {
            MapBattle.OnRestart(); // World Map: a restarted map battle replays the same waves (no-op otherwise)
            if (Run != null)
            {
                Run.RestartLevel();
            }
        }

        private void Home()
        {
            MapBattle.OnLeave(); // World Map: leaving ends the hand-off
            if (Run != null)
            {
                Run.GoHome();
            }
        }
    }
}

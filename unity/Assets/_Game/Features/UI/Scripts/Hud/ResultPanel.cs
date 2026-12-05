using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>The one result panel for both outcomes: a title that says won or lost, Restart and Home.</summary>
    public class ResultPanel : LevelRunListener
    {
        [Tooltip("The panel to show when the run ends. Inactive when the game starts.")]
        [SerializeField] private GameObject _panel;

        [Tooltip("Reads the victory or defeat line.")]
        [SerializeField] private TMP_Text _title;

        [Tooltip("Optional: the amber this run paid, e.g. \"+7 amber\".")]
        [SerializeField] private TMP_Text _amber;

        [Tooltip("Optional: what the amber came from, one line.")]
        [SerializeField] private TMP_Text _amberBreakdown;

        [SerializeField] private Button _restart;
        [SerializeField] private Button _home;

        protected override void OnEnable()
        {
            _restart.onClick.AddListener(Restart);
            _home.onClick.AddListener(Home);
            _panel.SetActive(false);
            LevelProgressRecorder.PayoutRecorded += ShowAmber;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            LevelProgressRecorder.PayoutRecorded -= ShowAmber;
            _restart.onClick.RemoveListener(Restart);
            _home.onClick.RemoveListener(Home);
        }

        protected override void Bind(LevelRun run)
        {
            run.Finished += Show;
            if (run.Outcome != RunOutcome.Playing)
            {
                Show(run.Outcome);
            }
            else
            {
                _panel.SetActive(false);
            }
        }

        protected override void Unbind(LevelRun run)
        {
            run.Finished -= Show;
            _panel.SetActive(false);
        }

        private void Show(RunOutcome outcome)
        {
            _title.text = outcome == RunOutcome.Won ? UiStrings.Victory : UiStrings.Defeat;
            ShowAmber(LevelProgressRecorder.LastPayout);
            _panel.SetActive(true);

            // Take the keyboard focus from whatever HUD button had it, so Enter means Restart, not Sell.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_restart.gameObject);
            }
        }

        // The recorder may pay before or after this panel hears the run end, so it also calls this.
        private void ShowAmber(AmberBreakdown payout)
        {
            if (_amber != null)
            {
                _amber.text = string.Format(UiStrings.AmberEarnedFormat, payout.Total);
            }

            if (_amberBreakdown != null)
            {
                var parts = new List<string>();
                if (payout.Waves > 0) parts.Add(string.Format(UiStrings.AmberWavesFormat, payout.Waves));
                if (payout.Win > 0) parts.Add(string.Format(UiStrings.AmberWinFormat, payout.Win));
                if (payout.FirstWin > 0) parts.Add(string.Format(UiStrings.AmberFirstWinFormat, payout.FirstWin));
                if (payout.Boss > 0) parts.Add(string.Format(UiStrings.AmberBossFormat, payout.Boss));
                _amberBreakdown.text = string.Join(", ", parts);
            }
        }

        private void Restart()
        {
            if (Run != null)
            {
                Run.RestartLevel();
            }
        }

        private void Home()
        {
            if (Run != null)
            {
                Run.GoHome();
            }
        }
    }
}

using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Progression;
using HoldTheHill.Features.WorldMap;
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

        [Tooltip("World Map: back to the campaign map. Optional; shown only after a map battle.")]
        [SerializeField] private Button _backToMap;

        protected override void OnEnable()
        {
            _restart.onClick.AddListener(Restart);
            _home.onClick.AddListener(Home);
            if (_backToMap != null) _backToMap.onClick.AddListener(BackToMap);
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
            if (_backToMap != null) _backToMap.onClick.RemoveListener(BackToMap);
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
            if (_backToMap != null) _backToMap.gameObject.SetActive(MapBattle.Active); // World Map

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
            MapBattle.OnRestart(); // World Map: a restarted map battle replays the same waves (no-op otherwise)
            if (Run != null)
            {
                Run.RestartLevel();
            }
        }

        private void Home()
        {
            MapBattle.OnLeave(); // World Map: leaving ends the hand-off; the claim was saved on Finished
            if (Run != null)
            {
                Run.GoHome();
            }
        }

        // World Map: leaves the finished map battle for the map. The claim was already saved on Finished.
        private void BackToMap()
        {
            MapBattle.OnLeave();
            if (SceneLoader.Current != null)
            {
                SceneLoader.Current.OpenWorldMap();
            }
        }
    }
}

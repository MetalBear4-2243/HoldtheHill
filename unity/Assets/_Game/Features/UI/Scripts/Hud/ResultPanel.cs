using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Progression;
using HoldTheHill.Features.WorldMap;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The one result panel for both outcomes: a title that says won or lost, Restart and Home.
    /// VC 9 (P1a-3, 12-08): one button is the primary one, bigger and first in the row (Next, else Back to map
    /// after a map fight or siege, else Restart), and it takes the keyboard focus; while the panel shows, the
    /// HUD pieces that would draw over it or invite a click (Next Wave, Burrow All, the controls box, the
    /// tower card) are hidden through their CanvasGroups, and the hover box is put away.
    /// </summary>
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

        [Tooltip("Optional: on to the next level of the level list. Shown only after a win on a listed level that has one.")]
        [SerializeField] private Button _next;

        [Tooltip("HUD pieces hidden while the panel shows (each with its own CanvasGroup): Next Wave, Burrow All, the controls box, the tower card.")]
        [SerializeField] private CanvasGroup[] _hiddenWhileShown = new CanvasGroup[0];

        [Tooltip("The primary button's size; the other buttons take Button Size.")]
        [SerializeField] private Vector2 _primarySize = new Vector2(400f, 96f);
        [SerializeField] private Vector2 _buttonSize = new Vector2(320f, 72f);

        /// <summary>Which button leads the row.</summary>
        public enum Primary
        {
            Next,
            BackToMap,
            Restart
        }

        private string _nextLevelId;
        private bool _nextIsMapFight;
        private bool _nextIsKingdomChoice;
        private TMP_Text _nextLabel;
        private string _nextLevelLabel;

        /// <summary>True while the Next button is shown as the campaign's "Next fight" (or "To the siege"). For tests.</summary>
        public bool NextFightShown => _next != null && _next.gameObject.activeSelf && _nextIsMapFight;

        /// <summary>The level the Next Level button would open, or null while it is hidden. For tests.</summary>
        public string NextLevelId => _next != null && _next.gameObject.activeSelf ? _nextLevelId : null;

        /// <summary>True while the Next button is "Choose your kingdom" (Boot Camp just won, no kingdom yet). For tests.</summary>
        public bool KingdomChoiceShown => _next != null && _next.gameObject.activeSelf && _nextIsKingdomChoice;

        /// <summary>The button that leads: on to what comes next when there is something, else back to the map after a map battle, else Restart.</summary>
        public static Primary PrimaryFor(bool hasNext, bool backToMapShown)
        {
            return hasNext ? Primary.Next : backToMapShown ? Primary.BackToMap : Primary.Restart;
        }

        /// <summary>The primary button now shown, or null while the panel is hidden. For tests and the renders.</summary>
        public Button PrimaryButton => _panel != null && _panel.activeSelf ? _primary : null;

        private Button _primary;

        protected override void OnEnable()
        {
            _restart.onClick.AddListener(Restart);
            _home.onClick.AddListener(Home);
            if (_backToMap != null) _backToMap.onClick.AddListener(BackToMap);
            if (_next != null) _next.onClick.AddListener(NextLevel);
            _panel.SetActive(false);
            HideHud(false);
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
            if (_next != null) _next.onClick.RemoveListener(NextLevel);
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
                HideHud(false);
            }
        }

        protected override void Unbind(LevelRun run)
        {
            run.Finished -= Show;
            _panel.SetActive(false);
            HideHud(false);
        }

        private void HideHud(bool hidden)
        {
            if (_hiddenWhileShown == null)
            {
                return;
            }

            foreach (CanvasGroup group in _hiddenWhileShown)
            {
                if (group != null)
                {
                    group.alpha = hidden ? 0f : 1f;
                    group.blocksRaycasts = !hidden;
                    group.interactable = !hidden;
                }
            }
        }

        // The primary button is bigger and first; the others take the plain size in the order the builder set.
        private void Lead(Button primary)
        {
            _primary = primary;
            foreach (Button button in new[] { _next, _restart, _backToMap, _home })
            {
                if (button != null)
                {
                    ((RectTransform)button.transform).sizeDelta = button == primary ? _primarySize : _buttonSize;
                }
            }

            if (primary != null)
            {
                primary.transform.SetAsFirstSibling();
            }
        }

        private void Show(RunOutcome outcome)
        {
            LevelRun run = Run;
            _title.text = run != null && run.IsSiege
                ? run.Siege.ResultTitle(outcome)
                : outcome == RunOutcome.Won ? UiStrings.Victory : UiStrings.Defeat;
            ShowAmber(LevelProgressRecorder.LastPayout);
            ShowUnlocks(outcome == RunOutcome.Won && !MapBattle.Active ? KingdomOffers.BootCampWinLine : "");
            _panel.SetActive(true);
            if (_backToMap != null) _backToMap.gameObject.SetActive(MapBattle.Active); // World Map

            // Next Level: after a win on a level of the list (First Dig > B2 > B3 > B4 > Meadow). A map
            // battle goes back to the map instead.
            _nextLevelId = null;
            SceneLoader loader = SceneLoader.Current;
            bool hasNext = false;
            if (outcome == RunOutcome.Won && !MapBattle.Active && loader != null
                && LevelCatalogue.TryNext(loader.OpenLevelId, out LevelInfo next))
            {
                hasNext = true;
                _nextLevelId = next.Id;
            }

            // First run: Boot Camp's last lesson (B4) won from the Map Room with no kingdom chosen yet. The kingdom
            // comes before the next level, so the button goes home, where the nest opens the throne.
            _nextIsKingdomChoice = false;
            if (outcome == RunOutcome.Won && !MapBattle.Active && loader != null
                && loader.OpenLevelId == FirstRun.KingdomLevelId && !ColonyGrowth.HasChosen)
            {
                hasNext = true;
                _nextIsKingdomChoice = true;
                _nextLevelId = null;
            }

            // World Map: after a won fight with another fight waiting on the same hex, the same button
            // goes straight on to it ("Next fight", or "To the siege" after the sixth).
            _nextIsMapFight = false;
            // With no kingdom leading and Boot Camp behind, the next fight would sell no kingdom's towers:
            // the button goes home to the throne instead.
            if (outcome == RunOutcome.Won && CampaignSession.NextFightAvailable)
            {
                hasNext = true;
                if (CampaignSession.NextFightNeedsKingdom)
                {
                    _nextIsKingdomChoice = true;
                    _nextLevelId = null;
                }
                else
                {
                    _nextIsMapFight = true;
                }
            }

            if (_next != null)
            {
                if (_nextLabel == null)
                {
                    _nextLabel = _next.GetComponentInChildren<TMP_Text>(true);
                    _nextLevelLabel = _nextLabel != null ? _nextLabel.text : null;
                }

                if (_nextLabel != null)
                {
                    _nextLabel.text = _nextIsMapFight
                        ? CampaignSession.NextFightIsSiege ? CampaignStrings.ToSiege : CampaignStrings.NextFight
                        : _nextIsKingdomChoice ? UiStrings.ChooseKingdom : _nextLevelLabel;
                }

                _next.gameObject.SetActive(hasNext);
            }

            bool backToMapShown = _backToMap != null && _backToMap.gameObject.activeSelf;
            Primary lead = PrimaryFor(hasNext && _next != null, backToMapShown);
            Button primary = lead == Primary.Next ? _next : lead == Primary.BackToMap ? _backToMap : _restart;
            Lead(primary);
            HideHud(true);
            HoverTipBox tips = HoverTipBox.Current;
            if (tips != null)
            {
                tips.HideAll();
            }

            // Take the keyboard focus from whatever HUD button had it, so Enter means the primary button, not Sell.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(primary.gameObject);
            }
        }

        // After a Boot Camp win: which teaser tower opened, and "one more tower for your kingdom". The line is a
        // copy of the amber breakdown's label (same kit font and colour), set under it.
        private void ShowUnlocks(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                if (_unlocks != null)
                {
                    _unlocks.gameObject.SetActive(false);
                }

                return;
            }

            if (_unlocks == null)
            {
                TMP_Text source = _amberBreakdown != null ? _amberBreakdown : _amber;
                if (source == null)
                {
                    return;
                }

                _unlocks = Instantiate(source, source.transform.parent);
                _unlocks.name = "Unlocks";
                _unlocks.raycastTarget = false;
                RectTransform rect = _unlocks.rectTransform;
                rect.anchoredPosition = UnlocksPosition;
                rect.sizeDelta = new Vector2(1240f, 40f);
            }

            _unlocks.text = line;
            _unlocks.gameObject.SetActive(true);
        }

        private static readonly Vector2 UnlocksPosition = new Vector2(0f, -167f);
        private TMP_Text _unlocks;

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

        private void NextLevel()
        {
            if (_nextIsKingdomChoice)
            {
                Home();
                return;
            }

            if (_nextIsMapFight)
            {
                CampaignSession.LaunchNext();
                return;
            }

            if (_nextLevelId != null && SceneLoader.Current != null)
            {
                SceneLoader.Current.LoadLevel(_nextLevelId);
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

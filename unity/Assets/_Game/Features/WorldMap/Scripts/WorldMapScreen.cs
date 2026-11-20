using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// The World Map screen: loads the campaign, drives the hex board and side panel, and starts battles.
    /// Statuses are computed once per state change and cached; hover and click read the cache.
    /// </summary>
    public class WorldMapScreen : MonoBehaviour
    {
        public enum Mode { ChoosingStart, TutorialPending, Campaign, Complete }

        [SerializeField] MapLayout _layout;
        [SerializeField] HexMapView _view;
        [SerializeField] MapSidePanel _panel;

        [Header("Complete teaser")]
        [SerializeField] GameObject _completePanel;
        [SerializeField] TMP_Text _completeTitle;
        [SerializeField] TMP_Text _completeBody;
        [SerializeField] Button _startOverButton;
        [SerializeField] Button _keepViewingButton;

        [Header("Always-on buttons")]
        [SerializeField] Button _homeButton;
        [SerializeField] Button _newCampaignButton;
        [SerializeField] GameObject _confirmPanel;
        [SerializeField] TMP_Text _confirmText;
        [SerializeField] Button _confirmYesButton;
        [SerializeField] Button _confirmNoButton;

        CampaignState _state;
        readonly Dictionary<HexCoord, HexStatus> _status = new Dictionary<HexCoord, HexStatus>();
        Mode _mode;
        bool _teaserDismissed;
        HexTile _hovered;
        HexTile _selected;

        public Mode CurrentMode => _mode;

        // ---- Pure decisions (unit-tested) ----

        /// <summary>
        /// The panel's action for a hex. <paramref name="borderBoss"/> is the region whose boss the
        /// border-closed note names (see <see cref="MapRules.BossThatOpens"/>); other statuses ignore it.
        /// </summary>
        public static (string label, bool enabled, string note) ActionFor(
            HexStatus status, HexKind kind, bool choosingStart, bool tutorialPending, RegionData borderBoss)
        {
            if (choosingStart)
                return (WorldMapStrings.StartHere, kind == HexKind.Start, "");

            // While the tutorial is pending the chosen start carries Attackable (it is the one thing to play); the rest are Unreachable.
            if (tutorialPending)
                return status == HexStatus.Attackable && kind == HexKind.Start
                    ? (WorldMapStrings.PlayTutorial, true, "")
                    : (WorldMapStrings.Locked, false, "");

            if (status == HexStatus.Owned)
                return (WorldMapStrings.Owned, false, "");

            if (kind == HexKind.Moon || status == HexStatus.Locked || status == HexStatus.Unreachable)
                return (WorldMapStrings.Locked, false, "");

            if (status == HexStatus.BorderClosed)
            {
                string boss = borderBoss != null ? borderBoss.BossName : "";
                return (WorldMapStrings.Attack, false, string.Format(WorldMapStrings.BorderClosedFormat, boss));
            }

            return (WorldMapStrings.Attack, status == HexStatus.Attackable, "");
        }

        /// <summary>A save made for another layout (an older or different map) is dropped: a fresh campaign starts.</summary>
        public static CampaignState Reconcile(CampaignState loaded, string layoutId)
        {
            if (loaded == null) return new CampaignState();
            if (!string.IsNullOrEmpty(loaded.LayoutId) && loaded.LayoutId != layoutId) return new CampaignState();
            return loaded;
        }

        public static Mode ModeFor(CampaignState s, bool completeAndNotDismissed)
        {
            if (!s.HasStart) return Mode.ChoosingStart;
            if (!s.TutorialWon) return Mode.TutorialPending;
            return completeAndNotDismissed ? Mode.Complete : Mode.Campaign;
        }

        /// <summary>Which hexes hover and click may inspect: only starts while choosing, any hex otherwise.</summary>
        public static bool CanSelect(Mode mode, HexKind kind)
        {
            if (mode == Mode.ChoosingStart) return kind == HexKind.Start;
            return true;
        }

        public static bool CanAttack(bool loaderBusy, HexStatus status) =>
            !loaderBusy && status == HexStatus.Attackable;

        // ---- Lifecycle ----

        void Start()
        {
            Wire(_startOverButton, ResetCampaign);
            Wire(_keepViewingButton, KeepViewing);
            Wire(_homeButton, GoHome);
            Wire(_newCampaignButton, AskNewCampaign);
            Wire(_confirmYesButton, ResetCampaign);
            Wire(_confirmNoButton, () => SetActive(_confirmPanel, false));
            if (_panel != null)
            {
                _panel.ActionPressed += OnActionPressed;
                _panel.SecondaryPressed += OnSecondaryPressed;
            }

            if (_completeTitle != null) _completeTitle.text = WorldMapStrings.CompleteTitle;
            if (_completeBody != null) _completeBody.text = WorldMapStrings.CompleteBody;
            if (_confirmText != null) _confirmText.text = WorldMapStrings.ConfirmNewCampaign;
            SetActive(_confirmPanel, false);

            if (_view != null) _view.Build(_layout);
            if (_view != null)
            {
                foreach (HexTile t in _view.Tiles)
                {
                    t.Clicked += OnTileClicked;
                    t.Hovered += OnTileHovered;
                    t.Unhovered += OnTileUnhovered;
                }
            }

            _state = Reconcile(CampaignSave.Load(CampaignSave.DefaultPath), _layout != null ? _layout.LayoutId : null);
            RefreshAll();
        }

        void OnDestroy()
        {
            if (_panel != null)
            {
                _panel.ActionPressed -= OnActionPressed;
                _panel.SecondaryPressed -= OnSecondaryPressed;
            }
        }

        static void Wire(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b != null) b.onClick.AddListener(a);
        }

        static void SetActive(GameObject go, bool on)
        {
            if (go != null) go.SetActive(on);
        }

        // ---- State refresh ----

        void RefreshAll()
        {
            _hovered = null;
            _selected = null;
            _status.Clear();
            if (_layout != null)
                foreach (HexEntry e in _layout.Hexes)
                    _status[e.Coord] = _state.TutorialWon
                        ? MapRules.StatusOf(_layout, _state, e.Coord) : HexStatus.Unreachable;

            _mode = ModeFor(_state, _state.TutorialWon && !_teaserDismissed && MapRules.IsComplete(_layout, _state));
            if (_mode == Mode.TutorialPending) _status[_state.Start] = HexStatus.Attackable;

            SetActive(_completePanel, _mode == Mode.Complete);
            ApplyVisuals();
            if (_panel != null)
            {
                _panel.ShowSecondary(WorldMapStrings.ChangeStart, _mode == Mode.TutorialPending);
                _panel.ShowColony(HexBuffs.ColonyLine(HexBuffs.Sum(_layout, _state)));
            }
            if (_mode == Mode.TutorialPending) _selected = TileAt(_state.Start);
            ShowPanelFor(_selected);
        }

        void ApplyVisuals()
        {
            if (_view == null) return;
            RegionData hoverRegion = _mode == Mode.ChoosingStart && _hovered != null ? _hovered.Entry.Region : null;
            foreach (HexTile t in _view.Tiles)
            {
                HexEntry e = t.Entry;
                if (e == null) e = EntryAt(t);
                bool highlight = hoverRegion != null && e.Region == hoverRegion;
                bool dim = hoverRegion != null && !highlight;
                if (_mode == Mode.TutorialPending && e.Coord == _state.Start) highlight = true;
                _status.TryGetValue(e.Coord, out HexStatus status);
                t.Show(e, status, highlight, dim);
            }
        }

        HexTile TileAt(HexCoord c)
        {
            if (_view == null) return null;
            foreach (HexTile t in _view.Tiles)
                if (t.Entry != null && t.Entry.Coord == c) return t;
            return null;
        }

        // While the tutorial is pending any hex can be inspected; ActionFor keeps "Play tutorial" for the chosen start only.
        bool Selectable(HexTile t) => CanSelect(_mode, t.Entry.Kind);

        // Tiles are built in layout order, so a tile's index matches its layout entry until Show first runs.
        HexEntry EntryAt(HexTile t)
        {
            int i = 0;
            foreach (HexTile other in _view.Tiles)
            {
                if (other == t) break;
                i++;
            }
            return _layout.Hexes[i];
        }

        // ---- Input ----

        void OnTileHovered(HexTile t)
        {
            if (!Selectable(t)) return;
            _hovered = t;
            if (_mode == Mode.ChoosingStart) ApplyVisuals();
            ShowPanelFor(t);
        }

        void OnTileUnhovered(HexTile t)
        {
            if (_hovered != t) return;
            _hovered = null;
            if (_mode == Mode.ChoosingStart) ApplyVisuals();
            ShowPanelFor(_selected);
        }

        void OnTileClicked(HexTile t)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (!Selectable(t)) return;
            _selected = t;
            ShowPanelFor(t);
        }

        void ShowPanelFor(HexTile t)
        {
            if (_panel == null) return;
            if (t == null)
            {
                if (_mode == Mode.ChoosingStart) _panel.ShowHint(WorldMapStrings.ChooseStartHint);
                else if (_mode == Mode.TutorialPending) _panel.ShowHint("");
                else if (_mode == Mode.Campaign) _panel.ShowHint(WorldMapStrings.PickNeighbourHint);
                else _panel.ShowHint("");
                return;
            }

            HexEntry e = t.Entry;
            _status.TryGetValue(e.Coord, out HexStatus status);
            RegionData borderBoss = status == HexStatus.BorderClosed ? MapRules.BossThatOpens(_layout, _state, e.Coord) : e.Region;
            var action = ActionFor(status, e.Kind, _mode == Mode.ChoosingStart, _mode == Mode.TutorialPending, borderBoss);
            _panel.ShowRegion(e.Region, e.Kind, DistanceToMoon(e.Coord), action.label, action.enabled, action.note, BuffLine(e, status));
        }

        static string BuffLine(HexEntry e, HexStatus status)
        {
            if (e.Buff == null) return "";
            return string.Format(status == HexStatus.Owned ? WorldMapStrings.OwnedFormat : WorldMapStrings.GivesFormat, e.Buff.DisplayText);
        }

        int DistanceToMoon(HexCoord c)
        {
            foreach (HexEntry e in _layout.Hexes)
                if (e.Kind == HexKind.Moon) return HexGrid.Distance(c, e.Coord);
            return -1;
        }

        // ---- Actions ----

        void OnActionPressed()
        {
            if (_selected == null) return;
            HexEntry e = _selected.Entry;

            if (_mode == Mode.ChoosingStart)
            {
                if (e.Kind != HexKind.Start) return;
                _state.ChooseStart(e.Coord);
                _state.LayoutId = _layout.LayoutId;
                TryWriteSave(() => CampaignSave.Save(_state, CampaignSave.DefaultPath), "save");
                RefreshAll();
                LaunchTutorial();
                return;
            }

            if (_mode == Mode.TutorialPending)
            {
                if (e.Coord == _state.Start) LaunchTutorial();
                return;
            }

            if (_mode != Mode.Campaign) return;
            SceneLoader loader = SceneLoader.Current;
            _status.TryGetValue(e.Coord, out HexStatus status);
            if (loader == null || e.Region == null || !CanAttack(loader.Busy, status)) return;

            MapBattle.Begin(e.Coord, e.Region, e.Kind == HexKind.Boss, MapRules.StepOf(_state, e.Coord), HexBuffs.Sum(_layout, _state));
            loader.LoadLevel(e.Region.LevelId);
        }

        void LaunchTutorial()
        {
            SceneLoader loader = SceneLoader.Current;
            if (loader == null || loader.Busy) return;
            MapBattle.BeginTutorial(_state.Start);
            loader.LoadLevel(WorldMapStrings.TutorialLevelId);
        }

        void OnSecondaryPressed()
        {
            if (_mode != Mode.TutorialPending) return;
            _state.ClearStart();
            TryWriteSave(() => CampaignSave.Save(_state, CampaignSave.DefaultPath), "save");
            RefreshAll();
        }

        void ResetCampaign()
        {
            TryWriteSave(() => CampaignSave.Delete(CampaignSave.DefaultPath), "delete");
            _state = new CampaignState();
            _teaserDismissed = false;
            SetActive(_confirmPanel, false);
            RefreshAll();
        }

        // A disk error must not escape a button handler and leave the screen half-updated: log it and carry on.
        static void TryWriteSave(Action write, string verb)
        {
            try
            {
                write();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"Could not {verb} the campaign at '{CampaignSave.DefaultPath}': {e.Message}");
            }
        }

        void KeepViewing()
        {
            _teaserDismissed = true;
            RefreshAll();
        }

        void AskNewCampaign() => SetActive(_confirmPanel, true);

        void GoHome()
        {
            MapBattle.OnLeave();
            if (SceneLoader.Current != null) SceneLoader.Current.GoHome();
        }
    }
}

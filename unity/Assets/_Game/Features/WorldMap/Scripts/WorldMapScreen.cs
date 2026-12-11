using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// The World Map screen: loads the campaign, drives the hex board and side panel, and starts fights
    /// through <see cref="CampaignSession"/>. Statuses are computed once per state change and cached;
    /// hover and click read the cache. One screen, nothing scrolls.
    /// </summary>
    public class WorldMapScreen : MonoBehaviour
    {
        /// <summary><c>TutorialPending</c>: a start is chosen and its six fights (Boot Camp first) are not all won yet.</summary>
        public enum Mode { ChoosingStart, TutorialPending, Campaign, Complete }

        [SerializeField] MapLayout _layout;
        [Tooltip("Every kingdom's data, to name the leading kingdom's tower a hex opens level 3 for.")]
        [SerializeField] KingdomRoster _roster;
        [SerializeField] HexMapView _view;
        [SerializeField] MapSidePanel _panel;
        [SerializeField] MapTopBar _topBar;

        [Tooltip("The colour of a won wedge. Art wiring may set it from the chosen kingdom.")]
        [SerializeField] Color _wonColour = new Color32(0x3f, 0xae, 0x4a, 0xff);   // green: never the claimed gold

        [Header("Ending panel")]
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
        bool _endingShown;
        HexTile _hovered;
        HexTile _selected;
        string _notice = "";
        HexCoord _noticeHex;
        bool _coach = true;
        string _previewKingdom;
        int _previewAmber = -1;

        public Mode CurrentMode => _mode;

        /// <summary>The campaign as the screen holds it. For tests.</summary>
        public CampaignState State => _state;

        public MapLayout Layout => _layout;

        public MapSidePanel Panel => _panel;

        public MapTopBar TopBar => _topBar;

        public HexMapView View => _view;

        /// <summary>The selected hex, or null.</summary>
        public HexEntry Selected => _selected != null ? _selected.Entry : null;

        public bool EndingShown => _completePanel != null && _completePanel.activeSelf;

        // ---- Pure decisions (unit-tested) ----

        /// <summary>
        /// The panel's action for a hex. <paramref name="fight"/> is the hex's next fight
        /// (<see cref="MapRules.FightOf"/>: 1 to 6, 7 for the siege, 0 for none). <paramref name="borderBoss"/>
        /// is the region whose boss the border-closed note names (see <see cref="MapRules.BossThatOpens"/>).
        /// The Moon's note says how many threads still hold her.
        /// </summary>
        public static (string label, bool enabled, string note) ActionFor(
            HexStatus status, HexKind kind, bool choosingStart, int fight, RegionData borderBoss,
            int threadsLeft = 0, int threadsToCut = 0)
        {
            if (choosingStart)
                return (WorldMapStrings.StartHere, kind == HexKind.Start, kind == HexKind.Start ? CampaignStrings.ChooseStartNote : "");

            if (status == HexStatus.Owned)
                return (CampaignStrings.Claimed, false, "");

            if (MapRules.CanFight(status) && fight > 0)
                return (fight >= FightTuning.SiegeFight ? CampaignStrings.Siege : CampaignStrings.Fight, true, "");

            if (kind == HexKind.Moon)
            {
                string held = threadsToCut > 0
                    ? CampaignStrings.MoonHeld(threadsLeft, threadsToCut)
                    : CampaignStrings.MoonNeedsLand;
                return (WorldMapStrings.Locked, false, held);
            }

            if (status == HexStatus.BorderClosed)
            {
                string boss = borderBoss != null ? borderBoss.BossName : "";
                // A closed border is locked, not a fight: the button said "Fight" while it could not be pressed (CUT3, 12-09).
                return (WorldMapStrings.Locked, false, string.Format(WorldMapStrings.BorderClosedFormat, boss));
            }

            return (WorldMapStrings.Locked, false, CampaignStrings.NotReachable);
        }

        /// <summary>
        /// What a kingdom tile gives, for the side panel: a cut moon thread. A kingdom tile is a rival hill;
        /// it frees no kingdom (owner, 2026-12-09: every playable kingdom is open from the end of Boot Camp).
        /// </summary>
        public static string KingdomRewardLine(string kingdomName, bool owned)
        {
            return string.Format(owned ? CampaignStrings.RewardThreadCutFormat : CampaignStrings.RewardThreadFormat, kingdomName);
        }

        /// <summary>
        /// A save made for another layout (an older or different map) is dropped: a fresh campaign starts.
        /// A started campaign with no layout id was made before ids, on the first board: dropped too.
        /// </summary>
        public static CampaignState Reconcile(CampaignState loaded, string layoutId)
        {
            if (loaded == null) return Fresh();
            if (!string.IsNullOrEmpty(loaded.LayoutId) && loaded.LayoutId != layoutId) return Fresh();
            if (string.IsNullOrEmpty(loaded.LayoutId) && loaded.HasStart && !string.IsNullOrEmpty(layoutId)) return Fresh();
            loaded.Upgrade();
            return loaded;
        }

        static CampaignState Fresh()
        {
            var state = new CampaignState();
            state.Upgrade();
            return state;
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
            !loaderBusy && MapRules.CanFight(status);

        /// <summary>The rows of the side panel's fight list for a hex: six wedges, and the siege where there is one.</summary>
        public static List<FightRow> RowsFor(MapLayout layout, CampaignState state, HexEntry entry, HexStatus status)
        {
            var rows = new List<FightRow>();
            bool home = entry.Kind == HexKind.Start && (!state.HasStart || entry.Coord == state.Start);
            int wins = state.WinsOn(entry.Coord);
            bool owned = status == HexStatus.Owned;
            int next = MapRules.CanFight(status) ? MapRules.FightOf(layout, state, entry.Coord) : 0;
            bool tried = state.TriedOn(entry.Coord);
            int count = FightTuning.WedgesPerHex + (MapLayout.HasSiege(entry) ? 1 : 0);

            for (int fight = 1; fight <= count; fight++)
            {
                var row = new FightRow();
                if (owned || fight <= wins) row.State = FightRowState.Won;
                else if (fight == next) row.State = tried ? FightRowState.Tried : FightRowState.Next;
                else row.State = FightRowState.Locked;

                string bootCamp = home ? CampaignRules.BootCampLevelFor(fight) : null;
                if (bootCamp != null)
                {
                    row.Title = string.Format(CampaignStrings.RowTitleFormat, fight, CampaignStrings.BootCampNames[fight - 1]);
                    row.Detail = CampaignStrings.BootCampDetail;
                }
                else if (fight >= FightTuning.SiegeFight)
                {
                    row.Title = string.Format(CampaignStrings.RowTitleFormat, fight, CampaignStrings.SiegeTypeName);
                    row.Detail = entry.Kind == HexKind.Moon
                        ? CampaignStrings.MoonSiegeDetail
                        : string.Format(CampaignStrings.SiegeDetailFormat, KingdomCatalogue.NameOf(entry.KingdomId));
                }
                else
                {
                    FightPlan plan = CampaignSession.PlanFor(layout, state, entry, fight);
                    row.Title = string.Format(CampaignStrings.RowTitleFormat, fight, plan != null ? plan.TypeName : "");
                    row.Detail = plan != null ? DetailFor(plan) : "";
                    if (plan != null) FillPictures(ref row, layout, plan);
                }

                rows.Add(row);
            }

            return rows;
        }

        /// <summary>"Basic, Mantis Spawn, Stag Beetle (boss)  |  Wind Gust + Bird".</summary>
        public static string DetailFor(FightPlan plan)
        {
            var names = new List<string>();
            foreach (string name in plan.EnemyNames)
            {
                string suffix = plan.ChampionIsBoss ? CampaignStrings.BossSuffixFormat : CampaignStrings.ChampionSuffixFormat;
                names.Add(name == plan.ChampionName ? string.Format(suffix, name) : name);
            }

            string enemies = string.Join(", ", names);
            if (plan.Hazards.Count == 0) return string.Format(CampaignStrings.RowDetailFormat, enemies);

            var hazards = new List<string>();
            foreach (PlannedHazard hazard in plan.Hazards)
            {
                hazards.Add(string.IsNullOrEmpty(hazard.DisplayName) ? hazard.Hazard : hazard.DisplayName);
            }

            return string.Format(CampaignStrings.RowDetailHazardFormat, enemies, string.Join(CampaignStrings.HazardJoin, hazards));
        }

        // The row's enemies and hazards as pictures. All or nothing: one missing picture and the row keeps its words.
        static void FillPictures(ref FightRow row, MapLayout layout, FightPlan plan)
        {
            var enemies = new List<RowIcon>();
            var seen = new HashSet<string>();
            foreach (PlannedWave wave in plan.Waves)
            {
                foreach (PlannedGroup group in wave.Groups)
                {
                    if (group.IsChampion || !seen.Add(group.Enemy)) continue;
                    Sprite icon = layout.IconFor(group.Enemy);
                    if (icon == null) return;
                    enemies.Add(new RowIcon { Sprite = icon });
                }
            }

            if (!string.IsNullOrEmpty(plan.Champion))
            {
                Sprite icon = layout.IconFor(plan.Champion);
                if (icon == null) return;
                enemies.Add(new RowIcon { Sprite = icon, Champion = true });
            }

            var hazards = new List<RowIcon>();
            foreach (PlannedHazard hazard in plan.Hazards)
            {
                Sprite icon = layout.IconFor(hazard.Hazard);
                if (icon == null) return;
                hazards.Add(new RowIcon { Sprite = icon });
            }

            if (enemies.Count == 0) return;
            row.Enemies = enemies;
            row.Hazards = hazards;
        }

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
                KeepArrowsForTheBoard(_panel.ActionButton);
                _panel.ActionPressed += OnActionPressed;
                _panel.SecondaryPressed += OnSecondaryPressed;
            }

            if (_completeTitle != null) _completeTitle.text = CampaignStrings.EndingTitle;
            if (_completeBody != null) _completeBody.text = CampaignStrings.EndingBody;
            if (_confirmText != null) _confirmText.text = WorldMapStrings.ConfirmNewCampaign;
            SetActive(_confirmPanel, false);

            CampaignSession.Layout = _layout;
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

            _state = Reconcile(CampaignSave.LoadCurrent(), _layout != null ? _layout.LayoutId : null);
            Repair();
            CampaignResume.MarkMap();   // a restart comes back here while the campaign goes on

            // Back from a fight: its hex stays selected, with what the win changed in the note line.
            int opened = MapBattleResult.LastUnlockSlot;
            _notice = CampaignStrings.NoticeWithLevel3(MapBattleResult.LastNotice, opened, RosterTowerName(opened));
            _noticeHex = MapBattleResult.LastTarget;
            bool ending = MapBattleResult.LastResult.Ending;
            bool cameBack = MapBattleResult.HasLast;
            MapBattleResult.ClearNotice();

            RefreshAll();
            if (cameBack && _mode != Mode.ChoosingStart)
            {
                Select(_noticeHex);
            }

            if (ending) ShowEnding();
            CoachOnOpen();
        }

        /// <summary>
        /// Shows <paramref name="state"/> on the board without reading or writing the save and without
        /// lessons: for offscreen renders and tests. <paramref name="select"/> is selected as a click would.
        /// </summary>
        public void Preview(CampaignState state, HexCoord? select = null, string notice = "", string kingdomId = null, int amber = 0)
        {
            _coach = false;
            _previewKingdom = kingdomId ?? "";
            _previewAmber = amber;
            _state = state ?? Fresh();
            _state.Upgrade();
            CampaignSession.Layout = _layout;
            if (_view != null && _view.Tiles.Count == 0) _view.Build(_layout);
            _notice = notice ?? "";
            _noticeHex = select ?? default;
            RefreshAll();
            if (select.HasValue) Select(select.Value);
        }

        // Old saves and wins made outside the map: cut the thread of every kingdom tile already owned, and
        // count Boot Camp levels already won as the start hex's first fights.
        void Repair()
        {
            if (_layout == null) return;
            bool changed = CampaignRules.CutOwnedThreads(_layout, _state).Count > 0;
            changed |= SyncBootCamp();
            if (changed) WriteSave(CampaignSave.SaveCurrent(_state), "save");
        }

        bool SyncBootCamp()
        {
            return CampaignRules.SyncBootCamp(_state, id =>
            {
                LevelRecord record = SaveStore.Data.FindLevel(id);
                return record != null && record.completed;
            });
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
                    _status[e.Coord] = _state.HasStart
                        ? MapRules.StatusOf(_layout, _state, e.Coord) : HexStatus.Unreachable;

            _mode = ModeFor(_state, false);
            if (_mode == Mode.TutorialPending) _selected = TileAt(_state.Start);

            ApplyVisuals();
            if (_panel != null)
            {
                BuffTotals totals = HexBuffs.Sum(_layout, _state);
                _panel.ShowColony(HexBuffs.ColonyChips(_layout, totals), WorldMapStrings.ColonyEmpty);
                _panel.ShowSecondary(WorldMapStrings.ChangeStart, _mode == Mode.TutorialPending && CampaignRules.CanChangeStart(_state));
            }

            ShowTopBar();
            ShowPanelFor(_selected);
        }

        void ShowTopBar()
        {
            if (_topBar == null) return;
            string threads = ThreadsLine();
            bool preview = _previewKingdom != null;
            string kingdom = preview ? _previewKingdom : ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : "";
            int amber = preview ? _previewAmber : SaveStore.Data.amber;
            _topBar.Show(amber, threads, kingdom);
        }

        void ApplyVisuals()
        {
            if (_view == null) return;
            RegionData hoverRegion = _mode == Mode.ChoosingStart && _hovered != null ? _hovered.Entry.Region : null;
            foreach (HexTile t in _view.Tiles)
            {
                HexEntry e = t.Entry;
                _status.TryGetValue(e.Coord, out HexStatus status);
                bool highlight = hoverRegion != null && e.Region == hoverRegion;
                int wins = _state.WinsOn(e.Coord);
                int fight = MapRules.CanFight(status) ? MapRules.FightOf(_layout, _state, e.Coord) : 0;
                t.Show(e, new HexLook
                {
                    Status = status,
                    Wins = wins,
                    NextWedge = fight >= 1 && fight <= FightTuning.WedgesPerHex ? fight : 0,
                    Tried = _state.TriedOn(e.Coord),
                    SiegePending = fight == FightTuning.SiegeFight,
                    Tied = e.IsKingdomTile && !_state.SeveredLinks.Contains(e.KingdomId),
                    Highlighted = highlight,
                    Dimmed = hoverRegion != null && !highlight,
                    Unshaded = _mode == Mode.ChoosingStart,
                    // While choosing, every start hex wears the white ring: the "glowing hex" the panel names.
                    Selected = t == _selected || (_mode == Mode.ChoosingStart && e.Kind == HexKind.Start),
                    WonColour = _wonColour,
                });
            }

            ShowThreads();
        }

        // One whole thread at a time: the hovered or selected kingdom tile's. The Moon hex shows every
        // thread that still holds her. Cut threads are always faint stubs.
        void ShowThreads()
        {
            if (_view == null) return;
            HexEntry picked = _hovered != null ? _hovered.Entry : _selected != null ? _selected.Entry : null;
            _view.ShowThreads(id => _state.SeveredLinks.Contains(id),
                picked != null && picked.IsKingdomTile ? picked.KingdomId : null,
                picked != null && picked.Kind == HexKind.Moon);
        }

        HexTile TileAt(HexCoord c) => _view != null ? _view.TileAt(c) : null;

        bool Selectable(HexTile t) => CanSelect(_mode, t.Entry.Kind);

        /// <summary>The cached status of a hex. For tests.</summary>
        public HexStatus StatusAt(HexCoord c)
        {
            _status.TryGetValue(c, out HexStatus status);
            return status;
        }

        // ---- Input ----

        void OnTileHovered(HexTile t)
        {
            if (!Selectable(t)) return;
            _hovered = t;
            if (_mode == Mode.ChoosingStart) ApplyVisuals();
            else ShowThreads();
            ShowPanelFor(t);
        }

        void OnTileUnhovered(HexTile t)
        {
            if (_hovered != t) return;
            _hovered = null;
            if (_mode == Mode.ChoosingStart) ApplyVisuals();
            else ShowThreads();
            ShowPanelFor(_selected);
        }

        void OnTileClicked(HexTile t)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            SelectTile(t);
        }

        /// <summary>Selects a hex as a click on it does. False when it cannot be selected right now.</summary>
        public bool Select(HexCoord c)
        {
            HexTile t = TileAt(c);
            return t != null && SelectTile(t);
        }

        bool SelectTile(HexTile t)
        {
            if (!Selectable(t)) return false;
            _selected = t;
            ApplyVisuals();
            ShowPanelFor(t);
            CoachOnSelect(t.Entry);
            FocusAction();
            return true;
        }

        // ---- Keys and pad (AX 4): Navigate moves between tiles, Submit opens the selected one, Cancel backs out ----
        // Read through the UI actions the EventSystem's input module already runs (UI.unity: Unity's default UI
        // actions, so arrows/WASD, Enter, Esc and a gamepad's stick, A and B), not from a device (UNITY_RULES 5).

        void Update()
        {
            if (SceneLoader.Current != null && SceneLoader.Current.Busy) return;
            var ui = EventSystem.current != null
                ? EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>()
                : null;
            if (ui == null) return;

            if (PressedNow(ui.cancel))
            {
                BackOut();
                return;
            }

            // The ending and the confirm box own the keys while they show (their buttons take Submit).
            if (IsShown(_completePanel) || IsShown(_confirmPanel)) return;

            if (PressedNow(ui.move))
            {
                Vector2Int step = NavigateStep(ui.move.action.ReadValue<Vector2>());
                if (step != Vector2Int.zero) MoveSelection(step.x, step.y);
            }
            else if (PressedNow(ui.submit) && EventSystem.current.currentSelectedGameObject == null
                     && _selected != null && _panel != null && _panel.ActionEnabled)
            {
                // Nothing has the focus (a click elsewhere took it): Submit still means Fight.
                PressAction();
            }
        }

        static bool PressedNow(InputActionReference action) =>
            action != null && action.action != null && action.action.WasPressedThisFrame();

        /// <summary>
        /// The board step for a Navigate value: its stronger axis, one tile. Up on the stick or the keys is
        /// a row up the board (dy -1); zero when the value is too small to count.
        /// </summary>
        public static Vector2Int NavigateStep(Vector2 value)
        {
            if (value.sqrMagnitude < 0.25f) return Vector2Int.zero;
            if (Mathf.Abs(value.x) >= Mathf.Abs(value.y)) return new Vector2Int(value.x > 0f ? 1 : -1, 0);
            return new Vector2Int(0, value.y > 0f ? -1 : 1);
        }

        /// <summary>Esc: shuts the confirm box or the ending first; otherwise goes home.</summary>
        public void BackOut()
        {
            if (IsShown(_confirmPanel)) SetActive(_confirmPanel, false);
            else if (IsShown(_completePanel)) KeepViewing();
            else GoHome();
        }

        /// <summary>
        /// Moves the selection one tile left, right, up or down (up and down keep the column, as the
        /// board draws it), skipping tiles that cannot be picked now, so while choosing a start the
        /// arrows jump between start hexes. Starts from the start hex when nothing is selected.
        /// </summary>
        public bool MoveSelection(int dx, int dy)
        {
            if (_view == null) return false;
            HexCoord from;
            if (_selected != null && _selected.Entry != null) from = _selected.Entry.Coord;
            else if (_state != null && _state.HasStart) from = _state.Start;
            else
            {
                foreach (HexTile t in _view.Tiles)
                    if (t != null && Selectable(t)) return SelectTile(t);
                return false;
            }

            HexCoord c = from;
            for (int i = 0; i < 16; i++)
            {
                c = Step(c, dx, dy);
                HexTile t = TileAt(c);
                if (t != null && Selectable(t)) return SelectTile(t);
            }

            return false;
        }

        // One step on the odd-r board: up and down pick the neighbour in the same drawn column.
        static HexCoord Step(HexCoord c, int dx, int dy)
        {
            if (dy == 0) return new HexCoord(c.Q + dx, c.R);
            bool oddRow = (c.R & 1) != 0;
            if (dy < 0) return oddRow ? new HexCoord(c.Q, c.R - 1) : new HexCoord(c.Q + 1, c.R - 1);
            return oddRow ? new HexCoord(c.Q - 1, c.R + 1) : new HexCoord(c.Q, c.R + 1);
        }

        void FocusAction()
        {
            if (EventSystem.current == null || _panel == null || _panel.ActionButton == null) return;
            bool ready = _panel.ActionEnabled && _panel.ActionButton.gameObject.activeInHierarchy;
            EventSystem.current.SetSelectedGameObject(ready ? _panel.ActionButton.gameObject : null);
        }

        static void KeepArrowsForTheBoard(Button button)
        {
            if (button == null) return;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
        }

        static bool IsShown(GameObject go) => go != null && go.activeInHierarchy;

        // "Threads cut 2 / 6": out of the threads the Moon needs while she is still out of reach, then out of
        // every kingdom's thread (the old "2 / 19" hid the goal).
        string ThreadsLine()
        {
            int needed = _layout != null && _layout.Tuning != null ? _layout.Tuning.ThreadsToReachMoon : 0;
            int all = _layout != null ? _layout.KingdomTileCount : 0;
            int goal = needed > 0 && _state.ThreadsCut < needed ? needed : all;
            return string.Format(CampaignStrings.ThreadsFormat, _state.ThreadsCut, goal);
        }

        void ShowPanelFor(HexTile t)
        {
            if (_panel == null) return;
            string threads = ThreadsLine();
            if (t == null)
            {
                if (_mode == Mode.ChoosingStart) _panel.ShowHint(WorldMapStrings.ChooseStartHint, "", WorldMapStrings.ChooseStartGuide);
                else _panel.ShowHint(WorldMapStrings.PickNeighbourHint, threads);
                return;
            }

            _panel.Show(ViewFor(t.Entry, threads));
        }

        HexPanelView ViewFor(HexEntry e, string threads)
        {
            _status.TryGetValue(e.Coord, out HexStatus status);
            bool choosing = _mode == Mode.ChoosingStart;
            int fight = MapRules.CanFight(status) ? MapRules.FightOf(_layout, _state, e.Coord) : 0;
            RegionData borderBoss = status == HexStatus.BorderClosed ? MapRules.BossThatOpens(_layout, _state, e.Coord) : e.Region;
            int needed = _layout.Tuning != null ? _layout.Tuning.ThreadsToReachMoon : 0;
            var action = ActionFor(status, e.Kind, choosing, fight, borderBoss,
                _layout.KingdomTileCount - _state.ThreadsCut, Mathf.Max(0, needed - _state.ThreadsCut));

            RegionData region = _layout.RegionOf(e);
            var view = new HexPanelView
            {
                Title = TitleFor(e, region),
                RegionLine = RegionLineFor(e, region, choosing),
                Emblem = e.Emblem,
                Reward = CampaignStrings.RewardWithUnlocks(
                    CampaignStrings.RewardWithUnlocks(RewardFor(e, status), CampaignStrings.UnlocksLine(e.Unlocks)), Level3LineFor(e)),
                Rows = RowsFor(_layout, _state, e, status),
                Threads = choosing ? "" : threads,
                ActionLabel = action.label,
                ActionEnabled = action.enabled && (SceneLoader.Current == null || !SceneLoader.Current.Busy),
            };

            // What the last fight changed, on the hex it was fought for; otherwise the rule's own note.
            view.Note = !string.IsNullOrEmpty(action.note) ? action.note
                : !string.IsNullOrEmpty(_notice) && e.Coord == _noticeHex ? _notice
                : status == HexStatus.Contested && fight <= FightTuning.WedgesPerHex
                    ? string.Format(CampaignStrings.ContestedFormat, _state.WinsOn(e.Coord)) : "";
            return view;
        }

        string TitleFor(HexEntry e, RegionData region)
        {
            if (e.Kind == HexKind.Moon) return WorldMapStrings.MoonName;
            if (e.IsKingdomTile) return KingdomCatalogue.NameOf(e.KingdomId);
            if (e.Kind == HexKind.Boss && region != null && !string.IsNullOrEmpty(region.BossName)) return region.BossName;
            if (e.Kind == HexKind.Start && (!_state.HasStart || e.Coord == _state.Start)) return CampaignStrings.RewardStart;
            // A bonus hex is named for its bonus; the line under the title says the region and distance.
            if (e.Buff != null) return CampaignStrings.BuffTitle(e.Buff.Kind);
            if (TowerGateRule.IsGateHex(e)) return CampaignStrings.TowerLandTitle;
            return region != null ? region.DisplayName : "";
        }

        // "Unlocks level 3: Bivouac" for a tower hex, a boss or a rival hill that still opens a level; else empty.
        string Level3LineFor(HexEntry e)
        {
            int slot = TowerGateRule.NextSlot(_layout, _state, e);
            return CampaignStrings.Level3Line(slot, RosterTowerName(slot));
        }

        // The leading kingdom's name for its roster tower in a slot (from 1); empty when no kingdom leads or its roster is shorter.
        string RosterTowerName(int slot)
        {
            string kingdom = _previewKingdom != null ? _previewKingdom : ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : null;
            return RosterTowerName(_roster, kingdom, slot);
        }

        /// <summary>A kingdom's name for its roster tower in a slot (from 1); empty when unknown.</summary>
        public static string RosterTowerName(KingdomRoster roster, string kingdomId, int slot)
        {
            KingdomData lead = roster != null && !string.IsNullOrEmpty(kingdomId) ? roster.Find(kingdomId) : null;
            if (lead == null || slot < 1 || slot > lead.TowerRoster.Count) return "";
            KingdomData.TowerRow row = lead.TowerRoster[slot - 1];
            return !string.IsNullOrEmpty(row.DisplayName) ? row.DisplayName : row.Data != null ? row.Data.towerName : "";
        }

        string RegionLineFor(HexEntry e, RegionData region, bool choosing)
        {
            string name = region != null ? region.DisplayName : "";
            if (choosing || !_state.HasStart) return name;
            return CampaignStrings.RegionLine(name, MapRules.StepOf(_state, e.Coord), e.Kind == HexKind.Moon);
        }

        string RewardFor(HexEntry e, HexStatus status)
        {
            bool owned = status == HexStatus.Owned;
            if (e.Kind == HexKind.Moon) return owned ? CampaignStrings.RewardMoonDone : CampaignStrings.RewardMoon;
            if (e.IsKingdomTile)
            {
                return KingdomRewardLine(KingdomCatalogue.NameOf(e.KingdomId), owned);
            }

            if (e.Buff != null)
            {
                return string.Format(owned ? CampaignStrings.RewardBuffOwnedFormat : CampaignStrings.RewardBuffFormat, e.Buff.DisplayText);
            }

            // A tower hex has no bonus: its prize is the level 3 line under this one.
            if (e.Kind == HexKind.Normal && TowerGateRule.IsGateHex(e)) return owned ? CampaignStrings.RewardLevel3Owned : "";

            return e.Kind == HexKind.Start && (!_state.HasStart || e.Coord == _state.Start)
                ? CampaignStrings.RewardStartLine : CampaignStrings.RewardNone;
        }

        // ---- Lessons ----

        // One coach mark at most per moment; each shows once ever (the lesson store remembers).
        void CoachOnOpen()
        {
            if (!_coach || _mode == Mode.ChoosingStart || _panel == null) return;
            int needed = _layout.Tuning != null ? _layout.Tuning.ThreadsToReachMoon : 0;
            if (_state.ThreadsCut >= needed && needed > 0 && !_state.MoonQueenBeaten && Lessons.Coach("moon-open")) return;
            Lessons.Coach("map", target: _panel.ActionRect);
        }

        void CoachOnSelect(HexEntry e)
        {
            if (!_coach || _mode == Mode.ChoosingStart || e == null) return;
            _status.TryGetValue(e.Coord, out HexStatus status);
            if (status == HexStatus.BorderClosed && Lessons.Coach("map-border")) return;
            if (e.IsKingdomTile && status != HexStatus.Owned && Lessons.Coach("map-thread")) return;
            if (e.Buff != null && e.Buff.Kind == HexBuffKind.StartingHoneydew && status != HexStatus.Owned && Lessons.Coach("map-reward")) return;
            if (_state.HasStart && MapRules.StepOf(_state, e.Coord) >= 3) Lessons.Coach("map-distance");
        }

        // ---- Actions ----

        /// <summary>Presses the side panel's action button for the selected hex, as a click does.</summary>
        public void PressAction() => OnActionPressed();

        void OnActionPressed()
        {
            if (_selected == null) return;
            HexEntry e = _selected.Entry;

            if (_mode == Mode.ChoosingStart)
            {
                if (e.Kind != HexKind.Start) return;
                _state.ChooseStart(e.Coord);
                _state.LayoutId = _layout.LayoutId;
                SyncBootCamp();
                WriteSave(CampaignSave.SaveCurrent(_state), "save");
                RefreshAll();

                // A new player goes straight into Boot Camp's first fight, as before. One who already
                // won it stays on the map with the next fight ready.
                if (MapRules.FightOf(_layout, _state, e.Coord) == 1) CampaignSession.Launch(e.Coord);
                return;
            }

            SceneLoader loader = SceneLoader.Current;
            _status.TryGetValue(e.Coord, out HexStatus status);
            if (loader == null || !CanAttack(loader.Busy, status)) return;
            CampaignSession.Launch(e.Coord);
        }

        void OnSecondaryPressed()
        {
            if (_mode != Mode.TutorialPending || !CampaignRules.CanChangeStart(_state)) return;
            _state.ClearStart();
            WriteSave(CampaignSave.SaveCurrent(_state), "save");
            RefreshAll();
        }

        void ResetCampaign()
        {
            WriteSave(CampaignSave.ClearCurrent(), "clear");
            _state = Fresh();
            _notice = "";
            SetActive(_confirmPanel, false);
            SetActive(_completePanel, false);
            RefreshAll();
        }

        // The save file logs its own disk errors and never throws; this adds which campaign step was lost.
        static void WriteSave(bool written, string verb)
        {
            if (!written)
            {
                Debug.LogError($"Could not {verb} the campaign in the save file.");
            }
        }

        /// <summary>Shows the ending panel (the Moon hex was claimed). The map stays open behind it.</summary>
        public void ShowEnding()
        {
            _endingShown = true;
            _mode = Mode.Complete;
            SetActive(_completePanel, true);
            if (EventSystem.current != null && _keepViewingButton != null)
                EventSystem.current.SetSelectedGameObject(_keepViewingButton.gameObject);
        }

        void KeepViewing()
        {
            SetActive(_completePanel, false);
            if (_endingShown) _mode = ModeFor(_state, false);
        }

        void AskNewCampaign() => SetActive(_confirmPanel, true);

        void GoHome()
        {
            MapBattle.OnLeave();
            if (SceneLoader.Current != null) SceneLoader.Current.GoHome();
        }
    }
}

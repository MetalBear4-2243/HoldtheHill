using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// The HUD of a siege, in the persistent UI scene. When a run is a siege it puts away what a
    /// defence fight shows (the tower shop, the wave tracker, the hazard forecast, the fight badge,
    /// the power-up slot, Burrow All, Next Wave) and shows the siege's own pieces: the muster bar in
    /// the shop's place, the muster queue and the hill, time and brood in the left rail, your ants on
    /// the road and their towers in the right rail (the Colony list's place), the Charge button in Next
    /// Wave's place, and a banner that says the roles are reversed. On any other run
    /// it shows nothing and touches nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public class SiegeHud : LevelRunListener
    {
        [Header("Swapped")]
        [Tooltip("Shown in a defence fight, put away in a siege.")]
        [SerializeField] private GameObject[] _hidden = System.Array.Empty<GameObject>();
        [Tooltip("Shown only in a siege.")]
        [SerializeField] private GameObject[] _shown = System.Array.Empty<GameObject>();

        [Header("Top bar")]
        [Tooltip("The label on the Queen's health bar; reads \"Enemy hill\" in a siege.")]
        [SerializeField] private TMP_Text _hillBarLabel;
        [SerializeField] private TMP_Text _topTag;

        [Header("Muster bar")]
        [SerializeField] private MusterCardUI[] _cards = System.Array.Empty<MusterCardUI>();

        [Header("Left rail")]
        [SerializeField] private TMP_Text _timeText;
        [SerializeField] private TMP_Text _broodText;
        [SerializeField] private TMP_Text _hillText;
        [SerializeField] private TMP_Text _queueTitle;
        [SerializeField] private Button[] _queueSlots = System.Array.Empty<Button>();
        [SerializeField] private Sprite _slotEmpty;
        [SerializeField] private TMP_Text _hint;

        [Header("Right rail")]
        [Tooltip("Optional (P1a-4): your ants on the road now, in the Colony list's place.")]
        [SerializeField] private TMP_Text _roadText;
        [Tooltip("Optional (P1a-4): their towers still standing.")]
        [SerializeField] private TMP_Text _towersText;

        [Header("Charge")]
        [SerializeField] private Button _charge;

        [Header("Banner")]
        [SerializeField] private GameObject _banner;
        [SerializeField] private TMP_Text _bannerTitle;
        [SerializeField] private TMP_Text _bannerSub;
        [Tooltip("Seconds the opening banner stays up.")]
        [SerializeField, Min(0.5f)] private float _bannerSeconds = 6f;

        private readonly Key[] _keys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8,
        };

        private SiegeDirector _siege;
        private Honeydew _honeydew;
        private bool[] _wasActive;
        private string _hillBarDefault;
        private float _bannerLeft;
        private bool _bannerStays;
        private int _hovered = -1;
        private int _shownRoad = -1, _shownTowers = -1;
        private UnityEngine.Events.UnityAction[] _slotClicks;

        /// <summary>True while a siege's HUD is on show.</summary>
        public bool Showing => _siege != null;

        /// <summary>The banner's text now, or "" when it is down. For tests.</summary>
        public string BannerLine => _banner != null && _banner.activeSelf && _bannerTitle != null ? _bannerTitle.text : string.Empty;

        private void Awake()
        {
            _slotClicks = new UnityEngine.Events.UnityAction[_queueSlots.Length];
            for (int i = 0; i < _queueSlots.Length; i++)
            {
                int slot = i;
                _slotClicks[i] = () => Unmuster(slot);
            }

            SetShown(false);
        }

        protected override void OnEnable()
        {
            for (int i = 0; i < _queueSlots.Length; i++)
            {
                if (_queueSlots[i] != null)
                {
                    _queueSlots[i].onClick.AddListener(_slotClicks[i]);
                }
            }

            if (_charge != null)
            {
                _charge.onClick.AddListener(Charge);
            }

            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            for (int i = 0; i < _queueSlots.Length; i++)
            {
                if (_queueSlots[i] != null)
                {
                    _queueSlots[i].onClick.RemoveListener(_slotClicks[i]);
                }
            }

            if (_charge != null)
            {
                _charge.onClick.RemoveListener(Charge);
            }
        }

        protected override void Bind(LevelRun run)
        {
            SiegeDirector siege = run != null && run.IsSiege ? SiegeDirector.Active : null;
            if (siege == null)
            {
                SetShown(false);
                return;
            }

            _siege = siege;
            _siege.Changed += Refresh;
            _siege.Ticked += HandleTick;
            run.Finished += HandleFinished;
            if (run.Queen != null)
            {
                run.Queen.OnHealthChanged += HandleHillChanged;
            }

            _honeydew = run.Wallet != null ? run.Wallet.Honeydew : null;
            if (_honeydew != null)
            {
                _honeydew.Changed += HandleHoneydew;
            }

            // What the frame showed is remembered, so leaving the siege puts it back as it was.
            _wasActive = new bool[_hidden.Length];
            for (int i = 0; i < _hidden.Length; i++)
            {
                _wasActive[i] = _hidden[i] != null && _hidden[i].activeSelf;
            }

            SetShown(true);

            if (_hillBarLabel != null)
            {
                string title = _siege.Fight.Moon ? SiegeStrings.MoonHill : SiegeStrings.EnemyHill;
                // AX 2: the bar writes "<title>  176/176" itself; it only needs the title.
                if (_hillBarLabel.GetComponentInParent<QueenHealthBar>() is QueenHealthBar bar)
                {
                    _hillBarDefault = bar.Title;
                    bar.SetTitle(title);
                }
                else
                {
                    _hillBarDefault = _hillBarLabel.text;
                    _hillBarLabel.text = title;
                }
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                if (_cards[i] != null)
                {
                    SiegeUnitData unit = i < _siege.Roster.Units.Count ? _siege.Roster.Units[i] : null;
                    _cards[i].gameObject.SetActive(unit != null);
                    _cards[i].Show(this, i, unit);
                }
            }

            _shownRoad = _shownTowers = -1;
            _bannerStays = false;
            _bannerLeft = _bannerSeconds;
            ShowBanner(_siege.Fight.Moon ? SiegeStrings.BannerMoon : SiegeStrings.Banner, SiegeStrings.BannerSub);
            HandleTick(Mathf.CeilToInt(_siege.SecondsLeft));
            Hover(-1);
            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
            if (_siege == null)
            {
                return;
            }

            _siege.Changed -= Refresh;
            _siege.Ticked -= HandleTick;
            if (run != null)
            {
                run.Finished -= HandleFinished;
                if (run.Queen != null)
                {
                    run.Queen.OnHealthChanged -= HandleHillChanged;
                }
            }

            if (_honeydew != null)
            {
                _honeydew.Changed -= HandleHoneydew;
                _honeydew = null;
            }

            _siege = null;
            SetShown(false);
            if (_wasActive != null)
            {
                for (int i = 0; i < _hidden.Length && i < _wasActive.Length; i++)
                {
                    if (_hidden[i] != null)
                    {
                        _hidden[i].SetActive(_wasActive[i]);
                    }
                }

                _wasActive = null;
            }

            if (_hillBarLabel != null && _hillBarDefault != null)
            {
                if (_hillBarLabel.GetComponentInParent<QueenHealthBar>() is QueenHealthBar bar)
                {
                    bar.SetTitle(_hillBarDefault);
                }
                else
                {
                    _hillBarLabel.text = _hillBarDefault;
                }
            }
        }

        private void SetShown(bool siege)
        {
            foreach (GameObject piece in _shown)
            {
                if (piece != null && piece.activeSelf != siege)
                {
                    piece.SetActive(siege);
                }
            }

            if (!siege && _banner != null)
            {
                _banner.SetActive(false);
            }
        }

        private void Update()
        {
            if (_siege == null)
            {
                return;
            }

            LevelRun run = Run;
            if (_charge != null && run != null)
            {
                bool can = run.CanSendNextWave;
                if (_charge.interactable != can)
                {
                    _charge.interactable = can;
                }
            }

            RefreshRail();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && run != null && run.Outcome == RunOutcome.Playing && !run.Clock.Paused)
            {
                for (int i = 0; i < _keys.Length && i < _cards.Length; i++)
                {
                    if (keyboard[_keys[i]].wasPressedThisFrame)
                    {
                        Muster(i);
                    }
                }
            }

            if (!_bannerStays && _banner != null && _banner.activeSelf)
            {
                _bannerLeft -= Time.unscaledDeltaTime;
                if (_bannerLeft <= 0f)
                {
                    _banner.SetActive(false);
                }
            }
        }

        // Another HUD piece may bring one of its blocks back (the fight badge, the power-up slot); in
        // a siege they stay away.
        private void LateUpdate()
        {
            if (_siege == null)
            {
                return;
            }

            for (int i = 0; i < _hidden.Length; i++)
            {
                if (_hidden[i] != null && _hidden[i].activeSelf)
                {
                    _hidden[i].SetActive(false);
                }
            }
        }

        // ---- The cards and slots call these ----

        /// <summary>Musters card <paramref name="card"/> if it can be.</summary>
        public void Muster(int card)
        {
            if (_siege == null)
            {
                return;
            }

            SiegeMuster.Verdict verdict = _siege.TryMuster(card);
            if (_hint != null)
            {
                if (verdict == SiegeMuster.Verdict.QueueFull)
                {
                    _hint.text = SiegeStrings.QueueFull;
                }
                else if (verdict == SiegeMuster.Verdict.NoBrood)
                {
                    _hint.text = SiegeStrings.NoBrood;
                }
            }
        }

        /// <summary>Sends queued card <paramref name="slot"/> back for a refund.</summary>
        public void Unmuster(int slot)
        {
            if (_siege != null)
            {
                _siege.Unmuster(slot);
            }
        }

        /// <summary>The pointer is over card <paramref name="card"/> (-1: over none): the rail's hint says what it does.</summary>
        public void Hover(int card)
        {
            _hovered = card;
            if (_hint == null || _siege == null)
            {
                return;
            }

            SiegeUnitData unit = card >= 0 && card < _siege.Roster.Units.Count ? _siege.Roster.Units[card] : null;
            _hint.text = unit != null
                ? string.Format(SiegeStrings.CardTipFormat, unit.DisplayName, unit.Description, unit.Cost, unit.Ants)
                : SiegeStrings.QueueHint;
        }

        private void Charge()
        {
            if (Run != null)
            {
                Run.StartNextWave();
            }
        }

        // ---- Showing the state ----

        private void HandleHoneydew(int amount) => RefreshCards();

        private void HandleHillChanged(double current, double max)
        {
            if (_hillText != null)
            {
                _hillText.text = string.Format(SiegeStrings.HillValueFormat, Mathf.CeilToInt((float)current), Mathf.CeilToInt((float)max));
            }
        }

        private void HandleTick(int seconds)
        {
            string clock = SiegeTuning.Clock(seconds);
            if (_timeText != null)
            {
                _timeText.text = clock;
            }

            if (_topTag != null)
            {
                _topTag.text = string.Format(SiegeStrings.TopBarFormat, clock);
            }
        }

        private void HandleFinished(RunOutcome outcome)
        {
            if (_siege == null)
            {
                return;
            }

            _bannerStays = true;
            if (outcome == RunOutcome.Won)
            {
                string name = _siege.KingdomName;
                ShowBanner(SiegeStrings.WonTitle, _siege.Fight.Moon ? SiegeStrings.WonMoon
                    : string.IsNullOrEmpty(name) ? SiegeStrings.WonPlain
                    : string.Format(SiegeStrings.WonFormat, name));
            }
            else if (outcome == RunOutcome.Lost)
            {
                ShowBanner(SiegeStrings.LostTitle, _siege.LostToTime ? SiegeStrings.LostTime : SiegeStrings.LostBrood);
            }

            RefreshCards();
        }

        private void ShowBanner(string title, string sub)
        {
            if (_banner == null)
            {
                return;
            }

            if (_bannerTitle != null)
            {
                _bannerTitle.text = title;
            }

            if (_bannerSub != null)
            {
                _bannerSub.text = sub;
            }

            _banner.SetActive(true);
        }

        private void Refresh()
        {
            if (_siege == null)
            {
                return;
            }

            SiegeMuster muster = _siege.Muster;
            if (_broodText != null)
            {
                _broodText.text = string.Format(SiegeStrings.BroodValueFormat, muster.BroodLeft, muster.BroodTotal);
            }

            if (_queueTitle != null)
            {
                _queueTitle.text = string.Format(SiegeStrings.QueueCountFormat, muster.Queue.Count, muster.QueueCap);
            }

            for (int i = 0; i < _queueSlots.Length; i++)
            {
                Button slot = _queueSlots[i];
                if (slot == null || !(slot.targetGraphic is Image image))
                {
                    continue;
                }

                bool filled = i < muster.Queue.Count;
                SiegeUnitData unit = filled && muster.Queue[i] < _siege.Roster.Units.Count ? _siege.Roster.Units[muster.Queue[i]] : null;
                Sprite sprite = unit != null && unit.Card != null ? unit.Card : _slotEmpty;
                if (image.sprite != sprite)
                {
                    image.sprite = sprite;
                }

                if (slot.interactable != filled)
                {
                    slot.interactable = filled;
                }
            }

            if (_siege.Hill != null)
            {
                HandleHillChanged(_siege.Hill.CurrentHealth, _siege.Hill.MaxHealth);
            }

            RefreshCards();
        }

        // The director raises nothing when an ant dies or a tower falls, so the two counts are read each frame and
        // the words written only when a count changes.
        private void RefreshRail()
        {
            int road = _siege.LivingAnts;
            if (_roadText != null && road != _shownRoad)
            {
                _shownRoad = road;
                _roadText.text = road.ToString();
            }

            int towers = 0;
            var defenders = _siege.Defenders;
            for (int i = 0; i < defenders.Count; i++)
            {
                if (defenders[i] != null)
                {
                    towers++;
                }
            }

            if (_towersText != null && towers != _shownTowers)
            {
                _shownTowers = towers;
                _towersText.text = towers.ToString();
            }
        }

        private void RefreshCards()
        {
            if (_siege == null)
            {
                return;
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                if (_cards[i] != null)
                {
                    _cards[i].SetReady(_siege.Check(i) == SiegeMuster.Verdict.Ready);
                }
            }
        }
    }
}

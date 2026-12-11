using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The card for the selected standing tower: its name and level, an upgrade button with the
    /// price, the burrow order, and the standing order (First / Last / Closest). Shown while a
    /// tower is selected, plus a sell button that refunds part of what was spent, and two stat lines:
    /// damage and seconds between attacks, then range and whether it can hit flying enemies.
    /// </summary>
    public class TowerCardPanel : LevelRunListener
    {
        [Tooltip("The card root. Inactive while no tower is selected.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _level;

        [Tooltip("Optional: the stat lines (damage, rate, range, hits flying) under the name.")]
        [SerializeField] private TMP_Text _stats;

        [SerializeField] private Button _upgrade;
        [SerializeField] private TMP_Text _upgradeLabel;

        [Tooltip("Burrows the tower or brings it back up. Its label says which.")]
        [SerializeField] private Button _burrow;
        [SerializeField] private TMP_Text _burrowLabel;

        [Tooltip("Sells the tower for part of what was spent on it. Its label shows the refund.")]
        [SerializeField] private Button _sell;
        [SerializeField] private TMP_Text _sellLabel;

        [Tooltip("One button per standing order, in enum order: First, Last, Closest.")]
        [SerializeField] private Button[] _orderButtons = new Button[3];

        [Tooltip("The 'Target' heading over the order buttons; hidden with them for a tower that doesn't aim.")]
        [SerializeField] private GameObject _orderTitle;

        [Tooltip("Optional, one per order button: the kit's selection ring, shown on the chosen order only (P1a-4).")]
        [SerializeField] private GameObject[] _orderChosen = new GameObject[0];

        [Tooltip("Gap between the card and the screen's side, and its height above the screen's bottom (clear of the bottom bar).")]
        [SerializeField] private Vector2 _sideOffset = new Vector2(12f, 220f);

        [Tooltip("Docked on a rail (VC 1, 12-08): the card stays where the layout put it, off the map, instead of opening on the side away from the tower.")]
        [SerializeField] private bool _docked;

        [Tooltip("One stat per line, for a card as narrow as a rail.")]
        [SerializeField] private bool _statsOneColumn;

        private static readonly string[] OrderNames = { UiStrings.OrderFirst, UiStrings.OrderLast, UiStrings.OrderClosest };
        private const float DisabledLabelAlpha = 0.5f;

        private TowerPlacer _placer;
        private Honeydew _honeydew;
        private Tower _tower;
        private RectTransform _card;
        private TMP_Text[] _orderLabels;
        private TargetingPriority _shownOrder;

        private void Awake()
        {
            _card = (RectTransform)_panel.transform;

            // The panel is a column of buttons: a hover box under one would cover the next (the "Level 3: locked"
            // line hid the top of Sell), so every box of the panel opens beside its button.
            foreach (HoverTip tip in _panel.GetComponentsInChildren<HoverTip>(includeInactive: true))
            {
                tip.Beside = true;
            }

            _orderLabels = new TMP_Text[_orderButtons.Length];
            for (int i = 0; i < _orderButtons.Length; i++)
            {
                _orderLabels[i] = _orderButtons[i].GetComponentInChildren<TMP_Text>(includeInactive: true);
            }
        }

        protected override void OnEnable()
        {
            _upgrade.onClick.AddListener(Upgrade);
            if (_burrow != null)
            {
                _burrow.onClick.AddListener(ToggleBurrow);
            }
            if (_sell != null)
            {
                _sell.onClick.AddListener(Sell);
            }
            for (int i = 0; i < _orderButtons.Length; i++)
            {
                TargetingPriority order = (TargetingPriority)i;
                _orderButtons[i].onClick.AddListener(() => SetOrder(order));
            }

            Show(null);
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _upgrade.onClick.RemoveListener(Upgrade);
            if (_burrow != null)
            {
                _burrow.onClick.RemoveListener(ToggleBurrow);
            }
            if (_sell != null)
            {
                _sell.onClick.RemoveListener(Sell);
            }
            for (int i = 0; i < _orderButtons.Length; i++)
            {
                _orderButtons[i].onClick.RemoveAllListeners();
            }
        }

        protected override void Bind(LevelRun run)
        {
            _placer = run.Placer;
            if (_placer == null)
            {
                return;
            }

            _placer.SelectedTowerChanged += Show;
            if (_placer.Wallet != null)
            {
                _honeydew = _placer.Wallet.Honeydew;
                _honeydew.Changed += HandleHoneydewChanged;
            }

            Show(_placer.SelectedTower);
        }

        protected override void Unbind(LevelRun run)
        {
            if (_placer != null)
            {
                _placer.SelectedTowerChanged -= Show;
                _placer = null;
            }

            if (_honeydew != null)
            {
                _honeydew.Changed -= HandleHoneydewChanged;
                _honeydew = null;
            }

            Show(null);
        }

        private void Show(Tower tower)
        {
            if (_tower != null)
            {
                _tower.Upgraded -= HandleUpgraded;
                _tower.BurrowChanged -= HandleBurrowChanged;
            }

            _tower = tower;
            _panel.SetActive(tower != null);
            if (tower == null)
            {
                return;
            }

            _tower.Upgraded += HandleUpgraded;
            _tower.BurrowChanged += HandleBurrowChanged;
            _name.text = NameOf(tower);
            PlaceCard(tower);
            Refresh();
        }

        // The kingdom's name for the tower (12-06), else its own; the skin knows
        // which art it wears.
        private static string NameOf(Tower tower)
        {
            if (tower.ShopData == null)
            {
                return UiStrings.UnknownTower;
            }

            KingdomTowerSkin skin = tower.GetComponent<KingdomTowerSkin>();
            return KingdomTowerLook.CardNameFor(skin != null ? skin.Shown : null, tower.ShopData);
        }

        // The card opens on the side of the screen away from the selected tower, just above the
        // bottom bar, so it never hides that tower or the ones beside it. Drawn last, so the help box
        // or the shop can't cover it.
        private void PlaceCard(Tower tower)
        {
            if (_docked)
            {
                _card.SetAsLastSibling();
                return;
            }

            Camera view = Camera.main;
            bool towerRight = view != null && view.WorldToScreenPoint(tower.transform.position).x > Screen.width * 0.5f;

            Vector2 corner = towerRight ? Vector2.zero : new Vector2(1f, 0f);
            _card.anchorMin = corner;
            _card.anchorMax = corner;
            _card.pivot = corner;
            _card.anchoredPosition = new Vector2(towerRight ? _sideOffset.x : -_sideOffset.x, _sideOffset.y);
            _card.SetAsLastSibling();
        }

        private void Refresh()
        {
            if (_tower == null)
            {
                return;
            }

            _level.text = string.Format(UiStrings.TowerLevelFormat, _tower.Level, _tower.MaxLevel);
            if (_stats != null)
            {
                // The Matabele Ant attacks nothing: its card says how much faster it makes its neighbours.
                string lines = _tower.TryGetComponent(out RallyAura _)
                    ? RallyStatLines(_tower.Damage, _tower.FireInterval, _tower.Range, _tower.ReachesFlying)
                    : StatLines(_tower.Damage, _tower.FireInterval, _tower.Range, _tower.ReachesFlying);
                _stats.text = _statsOneColumn ? OneColumn(lines) : lines;
            }

            TowerUpgradeRule.Verdict verdict = RefreshUpgradeButton();
            _upgradeLabel.text = UpgradeLabelFor(verdict, _tower.Level, _tower.NextUpgradeCost);
            ShowLockHint(verdict == TowerUpgradeRule.Verdict.LevelLocked);

            if (_burrowLabel != null)
            {
                _burrowLabel.text = _tower.Burrowed ? UiStrings.Unburrow : UiStrings.Burrow;
            }

            if (_sellLabel != null && _placer != null)
            {
                _sellLabel.text = string.Format(UiStrings.SellFormat, _placer.SellValue(_tower));
            }

            // The Sap Ant's aura and the Carpenter Ant's mines pick no target, so an order would do nothing.
            bool aims = _tower.UsesTargeting;
            if (_orderTitle != null)
            {
                _orderTitle.SetActive(aims);
            }

            _shownOrder = _tower.Priority;
            for (int i = 0; i < _orderButtons.Length; i++)
            {
                _orderButtons[i].gameObject.SetActive(aims);
                bool current = (int)_tower.Priority == i;
                TMP_Text label = _orderLabels[i];
                if (label != null)
                {
                    // A mark as well as the ring, so the choice never rides on colour alone.
                    label.text = (current ? UiStrings.CurrentOrderMark : string.Empty) + OrderNames[i];
                }

                // P1a-4: every order stays pressable (choosing the current one again does nothing). The chosen one
                // wears the kit's selection ring; before, it was disabled and so looked greyed out, not chosen.
                _orderButtons[i].interactable = true;
                if (i < _orderChosen.Length && _orderChosen[i] != null && _orderChosen[i].activeSelf != current)
                {
                    _orderChosen[i].SetActive(current);
                }
            }
        }

        /// <summary>
        /// The card's two stat lines: "Damage 12   Rate 0.8 s" and "Range 1.5   Hits flyers: yes".
        /// A tower that deals no damage of its own (the Sap Ant) reads "Damage none".
        /// </summary>
        public static string StatLines(float damage, float fireInterval, float range, bool hitsFlying)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            string damageText = damage > 0f
                ? string.Format(FrameStrings.StatDamageFormat, damage.ToString("0.#", culture))
                : FrameStrings.StatNoDamage;
            string rate = string.Format(FrameStrings.StatRateFormat, fireInterval.ToString("0.##", culture));
            string reach = string.Format(FrameStrings.StatRangeFormat, range.ToString("0.#", culture));
            string flying = hitsFlying ? FrameStrings.StatHitsFlyingYes : FrameStrings.StatHitsFlyingNo;
            return damageText + "   " + rate + '\n' + reach + "   " + flying;
        }

        /// <summary>
        /// The Matabele Ant's two lines: "Rally +20%   Every 2 s" and "Range 2   Hits flyers: no". Its damage is
        /// read as the rally strength in percent (<see cref="RallyAura"/>), and its rate as the time between pulses.
        /// </summary>
        public static string RallyStatLines(float strengthPercent, float pulseInterval, float range, bool hitsFlying)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            string rally = string.Format(FrameStrings.StatRallyFormat, strengthPercent.ToString("0.#", culture));
            string every = string.Format(FrameStrings.StatRallyEveryFormat, pulseInterval.ToString("0.##", culture));
            string reach = string.Format(FrameStrings.StatRangeFormat, range.ToString("0.#", culture));
            string flying = hitsFlying ? FrameStrings.StatHitsFlyingYes : FrameStrings.StatHitsFlyingNo;
            return rally + "   " + every + '\n' + reach + "   " + flying;
        }

        /// <summary>The same stat lines one stat per line ("Damage 12", "Rate 0.8 s", ...), for the narrow docked card.</summary>
        public static string OneColumn(string statLines)
        {
            return statLines.Replace("   ", "\n");
        }

        // Honeydew only decides whether the upgrade is affordable; the level, prices, refund and
        // order stay as they are, so only the button is updated.
        private void HandleHoneydewChanged(int amount)
        {
            if (_tower != null)
            {
                RefreshUpgradeButton();
            }
        }

        /// <summary>The Upgrade button's words: the price, "Max level", or "Level 3: locked" while a map tile still holds the level.</summary>
        public static string UpgradeLabelFor(TowerUpgradeRule.Verdict verdict, int level, int nextCost)
        {
            switch (verdict)
            {
                case TowerUpgradeRule.Verdict.AtMaxLevel: return UiStrings.MaxLevel;
                case TowerUpgradeRule.Verdict.LevelLocked: return string.Format(UiStrings.LevelLockedFormat, level + 1);
                default: return string.Format(UiStrings.UpgradeFormat, nextCost);
            }
        }

        // The locked button's hover line says how the level opens; otherwise the button's own tip is back.
        private void ShowLockHint(bool locked)
        {
            if (_upgradeTip == null)
            {
                _upgradeTip = _upgrade.GetComponent<HoverTip>();
                if (_upgradeTip == null && locked)
                {
                    _upgradeTip = _upgrade.gameObject.AddComponent<HoverTip>();
                    _upgradeTip.Beside = true;
                }
            }

            if (_upgradeTip == null)
            {
                return;
            }

            string hint = null;
            if (locked && _tower.ShopData != null)
            {
                TowerGate.IsLevelLocked(_tower.ShopData.Id, _tower.Level + 1, out hint);
            }

            _upgradeTip.Text = hint;
        }

        private HoverTip _upgradeTip;

        private TowerUpgradeRule.Verdict RefreshUpgradeButton()
        {
            int honeydew = _honeydew != null ? _honeydew.Amount : int.MaxValue;
            TowerUpgradeRule.Verdict verdict = TowerUpgradeRule.Check(
                _tower.Level, _tower.MaxLevel, _tower.NextUpgradeCost, honeydew,
                TowerGate.OpenLevel(_tower.ShopData != null ? _tower.ShopData.Id : null));
            _upgrade.interactable = verdict == TowerUpgradeRule.Verdict.Ready;
            // The docked card's plate has no disabled piece, only a darker tint: the words dim too (12-08).
            if (_upgradeLabel != null)
            {
                _upgradeLabel.alpha = _upgrade.interactable ? 1f : DisabledLabelAlpha;
            }

            return verdict;
        }

        private void HandleUpgraded(int level)
        {
            Refresh();
        }

        private void HandleBurrowChanged(bool burrowed)
        {
            Refresh();
        }

        // Through the run, like U and B, so Enter on a focused button does nothing while paused or after the run.
        private void Upgrade()
        {
            if (Run != null)
            {
                Run.UpgradeSelectedTower();
            }
        }

        private void Sell()
        {
            if (Run != null)
            {
                Run.SellSelectedTower();
            }
        }

        private void ToggleBurrow()
        {
            if (Run != null)
            {
                Run.ToggleBurrowSelectedTower();
            }
        }

        // The R key changes the order through the run, not through this card (AX 4, 12-08): a comparison per frame
        // keeps the marked button in step.
        private void Update()
        {
            if (_tower != null && _tower.Priority != _shownOrder)
            {
                Refresh();
            }
        }

        private void SetOrder(TargetingPriority order)
        {
            if (_tower != null)
            {
                _tower.Priority = order;
                Refresh();
            }
        }
    }
}

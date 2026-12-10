using System;
using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Core;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Places and selects towers. A tower is picked from the shop (<see cref="Select(TowerData)"/>)
    /// or with the number keys; a ghost then follows the mouse, snapped to the grid. Left-click
    /// builds it on a free cell if the player can afford it, right-click puts the ghost away.
    /// Left-click on a standing tower selects it for the tower card (and puts any ghost away),
    /// <see cref="UpgradeSelectedTower"/> buys its next level and <see cref="ToggleBurrowAll"/>
    /// is the B key. What a click does is <see cref="TowerClickRule"/>. A tower a hazard removes
    /// frees its cell through its Removed event.
    /// </summary>
    public class TowerPlacer : MonoBehaviour
    {
        /// <summary>A tower the player can buy: the shop entry and the prefab it builds.</summary>
        [Serializable]
        public struct Offer
        {
            [Tooltip("The shop card's data; its Honeydew cost is what the player pays.")]
            public TowerData Data;

            [Tooltip("The tower prefab built for that card.")]
            public Tower Prefab;
        }

        /// <summary>The map's cells, x -10..9 and y -5..4: the area LevelCameraFit frames. Nothing is built outside it.</summary>
        public static readonly RectInt MapCells = new RectInt(-10, -5, 20, 10);

        [Header("Grid")]
        [Tooltip("Size of one grid cell in world units.")]
        [SerializeField] private float _cellSize = 1f;

        [Tooltip("The cells towers can be built on, in grid cells. A click outside them builds nothing.")]
        [SerializeField] private RectInt _buildArea = MapCells;

        [Header("Level")]
        [Tooltip("Towers can't be built on this path. Found automatically if left empty.")]
        [SerializeField] private EnemyPath _path;

        [Tooltip("The wallet towers are paid from.")]
        [SerializeField] private HoneydewWallet _wallet;

        [Header("Towers")]
        [Tooltip("Towers for sale, in number-key order (1 is the first).")]
        [SerializeField] private List<Offer> _offers = new List<Offer>();

        [Header("Selling")]
        [Tooltip("Share of everything spent on a tower that comes back when it is sold.")]
        [SerializeField, Range(0f, 1f)] private float _sellRefund = 0.75f;

        [Header("Input")]
        [Tooltip("The game's actions asset. Uses its Gameplay map: Point, Place, Cancel, SelectTower1-8.")]
        [SerializeField] private InputActionAsset _actions;

        [Header("Preview")]
        [SerializeField] private Color _freeCellColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color _blockedCellColor = new Color(1f, 0.3f, 0.3f, 0.35f);
        [SerializeField] private Color _unaffordableColor = new Color(1f, 0.8f, 0.2f, 0.35f);
        [SerializeField] private Color _selectionColor = new Color(0.4f, 0.9f, 1f, 0.45f);

        [Tooltip("Drawn over the picked tower's cell: an outline, so the tower stays visible. A filled square when empty.")]
        [SerializeField] private Sprite _selectionSprite;
        [Tooltip("Drawn cell markers (free, blocked, too dear). Left empty, the cell is the plain tinted square.")]
        [SerializeField] private Sprite _freeCellSprite;
        [SerializeField] private Sprite _blockedCellSprite;
        [SerializeField] private Sprite _unaffordableSprite;
        [Tooltip("The ring that shows how far the ghost or the selected tower reaches.")]
        [SerializeField] private Color _rangeColor = new Color(1f, 1f, 1f, 0.55f);
        [Tooltip("Drawn range ring, one unit across. Left empty, the ring is the thin line.")]
        [SerializeField] private Sprite _rangeRingSprite;

        private const int SelectKeys = 8;

        // The TowerData asset a free build token pays for.
        /// <summary>The tower a free build token pays for when no kingdom leads: the old Ant.</summary>
        public const string FreeTokenTower = "Ant";

        // Which grid cell holds which tower.
        private readonly Dictionary<Vector2Int, Tower> _towers = new Dictionary<Vector2Int, Tower>();
        private readonly InputAction[] _selectActions = new InputAction[SelectKeys];

        private Camera _camera;
        private SpriteRenderer _preview;
        private SpriteRenderer _selectionMark;
        private RangeRing _rangeRing;
        private InputActionMap _gameplay;
        private InputAction _point;
        private InputAction _place;
        private InputAction _cancel;
        private int _selected = -1;
        private Tower _selectedTower;

        /// <summary>Raised when a tower has been built and paid for.</summary>
        public event Action<Tower> TowerPlaced;

        /// <summary>Raised when the selected tower changes; null means nothing is selected.</summary>
        public event Action<Tower> SelectedTowerChanged;

        /// <summary>
        /// Raised when the player asks for something the wallet cannot pay: a build click on a free cell
        /// with a tower that costs too much, or an upgrade without the Honeydew. A sound or a flash can
        /// listen (polish 12-09, the "not enough Honeydew" hook).
        /// </summary>
        public event Action Refused;

        /// <summary>Raised when the towers for sale change (<see cref="SetOffers"/>). The shop re-reads its cards.</summary>
        public event Action OffersChanged;

        /// <summary>
        /// Replaces the towers for sale, in number-key order: the leading kingdom's roster in a fight, the
        /// rival's in a siege. Puts any ghost away (its index may now mean another tower). Standing towers stay.
        /// </summary>
        public void SetOffers(IReadOnlyList<Offer> offers)
        {
            _offers.Clear();
            if (offers != null)
            {
                for (int i = 0; i < offers.Count; i++)
                {
                    _offers.Add(offers[i]);
                }
            }

            _selected = -1;
            if (_preview != null)
            {
                _preview.enabled = false;
            }

            OffersChanged?.Invoke();
        }

        /// <summary>The offer the ghost shows, or null when nothing is selected.</summary>
        public Offer? Selected => _selected >= 0 ? _offers[_selected] : (Offer?)null;

        /// <summary>
        /// True when this level sells <paramref name="data"/>. The shop hides the cards of towers a
        /// level does not offer (Boot Camp opens the shop a few towers at a time).
        /// </summary>
        public bool Offers(TowerData data)
        {
            if (data == null)
            {
                return false;
            }

            for (int i = 0; i < _offers.Count; i++)
            {
                if (_offers[i].Data == data)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The standing tower the card shows, or null.</summary>
        public Tower SelectedTower => _selectedTower;

        /// <summary>
        /// Free builds in hand (Founding Swarm sets it to 1 at the start of a run). The next Ant built
        /// costs 0 and takes one. Selling a tower never gives a token back.
        /// </summary>
        public int FreeBuildTokens { get; set; }

        /// <summary>While true the next tower built costs nothing, whichever it is (Marching Orders sets and clears it).</summary>
        public bool NextBuildFree { get; set; }

        /// <summary>
        /// The tower (its TowerData name) a free build token pays for: the Ant, or the leading kingdom's first
        /// roster tower once the run sells a kingdom's roster (Ember Guard, Chisel Bite, Bivouac).
        /// </summary>
        public string FreeTokenTowerId { get; set; } = FreeTokenTower;

        /// <summary>One grid cell's size in world units; Chain Reaction measures "1 cell" with it.</summary>
        public float CellSize => _cellSize;

        /// <summary>What <paramref name="data"/> costs this player now, free build token included. The card label reads it.</summary>
        public int CostNow(TowerData data)
        {
            return NextBuildFree ? 0 : PlacementCost(data, FreeBuildTokens, FreeTokenTowerId);
        }

        /// <summary>The wallet towers and upgrades are paid from.</summary>
        public HoneydewWallet Wallet => _wallet;

        /// <summary>Towers currently standing, by grid cell.</summary>
        public IReadOnlyDictionary<Vector2Int, Tower> Towers => _towers;

        /// <summary>
        /// False while the run is paused or over: keys and clicks then leave towers alone.
        /// The level's run sets it.
        /// </summary>
        public bool AcceptsInput { get; set; } = true;

        private void Awake()
        {
            _camera = Camera.main;
            if (_path == null)
            {
                _path = FindAnyObjectByType<EnemyPath>();
            }

            _preview = MakeMarker("Placement Preview", 100);
            _selectionMark = MakeMarker("Selection Mark", 99);
            _selectionMark.color = _selectionColor;
            if (_selectionSprite != null)
            {
                _selectionMark.sprite = _selectionSprite;
            }
            _rangeRing = RangeRing.Create("Range Ring", gameObject.scene, _preview, _rangeColor, 101, _rangeRingSprite);

            if (_actions != null)
            {
                _gameplay = _actions.FindActionMap("Gameplay", throwIfNotFound: true);
                _point = _gameplay.FindAction("Point", throwIfNotFound: true);
                _place = _gameplay.FindAction("Place", throwIfNotFound: true);
                _cancel = _gameplay.FindAction("Cancel", throwIfNotFound: true);
                for (int i = 0; i < SelectKeys; i++)
                {
                    _selectActions[i] = _gameplay.FindAction($"SelectTower{i + 1}", throwIfNotFound: true);
                }
            }
            else
            {
                Debug.LogError("TowerPlacer has no actions asset, so nothing can be placed.", this);
            }
        }

        private SpriteRenderer MakeMarker(string name, int sortingOrder)
        {
            var marker = new GameObject(name).AddComponent<SpriteRenderer>();
            // A new object goes into the active scene, which during a level load is still Bootstrap or
            // UI. Moved into the level's own scene, the marker unloads with it on Restart and Home.
            SceneManager.MoveGameObjectToScene(marker.gameObject, gameObject.scene);
            marker.sprite = SpriteUtil.Square;
            marker.sortingOrder = sortingOrder;
            marker.transform.localScale = Vector3.one * _cellSize;
            marker.enabled = false;
            return marker;
        }

        private void OnEnable()
        {
            if (_gameplay != null)
            {
                _gameplay.Enable();
            }
        }

        private void OnDisable()
        {
            if (_gameplay != null)
            {
                _gameplay.Disable();
            }
        }

        /// <summary>
        /// Starts placing the tower sold by <paramref name="data"/>. The shop card calls this.
        /// Does nothing while the run is paused or over, like the number keys.
        /// </summary>
        public void Select(TowerData data)
        {
            if (!AcceptsInput)
            {
                return;
            }

            for (int i = 0; i < _offers.Count; i++)
            {
                if (_offers[i].Data == data)
                {
                    Select(i);
                    return;
                }
            }

            Debug.LogWarning($"No tower is on offer for '{(data != null ? data.towerName : "null")}'.", this);
        }

        /// <summary>Starts placing offer <paramref name="index"/>; an index out of range cancels.</summary>
        public void Select(int index)
        {
            bool valid = index >= 0 && index < _offers.Count && _offers[index].Prefab != null;
            _selected = valid ? index : -1;
            _preview.enabled = valid;
            if (valid)
            {
                SelectTower(null);
            }
        }

        /// <summary>Puts the ghost away without building anything, and drops the tower selection.</summary>
        public void Cancel()
        {
            Select(-1);
            SelectTower(null);
        }

        /// <summary>Makes <paramref name="tower"/> the one the card shows; null clears it.</summary>
        public void SelectTower(Tower tower)
        {
            if (_selectedTower == tower)
            {
                return;
            }

            _selectedTower = tower;
            _selectionMark.enabled = tower != null;
            if (tower != null)
            {
                _selectionMark.transform.position = CellToWorld(tower.Cell);
            }

            SelectedTowerChanged?.Invoke(tower);
        }

        /// <summary>
        /// Buys the selected tower's next level if it has one and the wallet covers it.
        /// The card and the U key both come here.
        /// </summary>
        public TowerUpgradeRule.Verdict UpgradeSelectedTower()
        {
            if (_selectedTower == null)
            {
                return TowerUpgradeRule.Verdict.AtMaxLevel;
            }

            int honeydew = _wallet != null ? _wallet.Honeydew.Amount : int.MaxValue;
            TowerUpgradeRule.Verdict verdict = TowerUpgradeRule.Check(
                _selectedTower.Level, _selectedTower.MaxLevel, _selectedTower.NextUpgradeCost, honeydew,
                TowerGate.OpenLevel(_selectedTower.ShopData != null ? _selectedTower.ShopData.Id : null));
            if (verdict != TowerUpgradeRule.Verdict.Ready)
            {
                if (verdict == TowerUpgradeRule.Verdict.CannotAfford || verdict == TowerUpgradeRule.Verdict.LevelLocked)
                {
                    Refused?.Invoke();
                }

                return verdict;
            }

            int cost = _selectedTower.NextUpgradeCost;
            if (_wallet == null || _wallet.Honeydew.TrySpend(cost))
            {
                // Counted first: Upgrade() tells the card, which reads the Sell refund from it.
                _selectedTower.HoneydewSpent += cost;
                _selectedTower.Upgrade();
            }

            return verdict;
        }

        /// <summary>Honeydew the player would get back for selling <paramref name="tower"/> now.</summary>
        public int SellValue(Tower tower)
        {
            return tower != null ? TowerSellRule.Refund(tower.HoneydewSpent, RefundFraction(_sellRefund)) : 0;
        }

        /// <summary>The Honeydew a card costs now: the shop price through the stat book. The card label, the affordability check, the charge and the spent record all use this.</summary>
        public static int BuildCost(TowerData data)
        {
            return data != null ? Stats.GetInt(StatId.TowerBuildCost, data.honeydewCost, data.Id) : 0;
        }

        /// <summary>
        /// The Honeydew a card costs while <paramref name="freeTokens"/> free builds are held: 0 for the
        /// Ant when a token is held (Founding Swarm), otherwise <see cref="BuildCost"/>.
        /// </summary>
        public static int PlacementCost(TowerData data, int freeTokens, string freeTower = FreeTokenTower)
        {
            return UsesFreeToken(data, freeTokens, freeTower) ? 0 : BuildCost(data);
        }

        /// <summary>
        /// The bookkeeping of one placement: uses up a free build token when the tower is the Ant and one is
        /// held, and returns the Honeydew to record as spent on the tower (<paramref name="paid"/>, so 0 for a
        /// free build and a sale then refunds 0).
        /// </summary>
        public static int RecordPlacement(TowerData data, ref int tokens, int paid, string freeTower = FreeTokenTower)
        {
            if (UsesFreeToken(data, tokens, freeTower))
            {
                tokens--;
            }

            return paid;
        }

        /// <summary>True when building <paramref name="data"/> would use up a free build token: the Ant, with a token held.</summary>
        public static bool UsesFreeToken(TowerData data, int freeTokens, string freeTower = FreeTokenTower)
        {
            return freeTokens > 0 && data != null && data.Id == freeTower;
        }

        /// <summary>The share of Honeydew a sale gives back, from the serialized value through the stat book, kept between 0 and 1.</summary>
        public static float RefundFraction(float serialized)
        {
            return Mathf.Clamp01(Stats.Get(StatId.SellRefund, serialized));
        }

        /// <summary>
        /// Sells the selected tower: refunds its <see cref="SellValue"/> and takes it off the map.
        /// Removing it frees the cell and clears the selection through its Removed event. The card comes here.
        /// </summary>
        public bool SellSelectedTower()
        {
            if (_selectedTower == null)
            {
                return false;
            }

            int refund = SellValue(_selectedTower);
            if (_wallet != null)
            {
                _wallet.Honeydew.Earn(refund);
            }

            _selectedTower.Remove();
            return true;
        }

        /// <summary>
        /// Burrows every tower, or brings every tower up when all of them are already down.
        /// The B key comes here.
        /// </summary>
        public void ToggleBurrowAll()
        {
            int burrowed = 0;
            foreach (Tower tower in _towers.Values)
            {
                if (tower.Burrowed)
                {
                    burrowed++;
                }
            }

            bool burrow = TowerCondition.BurrowAllNext(burrowed, _towers.Count);
            foreach (Tower tower in _towers.Values)
            {
                tower.Burrowed = burrow;
            }
        }

        /// <summary>The standing tower on the cell under <paramref name="world"/>, or null.</summary>
        public Tower TowerAt(Vector3 world)
        {
            return _towers.TryGetValue(WorldToCell(world), out Tower tower) ? tower : null;
        }

        private void HandleTowerRemoved(Tower tower)
        {
            tower.Removed -= HandleTowerRemoved;
            _towers.Remove(tower.Cell);
            if (_selectedTower == tower)
            {
                SelectTower(null);
            }
        }

        private void Update()
        {
            if (_gameplay == null || _camera == null || !AcceptsInput)
            {
                return;
            }

            for (int i = 0; i < SelectKeys; i++)
            {
                if (_selectActions[i].WasPressedThisFrame())
                {
                    Select(i);
                }
            }

            if (_cancel.WasPressedThisFrame())
            {
                Cancel();
            }

            // A click on the HUD (the shop, a button, the card) is not a click on the map, and a click
            // that squashed a silverfish must not also clear the selection or build.
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool clicked = _place.WasPressedThisFrame() && !overUi && !SilverfishClickReader.ClickUsedThisFrame;
            Vector3 mouseWorld = _camera.ScreenToWorldPoint(_point.ReadValue<Vector2>());
            Vector2Int cell = WorldToCell(mouseWorld);
            bool armed = _selected >= 0;
            _towers.TryGetValue(cell, out Tower standing);

            int cost = 0;
            bool blocked = false;
            bool affordable = true;
            if (armed)
            {
                Offer armedOffer = _offers[_selected];
                cost = CostNow(armedOffer.Data);
                // Off the map (under the HUD bands or beside the shop list) there is no cell to build on.
                bool onMap = _buildArea.Contains(cell);
                blocked = !onMap || standing != null || IsOnPath(cell);
                affordable = _wallet == null || _wallet.Honeydew.CanAfford(cost);

                _preview.enabled = onMap;
                _preview.transform.position = CellToWorld(cell);
                Sprite drawn = blocked ? _blockedCellSprite : affordable ? _freeCellSprite : _unaffordableSprite;
                if (drawn != null)
                {
                    // The drawn marker carries its own colour.
                    _preview.sprite = drawn;
                    _preview.color = Color.white;
                }
                else
                {
                    _preview.color = blocked ? _blockedCellColor : affordable ? _freeCellColor : _unaffordableColor;
                }
            }

            if (!clicked)
            {
                return;
            }

            switch (TowerClickRule.Decide(armed, standing != null, blocked, affordable))
            {
                case TowerClickRule.Outcome.SelectStanding:
                    // With a tower in hand too: the card, U and Sell then act on the tower clicked.
                    Select(-1);
                    SelectTower(standing);
                    break;
                case TowerClickRule.Outcome.ClearSelection:
                    SelectTower(null);
                    break;
                case TowerClickRule.Outcome.Build:
                    if (_wallet == null || _wallet.Honeydew.TrySpend(cost))
                    {
                        PlaceTower(_offers[_selected], cell, cost);
                    }
                    break;
                case TowerClickRule.Outcome.Nothing:
                    // A free cell, a tower in hand, and not the Honeydew for it.
                    if (armed && !blocked && !affordable)
                    {
                        Refused?.Invoke();
                    }

                    break;
            }
        }

        // After Update, and also while paused: the ring follows the ghost before a tower is bought,
        // and the selected tower otherwise (its range grows with each upgrade).
        private void LateUpdate()
        {
            if (_rangeRing == null)
            {
                return;
            }

            if (_selected >= 0 && _preview.enabled && _offers[_selected].Prefab != null)
            {
                // The prefab has no shop data, so ask it with the card's id: tower-only range bonuses show too.
                Offer offer = _offers[_selected];
                _rangeRing.Show(_preview.transform.position, offer.Prefab.RangeFor(offer.Data != null ? offer.Data.Id : null));
            }
            else if (_selected < 0 && _selectedTower != null)
            {
                _rangeRing.Show(_selectedTower.transform.position, _selectedTower.Range);
            }
            else
            {
                _rangeRing.Hide();
            }
        }

        private bool IsOnPath(Vector2Int cell)
        {
            return _path != null && _path.Blocks(CellToWorld(cell), _cellSize);
        }

        private void PlaceTower(Offer offer, Vector2Int cell, int paid)
        {
            BuildTower(offer, cell, paid, announce: true);
        }

        // PlaceTower keeps its three parameters (the Boot Camp play tests call it by name); a siege
        // defender comes through here with announce off.
        private void BuildTower(Offer offer, Vector2Int cell, int paid, bool announce)
        {
            // A free build uses its token up for good; HoneydewSpent is 0, so selling it refunds 0.
            int tokens = FreeBuildTokens;
            int spent = RecordPlacement(offer.Data, ref tokens, paid, FreeTokenTowerId);
            FreeBuildTokens = tokens;

            Tower tower = Instantiate(offer.Prefab, CellToWorld(cell), Quaternion.identity, transform);
            tower.Cell = cell;
            tower.ShopData = offer.Data;
            tower.HoneydewSpent = spent;
            tower.Removed += HandleTowerRemoved;
            _towers.Add(cell, tower);
            if (tower.TryGetComponent(out ITowerBuildStage stage))
            {
                tower.BeginBuild(stage.BuildSeconds);
            }

            // A siege defender is not the player's build: no build sound, no tutorial step, no run perks.
            if (announce)
            {
                TowerPlaced?.Invoke(tower);
            }

            // The ghost stays in hand for the next build. Opening the card now would put Upgrade
            // and Sell under the cursor, where the next build click would land on them.
            if (_selected < 0)
            {
                SelectTower(tower);
            }
        }

        // ---- Siege (the defenders are placed by a plan, not by the player) ----

        /// <summary>The towers this level sells, in number-key order. The siege's defence plan reads their prices.</summary>
        public IReadOnlyList<Offer> OfferList => _offers;

        /// <summary>The cells towers can stand on.</summary>
        public RectInt BuildArea => _buildArea;

        /// <summary>True when a tower could be built on <paramref name="cell"/>: on the map, off the road, nothing standing.</summary>
        public bool IsFree(Vector2Int cell)
        {
            return _buildArea.Contains(cell) && !_towers.ContainsKey(cell) && !IsOnPath(cell);
        }

        /// <summary>The world position of the middle of <paramref name="cell"/>.</summary>
        public Vector3 CellCenter(Vector2Int cell) => CellToWorld(cell);

        /// <summary>
        /// Builds offer <paramref name="offerIndex"/> on <paramref name="cell"/> for nothing, with the usual
        /// mound build. No wallet, no free build token, no selection: the siege's defence plan places the
        /// spellbound kingdom's towers through this. It does not raise <see cref="TowerPlaced"/>.
        /// Null when the offer or the cell cannot take a tower.
        /// </summary>
        public Tower PlaceFree(int offerIndex, Vector2Int cell)
        {
            if (offerIndex < 0 || offerIndex >= _offers.Count || _offers[offerIndex].Prefab == null || !IsFree(cell))
            {
                return null;
            }

            int tokens = FreeBuildTokens;
            FreeBuildTokens = 0;
            BuildTower(_offers[offerIndex], cell, paid: 0, announce: false);
            FreeBuildTokens = tokens;
            // PlaceTower opens the card of a tower built with nothing in hand; a defender is not the player's to open.
            SelectTower(null);
            return _towers.TryGetValue(cell, out Tower placed) ? placed : null;
        }

        private Vector2Int WorldToCell(Vector3 world)
        {
            return new Vector2Int(Mathf.FloorToInt(world.x / _cellSize), Mathf.FloorToInt(world.y / _cellSize));
        }

        private Vector3 CellToWorld(Vector2Int cell)
        {
            return new Vector3((cell.x + 0.5f) * _cellSize, (cell.y + 0.5f) * _cellSize, 0f);
        }
    }
}

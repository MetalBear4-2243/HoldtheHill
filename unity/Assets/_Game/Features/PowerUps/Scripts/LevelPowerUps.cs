using System;
using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Audio;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// The run's power-ups, in the level's gameplay scene. Rolls a drop when an enemy dies (through
    /// <see cref="EnemyRegistry.EnemyDied"/>, so Jason's enemy class is untouched), lets a click on
    /// the map collect a drop into the one <see cref="PowerUpSlot"/>, and carries out the slot when
    /// the HUD asks: Swarm Frenzy speeds every tower up through <see cref="TowerTempo"/> for a while;
    /// Royal Gift waits for a click on a standing tower and upgrades it for free; Royal Jelly heals
    /// the Queen; Sticky Flood slows and Acid Rain hurts every enemy on the map; Hard Shell keeps
    /// hazards off every tower for a while (<see cref="Tower.HazardImmuneUntil"/>).
    /// Which kinds may drop is asked of <see cref="PowerUpTeaching"/>. Every use shows a picture on
    /// what it touched and plays the settings' sound when there is one.
    /// A click it acts on claims <see cref="MapClick"/>, so the placer does not also build or select.
    /// </summary>
    // After the silverfish reader (-10), before the placer (0): one map click does one thing.
    [DefaultExecutionOrder(-5)]
    [DisallowMultipleComponent]
    public class LevelPowerUps : MonoBehaviour
    {
        [Tooltip("Drop chance, lifetimes, what each power-up does, and how they look.")]
        [SerializeField] private PowerUpSettings _settings;

        [Tooltip("The drop that appears where an enemy died.")]
        [SerializeField] private PowerUpPickup _pickupPrefab;

        [Tooltip("The level's placer, to find the tower a Royal Gift is aimed at.")]
        [SerializeField] private TowerPlacer _placer;

        [Tooltip("The game's actions asset. Uses its Gameplay map: Point, Place, Cancel.")]
        [SerializeField] private InputActionAsset _actions;

        [Tooltip("The level's Queen, healed by Royal Jelly. Found in the scene at Start when left empty.")]
        [SerializeField] private Queen _queen;

        [Tooltip("Drop chance for this level only, 0 to 1 (Boot Camp's power-up lesson uses 0.25). Below 0 uses the settings' chance.")]
        [SerializeField, Range(-1f, 1f)] private float _dropChanceOverride = -1f;

        private const int FxSortingOrder = 40;
        private const float BurstSeconds = 0.6f;

        private readonly List<BasicEnemy> _enemiesHit = new List<BasicEnemy>();
        private readonly List<PowerUpPickup> _pickups = new List<PowerUpPickup>();
        private readonly PowerUpSlot _slot = new PowerUpSlot();
        private System.Random _random;
        private Camera _camera;
        private InputActionMap _gameplay;
        private InputAction _point;
        private InputAction _place;
        private InputAction _cancel;
        private float _frenzyLeft;
        private PowerUpPickup _hoveredPickup;
        private bool _shellShown;

        /// <summary>Raised when the slot, the gift targeting or the frenzy state changes. The HUD listens.</summary>
        public event Action Changed;

        /// <summary>Raised when a Royal Gift was aimed at a tower already at its last level, so the HUD can say so.</summary>
        public event Action GiftRefused;

        /// <summary>Raised when a click lands on a drop while the slot is already full, so the HUD can say so.</summary>
        public event Action SlotFull;

        /// <summary>Raised when a kill (or a script) put a drop on the map.</summary>
        public event Action<PowerUpKind> Dropped;

        /// <summary>Raised when a drop was collected into the slot.</summary>
        public event Action<PowerUpKind> Collected;

        /// <summary>Raised when a power-up was used and has taken effect (for a Royal Gift: when the tower got it).</summary>
        public event Action<PowerUpKind> Used;

        /// <summary>The numbers and looks. The HUD reads icons from here.</summary>
        public PowerUpSettings Settings => _settings;

        /// <summary>The one slot.</summary>
        public PowerUpSlot Slot => _slot;

        /// <summary>True while a used Royal Gift waits for the player to click a tower.</summary>
        public bool PickingGiftTarget { get; private set; }

        /// <summary>Seconds of Swarm Frenzy left, or 0.</summary>
        public float FrenzySecondsLeft => _frenzyLeft;

        public bool FrenzyActive => _frenzyLeft > 0f;

        /// <summary>Seconds of Hard Shell left, or 0.</summary>
        public float ShellSecondsLeft => Mathf.Max(0f, Tower.HazardImmuneUntil - Time.time);

        public bool ShellActive => Tower.HazardImmune;

        /// <summary>The chance, 0 to 1, that a kill in this level drops a power-up.</summary>
        public float DropChance => _dropChanceOverride >= 0f ? _dropChanceOverride : (_settings != null ? _settings.DropChance : 0f);

        /// <summary>
        /// False while the run is paused or over: clicks and right-click then leave drops and the
        /// gift pick alone. The level's run sets it, as it does for the placer.
        /// </summary>
        public bool AcceptsInput { get; set; } = true;

        private void Awake()
        {
            _random = new System.Random();
            _camera = Camera.main;

            if (_actions == null)
            {
                Debug.LogError("PowerUps has no actions asset, so drops cannot be collected.", this);
                return;
            }

            _gameplay = _actions.FindActionMap("Gameplay", throwIfNotFound: true);
            _point = _gameplay.FindAction("Point", throwIfNotFound: true);
            _place = _gameplay.FindAction("Place", throwIfNotFound: true);
            _cancel = _gameplay.FindAction("Cancel", throwIfNotFound: true);
        }

        // Start, not Awake: it looks at another object.
        private void Start()
        {
            if (_queen == null)
            {
                _queen = FindAnyObjectByType<Queen>();
            }
        }

        private void OnEnable()
        {
            // A shell from the level before must not cover this one.
            Tower.HazardImmuneUntil = 0f;
            EnemyRegistry.EnemyDied += HandleEnemyDied;
            if (_gameplay != null)
            {
                _gameplay.Enable();
            }
        }

        private void OnDisable()
        {
            EnemyRegistry.EnemyDied -= HandleEnemyDied;
            if (_gameplay != null)
            {
                _gameplay.Disable();
            }

            // The level is going away; towers must not stay fast into the next one.
            if (_frenzyLeft > 0f)
            {
                _frenzyLeft = 0f;
                TowerTempo.FrenzyFactor = 1f;
            }

            Tower.HazardImmuneUntil = 0f;
        }

        private void HandleEnemyDied(BasicEnemy enemy)
        {
            if (enemy == null || _settings == null || _pickupPrefab == null)
            {
                return;
            }

            if (!RollDrop(_random.NextDouble(), out PowerUpKind kind))
            {
                return;
            }

            Drop(kind, enemy.transform.position);
        }

        /// <summary>
        /// One kill's roll: true, with the kind, when it drops. Weighted by the settings, and only
        /// among the kinds <see cref="PowerUpTeaching"/> allows (taught, and open in this fight).
        /// </summary>
        public bool RollDrop(double roll, out PowerUpKind kind)
        {
            kind = default;
            return _settings != null
                && PowerUpRule.RollDrop(roll, DropChance, _settings.Weights, PowerUpTeaching.Allows, out kind);
        }

        /// <summary>Puts a drop of <paramref name="kind"/> on the map at <paramref name="where"/>.</summary>
        public PowerUpPickup Drop(PowerUpKind kind, Vector3 where)
        {
            where.z = 0f;
            PowerUpPickup pickup = Instantiate(_pickupPrefab, where, Quaternion.identity, transform);
            pickup.Init(kind, _settings.PickupFor(kind), _settings.ColorFor(kind), _settings.DropLifetime,
                PowerUpStrings.Description(kind, _settings));
            PowerUpSettings.Look look = _settings.LookFor(kind);
            if (look != null && look.PickupFrames != null && look.PickupFrames.Length > 1
                && pickup.TryGetComponent(out HoldTheHill.Core.Animation.SpriteFlipbook shimmer))
            {
                shimmer.SetFrames(look.PickupFrames, look.FrameSeconds);
            }

            _pickups.Add(pickup);
            Dropped?.Invoke(kind);
            return pickup;
        }

        /// <summary>
        /// Puts a random allowed power-up straight into the slot (the map's "start with a power-up"
        /// tile). False when the slot is full or nothing is allowed.
        /// </summary>
        public bool GrantRandom()
        {
            if (_settings == null || !_slot.IsEmpty
                || !PowerUpRule.RollDrop(_random.NextDouble(), 1f, _settings.Weights, PowerUpTeaching.Allows, out PowerUpKind kind))
            {
                return false;
            }

            _slot.TryStore(kind);
            Collected?.Invoke(kind);
            Changed?.Invoke();
            return true;
        }

        private void Update()
        {
            TickFrenzy();
            TickShell();

            if (_gameplay == null || _camera == null || !AcceptsInput)
            {
                return;
            }

            // The drop under the pointer says what it does.
            Vector3 pointer = _camera.ScreenToWorldPoint(_point.ReadValue<Vector2>());
            pointer.z = 0f;
            Hover(PickupAt(pointer));

            // A tower taken in hand (a number key or a shop card) ends the gift pick, so one click
            // never both gifts and builds.
            bool towerInHand = _placer != null && _placer.Selected != null;
            if (PickingGiftTarget && (_cancel.WasPressedThisFrame() || towerInHand))
            {
                PickingGiftTarget = false;
                Changed?.Invoke();
            }

            // A click on the HUD (the slot itself, the card) is not a click on the map, and a click
            // that squashed a silverfish must not also collect the drop it may have left.
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!_place.WasPressedThisFrame() || overUi || MapClick.TakenThisFrame)
            {
                return;
            }

            ClickAt(pointer);
        }

        private void Hover(PowerUpPickup pickup)
        {
            if (pickup == _hoveredPickup)
            {
                return;
            }

            if (_hoveredPickup != null)
            {
                _hoveredPickup.SetHovered(false);
            }

            _hoveredPickup = pickup;
            if (_hoveredPickup != null)
            {
                _hoveredPickup.SetHovered(true);
            }
        }

        // The slot's countdown ends without an event of its own; tell the HUD when the shell drops.
        private void TickShell()
        {
            bool shell = Tower.HazardImmune;
            if (_shellShown && !shell)
            {
                Changed?.Invoke();
            }

            _shellShown = shell;
        }

        /// <summary>
        /// A left click on the map at <paramref name="world"/>. While a Royal Gift is waiting it goes
        /// to the tower clicked; otherwise it collects the drop clicked. A click that lands on a drop
        /// (even with the slot full) or, while gifting, on a tower claims <see cref="MapClick"/>, so the
        /// placer neither builds, pays nor changes the selection. True if the click was claimed.
        /// </summary>
        public bool ClickAt(Vector3 world)
        {
            if (PickingGiftTarget)
            {
                if (!GiftTowerAt(world))
                {
                    return false;
                }

                MapClick.Claim();
                return true;
            }

            if (PickupAt(world) == null)
            {
                return false;
            }

            MapClick.Claim();
            CollectAt(world);
            return true;
        }

        private void TickFrenzy()
        {
            if (_frenzyLeft <= 0f)
            {
                return;
            }

            _frenzyLeft -= Time.deltaTime;
            if (_frenzyLeft <= 0f)
            {
                _frenzyLeft = 0f;
                TowerTempo.FrenzyFactor = 1f;
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Collects the drop under <paramref name="world"/> into the slot. A full slot leaves the drop
        /// where it is and raises <see cref="SlotFull"/>. True if something was collected.
        /// </summary>
        public bool CollectAt(Vector3 world)
        {
            PowerUpPickup pickup = PickupAt(world);
            if (pickup == null)
            {
                return false;
            }

            if (!_slot.TryStore(pickup.Kind))
            {
                SlotFull?.Invoke();
                return false;
            }

            PowerUpKind kind = pickup.Kind;
            Vector3 where = pickup.transform.position;
            _pickups.Remove(pickup);
            Destroy(pickup.gameObject);
            Burst(kind, where, null, 0.5f, 1.4f);
            Play(_settings != null ? _settings.CollectSound : null);
            Collected?.Invoke(kind);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The first living drop a click at <paramref name="world"/> lands on, or null.</summary>
        public PowerUpPickup PickupAt(Vector3 world)
        {
            // Expired drops destroy themselves; drop their dead entries as they are met.
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                if (_pickups[i] == null)
                {
                    _pickups.RemoveAt(i);
                }
                else if (_pickups[i].Covers(world))
                {
                    return _pickups[i];
                }
            }

            return null;
        }

        /// <summary>
        /// The HUD slot was clicked. Royal Gift starts (or stops) waiting for a tower to be clicked;
        /// every other power-up takes effect at once. Nothing happens with an empty slot.
        /// </summary>
        public void Use()
        {
            if (_slot.Held == null)
            {
                return;
            }

            if (_slot.Held == PowerUpKind.RoyalGift)
            {
                PickingGiftTarget = !PickingGiftTarget;
                if (PickingGiftTarget && _placer != null)
                {
                    // Put the ghost away: a click that misses a tower must not build and pay for one.
                    _placer.Select(-1);
                }
                Changed?.Invoke();
                return;
            }

            PowerUpKind kind = _slot.Take().Value;
            Apply(kind);
            Play(_settings != null ? _settings.UseSound : null);
            Used?.Invoke(kind);
            Changed?.Invoke();
        }

        private void Apply(PowerUpKind kind)
        {
            if (_settings == null)
            {
                return;
            }

            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy:
                    StartFrenzy();
                    break;
                case PowerUpKind.RoyalJelly:
                    HealQueen();
                    break;
                case PowerUpKind.StickyFlood:
                    FloodEnemies();
                    break;
                case PowerUpKind.AcidRain:
                    RainOnEnemies();
                    break;
                case PowerUpKind.HardShell:
                    RaiseShell();
                    break;
            }
        }

        private void StartFrenzy()
        {
            // A second frenzy during the first restarts the clock rather than stacking the factor.
            _frenzyLeft = _settings.FrenzyDuration;
            TowerTempo.FrenzyFactor = _settings.FrenzyFireRateFactor;
            OnEveryTower(PowerUpKind.SwarmFrenzy, _settings.FrenzyDuration, 1.5f, Vector3.zero);
        }

        private void HealQueen()
        {
            if (_queen == null)
            {
                return;
            }

            _queen.Heal(_settings.JellyHeal);
            Burst(PowerUpKind.RoyalJelly, _queen.transform.position, _queen.transform, 0.8f, 2.6f);
        }

        private void FloodEnemies()
        {
            StatusEffectData slow = PowerUpRule.FloodEffect(_settings.FloodSlow, _settings.FloodDuration);
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy != null && enemy.IsActive)
                {
                    enemy.ApplyStatusEffect(slow);
                    Burst(PowerUpKind.StickyFlood, enemy.transform.position, enemy.transform, 0.4f, 1.2f);
                }
            }
        }

        private void RainOnEnemies()
        {
            // Collect first: a death removes the enemy from the registry while it is read.
            _enemiesHit.Clear();
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].IsActive)
                {
                    _enemiesHit.Add(enemies[i]);
                }
            }

            for (int i = 0; i < _enemiesHit.Count; i++)
            {
                Burst(PowerUpKind.AcidRain, _enemiesHit[i].transform.position, null, 0.4f, 1.2f);
                _enemiesHit[i].TakeDamage((double)_settings.RainDamage);
            }

            _enemiesHit.Clear();
        }

        private void RaiseShell()
        {
            Tower.HazardImmuneUntil = PowerUpRule.ShellUntil(Time.time, Tower.HazardImmuneUntil, _settings.ShellDuration);
            _shellShown = true;
            // The cap sits on the tower's head for as long as the shell lasts.
            OnEveryTower(PowerUpKind.HardShell, _settings.ShellDuration, 0.9f, new Vector3(0f, 0.35f, 0f));
        }

        // A picture on every standing tower for as long as the power-up runs.
        private void OnEveryTower(PowerUpKind kind, float seconds, float size, Vector3 offset)
        {
            IReadOnlyList<Tower> towers = TowerRegistry.All;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower != null)
                {
                    PowerUpFx fx = PowerUpFx.Spawn(kind, _settings.FxFor(kind), FxColor(kind), tower.transform.position + offset,
                        tower.transform, transform, seconds, size, size, lasting: true, FxSortingOrder);
                    Animate(fx, kind);
                }
            }
        }

        // A picture that grows and fades where the power-up landed.
        private void Burst(PowerUpKind kind, Vector3 where, Transform follow, float fromSize, float toSize)
        {
            if (_settings == null)
            {
                return;
            }

            where.z = 0f;
            PowerUpFx fx = PowerUpFx.Spawn(kind, _settings.FxFor(kind), FxColor(kind), where, follow, transform,
                BurstSeconds, fromSize, toSize, lasting: false, FxSortingOrder);
            Animate(fx, kind);
        }

        // Real effect art plays its own frames at its own pixel size instead of growing and fading.
        private void Animate(PowerUpFx fx, PowerUpKind kind)
        {
            PowerUpSettings.Look look = _settings.LookFor(kind);
            if (fx != null && look != null && look.FxFrames != null && look.FxFrames.Length > 0)
            {
                fx.SetFrames(look.FxFrames, look.FxFrameSeconds > 0f ? look.FxFrameSeconds : look.FrameSeconds);
            }
        }

        // See-through, so the tower or bug under the picture still shows.
        private Color FxColor(PowerUpKind kind)
        {
            Color color = _settings.ColorFor(kind);
            color.a *= 0.6f;
            return color;
        }

        private static void Play(SoundEffectSO sound)
        {
            if (sound != null && AudioManager.Current != null)
            {
                AudioManager.Current.PlayOneShot(sound);
            }
        }

        // True if the click landed on a tower, gifted or refused.
        private bool GiftTowerAt(Vector3 world)
        {
            Tower tower = _placer != null ? _placer.TowerAt(world) : null;
            if (tower == null)
            {
                // A click on empty ground keeps waiting; right-click (Cancel) gives up.
                return false;
            }

            if (!PowerUpRule.CanGift(tower.Level, tower.MaxLevel, TowerGate.OpenLevel(tower.ShopData != null ? tower.ShopData.Id : null)))
            {
                GiftRefused?.Invoke();
                return true;
            }

            tower.Upgrade();
            _slot.Take();
            PickingGiftTarget = false;
            Burst(PowerUpKind.RoyalGift, tower.transform.position, tower.transform, 0.6f, 2f);
            Play(_settings != null ? _settings.UseSound : null);
            Used?.Invoke(PowerUpKind.RoyalGift);
            Changed?.Invoke();
            return true;
        }
    }
}

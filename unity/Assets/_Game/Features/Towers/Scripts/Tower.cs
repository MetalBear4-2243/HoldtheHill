using System;
using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// A placed tower. Knows its grid cell, picks a target in range by its
    /// <see cref="TargetingPriority"/>, and attacks it on a cooldown: with a projectile when
    /// it has one, otherwise with a melee swing that hits every ground enemy in reach (or, with a
    /// cone set, every one in the cone toward the target: the Fire Ant's flames). Numbers
    /// live on the prefab variants, one set per level; <see cref="Upgrade"/> moves to the next set.
    /// </summary>
    /// <remarks>
    /// Towers that do something else in range (slow, lay mines) carry an <see cref="ITowerAbility"/>
    /// component that reads <see cref="Range"/> and <see cref="Damage"/>; such a tower, or one with
    /// no damage and no projectile, does not attack on its own.
    /// </remarks>
    public class Tower : MonoBehaviour
    {
        [Header("Range")]
        [Tooltip("How far this tower can reach, in world units.")]
        [SerializeField, Min(0f)] private float _range = 2.5f;

        [Header("Attack")]
        [Tooltip("Damage dealt per hit or per projectile. Zero with no projectile means the tower does not attack.")]
        [SerializeField, Min(0f)] private float _damage = 10f;

        [Tooltip("Seconds between attacks.")]
        [SerializeField, Min(0.05f)] private float _fireInterval = 1f;

        [Tooltip("Shot fired at the target. Leave empty for a melee tower that hits directly.")]
        [SerializeField] private Projectile _projectilePrefab;

        [Tooltip("Where shots leave the tower. Defaults to the tower itself.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("Melee only: 0 hits every ground enemy in reach. Above 0, only those inside a cone this many degrees wide, pointed at the target (the Fire Ant's flames).")]
        [SerializeField, Range(0f, 360f)] private float _coneDegrees;

        [Header("Targeting")]
        [Tooltip("Which enemy to attack when several are in range.")]
        [SerializeField] private TargetingPriority _priority = TargetingPriority.First;

        [Header("Upgrades")]
        [Tooltip("Levels 2 and 3, in order: what each costs and the numbers the tower has afterwards.")]
        [SerializeField] private TowerUpgrade[] _upgrades = new TowerUpgrade[0];

        [Tooltip("How much bigger the tower is drawn with each level, so an upgrade is visible.")]
        [SerializeField, Min(1f)] private float _scalePerLevel = 1.12f;

        [Header("Condition")]
        [Tooltip("How the sprite is tinted while burrowed: sunk into the ground, out of the fight.")]
        [SerializeField] private Color _burrowedTint = new Color(0.5f, 0.45f, 0.4f, 0.6f);

        [Tooltip("How the sprite is tinted while stunned by a hazard.")]
        [SerializeField] private Color _stunnedTint = new Color(0.55f, 0.7f, 1f, 1f);

        [Tooltip("How the sprite is tinted while a hazard makes the tower miss.")]
        [SerializeField] private Color _missingTint = new Color(1f, 0.85f, 0.45f, 1f);

        private readonly List<TargetPicker.Candidate> _candidates = new List<TargetPicker.Candidate>();
        private readonly List<BasicEnemy> _inRange = new List<BasicEnemy>();
        private readonly TowerCondition _condition = new TowerCondition();
        private readonly TowerRally _rally = new TowerRally();
        // A Mallet Drummer's scaffold: the same kind of timed factor as a rally, on the reach.
        private readonly TowerRally _scaffold = new TowerRally();
        // A Gas Sapper's order: the marked bug this tower turns on while it can reach it.
        private BasicEnemy _focus;
        private float _focusSeconds;
        private SpriteRenderer _sprite;
        private TowerStunRing _stunRing;
        private Color _baseColor = Color.white;
        private float _cooldown;
        private bool _hasAbility;
        private float _traitTempo = 1f;

        /// <summary>Raised after an upgrade, with the new level. The card and visuals listen.</summary>
        public event Action<int> Upgraded;

        /// <summary>Raised when the tower is burrowed or brought back up, with the new state.</summary>
        public event Action<bool> BurrowChanged;

        /// <summary>Raised just before a hazard removes the tower, so the placer can free its cell.</summary>
        public event Action<Tower> Removed;

        /// <summary>
        /// Raised the moment the tower attacks: a melee swing lands or a shot leaves. The attack
        /// animation lines its hit frame up with it.
        /// </summary>
        public event Action Attacked;

        /// <summary>
        /// Raised for each enemy a melee swing hits with real damage, before <see cref="Attacked"/>.
        /// The Crazy Ant's poison counts hits in a row with it.
        /// </summary>
        public event Action<BasicEnemy> HitEnemy;

        /// <summary>
        /// Raised for every enemy this tower hits with real damage: a melee hit (next to <see cref="HitEnemy"/>),
        /// a straight shot's hit and each victim of a lobbed shot's splash. The skill tree's on-hit
        /// perks (burn, chill) listen. Raised after the damage, so the enemy may already be dead.
        /// </summary>
        public event Action<BasicEnemy> HitAny;

        /// <summary>
        /// Raised when a tower that works through an ability uses it: the Carpenter Ant lays a mine,
        /// the Sap Ant's aura slows someone. The attack animation plays once for it.
        /// </summary>
        public event Action AbilityUsed;

        /// <summary>How far this tower can reach, in world units.</summary>
        public float Range => RangeFor(TowerId) * _scaffold.Factor;

        /// <summary>True while a Mallet Drummer's scaffold lengthens this tower's reach.</summary>
        public bool IsScaffolded => _scaffold.Active;

        /// <summary>The marked bug this tower was told to turn on (<see cref="Focus"/>), or null.</summary>
        public BasicEnemy FocusTarget => _focusSeconds > 0f && _focus != null && !_focus.IsDead ? _focus : null;

        /// <summary>
        /// This tower's reach as the tower <paramref name="towerId"/> would have it: the range preview
        /// asks the prefab (which has no shop data yet) with the card's TowerData name.
        /// </summary>
        public float RangeFor(string towerId) => Stats.Get(StatId.TowerRange, _range, towerId);

        private static float s_damageFactor = 1f;

        /// <summary>
        /// Multiplier on every tower's damage (the world map's owned-hex bonus). Never below 1. It is
        /// one source in the stat book, so it stacks with the skill tree's damage effects.
        /// </summary>
        public static float DamageFactor
        {
            get => s_damageFactor;
            set
            {
                s_damageFactor = Mathf.Max(1f, value);
                Stats.SetFactor(Stats.SourceCampaignDamage, StatId.TowerDamage, s_damageFactor);
            }
        }

        /// <summary>A base damage value with the global damage effects (campaign bonus included) applied.</summary>
        public static float ScaledDamage(float baseDamage) => Stats.Get(StatId.TowerDamage, baseDamage);

        // The stat book is rebuilt on every Play (Stats.ResetStatics); the mirror here follows it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDamageFactor()
        {
            s_damageFactor = 1f;
            HazardImmuneUntil = 0f;
        }

        /// <summary>
        /// The Hard Shell power-up: until this moment (<see cref="Time.time"/>) no tower can be stunned
        /// or made to miss, and the bird leaves them alone. 0 when no shell is up. The level's power-ups
        /// set it and put it back to 0 when the level goes away.
        /// </summary>
        public static float HazardImmuneUntil { get; set; }

        /// <summary>True while a Hard Shell covers the colony.</summary>
        public static bool HazardImmune => Time.time < HazardImmuneUntil;

        /// <summary>Damage dealt per hit, with the skill tree and the campaign bonus.</summary>
        public float Damage => Stats.Get(StatId.TowerDamage, _damage, TowerId);

        /// <summary>
        /// A support tower's strength (Raid Bugler, Mallet Drummer, Hearth Drummer, Gas Sapper): its level's damage
        /// number with only the skill tree effects aimed at this tower. Global damage effects and the map's damage
        /// bonus make attacks hit harder; they do not make a helper help more.
        /// </summary>
        public float SupportStrength => Stats.GetForTower(StatId.TowerDamage, _damage, TowerId);

        /// <summary>Seconds between attacks.</summary>
        public float FireInterval => _fireInterval;

        /// <summary>
        /// How fast this tower fires now, as one factor: the game's tempo (Swarm Frenzy, the skill tree)
        /// times a Matabele Ant's rally, times the tower's own trait (the Bivouac's pack). 1 is normal, 2 is twice as fast.
        /// </summary>
        public float FireRateFactor => TowerTempo.FireRateFactor * _rally.Factor * _traitTempo;

        /// <summary>
        /// A fire-rate factor from the tower's own trait (<see cref="PackTempo"/>: a Bivouac beside other
        /// Bivouacs). It multiplies with a rally, which is another tower's gift. Never below 1.
        /// </summary>
        public float TraitTempo
        {
            get => _traitTempo;
            set => _traitTempo = Mathf.Max(1f, value);
        }

        /// <summary>True while a Matabele Ant's ring speeds this tower up.</summary>
        public bool IsRallied => _rally.Active;

        /// <summary>Melee only: how wide the swing is, in degrees, pointed at the target. 0 is all round.</summary>
        public float ConeDegrees => Mathf.Min(360f, Stats.Get(StatId.FlameCone, _coneDegrees, TowerId));

        /// <summary>Seconds until the tower may attack again; zero when it is ready.</summary>
        public float CooldownRemaining => Mathf.Max(0f, _cooldown);

        /// <summary>Which grid cell this tower occupies.</summary>
        public Vector2Int Cell { get; set; }

        /// <summary>The shop entry this tower was bought from, for its name on the card. Set by the placer.</summary>
        public TowerData ShopData { get; set; }

        /// <summary>The TowerData asset name (for example "FireAnt"), the key tree modifiers target; null when not bought from the shop.</summary>
        public string TowerId => ShopData != null ? ShopData.Id : null;

        /// <summary>Every Honeydew paid for this tower so far: the build price plus each upgrade. The placer keeps it.</summary>
        public int HoneydewSpent { get; set; }

        /// <summary>Current level, from 1.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>The last level this tower can reach.</summary>
        public int MaxLevel => 1 + _upgrades.Length;

        /// <summary>The prefab's own range, before the stat book. The siege's defence plan reads it.</summary>
        public float BaseRange => _range;

        /// <summary>The prefab's own price of upgrade <paramref name="index"/> (0 = to level 2), or 0 past the last.</summary>
        public int BaseUpgradeCost(int index) => index >= 0 && index < _upgrades.Length ? _upgrades[index].Cost : 0;

        /// <summary>Honeydew for the next level, or 0 at the last level.</summary>
        public int NextUpgradeCost => Level < MaxLevel ? Stats.GetInt(StatId.TowerUpgradeCost, _upgrades[Level - 1].Cost, TowerId) : 0;

        /// <summary>Which enemy this tower prefers to attack. Set from the tower card.</summary>
        public TargetingPriority Priority
        {
            get => _priority;
            set => _priority = value;
        }

        /// <summary>The enemy being attacked this frame, or null.</summary>
        public BasicEnemy CurrentTarget { get; private set; }

        /// <summary>What is being done to this tower and what it may still do.</summary>
        public TowerCondition Condition => _condition;

        /// <summary>
        /// The burrow order. A burrowed tower does not act and is safe from the bird and the
        /// pesticide. Set from the tower card or the B key.
        /// </summary>
        public bool Burrowed
        {
            get => _condition.Burrowed;
            set
            {
                if (_condition.Burrowed == value)
                {
                    return;
                }

                _condition.Burrowed = value;
                CurrentTarget = null;
                RefreshTint();
                BurrowChanged?.Invoke(value);
            }
        }

        /// <summary>True when the tower may aim, fire, slow or lay mines. Companions check this.</summary>
        public bool CanAct => _condition.CanAct;

        public bool IsStunned => _condition.IsStunned;

        public bool IsMissing => _condition.IsMissing;

        /// <summary>True while a newly placed tower's mound is still going up: it does nothing yet.</summary>
        public bool IsBuilding => _condition.IsBuilding;

        /// <summary>A build began (<see cref="BeginBuild"/>), with its length in seconds.</summary>
        public event Action<float> BuildStarted;

        /// <summary>The build is over: the tower stands and fights.</summary>
        public event Action BuildFinished;

        /// <summary>The tower fired a shot (melee towers fire none).</summary>
        public event Action<Projectile> Fired;

        /// <summary>
        /// False for a melee or lobbed tower: it cannot reach a flying enemy (the wasp rule).
        /// Follows from how the tower attacks, so no prefab needs a flag.
        /// </summary>
        public bool ReachesFlying => TargetPicker.CanReach(
            enemyFlying: true, hasProjectile: _projectilePrefab != null,
            lobbed: _projectilePrefab != null && _projectilePrefab.IsLobbed);

        /// <summary>
        /// True when the tower picks its own targets, so its standing order (First / Last / Closest)
        /// matters. False for the Sap Ant's aura and the Carpenter Ant's mines. The card reads it.
        /// </summary>
        public bool UsesTargeting => Attacks;

        private bool Attacks => AttacksOnItsOwn(_hasAbility, Damage, _projectilePrefab != null);

        /// <summary>
        /// The attack rule: a tower with an <see cref="ITowerAbility"/> (a mine layer or a slow aura) does
        /// the work through it and only lends it its numbers; one with no damage and no projectile has nothing to hit with.
        /// </summary>
        public static bool AttacksOnItsOwn(bool hasAbility, float damage, bool hasProjectile)
        {
            return !hasAbility && (damage > 0f || hasProjectile);
        }

        private void Awake()
        {
            if (_muzzle == null)
            {
                _muzzle = transform;
            }

            _hasAbility = GetComponent<ITowerAbility>() != null;

            _sprite = GetComponentInChildren<SpriteRenderer>();
            if (_sprite != null)
            {
                _baseColor = _sprite.color;
            }
        }

        private void OnEnable()
        {
            TowerRegistry.Add(this);
        }

        private void OnDisable()
        {
            TowerRegistry.Remove(this);
        }

        private void Update()
        {
            bool wasBuilding = _condition.IsBuilding;
            if (_condition.Tick(Time.deltaTime))
            {
                RefreshTint();
            }

            if (wasBuilding && !_condition.IsBuilding)
            {
                BuildFinished?.Invoke();
            }

            _rally.Tick(Time.deltaTime);
            _scaffold.Tick(Time.deltaTime);
            if (_focusSeconds > 0f)
            {
                _focusSeconds -= Time.deltaTime;
            }

            _cooldown -= Time.deltaTime;

            // The Sap Ant and the Carpenter Ant work through their ability, so they never look for a
            // target of their own; nor does a tower that is stunned or burrowed.
            if (!_condition.CanAct || !Attacks)
            {
                CurrentTarget = null;
                return;
            }

            CurrentTarget = AcquireTarget();
            if (CurrentTarget == null || _cooldown > 0f)
            {
                return;
            }

            // The tower attacks (Swarm Frenzy's tempo and a rally apply here; MineLayer applies them to mines).
            _cooldown = TowerTempo.NextCooldown(_cooldown, _fireInterval, Time.deltaTime, FireRateFactor);
            Attack(CurrentTarget);
        }

        /// <summary>
        /// The placer built this tower just now: it does nothing for <paramref name="seconds"/> while its
        /// mound goes up (Nilly 12-06: the mound builds, then the tower appears). 0 or less does nothing.
        /// </summary>
        public void BeginBuild(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            _condition.Build(seconds);
            CurrentTarget = null;
            BuildStarted?.Invoke(seconds);
        }

        /// <summary>A hazard stuns the tower for <paramref name="seconds"/>: it does nothing meanwhile.</summary>
        public void Stun(float seconds)
        {
            if (HazardImmune)
            {
                return;
            }

            _condition.Stun(seconds);
            RefreshTint();

            // Made on the first stun, so no tower prefab has to carry one.
            if (_stunRing == null)
            {
                _stunRing = TowerStunRing.Attach(this, _sprite, _stunnedTint);
            }
        }

        /// <summary>
        /// A Matabele Ant's ring reaches this tower: it fires <paramref name="factor"/> times as fast for
        /// <paramref name="seconds"/>. Rallies do not stack; the strongest one on counts.
        /// </summary>
        public void Rally(float factor, float seconds)
        {
            _rally.Apply(factor, seconds);
        }

        /// <summary>
        /// A Mallet Drummer's scaffold reaches this tower: its range is <paramref name="factor"/> times as long
        /// for <paramref name="seconds"/>. Scaffolds do not stack; the strongest one on counts.
        /// </summary>
        public void Scaffold(float factor, float seconds)
        {
            _scaffold.Apply(factor, seconds);
        }

        /// <summary>
        /// A Gas Sapper's order: for <paramref name="seconds"/> this tower attacks <paramref name="enemy"/>
        /// before anything else, whenever it is in range and the tower can reach it. Its standing order
        /// (First / Last / Closest) picks again when the bug is gone or out of reach.
        /// </summary>
        public void Focus(BasicEnemy enemy, float seconds)
        {
            _focus = enemy;
            _focusSeconds = enemy != null ? Mathf.Max(0f, seconds) : 0f;
        }

        /// <summary>A hazard makes the tower miss for <paramref name="seconds"/>: it fires, to no effect.</summary>
        public void Miss(float seconds)
        {
            if (HazardImmune)
            {
                return;
            }

            _condition.Miss(seconds);
            RefreshTint();
        }

        /// <summary>A hazard takes the tower off the map. Tells the placer first, then destroys it.</summary>
        public void Remove()
        {
            Removed?.Invoke(this);
            Destroy(gameObject);
        }

        // One tint at a time, worst first, so every state is visible and not by colour alone:
        // a burrowed tower is also faded, a stunned one stops moving its target line.
        private void RefreshTint()
        {
            if (_sprite == null)
            {
                return;
            }

            Color tint = _condition.Burrowed ? _burrowedTint
                : _condition.IsStunned ? _stunnedTint
                : _condition.IsMissing ? _missingTint
                : Color.white;
            _sprite.color = _baseColor * tint;
        }

        /// <summary>
        /// Moves to the next level and takes its numbers. False at the last level. The caller
        /// (the placer) has already checked the price and paid.
        /// </summary>
        public bool Upgrade()
        {
            if (Level >= MaxLevel)
            {
                return false;
            }

            TowerUpgrade next = _upgrades[Level - 1];
            Level++;
            _range = next.Range;
            _damage = next.Damage;
            _fireInterval = next.FireInterval;
            transform.localScale *= _scalePerLevel;

            Upgraded?.Invoke(Level);
            return true;
        }

        /// <summary>Picks the best living enemy in range for this tower's priority, or null.</summary>
        public BasicEnemy AcquireTarget()
        {
            _inRange.Clear();
            _candidates.Clear();

            Vector3 here = transform.position;
            float rangeSqr = Range * Range;
            bool reachesFlying = ReachesFlying;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;

            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                // The wasp rule: a melee or lobbed tower does not even aim at a flyer.
                if (!reachesFlying && enemy is IFlyingEnemy flyer && flyer.IsFlying)
                {
                    continue;
                }

                Vector3 position = enemy.transform.position;
                float sqrDistance = (position - here).sqrMagnitude;
                if (sqrDistance > rangeSqr)
                {
                    continue;
                }

                _inRange.Add(enemy);
                _candidates.Add(new TargetPicker.Candidate
                {
                    PathProgress = TargetPicker.PathProgress(enemy.PathCoordinates, enemy.CurrentWaypointIndex, position),
                    SqrDistance = sqrDistance,
                });
            }

            int best = TargetPicker.PickWithFocus(_candidates, _priority, FocusIndex());
            return best >= 0 ? _inRange[best] : null;
        }

        // Where the bug this tower was told to turn on stands in this frame's in-range list, or -1.
        private int FocusIndex()
        {
            BasicEnemy focus = FocusTarget;
            return focus != null ? _inRange.IndexOf(focus) : -1;
        }

        private void Attack(BasicEnemy target)
        {
            // A missing tower goes through the motions; its hits carry no damage.
            float damage = _condition.HitsLand ? Damage : 0f;

            if (_projectilePrefab == null)
            {
                // A melee swing hits every ground enemy in reach (or in the cone toward the target), not
                // just the target. AcquireTarget filled the list this frame and left flyers out (the wasp
                // rule). A hit can kill and split a centipede; the list is a copy, so that is safe.
                Vector3 here = transform.position;
                Vector3 aim = target.transform.position - here;
                for (int i = 0; i < _inRange.Count; i++)
                {
                    BasicEnemy enemy = _inRange[i];
                    if (enemy == null || enemy.IsDead || !InCone(here, aim, enemy.transform.position, ConeDegrees))
                    {
                        continue;
                    }

                    enemy.TakeDamage(damage);
                    if (damage > 0f)
                    {
                        HitEnemy?.Invoke(enemy);
                        HitAny?.Invoke(enemy);
                    }
                }

                Attacked?.Invoke();
                return;
            }

            Projectile shot = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
            shot.Launch(target, damage, this);
            Fired?.Invoke(shot);
            Attacked?.Invoke();
        }

        /// <summary>
        /// The cone rule: true when <paramref name="point"/> lies within <paramref name="coneDegrees"/>
        /// (the whole width) of the direction <paramref name="aim"/> from <paramref name="from"/>, on the
        /// map's plane. A cone of 0 (or 360 and over) takes everything; so does a point on the tower itself.
        /// </summary>
        public static bool InCone(Vector3 from, Vector3 aim, Vector3 point, float coneDegrees)
        {
            if (coneDegrees <= 0f || coneDegrees >= 360f)
            {
                return true;
            }

            var toPoint = new Vector2(point.x - from.x, point.y - from.y);
            var forward = new Vector2(aim.x, aim.y);
            if (toPoint.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            return Vector2.Angle(forward, toPoint) <= coneDegrees * 0.5f;
        }

        /// <summary>A shot this tower fired hit <paramref name="enemy"/>: raises <see cref="HitAny"/>.</summary>
        public void RaiseHitAny(BasicEnemy enemy)
        {
            HitAny?.Invoke(enemy);
        }

        /// <summary>The tower's ability (mine layer, slow aura) tells the tower it acted, for the animation.</summary>
        public void ReportAbilityUsed()
        {
            AbilityUsed?.Invoke();
        }

        // Draws the range circle, and the current target, in the Scene view when the tower is selected.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _range);

            if (Application.isPlaying && CurrentTarget != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(transform.position, CurrentTarget.transform.position);
            }
        }
    }
}

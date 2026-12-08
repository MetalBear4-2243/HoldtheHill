using System;
using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// Plays a level's <see cref="TutorialScript"/>. Lives in the level's gameplay scene next to its
    /// <see cref="LevelRun"/>. It counts what the player does from the run's events and state, hands
    /// the counts to a <see cref="TutorialSequence"/>, holds the run clock while a gated step or a
    /// name card is up, and tells the HUD through <see cref="Changed"/>. The HUD lives in the UI
    /// scene, so it reaches the runner through <see cref="Current"/>, like it reaches the run.
    /// </summary>
    /// <remarks>
    /// A step holds the game only the first time its lesson is ever shown: the runner writes each
    /// finished lesson into the save file through <see cref="Lessons"/>, and a lesson found there
    /// shows for a few seconds with nothing held. It also keeps the level's locked towers out of the
    /// player's hand and drops the level's promised power-ups.
    /// </remarks>
    // After LevelRun (100), so the run's clock and the spawner's waves exist in Start.
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public class TutorialRunner : MonoBehaviour
    {
        [Tooltip("The lessons this level plays.")]
        [SerializeField] private TutorialScript _script;

        [Tooltip("The level's run: its clock, spawner, wallet, placer and Queen.")]
        [SerializeField] private LevelRun _run;

        [Tooltip("The level's camera, so the HUD pointer can mark map points and towers.")]
        [SerializeField] private Camera _worldCamera;

        private static TutorialRunner s_current;

        private TutorialSequence _sequence;
        private TutorialCounters _counters;
        private bool _hadPlacement;
        private int _lastLevelSum;
        private int _lastTowerCount;
        private int _lastBurrowed;
        private int _lastOrderSum;
        private Tower _newestTower;
        private bool _lastFast;
        private EnemySpawner _spawner;
        private Queen _queen;
        private TowerPlacer _placer;
        private LevelPowerUps _powerUps;
        private readonly List<PowerUpPickup> _pickupBuffer = new List<PowerUpPickup>();
        private int _lastDrops;
        private bool _lastSlotFull;
        private int _promised;
        private bool _ended;
        private float _lessonTime;

        /// <summary>The runner of the level being played, or null.</summary>
        public static TutorialRunner Current => s_current;

        /// <summary>Raised when a step shows or ends, and with null when the runner goes away.</summary>
        public static event Action<TutorialRunner> Changed;

        /// <summary>The step on screen, or null.</summary>
        public TutorialStep CurrentStep => _ended ? null : _sequence?.Current;

        /// <summary>True while the step on screen holds the game still.</summary>
        public bool Holding => !_ended && _sequence != null && _sequence.Holding;

        /// <summary>The share of a read-only countdown left (1 to 0), or 0 when the step isn't counting down.</summary>
        public float ReadLeft => _ended || _sequence == null ? 0f : _sequence.ReadLeft;

        /// <summary>True under the pause menu or the result panel; the HUD hides the lesson then.</summary>
        public bool RunPaused => _run != null && _run.Clock != null && _run.Clock.Paused;

        /// <summary>The level's camera, for the pointer.</summary>
        public Camera WorldCamera => _worldCamera;

        /// <summary>The level's placer: the selected tower and the newest one, for the pointer.</summary>
        public TowerPlacer Placer => _placer;

        /// <summary>The level's run, for the pointer (its power-ups).</summary>
        public LevelRun Run => _run;

        /// <summary>The tower built last that still stands, or null.</summary>
        public Tower NewestTower
        {
            get
            {
                if (_newestTower == null && _placer != null)
                {
                    foreach (KeyValuePair<Vector2Int, Tower> pair in _placer.Towers)
                    {
                        _newestTower = pair.Value;
                    }
                }

                return _newestTower;
            }
        }

        /// <summary>A standing tower that picks its own targets (the newest if it does), or null.</summary>
        public Tower AimingTower
        {
            get
            {
                Tower newest = NewestTower;
                if (newest != null && newest.UsesTargeting)
                {
                    return newest;
                }

                if (_placer != null)
                {
                    foreach (KeyValuePair<Vector2Int, Tower> pair in _placer.Towers)
                    {
                        if (pair.Value != null && pair.Value.UsesTargeting)
                        {
                            return pair.Value;
                        }
                    }
                }

                return null;
            }
        }

        /// <summary>The counts so far, for tests and the dev console.</summary>
        public TutorialCounters Counters => _counters;

        /// <summary>The level's lessons.</summary>
        public TutorialScript Script => _script;

        /// <summary>
        /// True when this level shows <paramref name="tower"/>'s card but does not sell it yet;
        /// <paramref name="taughtIn"/> is then the title of the level that teaches it.
        /// </summary>
        public bool IsLocked(TowerData tower, out string taughtIn)
        {
            taughtIn = null;
            if (_script == null || tower == null)
            {
                return false;
            }

            for (int i = 0; i < _script.Locked.Count; i++)
            {
                if (_script.Locked[i].Tower == tower)
                {
                    taughtIn = _script.Locked[i].TaughtIn;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True when one of this level's steps teaches the lesson or card <paramref name="key"/>, so the
        /// Queen's line comes from the step (with its pointer) and is not said a second time.
        /// </summary>
        public bool Teaches(string key)
        {
            if (_script == null || string.IsNullOrEmpty(key))
            {
                return false;
            }

            for (int i = 0; i < _script.Steps.Count; i++)
            {
                TutorialStep step = _script.Steps[i];
                if (step == null)
                {
                    continue;
                }

                if (step.LessonId == key)
                {
                    return true;
                }

                bool named = step.Trigger == TutorialTrigger.EnemyFirstSeen || step.Trigger == TutorialTrigger.HazardWarning
                    || step.Trigger == TutorialTrigger.PowerUpHeld;
                if (named && LessonStrings.KeyFor(step.Key) == key)
                {
                    return true;
                }
            }

            return false;
        }

        private void Start()
        {
            if (_run == null || _script == null)
            {
                Debug.LogError("The tutorial runner needs its Level Run and Tutorial Script.", this);
                enabled = false;
                return;
            }

            _sequence = new TutorialSequence(_script.Steps, gatesOn: true, Lessons.IsSeen);
            _sequence.StepEnded += HandleStepEnded;
            _counters.Flags = Lessons.RunFlags;
            _spawner = _run.Spawner;
            _queen = _run.Queen;
            _placer = _run.Placer;
            _powerUps = _run.PowerUps;

            if (_spawner != null)
            {
                _spawner.onWaveStarted.AddListener(HandleWaveStarted);
                _spawner.onWaveCleared.AddListener(HandleWaveCleared);
            }

            if (_queen != null)
            {
                _queen.OnHealthChanged += HandleQueenHealth;
            }

            if (_placer != null)
            {
                _placer.TowerPlaced += HandleTowerPlaced;
            }

            EnemyRegistry.EnemyDied += HandleEnemyDied;
            _run.Finished += HandleRunFinished;
            _lastFast = _run.Clock.Fast;

            s_current = this;
            Tick();
            Changed?.Invoke(this);
        }

        private void OnDestroy()
        {
            if (_spawner != null)
            {
                _spawner.onWaveStarted.RemoveListener(HandleWaveStarted);
                _spawner.onWaveCleared.RemoveListener(HandleWaveCleared);
            }

            if (_queen != null)
            {
                _queen.OnHealthChanged -= HandleQueenHealth;
            }

            if (_placer != null)
            {
                _placer.TowerPlaced -= HandleTowerPlaced;
            }

            if (_sequence != null)
            {
                _sequence.StepEnded -= HandleStepEnded;
            }

            EnemyRegistry.EnemyDied -= HandleEnemyDied;
            if (_run != null)
            {
                _run.Finished -= HandleRunFinished;
            }

            if (s_current == this)
            {
                s_current = null;
                Changed?.Invoke(null);
            }
        }

        private void Update()
        {
            if (_sequence != null)
            {
                _lessonTime = AdvanceLessonTime(_lessonTime, Time.unscaledDeltaTime, RunPaused);
                Tick();
            }
        }

        /// <summary>
        /// The lessons' clock: real time, so a held game still counts toward give-up timers, but
        /// stopped under the pause menu, where the HUD hides the lesson. A timed tip so never runs
        /// out (and is never remembered as seen) while nobody can see it.
        /// </summary>
        public static float AdvanceLessonTime(float lessonTime, float unscaledDelta, bool paused)
        {
            return paused || unscaledDelta <= 0f ? lessonTime : lessonTime + unscaledDelta;
        }

        private void Tick()
        {
            ReadState();

            if (_sequence.Tick(_counters, _lessonTime))
            {
                if (CurrentStep != null)
                {
                    Debug.Log($"[Tutorial] Step {CurrentStep.Id}");
                }

                Changed?.Invoke(this);
            }

            bool hold = (_sequence.Holding || Lessons.CardOpen) && _run.Outcome == RunOutcome.Playing;
            _run.Clock.SetHeld(hold);
        }

        // The run raises no event for these, so they are read each frame: a few field reads and one
        // walk over the standing towers (a dozen at most), no allocation.
        private void ReadState()
        {
            _counters.CardOpen = Lessons.CardOpen;

            if (_run.Wallet != null && _run.Wallet.Honeydew != null)
            {
                _counters.Honeydew = _run.Wallet.Honeydew.Amount;
            }

            if (_placer != null)
            {
                ReadPlacer();
            }

            if (_powerUps != null)
            {
                ReadPowerUps();
            }

            int silverfish = 0;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] is SilverfishEnemy)
                {
                    silverfish++;
                }
            }

            _counters.SilverfishAlive = silverfish;

            bool fast = _run.Clock.Fast;
            if (fast != _lastFast)
            {
                _counters.SpeedToggles++;
                _lastFast = fast;
            }
        }

        private void ReadPlacer()
        {
            TowerPlacer.Offer? inHand = _placer.Selected;
            bool placing = inHand.HasValue;

            // A locked tower can still be asked for with its number key; put it straight back.
            if (placing && IsLocked(inHand.Value.Data, out _))
            {
                _placer.Select(-1);
                placing = false;
            }

            if (placing && !_hadPlacement)
            {
                _counters.PlacementsStarted++;
            }

            _hadPlacement = placing;

            int levelSum = 0;
            int count = 0;
            int burrowed = 0;
            int orderSum = 0;
            bool canUpgrade = false;
            bool canAim = false;
            bool belowTop = false;
            foreach (KeyValuePair<Vector2Int, Tower> pair in _placer.Towers)
            {
                Tower tower = pair.Value;
                if (tower == null)
                {
                    continue;
                }

                levelSum += tower.Level - 1;
                count++;
                burrowed += tower.Burrowed ? 1 : 0;
                orderSum += (int)tower.Priority;
                canAim |= tower.UsesTargeting;
                belowTop |= tower.Level < tower.MaxLevel;
                canUpgrade |= tower.Level < tower.MaxLevel && tower.NextUpgradeCost <= _counters.Honeydew;
            }

            // A held upgrade lesson must not wait on an upgrade that can't happen.
            _counters.UpgradeBlocked = !canUpgrade;
            _counters.CanChangeOrder = canAim;
            _counters.AllTowersAtTop = !belowTop;
            _counters.TowersStanding = count;
            _counters.TowersBurrowed = burrowed;

            // A tower that left takes its levels with it; only a rise is an upgrade.
            if (count < _lastTowerCount)
            {
                _counters.Sells += _lastTowerCount - count;
            }
            else if (levelSum > _lastLevelSum)
            {
                _counters.Upgrades += levelSum - _lastLevelSum;
            }

            if (count == _lastTowerCount)
            {
                if (burrowed > _lastBurrowed)
                {
                    _counters.Burrows += burrowed - _lastBurrowed;
                }
                else if (burrowed < _lastBurrowed)
                {
                    _counters.Unburrows += _lastBurrowed - burrowed;
                }

                if (orderSum != _lastOrderSum)
                {
                    _counters.OrderChanges++;
                }
            }

            _lastLevelSum = levelSum;
            _lastTowerCount = count;
            _lastBurrowed = burrowed;
            _lastOrderSum = orderSum;
        }

        private void ReadPowerUps()
        {
            int drops = DropsOnMap(_powerUps, _pickupBuffer);
            if (drops > _lastDrops)
            {
                _counters.PowerUpsDropped += drops - _lastDrops;
            }

            _lastDrops = drops;
            _counters.DropsOnMap = drops;

            bool full = !_powerUps.Slot.IsEmpty;
            if (full && !_lastSlotFull)
            {
                _counters.PowerUpsCollected++;
            }
            else if (!full && _lastSlotFull)
            {
                _counters.PowerUpsUsed++;
            }

            _lastSlotFull = full;
            _counters.SlotFull = full;
        }

        /// <summary>
        /// The drops lying on the map: the pickups under <paramref name="powerUps"/>. Not its child
        /// count, which also holds each drop's name tag and every live power-up effect.
        /// </summary>
        public static int DropsOnMap(LevelPowerUps powerUps, List<PowerUpPickup> buffer)
        {
            if (powerUps == null)
            {
                return 0;
            }

            powerUps.GetComponentsInChildren(false, buffer);
            int count = buffer.Count;
            buffer.Clear();
            return count;
        }

        private void HandleStepEnded(TutorialStep step)
        {
            if (step != null && !string.IsNullOrEmpty(step.LessonId))
            {
                Lessons.MarkSeen(step.LessonId);
            }
        }

        private void HandleWaveStarted(int wave, int total)
        {
            _counters.WavesStarted = Mathf.Max(_counters.WavesStarted, wave);
        }

        private void HandleWaveCleared(int wave)
        {
            _counters.WavesCleared = Mathf.Max(_counters.WavesCleared, wave);
        }

        private void HandleEnemyDied(BasicEnemy enemy)
        {
            _counters.Kills++;
            if (enemy is SilverfishEnemy)
            {
                _counters.Squashes++;
            }

            DropPromised(enemy);
        }

        // The level's promised power-ups: one at a kill, while nothing is held and nothing lies waiting.
        private void DropPromised(BasicEnemy enemy)
        {
            if (enemy == null || _powerUps == null || _script.PromisedDrops == null || _promised >= _script.PromisedDrops.Count)
            {
                return;
            }

            bool waiting = DropsOnMap(_powerUps, _pickupBuffer) > 0;
            if (waiting || !_powerUps.Slot.IsEmpty || _powerUps.FrenzyActive)
            {
                return;
            }

            if (Enum.TryParse(_script.PromisedDrops[_promised], out PowerUpKind kind))
            {
                _powerUps.Drop(kind, enemy.transform.position);
            }

            _promised++;
        }

        private void HandleQueenHealth(double current, double max)
        {
            if (current < max)
            {
                _counters.QueenHurt = true;
            }
        }

        private void HandleTowerPlaced(Tower tower)
        {
            _counters.TowersBuilt++;
            _newestTower = tower;
            if (tower != null && tower.ShopData != null)
            {
                Lessons.RaiseFlag("built:" + tower.ShopData.name);
            }
        }

        private void HandleRunFinished(RunOutcome outcome)
        {
            _ended = true;
            _run.Clock.SetHeld(false);
            enabled = false;
            Changed?.Invoke(this);
        }

        // Domain reload is on, but clearing keeps Play mode safe if that ever changes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_current = null;
            Changed = null;
        }
    }
}

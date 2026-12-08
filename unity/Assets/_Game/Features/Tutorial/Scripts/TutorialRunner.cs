using System;
using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// Plays a level's <see cref="TutorialScript"/>. Lives in the level's gameplay scene next to its
    /// <see cref="LevelRun"/>. It counts what the player does from the run's events and state, hands
    /// the counts to a <see cref="TutorialSequence"/>, holds the run clock while a gated step is up,
    /// and tells the HUD through <see cref="Changed"/>. The HUD lives in the UI scene, so it reaches
    /// the runner through <see cref="Current"/>, like it reaches the run.
    /// </summary>
    /// <remarks>
    /// Gates only hold the first time through: once the level is in the save file as won, lines
    /// still show but nothing waits.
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
        private Tower _newestTower;
        private bool _lastFast;
        private EnemySpawner _spawner;
        private Queen _queen;
        private TowerPlacer _placer;
        private bool _ended;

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

        /// <summary>The counts so far, for tests and the dev console.</summary>
        public TutorialCounters Counters => _counters;

        private void Start()
        {
            if (_run == null || _script == null)
            {
                Debug.LogError("The tutorial runner needs its Level Run and Tutorial Script.", this);
                enabled = false;
                return;
            }

            _sequence = new TutorialSequence(_script.Steps, GatesOn());
            _spawner = _run.Spawner;
            _queen = _run.Queen;
            _placer = _run.Placer;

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
                Tick();
            }
        }

        private void Tick()
        {
            ReadState();

            if (_sequence.Tick(_counters, Time.unscaledTime))
            {
                if (CurrentStep != null)
                {
                    Debug.Log($"[Tutorial] Step {_sequence.Index + 1}: {CurrentStep.Id}");
                }

                Changed?.Invoke(this);
            }

            bool hold = _sequence.Holding && _run.Outcome == RunOutcome.Playing;
            _run.Clock.SetHeld(hold);
        }

        // The run raises no event for these, so they are read each frame: a few field reads and one
        // walk over the standing towers (a dozen at most), no allocation.
        private void ReadState()
        {
            if (_run.Wallet != null && _run.Wallet.Honeydew != null)
            {
                _counters.Honeydew = _run.Wallet.Honeydew.Amount;
            }

            if (_placer != null)
            {
                bool placing = _placer.Selected.HasValue;
                if (placing && !_hadPlacement)
                {
                    _counters.PlacementsStarted++;
                }

                _hadPlacement = placing;

                int levelSum = 0;
                int count = 0;
                bool canUpgrade = false;
                foreach (KeyValuePair<Vector2Int, Tower> pair in _placer.Towers)
                {
                    Tower tower = pair.Value;
                    if (tower != null)
                    {
                        levelSum += tower.Level - 1;
                        count++;
                        canUpgrade |= tower.Level < tower.MaxLevel && tower.NextUpgradeCost <= _counters.Honeydew;
                    }
                }

                // A held upgrade lesson must not wait on an upgrade that can't happen.
                _counters.UpgradeBlocked = !canUpgrade;

                // A tower that left takes its levels with it; only a rise is an upgrade.
                if (count < _lastTowerCount)
                {
                    _counters.Sells += _lastTowerCount - count;
                }
                else if (levelSum > _lastLevelSum)
                {
                    _counters.Upgrades += levelSum - _lastLevelSum;
                }

                _lastLevelSum = levelSum;
                _lastTowerCount = count;
            }

            bool fast = _run.Clock.Fast;
            if (fast != _lastFast)
            {
                _counters.SpeedToggles++;
                _lastFast = fast;
            }
        }

        private bool GatesOn()
        {
            string levelId = SceneLoader.Current != null ? SceneLoader.Current.OpenLevelId : null;
            if (string.IsNullOrEmpty(levelId))
            {
                return true;
            }

            LevelRecord record = SaveStore.Data.FindLevel(levelId);
            return record == null || !record.completed;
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

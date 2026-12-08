using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Moon Queen, the campaign's last boss: a <see cref="RhinoBeetleEnemy"/> (so she has the
    /// regrowing shield) who swaps phase on a clock (<see cref="MoonPhaseCycle"/>). Full Moon: shield
    /// up, walking, and the bugs near her move faster. New Moon: shield gone, she stands still and
    /// calls Moon Ants. New Moon is the player's opening. The tell: the boss bar names the phase,
    /// each phase is a sprite state, <see cref="PhaseProgress"/> runs like a clock for her crown, and
    /// a dark veil lies over the map during New Moon.
    /// </summary>
    public class MoonQueenBoss : RhinoBeetleEnemy, IBossBarSource
    {
        public const string FullMoonState = "FullMoon";
        public const string NewMoonState = "NewMoon";

        [Header("Phases")]
        [Tooltip("Seconds a Full Moon lasts: shield up, walking, bugs near her hurry.")]
        [SerializeField, Min(0.1f)] private float _fullMoonSeconds = 12f;

        [Tooltip("Seconds a New Moon lasts: shield down, standing still.")]
        [SerializeField, Min(0.1f)] private float _newMoonSeconds = 4f;

        [Header("New Moon: summons")]
        [Tooltip("The enemy she calls at each New Moon (Enemy_MoonAnt).")]
        [SerializeField] private BasicEnemy _summonPrefab;

        [Tooltip("How many she calls at each New Moon.")]
        [SerializeField, Min(0)] private int _summonCount = 4;

        [Tooltip("Radius of the ring around her the summons appear on.")]
        [SerializeField, Min(0f)] private float _summonRingRadius = 0.9f;

        [Header("Full Moon: hurry")]
        [Tooltip("Bugs this close to her move faster during Full Moon.")]
        [SerializeField, Min(0f)] private float _hasteRadius = 3f;

        [Tooltip("How much faster they move. 1.3 means 30 percent faster.")]
        [SerializeField, Min(1f)] private float _hasteFactor = 1.3f;

        [Tooltip("Seconds between checks of who is near her.")]
        [SerializeField, Min(0.05f)] private float _hasteCheckSeconds = 0.25f;

        [Header("New Moon tell")]
        [Tooltip("Optional: a dark square sprite on a child, laid over the whole map during New Moon.")]
        [SerializeField] private SpriteRenderer _veil;

        [Tooltip("World size of the veil; the map is 20 by 10 units around the origin.")]
        [SerializeField] private Vector2 _veilSize = new Vector2(40f, 24f);

        private readonly List<BasicEnemy> _hurried = new List<BasicEnemy>();
        private MoonPhaseCycle _cycle;
        private EnemySpriteStates _states;
        private EnemySpawner _spawner;
        private float _hasteTimer;
        private bool _entered;

        /// <summary>The phase clock, for tests and the look.</summary>
        public MoonPhaseCycle Cycle
        {
            get
            {
                if (_cycle == null)
                {
                    _cycle = new MoonPhaseCycle(_fullMoonSeconds, _newMoonSeconds);
                }
                return _cycle;
            }
        }

        /// <summary>Her phase now.</summary>
        public MoonPhase Phase => Cycle.Phase;

        /// <summary>How far through this phase she is, 0 to 1: her crown fills and empties with it.</summary>
        public float PhaseProgress => Cycle.Progress;

        /// <summary>The bugs her Full Moon is hurrying right now.</summary>
        public IReadOnlyList<BasicEnemy> Hurried => _hurried;

        /// <summary>She changed phase.</summary>
        public event Action<MoonPhase> PhaseChanged;

        /// <summary>Moon Ants appeared beside her; the number is how many.</summary>
        public event Action<int> Summoned;

        /// <inheritdoc />
        public string BossName => BossStrings.MoonQueen;

        /// <inheritdoc />
        public string PhaseText => Phase == MoonPhase.NewMoon ? BossStrings.MoonNew : BossStrings.MoonFull;

        /// <inheritdoc />
        public float HealthFraction => MaxHealth > 0.0 ? (float)(CurrentHealth / MaxHealth) : 0f;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
            if (_veil != null)
            {
                _veil.enabled = false;
            }
        }

        protected override void Start()
        {
            base.Start();

            // Once, as she walks in: her summons are counted by the level's spawner when there is one.
            _spawner = FindAnyObjectByType<EnemySpawner>();
            _entered = true;
            BossBars.Add(this);
            if (_states != null)
            {
                _states.Play(FullMoonState);
            }
        }

        protected override void OnDisable()
        {
            ReleaseHurried();
            if (_entered)
            {
                _entered = false;
                BossBars.Remove(this);
            }
            base.OnDisable();
        }

        protected override void Update()
        {
            if (IsActive && Cycle.Tick(Time.deltaTime))
            {
                EnterPhase();
            }

            // The base regrows the shield first; during New Moon it is knocked flat again.
            base.Update();
            if (!IsActive)
            {
                return;
            }

            if (Phase == MoonPhase.NewMoon)
            {
                AntlionDig.HoldDown(Shield);
                return;
            }

            _hasteTimer -= Time.deltaTime;
            if (_hasteTimer <= 0f)
            {
                _hasteTimer = _hasteCheckSeconds;
                RefreshHurried(EnemyRegistry.All);
            }
        }

        // She stands still during New Moon.
        protected override void TraversePath()
        {
            if (Phase == MoonPhase.NewMoon)
            {
                return;
            }
            base.TraversePath();
        }

        private void EnterPhase()
        {
            bool newMoon = Phase == MoonPhase.NewMoon;
            if (newMoon)
            {
                ReleaseHurried();
                AntlionDig.HoldDown(Shield);
                Summon(_summonCount);
            }
            else
            {
                _hasteTimer = 0f;
            }

            if (_veil != null)
            {
                if (newMoon)
                {
                    SpriteStretch.Cover(_veil.transform, Vector3.zero, _veilSize.x, _veilSize.y);
                }
                _veil.enabled = newMoon;
            }

            if (_states != null)
            {
                _states.Play(newMoon ? NewMoonState : FullMoonState);
            }
            PhaseChanged?.Invoke(Phase);
        }

        /// <summary>
        /// Speeds up the living bugs of <paramref name="enemies"/> within her reach, and lets go of
        /// the ones that have left it or died. Each bug is sped up once, however often this runs.
        /// </summary>
        public void RefreshHurried(IReadOnlyList<BasicEnemy> enemies)
        {
            Vector3 here = transform.position;
            for (int i = _hurried.Count - 1; i >= 0; i--)
            {
                BasicEnemy bug = _hurried[i];
                if (bug == null || !bug.IsActive)
                {
                    _hurried.RemoveAt(i);
                    continue;
                }

                Vector3 offset = bug.transform.position - here;
                if (!MoonPhaseCycle.Hastens(false, true, offset.x, offset.y, _hasteRadius))
                {
                    SpeedBoost.Remove(bug, _hasteFactor);
                    _hurried.RemoveAt(i);
                }
            }

            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy bug = enemies[i];
                if (bug == null || _hurried.Contains(bug))
                {
                    continue;
                }

                Vector3 offset = bug.transform.position - here;
                if (MoonPhaseCycle.Hastens(bug == this, bug.IsActive, offset.x, offset.y, _hasteRadius))
                {
                    // Recorded as a boost, so a centipede that splits while hurried gives its
                    // children its own speed, not hers.
                    SpeedBoost.Apply(bug, _hasteFactor);
                    _hurried.Add(bug);
                }
            }
        }

        /// <summary>Gives every hurried bug its own speed back.</summary>
        public void ReleaseHurried()
        {
            for (int i = 0; i < _hurried.Count; i++)
            {
                BasicEnemy bug = _hurried[i];
                if (bug != null)
                {
                    SpeedBoost.Remove(bug, _hasteFactor);
                }
            }
            _hurried.Clear();
        }

        // On a ring around her, on her road and walking on to her next waypoint, in her scene.
        private void Summon(int count)
        {
            if (count <= 0 || _summonPrefab == null)
            {
                return;
            }

            Transform parent = transform.parent;
            Vector3 here = transform.position;
            for (int i = 0; i < count; i++)
            {
                QueenMantisSummonRule.RingOffset(i, count, _summonRingRadius, out float x, out float y);
                BasicEnemy ant = Instantiate(_summonPrefab, here + new Vector3(x, y, 0f), Quaternion.identity, parent);
                if (parent == null)
                {
                    SceneManager.MoveGameObjectToScene(ant.gameObject, gameObject.scene);
                }

                // Set before its Start looks for a path of its own.
                if (PathCoordinates.Count > 0)
                {
                    ant.SetPath(PathCoordinates, CurrentWaypointIndex, teleportToStart: false);
                }

                // Counted, and on the World Map scaled like every other enemy of the fight (not
                // like the champion she is).
                if (_spawner != null)
                {
                    _spawner.TrackSummonedEnemy(ant.gameObject);
                }
            }
            Summoned?.Invoke(count);
        }
    }
}

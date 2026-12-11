using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Stag Beetle, the Garden's boss: a <see cref="BasicEnemy"/> that lowers its antlers and
    /// charges (<see cref="StagBeetleCharge"/>). It walks, winds up standing still, runs a stretch of
    /// road at several times its speed taking only a share of each hit, then stands winded. The
    /// tell: during the wind-up a line shows the road it will charge down, the boss bar names each
    /// phase, and each phase is a sprite state (<see cref="WindUpState"/>, <see cref="ChargeState"/>,
    /// <see cref="WindedState"/>).
    /// </summary>
    public class StagBeetleBoss : BasicEnemy, IBossBarSource
    {
        public const string WindUpState = "Windup";
        public const string ChargeState = "Charge";
        public const string WindedState = "Winded";

        [Header("Charge")]
        [Tooltip("Seconds it walks between charges.")]
        [SerializeField, Min(0.1f)] private float _walkSeconds = 9f;

        [Tooltip("Seconds it stands with its antlers down before it charges. The warning.")]
        [SerializeField, Min(0f)] private float _windUpSeconds = 1.2f;

        [Tooltip("Road covered by one charge, in tiles (one tile is one world unit).")]
        [SerializeField, Min(0f)] private float _chargeDistance = 4f;

        [Tooltip("Its speed while charging, as a multiple of its walking speed.")]
        [SerializeField, Min(1f)] private float _chargeSpeedFactor = 3f;

        [Tooltip("The share of each hit that lands while it charges. 0.4 means it takes 40 percent.")]
        [SerializeField, Range(0f, 1f)] private float _chargeDamageShare = 0.4f;

        [Tooltip("Seconds it stands winded after a charge. The player's opening.")]
        [SerializeField, Min(0f)] private float _windedSeconds = 2.5f;

        [Header("Charge path tell")]
        [Tooltip("Square sprites on child objects, one per straight of the charge path, shown during the wind-up.")]
        [SerializeField] private SpriteRenderer[] _chargeLine = Array.Empty<SpriteRenderer>();

        [Tooltip("Width of the charge path line in world units.")]
        [SerializeField, Min(0.02f)] private float _chargeLineWidth = 0.3f;

        private readonly List<Vector3> _ahead = new List<Vector3>(4);
        private StagBeetleCharge _charge;
        private EnemySpriteStates _states;
        private bool _entered;
        private bool _fast;

        /// <summary>The charge rule, for tests and the look.</summary>
        public StagBeetleCharge Charge
        {
            get
            {
                if (_charge == null)
                {
                    _charge = new StagBeetleCharge(_walkSeconds, _windUpSeconds, _chargeDistance, _chargeSpeedFactor, _chargeDamageShare, _windedSeconds);
                }
                return _charge;
            }
        }

        /// <summary>It began a new phase.</summary>
        public event Action<StagBeetlePhase> PhaseChanged;

        /// <inheritdoc />
        public string BossName => BossStrings.StagBeetle;

        /// <inheritdoc />
        public string PhaseText
        {
            get
            {
                switch (Charge.Phase)
                {
                    case StagBeetlePhase.WindUp: return BossStrings.StagWindUp;
                    case StagBeetlePhase.Charging: return BossStrings.StagCharging;
                    case StagBeetlePhase.Winded: return BossStrings.StagWinded;
                    default: return BossStrings.StagWalking;
                }
            }
        }

        /// <inheritdoc />
        public float HealthFraction => MaxHealth > 0.0 ? (float)(CurrentHealth / MaxHealth) : 0f;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
            ShowChargeLine(false);
        }

        protected override void Start()
        {
            base.Start();
            _entered = true;
            BossBars.Add(this);
        }

        protected override void OnDisable()
        {
            if (_entered)
            {
                _entered = false;
                BossBars.Remove(this);
            }
            base.OnDisable();
        }

        protected override void Update()
        {
            if (IsActive && Charge.Tick(Time.deltaTime))
            {
                EnterPhase();
            }

            Vector3 before = transform.position;
            base.Update();

            if (!IsActive || Charge.Phase != StagBeetlePhase.Charging)
            {
                return;
            }

            // A stun or freeze mid-charge ends it: it is winded at once and takes full damage, instead
            // of standing in its charge (taking 40%) until the effect wears off and it runs on.
            if (Charge.Hold(SpeedMultiplier) || Charge.Advance(Vector3.Distance(before, transform.position)))
            {
                EnterPhase();
            }
        }

        // It stands still while it winds up and while it is winded.
        protected override void TraversePath()
        {
            if (Charge.SpeedFactor <= 0f)
            {
                return;
            }
            base.TraversePath();
        }

        /// <inheritdoc />
        public override void TakeDamage(double damageAmount)
        {
            if (damageAmount <= 0.0 || !IsActive)
            {
                return;
            }

            base.TakeDamage(Charge.Hit(damageAmount));
        }

        private void EnterPhase()
        {
            StagBeetlePhase phase = Charge.Phase;

            // The charge multiplies whatever speed it has, so a speed-up from elsewhere is kept.
            bool fast = phase == StagBeetlePhase.Charging;
            if (fast != _fast)
            {
                _fast = fast;
                _moveSpeed = fast ? _moveSpeed * Charge.ChargeSpeedFactor : _moveSpeed / Charge.ChargeSpeedFactor;
            }

            ShowChargeLine(phase == StagBeetlePhase.WindUp);
            if (_states != null)
            {
                _states.Play(phase == StagBeetlePhase.WindUp ? WindUpState
                    : phase == StagBeetlePhase.Charging ? ChargeState
                    : phase == StagBeetlePhase.Winded ? WindedState
                    : EnemySpriteStates.Walk);
            }
            PhaseChanged?.Invoke(phase);
        }

        // One square per straight of the road it is about to run down.
        private void ShowChargeLine(bool show)
        {
            int straights = 0;
            if (show)
            {
                PathAhead.Points(_pathCoordinates, transform.position, _currentWaypointIndex, Charge.ChargeDistance, _ahead);
                straights = _ahead.Count - 1;
            }

            for (int i = 0; i < _chargeLine.Length; i++)
            {
                SpriteRenderer line = _chargeLine[i];
                if (line == null)
                {
                    continue;
                }

                bool used = i < straights;
                line.enabled = used;
                if (used)
                {
                    SpriteStretch.Between(line.transform, _ahead[i], _ahead[i + 1], _chargeLineWidth);
                }
            }
        }
    }
}

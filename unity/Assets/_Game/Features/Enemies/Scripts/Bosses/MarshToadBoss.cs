using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Marsh Toad, the Swamp's boss: a <see cref="BasicEnemy"/> whose tongue plucks ants off
    /// their mounds (<see cref="MarshToadTongue"/>). Every few seconds it marks the nearest unburrowed
    /// tower in reach, and when the mark runs out it swallows that tower: a long stun. Burrowing the
    /// marked tower in time makes the tongue miss. The tell: a tongue line creeps to the marked tower,
    /// a ring sits on it, and the boss bar reads "Tongue: burrow!".
    /// </summary>
    public class MarshToadBoss : BasicEnemy, IBossBarSource
    {
        public const string TongueState = "Tongue";
        public const string SwallowState = "Swallow";

        [Header("Tongue")]
        [Tooltip("Seconds between tongue attacks.")]
        [SerializeField, Min(0.1f)] private float _tongueInterval = 8f;

        [Tooltip("Seconds a tower stays marked before it is swallowed. The warning: time to burrow it.")]
        [SerializeField, Min(0f)] private float _markSeconds = 1.5f;

        [Tooltip("Towers this close can be marked.")]
        [SerializeField, Min(0.1f)] private float _tongueReach = 3f;

        [Tooltip("Seconds a swallowed tower stays stunned.")]
        [SerializeField, Min(0f)] private float _swallowStunSeconds = 6f;

        [Header("Tongue tell")]
        [Tooltip("A square sprite on a child, stretched from the toad towards the marked tower.")]
        [SerializeField] private SpriteRenderer _tongueLine;

        [Tooltip("A ring sprite on a child, drawn around the marked tower.")]
        [SerializeField] private SpriteRenderer _targetRing;

        [Tooltip("Width of the tongue line in world units.")]
        [SerializeField, Min(0.02f)] private float _tongueWidth = 0.16f;

        [Tooltip("Radius of the ring on the marked tower in world units.")]
        [SerializeField, Min(0.1f)] private float _targetRingRadius = 0.6f;

        private MarshToadTongue _tongue;
        private EnemySpriteStates _states;
        private Tower _marked;
        private bool _entered;

        /// <summary>The tongue rule, for tests and the look.</summary>
        public MarshToadTongue Tongue
        {
            get
            {
                if (_tongue == null)
                {
                    _tongue = new MarshToadTongue(_tongueInterval, _markSeconds);
                }
                return _tongue;
            }
        }

        /// <summary>The tower the tongue is on its way to; null when none is marked.</summary>
        public Tower Marked => _marked;

        /// <summary>A tower was marked: the player has the mark time to burrow it.</summary>
        public event Action<Tower> TowerMarked;

        /// <summary>The marked tower was swallowed (stunned).</summary>
        public event Action<Tower> TowerSwallowed;

        /// <summary>The tongue came back empty: the marked tower burrowed or was gone.</summary>
        public event Action TongueMissed;

        /// <inheritdoc />
        public string BossName => BossStrings.MarshToad;

        /// <inheritdoc />
        public string PhaseText => Tongue.IsMarking ? BossStrings.ToadTongue : BossStrings.ToadWalking;

        /// <inheritdoc />
        public float HealthFraction => MaxHealth > 0.0 ? (float)(CurrentHealth / MaxHealth) : 0f;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
            ShowTell(false);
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
            base.Update();
            if (!IsActive)
            {
                return;
            }

            switch (Tongue.Tick(Time.deltaTime))
            {
                case MarshToadTongueStep.Mark:
                    Mark(NearestTower(TowerRegistry.All));
                    break;
                case MarshToadTongueStep.Swallow:
                    Swallow();
                    break;
            }

            if (!Tongue.IsMarking)
            {
                return;
            }

            // Sold or taken by a bird while marked: nothing left to swallow.
            if (_marked == null)
            {
                Tongue.LoseMark();
                EndMark(swallowed: false);
                TongueMissed?.Invoke();
                return;
            }

            DrawTell();
        }

        /// <summary>The nearest tower of <paramref name="towers"/> the tongue may mark, or null.</summary>
        public Tower NearestTower(IReadOnlyList<Tower> towers)
        {
            Tower nearest = null;
            float nearestSqr = float.PositiveInfinity;
            Vector3 here = transform.position;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower == null)
                {
                    continue;
                }

                Vector3 offset = tower.transform.position - here;
                float sqr = offset.x * offset.x + offset.y * offset.y;
                if (sqr < nearestSqr && MarshToadTongue.CanMark(tower.Burrowed, offset.x, offset.y, _tongueReach))
                {
                    nearest = tower;
                    nearestSqr = sqr;
                }
            }
            return nearest;
        }

        private void Mark(Tower tower)
        {
            _marked = tower;
            Tongue.Marked(tower != null);
            if (tower == null)
            {
                return;
            }

            if (_states != null)
            {
                _states.Play(TongueState);
            }
            ShowTell(true);
            DrawTell();
            TowerMarked?.Invoke(tower);
        }

        private void Swallow()
        {
            Tower tower = _marked;
            bool gone = tower == null;
            bool lands = MarshToadTongue.SwallowLands(gone, !gone && tower.Burrowed);
            EndMark(swallowed: lands);

            if (lands)
            {
                tower.Stun(_swallowStunSeconds);
                TowerSwallowed?.Invoke(tower);
            }
            else
            {
                TongueMissed?.Invoke();
            }
        }

        private void EndMark(bool swallowed)
        {
            _marked = null;
            ShowTell(false);
            if (_states != null)
            {
                _states.Play(swallowed ? SwallowState : EnemySpriteStates.Walk);
            }
        }

        private void ShowTell(bool show)
        {
            if (_tongueLine != null)
            {
                _tongueLine.enabled = show;
            }

            if (_targetRing != null)
            {
                _targetRing.enabled = show;
            }
        }

        // The tongue creeps out over the mark, so its tip reaches the tower as the mark runs out.
        private void DrawTell()
        {
            Vector3 here = transform.position;
            Vector3 there = _marked.transform.position;
            if (_tongueLine != null)
            {
                SpriteStretch.Between(_tongueLine.transform, here, Vector3.Lerp(here, there, Mathf.Max(0.15f, Tongue.MarkProgress)), _tongueWidth);
            }

            if (_targetRing != null)
            {
                SpriteStretch.Around(_targetRing.transform, there, _targetRingRadius);
            }
        }
    }
}

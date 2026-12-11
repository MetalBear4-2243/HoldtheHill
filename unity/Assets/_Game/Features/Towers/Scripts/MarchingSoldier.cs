using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The soldier the Sabre Soldier's post sends out: it walks down the road toward where the bugs
    /// come from, bites the first ground bug it meets with the tower's damage, and is spent. It turns
    /// back into the earth when it has marched its distance or reached the road's start. A flyer passes
    /// over it. Nothing can hurt it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class MarchingSoldier : MonoBehaviour
    {
        [Tooltip("Walking speed along the road, in world units per second.")]
        [SerializeField, Min(0.1f)] private float _speed = 2.2f;

        [Tooltip("A ground bug this close is bitten, in world units.")]
        [SerializeField, Min(0.05f)] private float _biteRadius = 0.45f;

        [Header("Look")]
        [Tooltip("The walk loop (the kingdom's knight, facing east).")]
        [SerializeField] private Sprite[] _walkFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each walk frame shows.")]
        [SerializeField, Min(0.01f)] private float _frameSeconds = 0.1f;

        [Tooltip("Seconds one step takes: the soldier leans to the other side and its legs swap on each step.")]
        [SerializeField, Min(0.02f)] private float _stepSeconds = 0.16f;

        [Tooltip("How far it leans on each step, in degrees.")]
        [SerializeField, Range(0f, 30f)] private float _stepLean = 8f;

        private SpriteRenderer _renderer;
        private float _heading;
        private IReadOnlyList<Vector3> _road;
        private int _nextIndex;
        private double _damage;
        private Tower _source;
        private float _left;
        private float _clock;
        private bool _done;

        /// <summary>Raised once when the soldier is spent: true when it bit a bug, false when it marched out.</summary>
        public event System.Action<MarchingSoldier, bool> Done;

        public float Speed => _speed;
        public float BiteRadius => _biteRadius;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Sends the soldier off from where it stands, which is on <paramref name="road"/> just before
        /// waypoint <paramref name="nextIndex"/>: back along the road for at most <paramref name="distance"/>.
        /// </summary>
        public void March(IReadOnlyList<Vector3> road, int nextIndex, double damage, Tower source, float distance)
        {
            _road = road;
            _nextIndex = nextIndex;
            _damage = damage;
            _source = source;
            _left = distance;
        }

        private void Update()
        {
            if (_done)
            {
                return;
            }

            BasicEnemy met = FirstInReach();
            if (met != null)
            {
                met.TakeDamage(_damage);
                if (_source != null && _damage > 0.0)
                {
                    _source.RaiseHitAny(met);
                }

                Finish(true);
                return;
            }

            float step = Mathf.Min(_speed * Time.deltaTime, _left);
            Vector3 before = transform.position;
            transform.position = RoadSpots.StepBack(_road, before, ref _nextIndex, step, out bool atStart);
            _left -= step;

            Vector3 moved = transform.position - before;
            if (moved.sqrMagnitude > 0.0000001f)
            {
                _heading = Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg;
            }

            _clock += Time.deltaTime;
            // The two-frame step: the art has no walk row, so the body leans left and right of its heading and
            // the picture is mirrored across it, which swaps the legs.
            bool left = StepIsLeft(_clock, _stepSeconds);
            transform.rotation = Quaternion.Euler(0f, 0f, _heading + (left ? _stepLean : -_stepLean));
            _renderer.flipY = left;
            if (_walkFrames.Length > 0)
            {
                _renderer.sprite = _walkFrames[(int)(_clock / _frameSeconds) % _walkFrames.Length];
            }

            if (atStart || _left <= 0.0001f)
            {
                Finish(false);
            }
        }

        /// <summary>Which foot is forward at a time: the left on every second step.</summary>
        public static bool StepIsLeft(float clock, float stepSeconds)
        {
            return stepSeconds > 0f && ((int)(clock / stepSeconds) & 1) == 1;
        }

        private BasicEnemy FirstInReach()
        {
            Vector3 here = transform.position;
            float radiusSqr = _biteRadius * _biteRadius;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (Mine.Reaches(enemy) && enemy.IsActive && ((Vector2)(enemy.transform.position - here)).sqrMagnitude <= radiusSqr)
                {
                    return enemy;
                }
            }

            return null;
        }

        private void Finish(bool bit)
        {
            _done = true;
            Done?.Invoke(this, bit);
            Destroy(gameObject);
        }
    }
}

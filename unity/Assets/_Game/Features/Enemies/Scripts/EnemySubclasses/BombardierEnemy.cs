using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Bombardier Beetle: a <see cref="BasicEnemy"/> whose chemical tank bursts when it is
    /// killed, stunning every unburrowed tower within its blast radius (<see cref="BombardierBlast"/>).
    /// Reaching the Queen does not set it off. The tell: it plays <see cref="HotState"/> as its
    /// health drops, then <see cref="SwellState"/> with a ring showing the blast radius.
    /// </summary>
    public class BombardierEnemy : BasicEnemy
    {
        /// <summary>The sprite state once it is hurt: the abdomen glows.</summary>
        public const string HotState = "WalkHot";

        /// <summary>The sprite state once it is primed: about to blow, the ring shows.</summary>
        public const string SwellState = "Swell";

        [Header("Blast")]
        [Tooltip("Towers this close are stunned when it dies, unless they are burrowed.")]
        [SerializeField, Min(0.1f)] private float _blastRadius = 1.6f;

        [Tooltip("Seconds the towers caught in the blast stay stunned.")]
        [SerializeField, Min(0f)] private float _stunSeconds = 2.5f;

        [Tooltip("At or under this share of its health it starts to glow.")]
        [SerializeField, Range(0f, 1f)] private float _hotShare = 0.7f;

        [Tooltip("At or under this share of its health the blast ring shows.")]
        [SerializeField, Range(0f, 1f)] private float _primedShare = 0.4f;

        [Tooltip("A ring sprite one world unit across on a child, shown at the blast radius once primed.")]
        [SerializeField] private SpriteRenderer _blastRing;

        [Tooltip("Colour of the ring that bursts out when it dies.")]
        [SerializeField] private Color _burstColor = new Color(1f, 0.55f, 0.1f, 0.9f);

        [Tooltip("Seconds the burst ring takes to grow and fade.")]
        [SerializeField, Min(0.05f)] private float _burstSeconds = 0.45f;

        private EnemySpriteStates _states;

        /// <summary>Towers this close are stunned when it dies.</summary>
        public float BlastRadius => _blastRadius;

        /// <summary>Seconds the towers caught in the blast stay stunned.</summary>
        public float StunSeconds => _stunSeconds;

        /// <summary>True once it is weak enough that the blast ring shows.</summary>
        public bool IsPrimed => BombardierBlast.Primed(CurrentHealth, MaxHealth, _primedShare);

        /// <summary>It burst; the number is how many towers the blast stunned.</summary>
        public event Action<int> Burst;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
            if (_blastRing != null)
            {
                _blastRing.enabled = false;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (!IsActive)
            {
                return;
            }

            bool primed = IsPrimed;
            if (_blastRing != null && _blastRing.enabled != primed)
            {
                // Sized as it shows, so a beetle scaled up after it spawned still draws the true radius.
                SpriteStretch.Around(_blastRing.transform, transform.position, _blastRadius);
                _blastRing.enabled = primed;
            }

            if (_states != null)
            {
                _states.Play(primed ? SwellState
                    : BombardierBlast.Primed(CurrentHealth, MaxHealth, _hotShare) ? HotState
                    : EnemySpriteStates.Walk);
            }
        }

        /// <inheritdoc />
        protected override void Die()
        {
            if (!IsActive)
            {
                return;
            }

            int stunned = StunTowersAround(TowerRegistry.All);
            if (_blastRing != null)
            {
                EnemyBurstRing.Spawn(_blastRing.sprite, _blastRing, transform.position, _blastRadius, _burstColor, _burstSeconds, gameObject.scene);
            }
            Burst?.Invoke(stunned);

            base.Die();
        }

        /// <summary>Stuns every tower of <paramref name="towers"/> the blast catches. Returns how many.</summary>
        public int StunTowersAround(IReadOnlyList<Tower> towers)
        {
            int stunned = 0;
            Vector3 here = transform.position;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower == null)
                {
                    continue;
                }

                Vector3 offset = tower.transform.position - here;
                if (BombardierBlast.Catches(tower.Burrowed, offset.x, offset.y, _blastRadius))
                {
                    tower.Stun(_stunSeconds);
                    stunned++;
                }
            }
            return stunned;
        }
    }
}

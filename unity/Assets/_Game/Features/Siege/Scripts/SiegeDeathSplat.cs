using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// The Sap Carrier's last gift: when it dies, every tower within reach is gummed up and misses
    /// for a few seconds (<see cref="Tower.Miss"/>).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BasicEnemy))]
    public class SiegeDeathSplat : MonoBehaviour
    {
        [Tooltip("Towers this close to the dying ant are gummed.")]
        [SerializeField, Min(0.1f)] private float _radius = 1.5f;

        [Tooltip("Seconds the towers miss.")]
        [SerializeField, Min(0.1f)] private float _missSeconds = 2.5f;

        private BasicEnemy _owner;

        public float Radius => _radius;
        public float MissSeconds => _missSeconds;

        /// <summary>Raised with the number of towers gummed, for effects and tests.</summary>
        public event System.Action<int> Splatted;

        private void Awake()
        {
            _owner = GetComponent<BasicEnemy>();
        }

        private void OnEnable()
        {
            _owner.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            _owner.OnDied -= HandleDied;
        }

        private void HandleDied(BasicEnemy enemy)
        {
            Splatted?.Invoke(Splat(transform.position, TowerRegistry.All));
        }

        /// <summary>Gums every tower of <paramref name="towers"/> within the radius of <paramref name="at"/>. Returns how many.</summary>
        public int Splat(Vector3 at, IReadOnlyList<Tower> towers)
        {
            int hit = 0;
            float squared = _radius * _radius;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower != null && (tower.transform.position - at).sqrMagnitude <= squared)
                {
                    tower.Miss(_missSeconds);
                    hit++;
                }
            }

            return hit;
        }
    }
}

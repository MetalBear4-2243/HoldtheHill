using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Sabre Soldier: it does not strike from where it stands. While bugs are on the map it sends a
    /// <see cref="MarchingSoldier"/> from the road point nearest it (which must be in its range) down
    /// the road to meet them; the soldier bites the first bug it meets with the tower's damage. One
    /// soldier is out at a time; when it is spent the next marches after the tower's cooldown.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class SoldierPost : MonoBehaviour, ITowerAbility
    {
        [Tooltip("The soldier sent down the road.")]
        [SerializeField] private MarchingSoldier _soldierPrefab;

        [Tooltip("How far down the road a soldier marches before it gives up, in world units.")]
        [SerializeField, Min(0.5f)] private float _marchDistance = 7f;

        [Tooltip("The road soldiers walk. Found automatically if left empty.")]
        [SerializeField] private EnemyPath _path;

        private Tower _tower;
        private MarchingSoldier _out;
        private float _cooldown;

        public float MarchDistance => _marchDistance;

        /// <summary>The soldier on the road now, or null.</summary>
        public MarchingSoldier Soldier => _out;

        /// <summary>Soldiers sent so far.</summary>
        public int Sent { get; private set; }

        /// <summary>The rule: a soldier marches when the post is ready, none is out, a bug is on the map and the road is in reach.</summary>
        public static bool Sends(bool ready, bool soldierOut, int bugsOnMap, float roadDistance, float range)
        {
            return ready && !soldierOut && bugsOnMap > 0 && roadDistance <= range;
        }

        private void Awake()
        {
            _tower = GetComponent<Tower>();
        }

        private void Start()
        {
            if (_path == null)
            {
                _path = FindAnyObjectByType<EnemyPath>();
            }
        }

        private void OnDestroy()
        {
            if (_out != null)
            {
                _out.Done -= HandleDone;
                Destroy(_out.gameObject);
            }
        }

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            bool ready = _cooldown <= 0f && _tower.CanAct && !_tower.IsMissing && _soldierPrefab != null && _path != null;
            if (!ready || _out != null || EnemyRegistry.All.Count == 0)
            {
                return;
            }

            IReadOnlyList<Vector3> road = _path.Waypoints;
            if (!RoadSpots.Nearest(road, transform.position, out Vector3 from, out int next, out float distance)
                || !Sends(ready, _out != null, EnemyRegistry.All.Count, distance, _tower.Range))
            {
                return;
            }

            // Not a child of the tower: it walks the road on its own.
            _out = Instantiate(_soldierPrefab, from, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(_out.gameObject, gameObject.scene);
            _out.March(road, next, _tower.Damage, _tower, _marchDistance);
            _out.Done += HandleDone;
            Sent++;
            _tower.ReportAbilityUsed();
        }

        private void HandleDone(MarchingSoldier soldier, bool bit)
        {
            soldier.Done -= HandleDone;
            _out = null;
            // The same tempo as a tower's own cooldown, so a rally or the Swarm Frenzy musters faster.
            _cooldown = _tower.FireInterval / _tower.FireRateFactor;
        }
    }
}

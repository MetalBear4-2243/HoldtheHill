using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Oak Doorkeeper: keeps a few <see cref="Barricade"/>s standing on the stretch of road inside
    /// the tower's range, laying a new one on the tower's cooldown whenever one has broken. Each
    /// barricade's splinters carry the tower's damage at the time it was laid. They go when the tower goes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class BarricadeLayer : MonoBehaviour, ITowerAbility
    {
        [Tooltip("The barricade laid on the road.")]
        [SerializeField] private Barricade _barricadePrefab;

        [Tooltip("How many of this tower's barricades can stand at once.")]
        [SerializeField, Min(1)] private int _maxBarricades = 2;

        [Tooltip("Gap in world units between the candidate spots sampled along the road.")]
        [SerializeField, Min(0.1f)] private float _spotSpacing = 0.5f;

        [Tooltip("A new barricade is not laid closer than this to one already standing, in world units.")]
        [SerializeField, Min(0f)] private float _minGap = 0.9f;

        [Tooltip("The road barricades go on. Found automatically if left empty.")]
        [SerializeField] private EnemyPath _path;

        private readonly List<Vector3> _spots = new List<Vector3>();
        private readonly List<Barricade> _standing = new List<Barricade>();
        private Tower _tower;
        private float _cooldown;
        private float _spotsRange = -1f;

        public int MaxBarricades => _maxBarricades;

        /// <summary>The barricades standing now.</summary>
        public IReadOnlyList<Barricade> Standing => _standing;

        /// <summary>Points on the road inside range where a barricade may go. Empty if none.</summary>
        public IReadOnlyList<Vector3> Spots => _spots;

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

            CollectSpots();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _standing.Count; i++)
            {
                if (_standing[i] != null)
                {
                    _standing[i].Broken -= HandleBroken;
                    Destroy(_standing[i].gameObject);
                }
            }
        }

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            // An upgrade or a scaffold lengthens the reach: more of the road is in it.
            if (!Mathf.Approximately(_spotsRange, _tower.Range))
            {
                CollectSpots();
            }

            if (_cooldown > 0f || !_tower.CanAct || _tower.IsMissing || _barricadePrefab == null || _spots.Count == 0
                || _standing.Count >= _maxBarricades)
            {
                return;
            }

            // A few tries for a spot clear of the barricades already standing; none this time means try again next frame.
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector3 spot = _spots[Random.Range(0, _spots.Count)];
                if (ClearOfOthers(spot))
                {
                    _cooldown = _tower.FireInterval / _tower.FireRateFactor;
                    Lay(spot);
                    return;
                }
            }
        }

        private bool ClearOfOthers(Vector3 spot)
        {
            float gapSqr = _minGap * _minGap;
            for (int i = 0; i < _standing.Count; i++)
            {
                if (_standing[i] != null && ((Vector2)(_standing[i].transform.position - spot)).sqrMagnitude < gapSqr)
                {
                    return false;
                }
            }

            return true;
        }

        private void Lay(Vector3 spot)
        {
            // Not a child of the tower: an upgrade scales the tower, which would push it off the road.
            Barricade barricade = Instantiate(_barricadePrefab, spot, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(barricade.gameObject, gameObject.scene);
            Vector3 direction = Vector3.right;
            if (_path != null && RoadSpots.Nearest(_path.Waypoints, spot, out _, out int next, out _))
            {
                direction = RoadSpots.Direction(_path.Waypoints, next);
            }

            barricade.Arm(_tower.Damage, _tower, direction);
            barricade.Broken += HandleBroken;
            _standing.Add(barricade);
            _tower.ReportAbilityUsed();
        }

        private void HandleBroken(Barricade barricade)
        {
            barricade.Broken -= HandleBroken;
            _standing.Remove(barricade);
        }

        private void CollectSpots()
        {
            _spotsRange = _tower.Range;
            RoadSpots.Collect(_path != null ? _path.Waypoints : null, transform.position, _spotsRange, _spotSpacing, _spots);
        }
    }
}

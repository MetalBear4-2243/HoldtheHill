using System;
using System.Collections.Generic;
using HoldTheHill.Features.WorldMap;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Specialized subclass of <see cref="BasicEnemy"/> representing a Centipede enemy.
    /// When defeated, it splits into 2 smaller enemies with half of the parent's maximum health and damage
    /// (the Wolf Spider sets <c>_childrenPerSplit</c> to 4 and a Spiderling split prefab that keeps its own numbers).
    /// The newly spawned enemies continue to split upon reaching 0 HP until they only have 1 HP.
    /// Can also be constrained by a "splits remaining" counter (-1 for infinite splits until 1 HP).
    /// </summary>
    public class CentipedeEnemy : BasicEnemy
    {
        [Header("Centipede Splitting")]
        [Tooltip("Number of remaining splits allowed. Decrements with each split. Set to -1 for unlimited splits until 1 HP.")]
        [SerializeField] private int _splitsRemaining = -1;

        [Tooltip("Optional prefab to instantiate for child segments; it must carry a CentipedeEnemy. If null, this GameObject is used as the template.")]
        [SerializeField] private GameObject _splitPrefab = null;

        [Tooltip("Visual scale multiplier applied to child enemies when splitting.")]
        [SerializeField] private float _sizeMultiplier = 0.8f;

        [Tooltip("Distance forward along the path where the second child enemy is spawned.")]
        [SerializeField] private float _splitForwardDistance = 1.0f;

        [Tooltip("How many children one split makes. 2 for the Centipede; the Wolf Spider drops 4 Spiderlings.")]
        [SerializeField, Min(1)] private int _childrenPerSplit = 2;

        [Tooltip("Only with a Split Prefab. On: children keep that prefab's own health, damage, speed and size (Spiderlings). Off: they get half of the parent's, as the Centipede's do.")]
        [SerializeField] private bool _childrenKeepPrefabStats = false;

        // Events for split detection (useful for audio, VFX, and wave monitoring)
        public event Action<CentipedeEnemy, List<CentipedeEnemy>> OnSplit;
        public static event Action<CentipedeEnemy, List<CentipedeEnemy>> OnAnyCentipedeSplit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            OnAnyCentipedeSplit = null;
        }

        /// <summary>
        /// Gets or sets the number of splits remaining.
        /// -1 enables splitting until the 1 HP condition is reached.
        /// </summary>
        public int SplitsRemaining
        {
            get => _splitsRemaining;
            set => _splitsRemaining = value;
        }

        /// <summary>
        /// Gets or sets the visual scale factor applied to child segments upon splitting.
        /// </summary>
        public float SizeMultiplier
        {
            get => _sizeMultiplier;
            set => _sizeMultiplier = Mathf.Max(0.1f, value);
        }

        /// <summary>
        /// Gets or sets the distance forward along the path where the second child enemy is spawned.
        /// </summary>
        public float SplitForwardDistance
        {
            get => _splitForwardDistance;
            set => _splitForwardDistance = Mathf.Max(0f, value);
        }

        /// <summary>
        /// Backward-compatible alias for <see cref="SplitForwardDistance"/>.
        /// </summary>
        public float SplitOffsetDistance
        {
            get => _splitForwardDistance;
            set => _splitForwardDistance = value;
        }

        /// <summary>How many children one split makes; at least 1.</summary>
        public int ChildrenPerSplit
        {
            get => _childrenPerSplit;
            set => _childrenPerSplit = Mathf.Max(1, value);
        }

        /// <summary>
        /// With a <see cref="SplitPrefab"/>: true when the children keep that prefab's own health,
        /// damage, speed and size instead of halves of the parent's.
        /// </summary>
        public bool ChildrenKeepPrefabStats
        {
            get => _childrenKeepPrefabStats;
            set => _childrenKeepPrefabStats = value;
        }

        /// <summary>
        /// Optional prefab template for child enemies. If null, copies of this instance are instantiated.
        /// </summary>
        public GameObject SplitPrefab
        {
            get => _splitPrefab;
            set => _splitPrefab = value;
        }

        /// <summary>
        /// Determines whether this centipede can split upon death based on remaining splits and health constraints.
        /// </summary>
        /// <returns>True if the enemy is eligible to split; otherwise false.</returns>
        public bool CanSplit()
        {
            // Splits remaining constraint: must be -1 (unlimited) or > 0
            bool hasSplitsRemaining = _splitsRemaining == -1 || _splitsRemaining > 0;
            if (!hasSplitsRemaining)
            {
                return false;
            }

            // Health constraint: must have more than 1 HP, and halved health must not drop below 1 HP
            double halvedHealth = MaxHealth / 2.0;
            if (MaxHealth <= 1.0 || halvedHealth < 1.0)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Overrides Die() to spawn 2 smaller child enemies when eligible before completing the death sequence.
        /// </summary>
        protected override void Die()
        {
            if (!IsActive)
            {
                return;
            }

            if (CanSplit())
            {
                Split();
            }

            base.Die();
        }

        /// <summary>
        /// Calculates the world position and next target waypoint index after advancing a given distance forward along the path.
        /// </summary>
        /// <param name="forwardDistance">Distance in world units to advance forward along the path.</param>
        /// <param name="targetWaypointIndex">The next waypoint index that the advanced position should target.</param>
        /// <returns>The calculated position in world space.</returns>
        public Vector3 CalculatePositionAlongPath(float forwardDistance, out int targetWaypointIndex)
        {
            targetWaypointIndex = _currentWaypointIndex;

            if (forwardDistance <= 0f)
            {
                return transform.position;
            }

            if (_pathCoordinates == null || _pathCoordinates.Count == 0)
            {
                Vector3 forward = transform.right.sqrMagnitude > 0.001f ? transform.right.normalized : Vector3.right;
                Vector3 fallbackPos = transform.position + forward * forwardDistance;
                fallbackPos.z = transform.position.z;
                return fallbackPos;
            }

            if (_currentWaypointIndex >= _pathCoordinates.Count)
            {
                targetWaypointIndex = _pathCoordinates.Count;
                return transform.position;
            }

            float remainingDist = forwardDistance;
            Vector3 currentPoint = transform.position;
            int waypointIdx = _currentWaypointIndex;

            while (remainingDist > 0.0001f && waypointIdx < _pathCoordinates.Count)
            {
                Vector3 nextWaypoint = _pathCoordinates[waypointIdx];
                nextWaypoint.z = currentPoint.z;

                Vector3 segment = nextWaypoint - currentPoint;
                float segmentDist = segment.magnitude;

                if (segmentDist <= 0.0001f)
                {
                    waypointIdx++;
                    continue;
                }

                if (remainingDist <= segmentDist)
                {
                    Vector3 result = currentPoint + (segment.normalized * remainingDist);
                    result.z = transform.position.z;
                    targetWaypointIndex = waypointIdx;
                    return result;
                }

                remainingDist -= segmentDist;
                currentPoint = nextWaypoint;
                waypointIdx++;
            }

            // Path ended before covering full distance: clamp to final waypoint
            targetWaypointIndex = Mathf.Max(0, _pathCoordinates.Count - 1);
            currentPoint.z = transform.position.z;
            return currentPoint;
        }

        /// <summary>
        /// Distance left to walk along the path, from where the centipede stands to the last waypoint.
        /// Zero with no path or once the last waypoint is passed.
        /// </summary>
        public float RemainingPathDistance()
        {
            if (_pathCoordinates == null || _currentWaypointIndex >= _pathCoordinates.Count)
            {
                return 0f;
            }

            float total = 0f;
            Vector3 from = transform.position;
            for (int i = _currentWaypointIndex; i < _pathCoordinates.Count; i++)
            {
                Vector3 to = _pathCoordinates[i];
                to.z = from.z;
                total += Vector3.Distance(from, to);
                from = to;
            }

            return total;
        }

        /// <summary>
        /// Spawns <see cref="ChildrenPerSplit"/> child enemies (2 unless set otherwise). Each has half
        /// the maximum health, half the damage to the Queen and one split fewer, unless
        /// <see cref="ChildrenKeepPrefabStats"/> leaves them the split prefab's own numbers. The first
        /// child is spawned at the original enemy's position and the last one the split distance
        /// forward along the path, the others spread evenly between; unless that would put a child
        /// at the end of the path, where it would reach the Queen at once: then they all start
        /// where the parent stood.
        /// </summary>
        /// <returns>List of the newly instantiated child centipede enemies.</returns>
        public List<CentipedeEnemy> Split()
        {
            double newMaxHealth = MaxHealth / 2.0;
            int childSplitsRemaining = (_splitsRemaining == -1) ? -1 : (_splitsRemaining - 1);
            int childDamage = Damage <= 0 ? 0 : Mathf.Max(1, Damage / 2);
            int childCount = Mathf.Max(1, _childrenPerSplit);

            List<CentipedeEnemy> spawnedChildren = new List<CentipedeEnemy>(childCount);
            GameObject template = SplitTemplate();
            bool keepPrefabStats = _childrenKeepPrefabStats && template != gameObject;

            // Children that keep their own prefab's health get the fight's World Map scaling, the same
            // every spawned enemy gets (1 outside a map fight). Not the parent's own ratio: a champion
            // parent's extra health is its own, and its Spiderlings are ordinary ones.
            double inheritedScale = MapBattle.HealthFactor;

            // Its own speed, not a boost it carries now (the Moon Queen's haste): the children are
            // hurried again only if they are in her reach themselves.
            float parentSpeed = SpeedBoost.BaseSpeed(this);

            // Children are spread forward along the path, if the path goes on that far
            bool spreadForward = childCount > 1 && RemainingPathDistance() > _splitForwardDistance + _waypointTolerance;

            for (int i = 0; i < childCount; i++)
            {
                // The first child is spawned at the original enemy's position
                Vector3 spawnPos = transform.position;
                int waypointIndex = _currentWaypointIndex;
                if (spreadForward && i > 0)
                {
                    spawnPos = CalculatePositionAlongPath(_splitForwardDistance * i / (childCount - 1), out waypointIndex);
                }
                waypointIndex = ChildWaypointIndex(waypointIndex);
                spawnPos.z = transform.position.z;

                GameObject childObj = Instantiate(template, spawnPos, transform.rotation, transform.parent);
                CentipedeEnemy childCentipede = childObj.GetComponent<CentipedeEnemy>();

                childCentipede.SplitsRemaining = childSplitsRemaining;
                if (keepPrefabStats)
                {
                    if (inheritedScale != 1.0)
                    {
                        childCentipede.ScaleMaxHealth(inheritedScale);
                    }
                }
                else
                {
                    // Apply half max health, half damage, and the parent's speed
                    childCentipede.SetMaxHealth(newMaxHealth, resetCurrentHealth: true);
                    childCentipede.Damage = childDamage;
                    childCentipede.MoveSpeed = parentSpeed;

                    // Scale down visuals to represent a smaller enemy
                    childCentipede.transform.localScale = transform.localScale * _sizeMultiplier;
                }

                // Inherit path and appropriate waypoint index so the children smoothly continue towards the goal
                if (_pathCoordinates != null && _pathCoordinates.Count > 0)
                {
                    childCentipede.SetPath(_pathCoordinates, waypointIndex, teleportToStart: false);
                }

                spawnedChildren.Add(childCentipede);
            }

            OnSplit?.Invoke(this, spawnedChildren);
            OnAnyCentipedeSplit?.Invoke(this, spawnedChildren);

            return spawnedChildren;
        }

        // The split prefab must be a centipede: a plain BasicEnemy can't take a CentipedeEnemy as
        // well (one enemy component per object), and the parent would walk on at 0 HP. Such a
        // prefab is refused with an error, and the parent itself is copied instead.
        private GameObject SplitTemplate()
        {
            if (_splitPrefab == null)
            {
                return gameObject;
            }

            if (_splitPrefab.GetComponent<CentipedeEnemy>() == null)
            {
                Debug.LogError($"{name}: the split prefab '{_splitPrefab.name}' has no CentipedeEnemy, so the centipede splits into copies of itself instead.", this);
                return gameObject;
            }

            return _splitPrefab;
        }

        // A child must have a waypoint left to walk to: an index past the last waypoint would leave
        // it standing still at the end of the path forever, and the run could never end.
        private int ChildWaypointIndex(int index)
        {
            if (_pathCoordinates == null || _pathCoordinates.Count == 0)
            {
                return 0;
            }

            return Mathf.Clamp(index, 0, _pathCoordinates.Count - 1);
        }
    }
}

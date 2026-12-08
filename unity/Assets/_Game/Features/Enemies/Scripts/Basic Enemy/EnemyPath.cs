using System.Collections.Generic;
using HoldTheHill.Core;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The route enemies walk. Each child object is a waypoint, visited in Hierarchy order.
    /// Shows the route in the Scene view and lays down a road when the game starts.
    /// </summary>
    public class EnemyPath : MonoBehaviour
    {
        private const string RoadName = "Road";

        [Tooltip("Width of the road in world units. Towers can't be placed on it.")]
        [SerializeField] private float _roadWidth = 1f;

        [SerializeField] private Color _roadColor = new Color(0.55f, 0.42f, 0.3f);

        [Tooltip("Lay the plain coloured road when the game starts. Off on levels whose map art already draws the road.")]
        [SerializeField] private bool _drawRoad = true;

        private readonly List<Vector3> _waypoints = new List<Vector3>();

        // Battlefields (2026-12-08): cells that hold a prop or a hill, so nothing is built on them.
        private readonly HashSet<Vector2Int> _noBuildCells = new HashSet<Vector2Int>();

        // True once SetWaypoints gave the route, so Awake does not read the children over it.
        private bool _routeSet;

        /// <summary>Waypoint positions in world space, in walking order.</summary>
        public IReadOnlyList<Vector3> Waypoints => _waypoints;

        private void Awake()
        {
            if (_routeSet)
            {
                return;
            }

            _waypoints.Clear();
            foreach (Transform child in transform)
            {
                _waypoints.Add(child.position);
            }

            if (_drawRoad)
            {
                CreateRoad();
            }
        }

        /// <summary>
        /// Replaces the route (battlefields: one shared scene, many roads). The waypoint children are
        /// moved, added or removed to match, so anything that points at "Waypoint 0" (the spawner's
        /// spawn point) follows. Call it before enemies spawn: an enemy reads the route once, at Start.
        /// </summary>
        /// <param name="points">The new route in world units, in walking order.</param>
        /// <param name="drawRoad">Lay the plain coloured road, for a battlefield with no map art.</param>
        public void SetWaypoints(IReadOnlyList<Vector2> points, bool drawRoad = false)
        {
            _routeSet = true;
            _drawRoad = drawRoad;

            var children = new List<Transform>();
            Transform oldRoad = null;
            foreach (Transform child in transform)
            {
                if (child.name == RoadName)
                {
                    oldRoad = child;
                }
                else
                {
                    children.Add(child);
                }
            }

            _waypoints.Clear();
            int count = points != null ? points.Count : 0;
            for (int i = 0; i < count; i++)
            {
                Transform waypoint;
                if (i < children.Count)
                {
                    waypoint = children[i];
                }
                else
                {
                    waypoint = new GameObject($"Waypoint {i}").transform;
                    waypoint.SetParent(transform, false);
                }

                waypoint.position = new Vector3(points[i].x, points[i].y, transform.position.z);
                _waypoints.Add(waypoint.position);
            }

            for (int i = count; i < children.Count; i++)
            {
                Remove(children[i].gameObject);
            }

            if (oldRoad != null)
            {
                Remove(oldRoad.gameObject);
            }

            if (drawRoad)
            {
                CreateRoad();
            }
        }

        /// <summary>
        /// Cells nothing can be built on besides the road (props, the two hills), each given by its
        /// lower-left corner in world units. Null or empty clears them.
        /// </summary>
        public void SetNoBuildCells(IReadOnlyList<Vector2Int> cells)
        {
            _noBuildCells.Clear();
            if (cells == null)
            {
                return;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                _noBuildCells.Add(cells[i]);
            }
        }

        // Destroy waits for the end of the frame, so the object is hidden and unparented first.
        private static void Remove(GameObject gone)
        {
            gone.SetActive(false);
            gone.transform.SetParent(null, false);
            if (Application.isPlaying)
            {
                Destroy(gone);
            }
            else
            {
                DestroyImmediate(gone);
            }
        }

        /// <summary>
        /// True if a grid cell centered at <paramref name="cellCenter"/> overlaps the road, or is one
        /// of the battlefield's no-build cells.
        /// </summary>
        public bool Blocks(Vector3 cellCenter, float cellSize)
        {
            if (_noBuildCells.Count > 0
                && _noBuildCells.Contains(new Vector2Int(Mathf.FloorToInt(cellCenter.x), Mathf.FloorToInt(cellCenter.y))))
            {
                return true;
            }

            // Small margin so cells that only touch the road's edge stay buildable.
            float reach = (cellSize + _roadWidth) * 0.5f - 0.01f;
            return DistanceToRoute(cellCenter) < reach;
        }

        private float DistanceToRoute(Vector2 point)
        {
            float closest = float.PositiveInfinity;
            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                closest = Mathf.Min(closest, DistanceToSegment(point, _waypoints[i], _waypoints[i + 1]));
            }
            return closest;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(point, a + ab * t);
        }

        // One stretched square per segment. Each is lengthened by the road width so corners overlap cleanly.
        private void CreateRoad()
        {
            Transform road = new GameObject(RoadName).transform;
            road.SetParent(transform, false);

            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                Vector3 a = _waypoints[i];
                Vector3 b = _waypoints[i + 1];
                Vector3 delta = b - a;

                var segment = new GameObject($"Segment {i}").AddComponent<SpriteRenderer>();
                segment.sprite = SpriteUtil.Square;
                segment.color = _roadColor;
                segment.sortingOrder = -10;

                segment.transform.SetParent(road, true);
                segment.transform.position = (a + b) * 0.5f;
                segment.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                segment.transform.localScale = new Vector3(delta.magnitude + _roadWidth, _roadWidth, 1f);
            }
        }

        // Yellow route line and waypoint dots, visible in the Scene view even when not playing.
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Transform previous = null;
            foreach (Transform child in transform)
            {
                if (child.name == RoadName)
                {
                    continue;
                }

                Gizmos.DrawSphere(child.position, 0.15f);
                if (previous != null)
                {
                    Gizmos.DrawLine(previous.position, child.position);
                }
                previous = child;
            }
        }
    }
}

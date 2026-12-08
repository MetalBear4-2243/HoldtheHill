using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>
    /// One battlefield: the picture of the ground, the road enemies walk, and where things may not be
    /// built. The shared battle scene (<c>L10_Field</c>) loads any of them through its
    /// <see cref="BattlefieldLoader"/>. The assets are written by Tools > Hold the Hill > Battlefields
    /// from the <c>_MapArt.json</c> beside each picture; edit the JSON and rebuild, not the asset.
    /// </summary>
    [CreateAssetMenu(fileName = "Battlefield", menuName = "Hold the Hill/Battlefield")]
    public class BattlefieldData : ScriptableObject
    {
        [Tooltip("Unique name, e.g. Garden_A. Also the picture's file name stem.")]
        public string Id;

        [Tooltip("The region's id (RegionData.Id): garden, swamp, dunes or moon.")]
        public string RegionId;

        [Tooltip("The ground picture with the road drawn in. Empty: a plain tinted ground and the plain road are shown.")]
        public Sprite MapArt;

        [Tooltip("The part of the world the ground covers (x, y, width, height in world units).")]
        public Rect WorldRect = new Rect(-10f, -5f, 20f, 10f);

        [Tooltip("The cells towers may stand on. The same as TowerPlacer.MapCells on every battlefield so far.")]
        public RectInt BuildArea = new RectInt(-10, -5, 20, 10);

        [Tooltip("The road in world units, in walking order. The first point is the enemy ant hill, the last is the Queen's hill.")]
        public List<Vector2> Waypoints = new List<Vector2>();

        [Tooltip("Points on the road where a hazard may land.")]
        public List<Vector2> HazardSpots = new List<Vector2>();

        [Tooltip("Cells (lower-left corner, world units) that hold a prop or a hill, so nothing is built there. The road is blocked by the route itself.")]
        public List<Vector2Int> NoBuildCells = new List<Vector2Int>();

        [Tooltip("Centre of the 2 x 2 cells kept free for the enemy ant hill's picture.")]
        public Vector2 EnemyHillCentre;

        [Tooltip("Centre of the 2 x 2 cells kept free for the player's hill picture.")]
        public Vector2 HillCentre;

        [Tooltip("Colour of the plain ground shown while there is no picture.")]
        public Color GroundTint = new Color(0.25f, 0.5f, 0.25f);

        [Tooltip("Optional hazards for this battlefield when the fight brings none of its own.")]
        public Hazards.LevelHazardSchedule DefaultHazards;

        /// <summary>Where enemies come out: the first waypoint.</summary>
        public Vector2 Spawn => Waypoints.Count > 0 ? Waypoints[0] : Vector2.zero;

        /// <summary>Where the Queen stands: the last waypoint.</summary>
        public Vector2 Hill => Waypoints.Count > 0 ? Waypoints[Waypoints.Count - 1] : Vector2.zero;

        /// <summary>The road's length in world units.</summary>
        public float RoadLength
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < Waypoints.Count - 1; i++)
                {
                    total += Vector2.Distance(Waypoints[i], Waypoints[i + 1]);
                }

                return total;
            }
        }
    }
}

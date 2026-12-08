using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Hazards;
using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>
    /// Turns the shared battle scene into one battlefield when it loads: the ground picture, the road,
    /// the no-build cells, the enemy ant hill at the road's start, the Queen at its end, and the
    /// fight's hazards. Reads <see cref="BattlefieldChoice"/>; with none chosen (Play pressed in the
    /// scene) it shows the default battlefield. Runs before the other objects of the scene wake up.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class BattlefieldLoader : MonoBehaviour
    {
        [Tooltip("The scene's road. Its waypoints are replaced by the battlefield's.")]
        [SerializeField] private EnemyPath _path;

        [Tooltip("The scene's hazard scheduler. It gets the fight's hazards.")]
        [SerializeField] private HazardScheduler _hazards;

        [Tooltip("The Queen object. It is moved to the end of the road.")]
        [SerializeField] private Transform _queen;

        [Tooltip("The enemy ant hill's picture. It is moved to the start of the road. Art: enemy_hill.")]
        [SerializeField] private SpriteRenderer _enemyAntHill;

        [Tooltip("Shows the battlefield's ground picture.")]
        [SerializeField] private SpriteRenderer _ground;

        [Tooltip("Every battlefield, for lookups by id.")]
        [SerializeField] private BattlefieldSet _set;

        [Tooltip("Shown when no battlefield was chosen, e.g. Play pressed in this scene.")]
        [SerializeField] private BattlefieldData _default;

        [Tooltip("Colour of the stand-in enemy ant hill, shown until its picture is set.")]
        [SerializeField] private Color _standInHillColor = new Color(0.25f, 0.16f, 0.1f);

        /// <summary>The battlefield on show, or null before Awake or when none could be found.</summary>
        public BattlefieldData Current { get; private set; }

        /// <summary>Every battlefield of the game.</summary>
        public BattlefieldSet Set => _set;

        /// <summary>The enemy ant hill's renderer, for the art and animation that come later.</summary>
        public SpriteRenderer EnemyAntHill => _enemyAntHill;

        private void Awake()
        {
            BattlefieldData field = BattlefieldChoice.Field != null ? BattlefieldChoice.Field : _default;
            if (field == null)
            {
                Debug.LogError("BattlefieldLoader has no battlefield to show: none was chosen and no default is set.", this);
                return;
            }

            IReadOnlyList<LevelHazardSchedule.Entry> hazards = BattlefieldChoice.Hazards;
            if (hazards == null && field.DefaultHazards != null)
            {
                hazards = field.DefaultHazards.Entries;
            }

            Show(field, hazards);
        }

        /// <summary>
        /// Shows <paramref name="field"/> with these hazards (null or empty: none). Awake calls it; call
        /// it yourself only before any enemy has spawned, since an enemy reads the road once.
        /// </summary>
        public void Show(BattlefieldData field, IReadOnlyList<LevelHazardSchedule.Entry> hazards)
        {
            Current = field;
            bool hasArt = field.MapArt != null;

            if (_ground != null)
            {
                Rect rect = field.WorldRect;
                _ground.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);
                if (hasArt)
                {
                    _ground.sprite = field.MapArt;
                    _ground.color = Color.white;
                    _ground.transform.localScale = Vector3.one;
                }
                else
                {
                    // No picture yet: a plain ground in the region's colour, one unit square stretched.
                    _ground.sprite = SpriteUtil.Square;
                    _ground.color = field.GroundTint;
                    _ground.transform.localScale = new Vector3(rect.width, rect.height, 1f);
                }
            }

            if (_path != null)
            {
                _path.SetWaypoints(field.Waypoints, drawRoad: !hasArt);
                _path.SetNoBuildCells(field.NoBuildCells);
            }

            if (_enemyAntHill != null)
            {
                _enemyAntHill.transform.position = new Vector3(field.Spawn.x, field.Spawn.y, 0f);
                if (_enemyAntHill.sprite == null)
                {
                    _enemyAntHill.sprite = SpriteUtil.Square;
                    _enemyAntHill.color = _standInHillColor;
                }
            }

            if (_queen != null)
            {
                _queen.position = new Vector3(field.Hill.x, field.Hill.y, _queen.position.z);
            }

            if (_hazards != null)
            {
                _hazards.SetSchedule(hazards ?? System.Array.Empty<LevelHazardSchedule.Entry>());
            }
        }
    }
}

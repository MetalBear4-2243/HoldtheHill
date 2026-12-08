using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.HoneydewDrops;
using HoldTheHill.Features.PowerUps;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// Watches one run for things appearing for the first time: a kind of enemy, a hazard, a held
    /// power-up, a Honeydew cluster. Each raises a run flag (Boot Camp's triggers read those) and asks
    /// <see cref="Lessons"/> to teach it once. It goes by prefab and kind names (fixed in DESIGN.md), so
    /// new enemies, hazards and power-ups are covered without a call from their own code.
    /// Plain C#; the HUD's lesson director makes one per run and ticks it.
    /// </summary>
    public sealed class RunWatch
    {
        private readonly LevelRun _run;
        private readonly Transform _hazards;
        private readonly Transform _clusters;
        private readonly int _clusterBase;
        private readonly HashSet<string> _enemyKinds = new HashSet<string>();
        private readonly Dictionary<string, Transform> _liveHazards = new Dictionary<string, Transform>();
        private readonly List<string> _gone = new List<string>();

        // The enemies whose names the last look read, and the ones this look finds. Only enemies new
        // since the last look have their names read: a name read makes two strings, and in a crowded
        // wave every spawn used to read them all.
        private HashSet<BasicEnemy> _looked = new HashSet<BasicEnemy>();
        private HashSet<BasicEnemy> _looking = new HashSet<BasicEnemy>();

        private int _enemyCount;
        private int _hazardCount = -1;
        private PowerUpKind? _held;
        private bool _clusterSeen;
        private BasicEnemy _foundEnemy;
        private string _foundKind;

        /// <summary>The watch of the run being played, or null.</summary>
        public static RunWatch Current { get; private set; }

        /// <param name="hazards">The level's hazard scheduler (hazards are made under it); may be null.</param>
        /// <param name="clusters">The level's Honeydew drops (clusters are made under it); may be null.</param>
        public RunWatch(LevelRun run, HazardScheduler hazards, LevelHoneydewDrops clusters)
        {
            _run = run;
            _hazards = hazards != null ? hazards.transform : null;
            _clusters = clusters != null ? clusters.transform : null;
            _clusterBase = _clusters != null ? _clusters.childCount : 0;
            Current = this;
        }

        /// <summary>The run is over or gone.</summary>
        public void Release()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Once a frame. Counts are compared first; names are only read when a count moved.</summary>
        public void Tick()
        {
            WatchEnemies();
            WatchHazards();
            WatchPowerUps();
            WatchClusters();
        }

        /// <summary>The hazard of that prefab name on the map now, or null.</summary>
        public Transform Hazard(string prefabName)
        {
            return prefabName != null && _liveHazards.TryGetValue(prefabName, out Transform hazard) && hazard != null ? hazard : null;
        }

        /// <summary>The first power-up drop lying on the map, or null.</summary>
        public Transform FirstDrop()
        {
            LevelPowerUps powerUps = _run != null ? _run.PowerUps : null;
            if (powerUps == null)
            {
                return null;
            }

            Transform root = powerUps.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                if (root.GetChild(i).GetComponent<PowerUpPickup>() != null)
                {
                    return root.GetChild(i);
                }
            }

            return null;
        }

        /// <summary>A living enemy of that prefab name, or null. The one found is kept until it dies.</summary>
        public BasicEnemy FirstEnemy(string prefabName)
        {
            if (_foundEnemy != null && _foundKind == prefabName && EnemyRegistry.Contains(_foundEnemy))
            {
                return _foundEnemy;
            }

            _foundEnemy = null;
            _foundKind = prefabName;
            IReadOnlyList<BasicEnemy> all = EnemyRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && LessonStrings.CleanName(all[i].name) == prefabName)
                {
                    _foundEnemy = all[i];
                    break;
                }
            }

            return _foundEnemy;
        }

        private void WatchEnemies()
        {
            IReadOnlyList<BasicEnemy> all = EnemyRegistry.All;
            int count = all.Count;
            if (count <= _enemyCount)
            {
                _enemyCount = count;
                return;
            }

            _enemyCount = count;
            _looking.Clear();
            for (int i = 0; i < count; i++)
            {
                BasicEnemy enemy = all[i];
                if (enemy == null)
                {
                    continue;
                }

                // Seen on the last look, so its kind is already known.
                _looking.Add(enemy);
                if (_looked.Contains(enemy))
                {
                    continue;
                }

                string kind = LessonStrings.CleanName(enemy.name);
                if (!_enemyKinds.Add(kind))
                {
                    continue;
                }

                Lessons.RaiseFlag("enemy");
                Lessons.RaiseFlag("enemy:" + kind);
                SpriteRenderer art = enemy.GetComponentInChildren<SpriteRenderer>();
                Lessons.ShowOnceFor(kind, art != null ? art.sprite : null);
            }

            // Enemies gone since then drop out here, so the set stays as small as the crowd.
            HashSet<BasicEnemy> swap = _looked;
            _looked = _looking;
            _looking = swap;
        }

        private void WatchHazards()
        {
            if (_hazards == null || _hazards.childCount == _hazardCount)
            {
                return;
            }

            _hazardCount = _hazards.childCount;

            _gone.Clear();
            foreach (KeyValuePair<string, Transform> pair in _liveHazards)
            {
                if (pair.Value == null || pair.Value.parent != _hazards)
                {
                    _gone.Add(pair.Key);
                }
            }

            for (int i = 0; i < _gone.Count; i++)
            {
                _liveHazards.Remove(_gone[i]);
                Lessons.RaiseFlag("hazard-ended:" + _gone[i]);
            }

            for (int i = 0; i < _hazards.childCount; i++)
            {
                Transform child = _hazards.GetChild(i);
                string kind = LessonStrings.CleanName(child.name);
                if (_liveHazards.ContainsKey(kind))
                {
                    continue;
                }

                _liveHazards[kind] = child;
                Lessons.RaiseFlag("hazard");
                Lessons.RaiseFlag("hazard:" + kind);
                SpriteRenderer art = child.GetComponentInChildren<SpriteRenderer>();
                Lessons.ShowOnceFor(kind, art != null ? art.sprite : null);
            }
        }

        private void WatchPowerUps()
        {
            LevelPowerUps powerUps = _run != null ? _run.PowerUps : null;
            if (powerUps == null)
            {
                return;
            }

            PowerUpKind? held = powerUps.Slot.Held;
            if (held == _held)
            {
                return;
            }

            _held = held;
            if (held == null)
            {
                return;
            }

            string kind = held.Value.ToString();
            Lessons.RaiseFlag("held");
            Lessons.RaiseFlag("held:" + kind);
            Lessons.ShowOnceFor(kind, powerUps.Settings != null ? powerUps.Settings.IconFor(held.Value) : null,
                PowerUpStrings.Description(held.Value, powerUps.Settings));
        }

        private void WatchClusters()
        {
            if (_clusterSeen || _clusters == null || _clusters.childCount <= _clusterBase)
            {
                return;
            }

            _clusterSeen = true;
            Lessons.RaiseFlag("cluster");
            Lessons.ShowOnce("cluster");
        }
    }
}

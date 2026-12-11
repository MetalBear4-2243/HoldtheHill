using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// Spawns the level's hazards on their waves, from its <see cref="LevelHazardSchedule"/>.
    /// Lives in the gameplay scene beside the spawner and listens to its wave-started event.
    /// </summary>
    [DisallowMultipleComponent]
    public class HazardScheduler : MonoBehaviour
    {
        [Tooltip("The level's spawner. Its wave-started event triggers the schedule.")]
        [SerializeField] private EnemySpawner _spawner;

        [Tooltip("What happens on which wave.")]
        [SerializeField] private LevelHazardSchedule _schedule;

        /// <summary>The schedule in use, for the Inspector and tests.</summary>
        public LevelHazardSchedule Schedule => _schedule;

        // Battlefields (2026-12-08): a generated fight brings its own list, used in place of the asset.
        private List<LevelHazardSchedule.Entry> _runtimeEntries;

        private static readonly List<LevelHazardSchedule.Entry> NoEntries = new List<LevelHazardSchedule.Entry>();

        /// <summary>What this run will spawn: the list from <see cref="SetSchedule"/>, else the asset's, else nothing.</summary>
        public IReadOnlyList<LevelHazardSchedule.Entry> ActiveEntries
        {
            get
            {
                if (_runtimeEntries != null)
                {
                    return _runtimeEntries;
                }

                return _schedule != null ? _schedule.Entries : NoEntries;
            }
        }

        /// <summary>
        /// A hazard was just spawned: the new object and its schedule entry. For announcers and the HUD.
        /// Static, so subscribers must unsubscribe; it is cleared when Play mode starts.
        /// </summary>
        public static event Action<GameObject, LevelHazardSchedule.Entry> HazardSpawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HazardSpawned = null;
        }

        /// <summary>
        /// Uses <paramref name="entries"/> (copied) in place of the schedule asset, from the next wave
        /// start on. An empty list means no hazards; null goes back to the asset.
        /// </summary>
        public void SetSchedule(IReadOnlyList<LevelHazardSchedule.Entry> entries)
        {
            _runtimeEntries = entries != null ? new List<LevelHazardSchedule.Entry>(entries) : null;
        }

        private void OnEnable()
        {
            if (_spawner != null)
            {
                _spawner.onWaveStarted.AddListener(HandleWaveStarted);
            }
        }

        private void OnDisable()
        {
            if (_spawner != null)
            {
                _spawner.onWaveStarted.RemoveListener(HandleWaveStarted);
            }

            // A level going away takes its pending hazards with it.
            StopAllCoroutines();
        }

        private void HandleWaveStarted(int waveNumber, int totalWaves)
        {
            IReadOnlyList<LevelHazardSchedule.Entry> entries = ActiveEntries;
            for (int i = 0; i < entries.Count; i++)
            {
                LevelHazardSchedule.Entry entry = entries[i];
                if (entry.Wave == waveNumber && entry.Hazard != null)
                {
                    StartCoroutine(SpawnAfter(entry));
                }
            }
        }

        // Scaled time, so a paused run holds its hazards back too.
        private IEnumerator SpawnAfter(LevelHazardSchedule.Entry entry)
        {
            if (entry.Delay > 0f)
            {
                yield return new WaitForSeconds(entry.Delay);
            }

            GameObject hazard = Instantiate(entry.Hazard, new Vector3(entry.Position.x, entry.Position.y, 0f), Quaternion.identity, transform);
            HazardSpawned?.Invoke(hazard, entry);
        }
    }
}

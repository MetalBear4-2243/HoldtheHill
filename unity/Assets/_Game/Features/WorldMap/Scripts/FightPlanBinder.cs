using System.Collections.Generic;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Levels;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// The thin Unity side of <see cref="FightGenerator"/>: turns a region asset into the generator's
    /// plain <see cref="FightSpec"/>, and a finished <see cref="FightPlan"/> into the spawner's waves
    /// and the hazard scheduler's entries.
    /// </summary>
    public static class FightPlanBinder
    {
        public static FightSpec SpecOf(RegionData region, int fieldCount, int hazardSpots = 4)
        {
            var spec = new FightSpec
            {
                RegionId = region.Id,
                Boss = NameOf(region.Boss),
                BossName = region.BossName,
                Champion = NameOf(region.Champion),
                ChampionName = region.ChampionName,
                ChampionHealthFactor = region.ChampionHealthFactor,
                ChampionScale = region.ChampionScale,
                MidChampion = NameOf(region.MidChampion),
                MidChampionName = region.MidChampionName,
                MidChampionWedge = region.MidChampionWedge,
                FirstHazard = NameOf(region.FirstHazard),
                FirstHazardName = region.FirstHazardName,
                SecondHazard = NameOf(region.SecondHazard),
                SecondHazardName = region.SecondHazardName,
                FieldCount = Mathf.Max(1, fieldCount),
                HazardSpotCount = Mathf.Max(1, hazardSpots),
            };

            foreach (RosterEntry entry in region.Roster)
            {
                if (entry == null || entry.Prefab == null) continue;
                spec.Roster.Add(new RosterLine
                {
                    Enemy = entry.Prefab.name,
                    DisplayName = entry.DisplayName,
                    Cost = entry.Cost,
                    MinWedge = entry.MinWedge,
                    Weight = entry.Weight,
                    Guest = entry.Guest,
                });
            }

            return spec;
        }

        /// <summary>The plan as the spawner's wave list. An enemy the region has no prefab for is left out and logged.</summary>
        public static List<Wave> ToWaves(FightPlan plan, RegionData region)
        {
            var prefabs = new Dictionary<string, GameObject>();
            foreach (RosterEntry entry in region.Roster)
            {
                if (entry != null && entry.Prefab != null) prefabs[entry.Prefab.name] = entry.Prefab;
            }

            Add(prefabs, region.Boss);
            Add(prefabs, region.Champion);
            Add(prefabs, region.MidChampion);

            var waves = new List<Wave>(plan.Waves.Count);
            for (int w = 0; w < plan.Waves.Count; w++)
            {
                PlannedWave planned = plan.Waves[w];
                var wave = new Wave
                {
                    waveName = string.Format(CampaignStrings.WaveNameFormat, w + 1),
                    waveDescription = planned.Description,
                };

                foreach (PlannedGroup group in planned.Groups)
                {
                    if (!prefabs.TryGetValue(group.Enemy, out GameObject prefab))
                    {
                        Debug.LogError($"Region '{region.Id}' has no prefab named '{group.Enemy}'; the fight plays without it.");
                        continue;
                    }

                    for (int i = 0; i < group.Count; i++)
                    {
                        wave.enemies.Add(new EnemySpawnEntry
                        {
                            enemyPrefab = prefab,
                            delayBeforeNext = i < group.Count - 1 ? group.Gap : group.GapAfter,
                        });
                    }
                }

                if (wave.enemies.Count > 0)
                {
                    wave.enemies[wave.enemies.Count - 1].delayBeforeNext = 0f;
                }

                waves.Add(wave);
            }

            return waves;
        }

        /// <summary>The plan's hazards as scheduler entries, placed on the battlefield's hazard spots.</summary>
        public static List<LevelHazardSchedule.Entry> ToHazards(FightPlan plan, RegionData region, BattlefieldData field)
        {
            var entries = new List<LevelHazardSchedule.Entry>();
            foreach (PlannedHazard hazard in plan.Hazards)
            {
                GameObject prefab = hazard.Slot == 0 ? region.FirstHazard : region.SecondHazard;
                if (prefab == null) continue;

                Vector2 where = Vector2.zero;
                if (field != null && field.HazardSpots != null && field.HazardSpots.Count > 0)
                {
                    where = field.HazardSpots[hazard.Spot % field.HazardSpots.Count];
                }

                entries.Add(new LevelHazardSchedule.Entry
                {
                    Wave = hazard.Wave, Delay = hazard.Delay, Hazard = prefab, Position = where,
                });
            }

            return entries;
        }

        private static string NameOf(GameObject prefab) => prefab != null ? prefab.name : null;

        private static void Add(Dictionary<string, GameObject> prefabs, GameObject prefab)
        {
            if (prefab != null) prefabs[prefab.name] = prefab;
        }
    }
}

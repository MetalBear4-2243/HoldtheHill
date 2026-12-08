using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>Makes a region's waves harder the further the hex is from the start. Never changes the source asset.</summary>
    public static class WaveScaler
    {
        /// <summary>
        /// Deep-copies the waves and adds <c>step * extraEnemiesPerStep</c> copies of each wave's last entry.
        /// With <paramref name="hasBossAtEnd"/>, the final entry of the final wave is the boss: the copies
        /// (of the entry before it) go just ahead of it, so the boss stays last.
        /// </summary>
        public static List<Wave> Scale(IReadOnlyList<Wave> source, int step, int extraEnemiesPerStep, bool hasBossAtEnd)
        {
            var result = new List<Wave>(source.Count);
            int extra = step * extraEnemiesPerStep;
            for (int w = 0; w < source.Count; w++)
            {
                Wave src = source[w];
                var copy = new Wave
                {
                    waveName = src.waveName,
                    waveDescription = src.waveDescription,
                    enemies = new List<EnemySpawnEntry>(src.enemies.Count),
                };
                foreach (EnemySpawnEntry e in src.enemies)
                    copy.enemies.Add(CopyEntry(e));

                bool bossWave = hasBossAtEnd && w == source.Count - 1;
                int repeatIndex = copy.enemies.Count - (bossWave ? 2 : 1);
                if (extra > 0 && repeatIndex >= 0)
                {
                    EnemySpawnEntry template = copy.enemies[repeatIndex];
                    int insertAt = repeatIndex + 1;
                    for (int i = 0; i < extra; i++)
                        copy.enemies.Insert(insertAt + i, CopyEntry(template));
                }
                result.Add(copy);
            }
            return result;
        }

        /// <summary>Enemy health multiplier for a hex <paramref name="step"/> steps from the start.</summary>
        public static float HealthFactor(int step, float healthPerStep) => 1f + step * healthPerStep;

        static EnemySpawnEntry CopyEntry(EnemySpawnEntry e)
        {
            if (e == null) return null;
            return new EnemySpawnEntry
            {
                enemyPrefab = e.enemyPrefab,
                delayBeforeNext = e.delayBeforeNext,
                spawnPointOverride = e.spawnPointOverride,
            };
        }
    }
}

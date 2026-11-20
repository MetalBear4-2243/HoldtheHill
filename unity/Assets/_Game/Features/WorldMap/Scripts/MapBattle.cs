using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Hand-off from the World Map to a battle: which hex is being fought for and which waves to play.
    /// The spawner takes the waves once (<see cref="TryConsume"/>); the target and boss flag stay until
    /// <see cref="Clear"/> so the result listener can read them.
    /// </summary>
    public static class MapBattle
    {
        static IReadOnlyList<Wave> s_waves;
        static IReadOnlyList<Wave> s_source; // kept after TryConsume so Rearm can replay the battle

        /// <summary>True while the waves wait to be taken (from Begin until TryConsume).</summary>
        public static bool HasPending => s_waves != null;
        /// <summary>True from Begin until Clear, including after the spawner took the waves: a map battle is under way or just ended.</summary>
        public static bool Active => s_source != null;
        public static HexCoord Target { get; private set; }
        public static bool IsBoss { get; private set; }
        public static string RegionId { get; private set; }
        /// <summary>Enemy health multiplier for this battle (1 + step * HealthPerStep).</summary>
        public static float HealthFactor { get; private set; } = 1f;
        /// <summary>Extra multiplier for the last enemy of a boss battle; 1 for a normal battle.</summary>
        public static float BossHealthFactor { get; private set; } = 1f;
        public static IReadOnlyList<Wave> Waves => s_waves;

        public static void Begin(HexCoord target, RegionData region, bool isBoss, int step)
        {
            Target = target;
            IsBoss = isBoss;
            RegionId = region.Id;
            HealthFactor = WaveScaler.HealthFactor(step, region.HealthPerStep);
            BossHealthFactor = isBoss ? region.BossHealthFactor : 1f;
            MapWaveDataSO source = isBoss ? region.BossWaves : region.NormalWaves;
            s_waves = WaveScaler.Scale(source.waves, step, region.ExtraEnemiesPerStep, isBoss);
            s_source = s_waves;
        }

        /// <summary>Hands out the waves once. A later call (e.g. a normal Meadow launch) gets false.</summary>
        public static bool TryConsume(out IReadOnlyList<Wave> waves, out float healthFactor)
        {
            waves = s_waves;
            healthFactor = HealthFactor;
            if (s_waves == null) return false;
            s_waves = null;
            return true;
        }

        /// <summary>Makes <see cref="TryConsume"/> succeed once more with the same waves and factors (Restart during a map battle). Does nothing without an active battle.</summary>
        public static void Rearm()
        {
            s_waves = s_source;
        }

        /// <summary>Every in-battle Restart button calls this before restarting, so the reloaded level replays the same waves. No-op outside a map battle.</summary>
        public static void OnRestart() => Rearm();

        /// <summary>Every in-battle Home / exit button calls this before leaving, so no hand-off outlives the battle. No-op outside a map battle.</summary>
        public static void OnLeave() => Clear();

        public static void Clear()
        {
            s_waves = null;
            s_source = null;
            Target = default;
            IsBoss = false;
            RegionId = null;
            HealthFactor = 1f;
            BossHealthFactor = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();
    }
}

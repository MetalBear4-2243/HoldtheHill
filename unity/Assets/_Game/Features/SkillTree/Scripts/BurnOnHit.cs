using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// Wildfire (the Fire crown's capstone): every tower hit has a 15% chance to set a 3-second burn
    /// of 4 damage per second. The burn is one "Burn" status effect on the enemy, so a new burn
    /// restarts the old one instead of stacking (one stack at most), and it does not touch the
    /// Crazy Ant's poison stacks.
    /// </summary>
    public static class BurnOnHit
    {
        public const float Chance = 0.15f;
        public const float Seconds = 3f;
        public const float DamagePerSecond = 4f;
        public const float TickInterval = 0.5f;

        private const string EffectName = "Burn";

        /// <summary>True when a roll between 0 and 1 sets the enemy alight.</summary>
        public static bool Rolls(float roll)
        {
            return roll < Chance;
        }

        /// <summary>Sets the enemy burning: 4 damage per second in ticks of half a second, for 3 seconds. A dead enemy is left alone.</summary>
        public static void Ignite(BasicEnemy enemy)
        {
            if (enemy == null || !enemy.IsActive)
            {
                return;
            }

            enemy.ApplyStatusEffect(new StatusEffectData
            {
                EffectName = EffectName,
                DamagePerTick = DamagePerSecond * TickInterval,
                TickInterval = TickInterval,
                Duration = Seconds,
                SlowMultiplier = 1f,
            });
        }
    }
}

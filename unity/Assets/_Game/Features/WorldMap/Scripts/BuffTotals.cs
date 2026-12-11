using System;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>The summed buffs of every owned hex. Percentages add, never compound.</summary>
    [Serializable]
    public struct BuffTotals
    {
        public int Honeydew;
        public int DamagePercent;
        public int SpeedPercent;
        public int QueenHealth;

        /// <summary>Percent off every tower's build price (4 = 4% cheaper).</summary>
        public int BuildCostPercent;

        /// <summary>Extra Honeydew per wave cleared.</summary>
        public int WaveReward;

        /// <summary>Extra ants in a siege's brood. Stored for the siege fight; a defence fight ignores it.</summary>
        public int SiegeBrood;

        /// <summary>How many owned hexes give a starting power-up. One slot, so any number above 0 gives one.</summary>
        public int StartPowerUps;

        public bool IsEmpty => Honeydew == 0 && DamagePercent == 0 && SpeedPercent == 0 && QueenHealth == 0
            && BuildCostPercent == 0 && WaveReward == 0 && SiegeBrood == 0 && StartPowerUps == 0;
        public float DamageFactor => 1 + DamagePercent / 100f;
        public float SpeedFactor => 1 + SpeedPercent / 100f;

        public static BuffTotals None => default;
    }
}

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

        public bool IsEmpty => Honeydew == 0 && DamagePercent == 0 && SpeedPercent == 0 && QueenHealth == 0;
        public float DamageFactor => 1 + DamagePercent / 100f;
        public float SpeedFactor => 1 + SpeedPercent / 100f;

        public static BuffTotals None => default;
    }
}

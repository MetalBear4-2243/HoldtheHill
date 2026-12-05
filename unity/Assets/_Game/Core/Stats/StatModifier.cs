namespace HoldTheHill.Core.Stats
{
    /// <summary>One change to one stat. A null <see cref="TowerId"/> applies to all towers.</summary>
    public readonly struct StatModifier
    {
        public readonly StatId Stat;
        public readonly ModOp Op;
        public readonly float Value;
        public readonly string TowerId;

        public StatModifier(StatId stat, ModOp op, float value, string towerId = null)
        {
            Stat = stat;
            Op = op;
            Value = value;
            TowerId = towerId;
        }
    }
}

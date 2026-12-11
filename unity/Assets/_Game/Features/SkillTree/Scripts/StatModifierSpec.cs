using System;
using HoldTheHill.Core.Stats;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// One stat change as authored on a node. A blank <see cref="TowerId"/> applies to all towers.
    /// <see cref="StatId.TowerFireRate"/> only takes global, non-negative effects (see its comment).
    /// </summary>
    [Serializable]
    public struct StatModifierSpec
    {
        public StatId Stat;
        public ModOp Op;
        public float Value;
        public string TowerId;

        public StatModifier ToModifier()
        {
            return new StatModifier(Stat, Op, Value, string.IsNullOrEmpty(TowerId) ? null : TowerId);
        }
    }
}

using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Kingdoms;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>Writes the owned, active nodes' effects into the stat book under <see cref="Stats.SourceTree"/>.</summary>
    public static class SkillTreeStats
    {
        /// <summary>
        /// Rebuilds the tree's modifiers from the current catalogue, save and chosen kingdom. With no
        /// catalogue or no save it clears them. Never throws.
        /// </summary>
        public static void Refresh()
        {
            SkillTreeCatalogue catalogue = SkillTreeCatalogue.Current;
            if (catalogue == null)
            {
                Stats.Remove(Stats.SourceTree);
                return;
            }

            SaveData data = SaveStore.Data;
            Refresh(data, catalogue, data != null ? ColonyGrowth.Chosen : "");
        }

        public static void Refresh(SaveData data, SkillTreeCatalogue catalogue, string kingdomId)
        {
            if (data == null || catalogue == null)
            {
                Stats.Remove(Stats.SourceTree);
                return;
            }

            var mods = new List<StatModifier>();
            foreach (SkillNodeData node in SkillTreeRule.ActiveNodes(data, catalogue, kingdomId))
            {
                if (node.Effects == null)
                {
                    continue;
                }

                foreach (StatModifierSpec spec in node.Effects)
                {
                    mods.Add(spec.ToModifier());
                }
            }

            Stats.Set(Stats.SourceTree, mods);
        }
    }
}

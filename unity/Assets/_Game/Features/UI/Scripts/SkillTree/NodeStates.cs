using HoldTheHill.Core.Save;
using HoldTheHill.Features.SkillTree;

namespace HoldTheHill.Features.UI
{
    /// <summary>Works out a node's <see cref="NodeState"/> from the save, with the same rules as <see cref="SkillTreeRule"/>.</summary>
    public static class NodeStates
    {
        public static NodeState StateOf(SaveData data, SkillNodeData node)
        {
            if (data == null || node == null)
            {
                return NodeState.Locked;
            }

            if (SkillTreeRule.IsOwned(data, node))
            {
                return NodeState.Owned;
            }

            if (!RequirementMet(data, node))
            {
                return NodeState.Locked;
            }

            return SkillTreeRule.CanBuy(data, node) ? NodeState.Affordable : NodeState.Available;
        }

        /// <summary>
        /// The card's line for a refund held back by <paramref name="blocker"/>. A blocker in a crown other
        /// than the one shown (<paramref name="shownKingdom"/>'s) is named with its kingdom, since it is
        /// not on screen: "Needed by Searing Bite (Fire crown)". Empty with no blocker.
        /// </summary>
        public static string NeededByText(SkillTreeCatalogue catalogue, SkillNodeData blocker, string shownKingdom)
        {
            if (blocker == null)
            {
                return "";
            }

            SkillTreeData hidden = HiddenCrownOf(catalogue, blocker, shownKingdom);
            return hidden != null
                ? string.Format(UiStrings.NeededByCrownFormat, blocker.DisplayName, hidden.DisplayName)
                : string.Format(UiStrings.NeededByFormat, blocker.DisplayName);
        }

        // The crown holding the node when that crown is not the shown one; null for trunk nodes.
        private static SkillTreeData HiddenCrownOf(SkillTreeCatalogue catalogue, SkillNodeData node, string shownKingdom)
        {
            if (catalogue == null || catalogue.Crowns == null)
            {
                return null;
            }

            foreach (SkillTreeData crown in catalogue.Crowns)
            {
                if (crown != null && crown.Nodes != null && crown.Nodes.Contains(node))
                {
                    return crown.Id != shownKingdom ? crown : null;
                }
            }

            return null;
        }

        /// <summary>No requirements, or at least one of them owned.</summary>
        public static bool RequirementMet(SaveData data, SkillNodeData node)
        {
            if (node.Requires == null || node.Requires.Count == 0)
            {
                return true;
            }

            foreach (SkillNodeData requirement in node.Requires)
            {
                if (SkillTreeRule.IsOwned(data, requirement))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

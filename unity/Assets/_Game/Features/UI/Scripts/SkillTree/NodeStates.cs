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

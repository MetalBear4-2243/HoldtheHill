using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// The trunk and every kingdom crown. <see cref="Current"/> is set by <see cref="SkillTreeBootstrap"/>
    /// from a serialized reference (no Resources folder); it is null until a scene with the bootstrap loads.
    /// </summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Skill Tree Catalogue", fileName = "SkillTreeCatalogue")]
    public class SkillTreeCatalogue : ScriptableObject
    {
        public SkillTreeData Trunk;
        public List<SkillTreeData> Crowns = new List<SkillTreeData>();

        public static SkillTreeCatalogue Current { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        /// <summary>The crown for a kingdom id, or null when that kingdom has none.</summary>
        public SkillTreeData CrownFor(string kingdomId)
        {
            if (string.IsNullOrEmpty(kingdomId) || Crowns == null)
            {
                return null;
            }

            foreach (SkillTreeData crown in Crowns)
            {
                if (crown != null && crown.Id == kingdomId)
                {
                    return crown;
                }
            }

            return null;
        }

        /// <summary>The node with this id in the trunk or any crown, or null.</summary>
        public SkillNodeData FindNode(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            SkillNodeData found = FindIn(Trunk, id);
            if (found != null || Crowns == null)
            {
                return found;
            }

            foreach (SkillTreeData crown in Crowns)
            {
                found = FindIn(crown, id);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static SkillNodeData FindIn(SkillTreeData tree, string id)
        {
            if (tree == null || tree.Nodes == null)
            {
                return null;
            }

            foreach (SkillNodeData node in tree.Nodes)
            {
                if (node != null && node.Id == id)
                {
                    return node;
                }
            }

            return null;
        }
    }
}

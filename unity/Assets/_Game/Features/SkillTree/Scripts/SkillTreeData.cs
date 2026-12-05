using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>One branch of the tree: the trunk, or one kingdom's crown.</summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Skill Tree", fileName = "SkillTree")]
    public class SkillTreeData : ScriptableObject
    {
        [Tooltip("\"trunk\", or a kingdom id such as \"fire\".")]
        public string Id;
        public string DisplayName;
        public List<SkillNodeData> Nodes = new List<SkillNodeData>();
        public Color BranchColour = Color.white;
    }
}

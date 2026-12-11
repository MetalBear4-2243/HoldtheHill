using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>One buyable node of the skill tree.</summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Skill Node", fileName = "SkillNode")]
    public class SkillNodeData : ScriptableObject
    {
        public string Id;
        public string DisplayName;

        [Tooltip("Shown on the node. {value} becomes the first effect's value.")]
        [TextArea] public string Description;

        [Min(0)] public int Cost;

        [Tooltip("Buying needs at least one of these owned. Empty means it can be bought first.")]
        public List<SkillNodeData> Requires = new List<SkillNodeData>();

        public List<StatModifierSpec> Effects = new List<StatModifierSpec>();
        public RunPerk Perk;
        public Sprite Icon;

        [Tooltip("Where the node sits on the sky page.")]
        public Vector2 SkyPosition;
    }
}

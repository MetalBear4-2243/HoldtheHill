using HoldTheHill.Features.Kingdoms;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// Hands the skill tree catalogue to the game and keeps the stat book in step with the chosen
    /// kingdom. Lives in the Bootstrap scene (added by the skill tree builder).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [DisallowMultipleComponent]
    public class SkillTreeBootstrap : MonoBehaviour
    {
        [SerializeField] private SkillTreeCatalogue _catalogue;

        private void Awake()
        {
            SkillTreeCatalogue.Current = _catalogue;
            SkillTreeStats.Refresh();
        }

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
        }

        private static void HandleKingdomChosen(string kingdomId)
        {
            SkillTreeStats.Refresh();
        }
    }
}

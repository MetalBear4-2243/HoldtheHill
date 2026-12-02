using HoldTheHill.Core.Save;

namespace HoldTheHill.Features.Progression
{
    /// <summary>
    /// Whether the player has finished the tutorial phase with the basic ants. The kingdom page opens
    /// after it. Today the tutorial is one level, Tutorial Hill. When Boot Camp lands (B1-B4, see
    /// docs/TUTORIAL_PLAN.md on nilly/boot-camp), this is the one place to change: B4 won, or Boot
    /// Camp skipped.
    /// </summary>
    public static class TutorialPhase
    {
        /// <summary>The level whose win ends the tutorial phase.</summary>
        public const string LastLevelId = "L00_TutorialHill";

        /// <summary>True when the tutorial phase is won.</summary>
        public static bool IsComplete(SaveData data)
        {
            LevelRecord record = data?.FindLevel(LastLevelId);
            return record != null && record.completed;
        }

        /// <summary>True for a level that belongs to the tutorial phase, so its win is not colony growth.</summary>
        public static bool IsTutorialLevel(string levelId) => levelId == LastLevelId;
    }
}

using HoldTheHill.Core.Save;

namespace HoldTheHill.Features.Progression
{
    /// <summary>
    /// Whether the player has finished the tutorial phase with the basic ants. The kingdom page opens
    /// after it: Boot Camp B1-B4, so B4 won (changed from First Dig on 2026-12-08, coordinator's call on R2 #2).
    /// </summary>
    public static class TutorialPhase
    {
        /// <summary>
        /// The level whose win ends the tutorial phase and opens the kingdoms: Boot Camp's last, B4 Royal Decree
        /// (DESIGN 9.2). It was First Dig until 2026-12-08.
        /// </summary>
        public const string LastLevelId = "B4_RoyalDecree";

        /// <summary>First Dig (Boot Camp B1), the very first level a new player defends.</summary>
        public const string FirstLevelId = "L00_TutorialHill";

        /// <summary>
        /// True when the tutorial phase is won. A save from before the move to B4 that already opened the kingdoms
        /// (a kingdom chosen, or any kingdom unlocked) counts as won too: an unlock is never taken away.
        /// </summary>
        public static bool IsComplete(SaveData data)
        {
            if (data == null)
            {
                return false;
            }

            LevelRecord record = data.FindLevel(LastLevelId);
            return (record != null && record.completed)
                || !string.IsNullOrEmpty(data.chosenKingdom)
                || (data.unlockedKingdoms != null && data.unlockedKingdoms.Count > 0);
        }

        /// <summary>True for a level that belongs to the tutorial phase, so its win is not colony growth.</summary>
        public static bool IsTutorialLevel(string levelId) => levelId == LastLevelId;
    }
}

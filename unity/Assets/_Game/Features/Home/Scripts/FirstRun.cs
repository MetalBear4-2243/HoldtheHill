using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Progression;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// Where a new player is sent next: First Dig until it is won, then on through Boot Camp, then the throne
    /// (once B4 Royal Decree is won) until a kingdom is chosen.
    /// The nest home and the result panel both ask, so the first steps read the same everywhere.
    /// </summary>
    public static class FirstRun
    {
        /// <summary>The first lesson, played from the Map Room.</summary>
        public const string FirstLevelId = TutorialPhase.FirstLevelId;

        /// <summary>The level whose win opens the kingdoms (Boot Camp's last, B4): its result offers the throne.</summary>
        public const string KingdomLevelId = TutorialPhase.LastLevelId;

        /// <summary>First Dig is not won yet (and the kingdoms are not open some other way).</summary>
        public static bool FirstDigDue
        {
            get
            {
                LevelRecord record = SaveStore.Data != null ? SaveStore.Data.FindLevel(FirstLevelId) : null;
                return (record == null || !record.completed) && !ColonyGrowth.KingdomsOpen;
            }
        }

        /// <summary>Boot Camp is won and no kingdom is chosen yet: the throne is next.</summary>
        public static bool KingdomChoiceDue
        {
            get
            {
                ColonyGrowth.Refresh();
                return ColonyGrowth.KingdomsOpen && !ColonyGrowth.HasChosen;
            }
        }
    }
}

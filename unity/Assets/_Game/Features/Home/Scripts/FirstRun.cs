using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Progression;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// Where a new player is sent next: First Dig until it is won, then the throne until a kingdom is chosen.
    /// The nest home and the result panel both ask, so the first steps read the same everywhere.
    /// </summary>
    public static class FirstRun
    {
        /// <summary>The first lesson, played from the Map Room.</summary>
        public const string FirstLevelId = TutorialPhase.LastLevelId;

        /// <summary>First Dig is not won yet.</summary>
        public static bool FirstDigDue => !ColonyGrowth.KingdomsOpen;

        /// <summary>First Dig is won and no kingdom is chosen yet: the throne is next.</summary>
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

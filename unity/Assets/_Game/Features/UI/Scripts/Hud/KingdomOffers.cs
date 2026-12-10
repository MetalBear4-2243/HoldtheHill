using System.Collections.Generic;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Gives each run its towers for sale: the leading kingdom's roster (<see cref="KingdomData.TowerRoster"/>)
    /// in a map fight or a classic level, so every kingdom plays with its own towers and no others.
    /// The level's own list stays when no kingdom is chosen, when the kingdom has no roster, in Boot Camp
    /// (its scenes teach a fixed set) and in a siege (the siege's director gives the rival's roster).
    /// Sits in the persistent UI scene beside <see cref="ShopPlacerBinding"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class KingdomOffers : LevelRunListener
    {
        [Tooltip("Every kingdom's data, to find the leading kingdom's roster.")]
        [SerializeField] private KingdomRoster _roster;

        protected override void Bind(LevelRun run)
        {
            TowerPlacer placer = run != null ? run.Placer : null;
            if (placer == null || _roster == null)
            {
                return;
            }

            KingdomData lead = ColonyGrowth.HasChosen ? _roster.Find(ColonyGrowth.Chosen) : null;
            int rosterCount = lead != null ? lead.TowerRoster.Count : 0;
            if (UsesRoster(run.IsSiege, IsBootCamp(placer.gameObject.scene.name), lead != null, rosterCount))
            {
                placer.SetOffers(lead.RosterOffers());
                // The Founding Swarm's free build is the kingdom's own starter, not the old Ant.
                placer.FreeTokenTowerId = FreeBuildTower(lead.TowerRoster);
            }
        }

        protected override void Unbind(LevelRun run)
        {
        }

        /// <summary>
        /// The rule: a run sells the leading kingdom's roster when a kingdom leads and has one, outside
        /// Boot Camp and sieges. Otherwise the level's own list stays.
        /// </summary>
        public static bool UsesRoster(bool siege, bool bootCamp, bool kingdomLeads, int rosterCount)
        {
            return !siege && !bootCamp && kingdomLeads && rosterCount > 0;
        }

        /// <summary>The tower a free build pays for under a roster: its first tower. The Ant for an empty roster.</summary>
        public static string FreeBuildTower(IReadOnlyList<KingdomData.TowerRow> roster)
        {
            return roster != null && roster.Count > 0 && roster[0].Data != null ? roster[0].Data.Id : TowerPlacer.FreeTokenTower;
        }

        /// <summary>True for a Boot Camp level's scene ("L00_TutorialHill_Gameplay", "B2_KnowYourAnts_Gameplay", ...).</summary>
        public static bool IsBootCamp(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            IReadOnlyList<BootCampPlan.Level> levels = BootCampPlan.Levels;
            for (int i = 0; i < levels.Count; i++)
            {
                if (sceneName.StartsWith(levels[i].Id, System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

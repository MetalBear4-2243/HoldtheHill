using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.WorldMap;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Gives each run its towers for sale: the leading kingdom's roster (<see cref="KingdomData.TowerRoster"/>)
    /// in a map fight or a classic level, so every kingdom plays with its own towers and no others.
    /// The level's own list stays when no kingdom is chosen, when the kingdom has no roster, in Boot Camp
    /// (its scenes teach a fixed set) and in a siege (the siege's director gives the rival's roster).
    /// It also fills the run's <see cref="TowerGate"/>: the roster towers Boot Camp has not banked yet show as
    /// locked cards (<see cref="TowerBanking"/>), and in a map fight level 3 stays closed for the roster towers
    /// no tile has opened (<see cref="TowerGateRule"/>). In Boot Camp it turns the teaser look on, so each
    /// teaser tower wears its own kingdom's art.
    /// Sits in the persistent UI scene beside <see cref="ShopPlacerBinding"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class KingdomOffers : LevelRunListener
    {
        [Tooltip("Every kingdom's data, to find the leading kingdom's roster.")]
        [SerializeField] private KingdomRoster _roster;

        private TowerPlacer _placer;

        /// <summary>
        /// What the result screen adds after this run is won, when it is a Boot Camp lesson: the teaser towers
        /// the win opens and "one more tower for your kingdom". Empty in any other run.
        /// </summary>
        public static string BootCampWinLine { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => BootCampWinLine = "";

        protected override void Bind(LevelRun run)
        {
            TowerGate.Clear();
            BootCampWinLine = "";
            _placer = run != null ? run.Placer : null;
            if (_placer == null || _roster == null)
            {
                KingdomTowerLook.SetTeaser(false);
                return;
            }

            string sceneName = _placer.gameObject.scene.name;
            bool bootCamp = IsBootCamp(sceneName);
            KingdomTowerLook.SetTeaser(bootCamp);
            if (bootCamp)
            {
                BootCampWinLine = WinLineFor(BootCampLevelOf(sceneName));
            }

            KingdomData lead = ColonyGrowth.HasChosen ? _roster.Find(ColonyGrowth.Chosen) : null;
            int rosterCount = lead != null ? lead.TowerRoster.Count : 0;
            if (!UsesRoster(run.IsSiege, bootCamp, lead != null, rosterCount))
            {
                return;
            }

            _placer.SetOffers(lead.RosterOffers());
            // The Founding Swarm's free build is the kingdom's own starter, not the old Ant.
            _placer.FreeTokenTowerId = FreeBuildTower(lead.TowerRoster);
            LockUnbanked(lead);
            if (MapBattle.Active && !MapBattle.IsTutorial && !MapBattle.IsSiege)
            {
                LockLevels(lead, CampaignSession.Layout, TowerGateRule.OpenSlots(CampaignSession.Layout, CampaignSave.LoadCurrent()));
            }
        }

        protected override void Unbind(LevelRun run)
        {
            _placer = null;
            TowerGate.Clear();
            BootCampWinLine = "";
            KingdomTowerLook.SetTeaser(false);
        }

        // A locked tower can still be asked for with its number key; put it straight back (as the lesson runner does).
        private void Update()
        {
            if (_placer == null || TowerGate.IsEmpty)
            {
                return;
            }

            TowerPlacer.Offer? inHand = _placer.Selected;
            if (inHand.HasValue && inHand.Value.Data != null && TowerGate.IsTowerLocked(inHand.Value.Data.Id, out _))
            {
                _placer.Select(-1);
            }
        }

        // The roster towers no Boot Camp win has banked yet: locked cards that say which lesson opens them.
        private static void LockUnbanked(KingdomData lead)
        {
            bool[] won = TowerBanking.WonLessons(SaveStore.Data);
            int wins = 0;
            for (int i = 0; i < won.Length; i++)
            {
                wins += won[i] ? 1 : 0;
            }

            IReadOnlyList<KingdomData.TowerRow> rows = lead.TowerRoster;
            for (int i = TowerBanking.OpenCount(rows.Count, wins); i < rows.Count; i++)
            {
                if (rows[i].Data != null)
                {
                    TowerGate.LockTower(rows[i].Data.Id, TowerBanking.LockedLine(TowerBanking.LessonToWin(i, won)));
                }
            }
        }

        /// <summary>Closes level 3 for every roster tower whose slot (from 1) is not in <paramref name="openSlots"/>.</summary>
        public static void LockLevels(KingdomData lead, MapLayout layout, IReadOnlyList<int> openSlots)
        {
            if (lead == null)
            {
                return;
            }

            IReadOnlyList<KingdomData.TowerRow> rows = lead.TowerRoster;
            for (int i = 0; i < rows.Count; i++)
            {
                bool open = false;
                for (int k = 0; openSlots != null && k < openSlots.Count; k++)
                {
                    open |= openSlots[k] == i + 1;
                }

                if (!open && rows[i].Data != null)
                {
                    TowerGate.LockLevel(rows[i].Data.Id, TowerGateRule.GatedLevel, TowerGateRule.HintFor(layout, i + 1));
                }
            }
        }

        private string WinLineFor(string levelId)
        {
            LevelRecord record = SaveStore.Data != null ? SaveStore.Data.FindLevel(levelId) : null;
            bool banks = record == null || !record.completed;
            return BootCampPlan.WinLine(levelId, TeaserName, banks);
        }

        // A teaser tower's name in its own kingdom ("Swarm Raider"), else the tower's own.
        private string TeaserName(string towerId)
        {
            IReadOnlyList<KingdomData> kingdoms = _roster.Kingdoms;
            for (int k = 0; k < kingdoms.Count; k++)
            {
                if (kingdoms[k] == null)
                {
                    continue;
                }

                IReadOnlyList<KingdomData.TowerRow> rows = kingdoms[k].TowerRoster;
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].Data != null && rows[i].Data.Id == towerId)
                    {
                        return string.IsNullOrEmpty(rows[i].DisplayName) ? rows[i].Data.towerName : rows[i].DisplayName;
                    }
                }
            }

            return towerId;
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
            return BootCampLevelOf(sceneName) != null;
        }

        /// <summary>The Boot Camp level a scene belongs to, or null.</summary>
        public static string BootCampLevelOf(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return null;
            }

            IReadOnlyList<BootCampPlan.Level> levels = BootCampPlan.Levels;
            for (int i = 0; i < levels.Count; i++)
            {
                if (sceneName.StartsWith(levels[i].Id, System.StringComparison.Ordinal))
                {
                    return levels[i].Id;
                }
            }

            return null;
        }
    }
}

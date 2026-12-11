using System;
using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>What one won fight is about. Filled from the map when the fight starts.</summary>
    public struct FightContext
    {
        public HexCoord Target;

        /// <summary>1 to 6 for a wedge, 7 for the siege.</summary>
        public int Fight;

        /// <summary>The hex has a seventh fight (a kingdom tile or the Moon).</summary>
        public bool HasSiege;
        public string KingdomId;
        public bool IsMoon;
        public bool BossHex;
        public string RegionId;
    }

    /// <summary>What a won fight changed.</summary>
    public struct FightResult
    {
        /// <summary>The wedge (or siege) was new: nothing changes on a replayed win.</summary>
        public bool Recorded;

        /// <summary>The hex became the player's with this win.</summary>
        public bool Claimed;

        /// <summary>All six wedges are won and the siege is now the next fight.</summary>
        public bool SiegeReady;

        /// <summary>
        /// The rival kingdom whose moon thread this win cut, or null. (The name is from when a cut thread
        /// freed the kingdom; since 2026-12-09 it frees nobody.)
        /// </summary>
        public string FreedKingdom;
        public bool BossBeaten;
        public bool MoonQueenBeaten;

        /// <summary>The Moon hex was claimed: the campaign's end.</summary>
        public bool Ending;
    }

    /// <summary>Pure campaign rules that change the state: recording wins, old-save repair, Boot Camp on the start hex.</summary>
    public static class CampaignRules
    {
        /// <summary>The start hex's first four fights are Boot Camp B1 to B4 (level ids, in order).</summary>
        public static readonly string[] BootCampLevels =
        {
            "L00_TutorialHill", "B2_KnowYourAnts", "B3_WeatherTheHill", "B4_RoyalDecree",
        };

        /// <summary>
        /// True while the player may pick another start hex: a start is chosen, and no fight past Boot Camp on it
        /// is won yet. Once a generated fight is won its first-win amber is paid, so changing start and winning
        /// it again would pay it twice (audit 12-11).
        /// </summary>
        public static bool CanChangeStart(CampaignState state) =>
            state != null && state.HasStart && !state.TutorialWon && state.WinsOn(state.Start) <= BootCampLevels.Length;

        /// <summary>The Boot Camp level that is fight <paramref name="fight"/> of the start hex, or null for fights 5 to 7.</summary>
        public static string BootCampLevelFor(int fight) =>
            fight >= 1 && fight <= BootCampLevels.Length ? BootCampLevels[fight - 1] : null;

        /// <summary>
        /// Records a won fight (DESIGN 3.2, 3.6). A wedge fills in order; the hex is claimed when wedge
        /// 6 is won, or on a kingdom tile and the Moon when the siege is won. Wedge 6 of a boss hex
        /// beats the region's boss; wedge 6 of the Moon beats the Moon Queen.
        /// </summary>
        public static FightResult ApplyWin(CampaignState state, FightContext f)
        {
            var result = new FightResult();
            if (state == null || f.Fight < 1) return result;

            if (f.Fight <= FightTuning.WedgesPerHex)
            {
                // Wedges are won in order: a win for wedge 4 on a hex with one win cannot happen through
                // the map, and is ignored if it does.
                if (f.Fight > state.WinsOn(f.Target) + 1) return result;
                result.Recorded = state.RecordWedge(f.Target, f.Fight);
                if (f.Fight < FightTuning.WedgesPerHex) return result;

                if (f.IsMoon)
                {
                    result.MoonQueenBeaten = !state.MoonQueenBeaten;
                    state.MoonQueenBeaten = true;
                }
                else if (f.BossHex)
                {
                    result.BossBeaten = !state.BossBeaten(f.RegionId);
                    state.MarkBossBeaten(f.RegionId);
                }

                if (f.HasSiege)
                {
                    result.SiegeReady = result.Recorded;
                    return result;
                }

                result.Claimed = !state.Owns(f.Target);
                state.Claim(f.Target);
                return result;
            }

            // The siege: only after all six wedges.
            if (!f.HasSiege || state.WinsOn(f.Target) < FightTuning.WedgesPerHex) return result;
            result.Recorded = !state.SiegeWonOn(f.Target);
            state.RecordSiege(f.Target);
            result.Claimed = !state.Owns(f.Target);
            state.Claim(f.Target);
            if (state.Sever(f.KingdomId)) result.FreedKingdom = f.KingdomId;
            result.Ending = f.IsMoon && result.Claimed;
            return result;
        }

        /// <summary>
        /// Old saves: every kingdom tile the player already owns has its thread cut. Returns the kingdom
        /// ids newly cut.
        /// </summary>
        public static List<string> CutOwnedThreads(MapLayout layout, CampaignState state)
        {
            var freed = new List<string>();
            if (layout == null || state == null) return freed;
            foreach (HexEntry e in layout.Hexes)
            {
                if (e.IsKingdomTile && state.Owns(e.Coord) && state.Sever(e.KingdomId))
                {
                    freed.Add(e.KingdomId);
                }
            }
            return freed;
        }

        /// <summary>
        /// The start hex's Boot Camp fights count as won when their level is already won (from the Map
        /// Room, or before the campaign began), so nobody plays a lesson twice. Returns true when the state changed.
        /// </summary>
        public static bool SyncBootCamp(CampaignState state, Func<string, bool> levelWon)
        {
            if (state == null || levelWon == null || !state.HasStart || state.Owns(state.Start)) return false;
            int wins = state.WinsOn(state.Start);
            int before = wins;
            while (wins < BootCampLevels.Length && levelWon(BootCampLevels[wins])) wins++;
            return wins > before && state.RecordWedge(state.Start, wins);
        }
    }
}

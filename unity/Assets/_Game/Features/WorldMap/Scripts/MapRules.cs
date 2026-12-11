using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Where a hex stands. <c>Contested</c> is an attackable hex with one or more of its fights won
    /// but not yet claimed: it keeps its wins for ever and can be fought on.
    /// </summary>
    public enum HexStatus { Owned, Attackable, BorderClosed, Unreachable, Locked, Contested }

    /// <summary>What the rules need to know about a campaign. Implemented by CampaignState.</summary>
    public interface ICampaignView
    {
        HexCoord Start { get; }
        bool Owns(HexCoord c);
        bool BossBeaten(string regionId);

        /// <summary>False until a start hex is chosen.</summary>
        bool HasStart => true;

        /// <summary>Moon threads cut so far.</summary>
        int ThreadsCut => 0;
        bool MoonQueenBeaten => false;

        /// <summary>Wedges won on a hex, 0 to 6.</summary>
        int WinsOn(HexCoord c) => Owns(c) ? FightTuning.WedgesPerHex : 0;
        bool SiegeWonOn(HexCoord c) => Owns(c);
    }

    /// <summary>Pure claim rules for the hex map.</summary>
    public static class MapRules
    {
        public static IEnumerable<HexEntry> StartHexes(MapLayout m)
        {
            foreach (HexEntry e in m.Hexes)
                if (e.Kind == HexKind.Start) yield return e;
        }

        /// <summary>True for the two statuses a fight can be started on.</summary>
        public static bool CanFight(HexStatus status) => status == HexStatus.Attackable || status == HexStatus.Contested;

        public static HexStatus StatusOf(MapLayout m, ICampaignView s, HexCoord c)
        {
            HexEntry entry = m.Find(c);
            if (entry == null) return HexStatus.Locked;
            if (s.Owns(c)) return HexStatus.Owned;

            if (entry.Kind == HexKind.Moon)
            {
                // The Moon opens when it touches owned land and enough threads are cut (DESIGN 3.7).
                int needed = m.Tuning != null ? m.Tuning.ThreadsToReachMoon : 0;
                if (!s.HasStart || !TouchesOwned(s, c) || s.ThreadsCut < needed) return HexStatus.Locked;
                return s.WinsOn(c) > 0 ? HexStatus.Contested : HexStatus.Attackable;
            }

            if (!s.HasStart) return HexStatus.Unreachable;

            // The chosen start is where the campaign begins: reachable before anything is owned.
            if (c != s.Start && !TouchesOwned(s, c)) return HexStatus.Unreachable;
            if (!IsBorderOpen(m, s, entry.Region)) return HexStatus.BorderClosed;
            return s.WinsOn(c) > 0 ? HexStatus.Contested : HexStatus.Attackable;
        }

        /// <summary>
        /// The next fight on a hex: 1 to 6 for its wedges in order, 7 for the siege of a kingdom tile
        /// or the Moon once all six are won, 0 when there is nothing to fight (claimed, or out of reach).
        /// </summary>
        public static int FightOf(MapLayout m, ICampaignView s, HexCoord c)
        {
            if (!CanFight(StatusOf(m, s, c))) return 0;
            int wins = s.WinsOn(c);
            if (wins < FightTuning.WedgesPerHex) return wins + 1;
            return MapLayout.HasSiege(m.Find(c)) && !s.SiegeWonOn(c) ? FightTuning.SiegeFight : 0;
        }

        /// <summary>The campaign is complete only when the Moon Queen is beaten and the Moon hex is claimed.</summary>
        public static bool IsComplete(MapLayout m, ICampaignView s)
        {
            if (!s.MoonQueenBeaten) return false;
            HexEntry moon = m.MoonHex();
            return moon == null || s.Owns(moon.Coord);
        }

        public static int StepOf(ICampaignView s, HexCoord c) => HexGrid.Distance(s.Start, c);

        static bool TouchesOwned(ICampaignView s, HexCoord c)
        {
            foreach (HexCoord n in HexGrid.Neighbours(c))
                if (s.Owns(n)) return true;
            return false;
        }

        // The start region is always open. Another region opens once the player has beaten the boss
        // of a neighbouring region (sharing an edge) in which they own at least one hex.
        static bool IsBorderOpen(MapLayout m, ICampaignView s, RegionData region)
        {
            HexEntry start = m.Find(s.Start);
            if (region == null || (start != null && start.Region == region)) return true;

            foreach (HexEntry e in m.Hexes)
            {
                if (e.Region != region) continue;
                foreach (HexCoord n in HexGrid.Neighbours(e.Coord))
                {
                    HexEntry other = m.Find(n);
                    if (other == null || other.Region == null || other.Region == region) continue;
                    if (s.BossBeaten(other.Region.Id) && OwnsAnyIn(m, s, other.Region)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The region whose boss opens the target hex's border: the first region (in layout order) that
        /// shares an edge with the target's region and in which the player owns a hex. Falls back to the
        /// target's own region when none qualifies; null for the Moon or a hex not on the map.
        /// </summary>
        public static RegionData BossThatOpens(MapLayout m, ICampaignView s, HexCoord c)
        {
            HexEntry target = m.Find(c);
            if (target == null || target.Region == null) return null;

            foreach (HexEntry e in m.Hexes)
            {
                RegionData candidate = e.Region;
                if (candidate == null || candidate == target.Region) continue;
                if (s.Owns(e.Coord) && Borders(m, candidate, target.Region)) return candidate;
            }
            return target.Region;
        }

        static bool Borders(MapLayout m, RegionData a, RegionData b)
        {
            foreach (HexEntry e in m.Hexes)
            {
                if (e.Region != a) continue;
                foreach (HexCoord n in HexGrid.Neighbours(e.Coord))
                {
                    HexEntry other = m.Find(n);
                    if (other != null && other.Region == b) return true;
                }
            }
            return false;
        }

        static bool OwnsAnyIn(MapLayout m, ICampaignView s, RegionData region)
        {
            foreach (HexEntry e in m.Hexes)
                if (e.Region == region && s.Owns(e.Coord)) return true;
            return false;
        }
    }
}

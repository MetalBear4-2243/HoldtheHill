using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    public enum HexStatus { Owned, Attackable, BorderClosed, Unreachable, Locked }

    /// <summary>What the rules need to know about a campaign. Implemented by CampaignState.</summary>
    public interface ICampaignView
    {
        HexCoord Start { get; }
        bool Owns(HexCoord c);
        bool BossBeaten(string regionId);
    }

    /// <summary>Pure claim rules for the hex map.</summary>
    public static class MapRules
    {
        public static IEnumerable<HexEntry> StartHexes(MapLayout m)
        {
            foreach (HexEntry e in m.Hexes)
                if (e.Kind == HexKind.Start) yield return e;
        }

        public static HexStatus StatusOf(MapLayout m, ICampaignView s, HexCoord c)
        {
            HexEntry entry = m.Find(c);
            if (entry == null || entry.Kind == HexKind.Moon) return HexStatus.Locked;
            if (s.Owns(c)) return HexStatus.Owned;
            if (!TouchesOwned(s, c)) return HexStatus.Unreachable;
            return IsBorderOpen(m, s, entry.Region) ? HexStatus.Attackable : HexStatus.BorderClosed;
        }

        public static bool IsComplete(MapLayout m, ICampaignView s)
        {
            foreach (HexEntry e in m.Hexes)
                if (StatusOf(m, s, e.Coord) == HexStatus.Attackable) return false;
            return true;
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

        static bool OwnsAnyIn(MapLayout m, ICampaignView s, RegionData region)
        {
            foreach (HexEntry e in m.Hexes)
                if (e.Region == region && s.Owns(e.Coord)) return true;
            return false;
        }
    }
}

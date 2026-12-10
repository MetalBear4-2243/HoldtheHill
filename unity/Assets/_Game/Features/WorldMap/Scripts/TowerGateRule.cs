using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// The tile gate (owner, 12-09: "we will unlock new towers / tower variants from tiles"): towers come from
    /// Boot Camp, so map tiles open the last upgrade level, level 3, one roster tower at a time. A hex's
    /// <see cref="TowerUnlock"/> names a run of roster slots; each owned hex opens the lowest slot of its run
    /// that is still closed. So the two tower hexes and the three bosses (slots 1 to 5) open them in the order
    /// the player takes them, from any start, and the rival hills (slot 6) open it with the first siege won.
    /// Worked out from the owned hexes: no save field. Plain C#.
    /// </summary>
    public static class TowerGateRule
    {
        /// <summary>The upgrade level the tiles open.</summary>
        public const int GatedLevel = 3;

        /// <summary>The roster slots (from 1) whose level 3 is open, in rising order.</summary>
        public static List<int> OpenSlots(MapLayout m, ICampaignView s)
        {
            var open = new List<int>();
            if (m == null || s == null)
            {
                return open;
            }

            foreach (HexEntry e in m.Hexes)
            {
                if (e == null || e.Unlocks == null || !s.Owns(e.Coord))
                {
                    continue;
                }

                foreach (TowerUnlock unlock in e.Unlocks)
                {
                    int slot = FirstClosed(unlock, open);
                    if (slot > 0)
                    {
                        open.Add(slot);
                    }
                }
            }

            open.Sort();
            return open;
        }

        /// <summary>
        /// The roster slot (from 1) whose level 3 <paramref name="e"/> would open if it were claimed next; 0 when
        /// it would open nothing (not a gate hex, already owned, or its slots are all open).
        /// </summary>
        public static int NextSlot(MapLayout m, ICampaignView s, HexEntry e)
        {
            if (m == null || s == null || e == null || e.Unlocks == null || s.Owns(e.Coord))
            {
                return 0;
            }

            List<int> open = OpenSlots(m, s);
            foreach (TowerUnlock unlock in e.Unlocks)
            {
                int slot = FirstClosed(unlock, open);
                if (slot > 0)
                {
                    return slot;
                }
            }

            return 0;
        }

        /// <summary>True when the hex opens a level 3 slot when claimed.</summary>
        public static bool IsGateHex(HexEntry e)
        {
            if (e == null || e.Unlocks == null)
            {
                return false;
            }

            foreach (TowerUnlock unlock in e.Unlocks)
            {
                if (Gates(unlock))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>How a closed slot opens, for the tower panel's hover line.</summary>
        public static string HintFor(MapLayout m, int slot)
        {
            if (m != null)
            {
                foreach (HexEntry e in m.Hexes)
                {
                    if (e == null || e.Unlocks == null || !e.IsKingdomTile)
                    {
                        continue;
                    }

                    foreach (TowerUnlock unlock in e.Unlocks)
                    {
                        if (Gates(unlock) && slot >= unlock.SlotFrom && slot <= unlock.SlotTo)
                        {
                            return CampaignStrings.GateHintSiege;
                        }
                    }
                }
            }

            return CampaignStrings.GateHintLand;
        }

        private static bool Gates(TowerUnlock unlock)
        {
            return unlock != null && unlock.IsSlots && unlock.Level == GatedLevel;
        }

        // The lowest slot of the unlock's run that is not open yet; 0 when the run is used up.
        private static int FirstClosed(TowerUnlock unlock, List<int> open)
        {
            if (!Gates(unlock))
            {
                return 0;
            }

            for (int slot = unlock.SlotFrom; slot <= unlock.SlotTo; slot++)
            {
                if (!open.Contains(slot))
                {
                    return slot;
                }
            }

            return 0;
        }
    }
}

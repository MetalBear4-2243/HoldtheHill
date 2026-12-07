using HoldTheHill.Features.Towers;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The one rule for which art a tower wears: the chosen kingdom's, when one is chosen and it has
    /// art for that tower; otherwise the plain brown set (Nilly 12-06: "plain brown ants ... nothing
    /// flashy"). The old prefab art is used only if even the plain set is missing.
    /// </summary>
    public static class KingdomTowerLook
    {
        /// <summary>The chosen kingdom's art for <paramref name="tower"/>, else the plain art, or null.</summary>
        public static KingdomTowerArt.Entry ForChosen(KingdomRoster roster, TowerData tower)
        {
            if (roster == null || tower == null)
            {
                return null;
            }

            KingdomTowerArt.Entry chosen = ColonyGrowth.HasChosen ? For(roster.Find(ColonyGrowth.Chosen), tower) : null;
            return chosen ?? Usable(roster.PlainTowerArt, tower);
        }

        /// <summary>The tower art set in use: the chosen kingdom's, else the plain set (may be null).</summary>
        public static KingdomTowerArt SetForChosen(KingdomRoster roster)
        {
            if (roster == null)
            {
                return null;
            }

            KingdomData kingdom = ColonyGrowth.HasChosen ? roster.Find(ColonyGrowth.Chosen) : null;
            return kingdom != null && kingdom.TowerArt != null ? kingdom.TowerArt : roster.PlainTowerArt;
        }

        /// <summary>The name to show for <paramref name="tower"/>: the chosen kingdom's, else the tower's own.</summary>
        public static string NameForChosen(KingdomRoster roster, TowerData tower)
        {
            return NameFor(ForChosen(roster, tower), tower);
        }

        /// <summary><paramref name="entry"/>'s name for the tower, or the tower's own name when it has none (the plain set).</summary>
        public static string NameFor(KingdomTowerArt.Entry entry, TowerData tower)
        {
            if (entry != null && !string.IsNullOrEmpty(entry.DisplayName))
            {
                return entry.DisplayName;
            }

            return tower != null ? tower.towerName : string.Empty;
        }

        /// <summary><paramref name="kingdom"/>'s art for <paramref name="tower"/>, or null.</summary>
        public static KingdomTowerArt.Entry For(KingdomData kingdom, TowerData tower)
        {
            return kingdom != null ? Usable(kingdom.TowerArt, tower) : null;
        }

        private static KingdomTowerArt.Entry Usable(KingdomTowerArt art, TowerData tower)
        {
            if (art == null)
            {
                return null;
            }

            KingdomTowerArt.Entry entry = art.Find(tower);
            return entry != null && entry.Idle != null && entry.Idle.Length > 0 ? entry : null;
        }
    }
}

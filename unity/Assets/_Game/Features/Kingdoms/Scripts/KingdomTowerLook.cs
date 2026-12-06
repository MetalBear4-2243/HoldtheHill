using HoldTheHill.Features.Towers;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The one rule for which art a tower wears: the chosen kingdom's, when one is chosen and it has
    /// art for that tower; otherwise none (the tower keeps its prefab's art).
    /// </summary>
    public static class KingdomTowerLook
    {
        /// <summary>The chosen kingdom's art for <paramref name="tower"/>, or null.</summary>
        public static KingdomTowerArt.Entry ForChosen(KingdomRoster roster, TowerData tower)
        {
            if (roster == null || tower == null || !ColonyGrowth.HasChosen)
            {
                return null;
            }

            return For(roster.Find(ColonyGrowth.Chosen), tower);
        }

        /// <summary><paramref name="kingdom"/>'s art for <paramref name="tower"/>, or null.</summary>
        public static KingdomTowerArt.Entry For(KingdomData kingdom, TowerData tower)
        {
            if (kingdom == null || kingdom.TowerArt == null)
            {
                return null;
            }

            KingdomTowerArt.Entry entry = kingdom.TowerArt.Find(tower);
            return entry != null && entry.Idle != null && entry.Idle.Length > 0 ? entry : null;
        }
    }
}

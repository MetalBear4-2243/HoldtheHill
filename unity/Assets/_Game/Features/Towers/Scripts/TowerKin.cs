namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// "Towers of my kingdom": a support tower's prefab lists the shop data of its kingdom's towers, and
    /// helps only those. Plain C#, so EditMode tests reach it.
    /// </summary>
    public static class TowerKin
    {
        /// <summary>True when <paramref name="tower"/> is one of <paramref name="kin"/>.</summary>
        public static bool Contains(TowerData[] kin, TowerData tower)
        {
            if (kin == null || tower == null)
            {
                return false;
            }

            for (int i = 0; i < kin.Length; i++)
            {
                if (kin[i] == tower)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>Pure buff maths for the hex map.</summary>
    public static class HexBuffs
    {
        public static BuffTotals Sum(MapLayout m, ICampaignView s)
        {
            BuffTotals t = BuffTotals.None;
            foreach (HexEntry e in m.Hexes)
                if (e.Buff != null && s.Owns(e.Coord)) t = Add(t, e.Buff);
            return t;
        }

        public static BuffTotals Add(BuffTotals t, HexBuffData b)
        {
            if (b == null) return t;
            switch (b.Kind)
            {
                case HexBuffKind.StartingHoneydew: t.Honeydew += b.Amount; break;
                case HexBuffKind.TowerDamagePercent: t.DamagePercent += b.Amount; break;
                case HexBuffKind.AttackSpeedPercent: t.SpeedPercent += b.Amount; break;
                case HexBuffKind.QueenHealth: t.QueenHealth += b.Amount; break;
                case HexBuffKind.BuildCostPercent: t.BuildCostPercent += b.Amount; break;
                case HexBuffKind.WaveReward: t.WaveReward += b.Amount; break;
                case HexBuffKind.SiegeBrood: t.SiegeBrood += b.Amount; break;
                case HexBuffKind.StartPowerUp: t.StartPowerUps += b.Amount; break;
                // AmberCache is paid once when the hex is claimed; it has no running total.
            }
            return t;
        }

        public static string ColonyLine(BuffTotals t)
        {
            var parts = new List<string>();
            if (t.Honeydew != 0) parts.Add(string.Format(WorldMapStrings.ColonyHoneydewFormat, t.Honeydew));
            if (t.DamagePercent != 0) parts.Add(string.Format(WorldMapStrings.ColonyDamageFormat, t.DamagePercent));
            if (t.SpeedPercent != 0) parts.Add(string.Format(WorldMapStrings.ColonySpeedFormat, t.SpeedPercent));
            if (t.QueenHealth != 0) parts.Add(string.Format(WorldMapStrings.ColonyQueenFormat, t.QueenHealth));
            if (t.BuildCostPercent != 0) parts.Add(string.Format(CampaignStrings.ColonyBuildCostFormat, t.BuildCostPercent));
            if (t.WaveReward != 0) parts.Add(string.Format(CampaignStrings.ColonyWaveRewardFormat, t.WaveReward));
            if (t.SiegeBrood != 0) parts.Add(string.Format(CampaignStrings.ColonySiegeBroodFormat, t.SiegeBrood));
            if (t.StartPowerUps != 0) parts.Add(CampaignStrings.ColonyStartPowerUp);
            if (parts.Count == 0) return WorldMapStrings.ColonyEmpty;
            return string.Format(WorldMapStrings.ColonyFormat, string.Join(", ", parts));
        }
    }
}

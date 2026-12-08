using System;
using System.Collections.Generic;
using HoldTheHill.Features.Levels;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    [Serializable]
    public class HexEntry
    {
        public HexCoord Coord;
        public RegionData Region; // null for Moon
        public HexKind Kind;
        public HexBuffData Buff; // null for start hexes, kingdom tiles and the Moon

        [Tooltip("Kingdom tile: the id of the kingdom this hex frees (e.g. \"sugar\"). Empty on every other hex.")]
        public string KingdomId;

        [Tooltip("Art: the hex's ground (region ground, kingdom land, boss ground, Moon Hill). Null falls back to the flat region colour.")]
        public Sprite Ground;

        [Tooltip("Art: the reward emblem shown on the hex before and after it is won (kingdom disc, bonus plaque, boss head, start marker).")]
        public Sprite Emblem;

        public bool IsKingdomTile => !string.IsNullOrEmpty(KingdomId);
    }

    /// <summary>The hand-authored hex map: every hex, its region, its kind and its reward, plus the campaign's numbers.</summary>
    [CreateAssetMenu(fileName = "MapLayout", menuName = "Hold the Hill/World Map/Map Layout")]
    public class MapLayout : ScriptableObject
    {
        public string LayoutId;
        public List<HexEntry> Hexes = new List<HexEntry>();

        [Tooltip("The Moon hex's region (its roster, hazards and bosses). The Moon's HexEntry keeps Region empty.")]
        public RegionData MoonRegion;

        [Tooltip("The battlefields the generated fights are played on.")]
        public BattlefieldSet Fields;

        public FightTuning Tuning = new FightTuning();

        public HexEntry Find(HexCoord c)
        {
            for (int i = 0; i < Hexes.Count; i++)
                if (Hexes[i].Coord == c) return Hexes[i];
            return null;
        }

        /// <summary>The Moon hex, or null on a map without one.</summary>
        public HexEntry MoonHex()
        {
            for (int i = 0; i < Hexes.Count; i++)
                if (Hexes[i].Kind == HexKind.Moon) return Hexes[i];
            return null;
        }

        /// <summary>The region whose fights a hex plays: its own, or the Moon's for the Moon hex.</summary>
        public RegionData RegionOf(HexEntry e)
        {
            if (e == null) return null;
            return e.Kind == HexKind.Moon ? MoonRegion : e.Region;
        }

        /// <summary>True when the hex has a seventh fight: kingdom tiles and the Moon.</summary>
        public static bool HasSiege(HexEntry e) => e != null && (e.IsKingdomTile || e.Kind == HexKind.Moon);

        public int KingdomTileCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Hexes.Count; i++)
                    if (Hexes[i].IsKingdomTile) n++;
                return n;
            }
        }
    }
}

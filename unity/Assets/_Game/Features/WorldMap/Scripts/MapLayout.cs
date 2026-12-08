using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    [Serializable]
    public class HexEntry
    {
        public HexCoord Coord;
        public RegionData Region; // null for Moon
        public HexKind Kind;
        public HexBuffData Buff; // null for the start hex and the Moon
    }

    /// <summary>The hand-authored hex map: every hex, its region and its kind.</summary>
    [CreateAssetMenu(fileName = "MapLayout", menuName = "Hold the Hill/World Map/Map Layout")]
    public class MapLayout : ScriptableObject
    {
        public string LayoutId;
        public List<HexEntry> Hexes = new List<HexEntry>();

        public HexEntry Find(HexCoord c)
        {
            for (int i = 0; i < Hexes.Count; i++)
                if (Hexes[i].Coord == c) return Hexes[i];
            return null;
        }
    }
}

using System;
using System.Collections.Generic;
using HoldTheHill.Features.Levels;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// One thing a hex opens for the player once it is owned: a tower (<see cref="Level"/> 0 or 1), or an
    /// upgrade level of a tower (<see cref="Level"/> 2 or 3). Data only for now: the side panel shows it, and
    /// the gate that reads it in battle is another piece of work.
    /// </summary>
    [Serializable]
    public class TowerUnlock
    {
        [Tooltip("The tower data asset's name, e.g. \"TrapJawAnt\".")]
        public string TowerId;

        [Tooltip("0 or 1: the tower itself. 2 or 3: that upgrade level of the tower.")]
        public int Level;

        [Tooltip("Tile gate: the first roster slot (from 1) this hex can open the level for; 0 when the unlock names a tower by id.")]
        public int SlotFrom;

        [Tooltip("Tile gate: the last roster slot this hex can open. The hex opens the lowest slot from SlotFrom to SlotTo that is still closed.")]
        public int SlotTo;

        /// <summary>True when this opens an upgrade level, false when it opens the tower itself.</summary>
        public bool IsLevel => Level > 1;

        /// <summary>True when this names roster slots (the tile gate), not a tower id.</summary>
        public bool IsSlots => SlotFrom > 0 && SlotTo >= SlotFrom;
    }

    [Serializable]
    public class HexEntry
    {
        public HexCoord Coord;
        public RegionData Region; // null for Moon
        public HexKind Kind;
        public HexBuffData Buff; // null for start hexes, kingdom tiles and the Moon

        [Tooltip("Kingdom tile: the id of the rival kingdom whose hill stands here (e.g. \"army\"); its siege cuts that kingdom's moon thread. Empty on every other hex.")]
        public string KingdomId;

        [Tooltip("What owning this hex unlocks (towers, upgrade levels). Empty means nothing. The side panel shows it when it is not empty.")]
        public List<TowerUnlock> Unlocks = new List<TowerUnlock>();

        [Tooltip("Art: the hex's ground (region ground, kingdom land, boss ground, Moon Hill). Null falls back to the flat region colour.")]
        public Sprite Ground;

        [Tooltip("Art: on a kingdom tile, its region's ground in a ragged band drawn over the kingdom land, so the land sits in its region. Null on every other hex.")]
        public Sprite Rim;

        [Tooltip("Art: the reward emblem shown on the hex before and after it is won (kingdom disc, bonus plaque, boss head, start marker).")]
        public Sprite Emblem;

        public bool IsKingdomTile => !string.IsNullOrEmpty(KingdomId);
    }

    /// <summary>A small picture for an enemy or hazard, by prefab name ("Enemy_Tick", "Hazard_WindGust").</summary>
    [Serializable]
    public class MapIcon
    {
        public string Name;
        public Sprite Icon;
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

        [Tooltip("Pictures for the side panel's fight rows: one per enemy and hazard prefab the fights use.")]
        public List<MapIcon> Icons = new List<MapIcon>();

        /// <summary>The picture for an enemy or hazard prefab name, or null.</summary>
        public Sprite IconFor(string prefabName)
        {
            if (string.IsNullOrEmpty(prefabName) || Icons == null) return null;
            for (int i = 0; i < Icons.Count; i++)
                if (Icons[i] != null && Icons[i].Name == prefabName) return Icons[i].Icon;
            return null;
        }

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

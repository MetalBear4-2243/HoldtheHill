using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One enemy kind a region's generated fights may field.</summary>
    [Serializable]
    public class RosterEntry
    {
        public GameObject Prefab;
        public string DisplayName;
        [Min(0.1f)] public float Cost = 1f;
        [Range(1, 6)] public int MinWedge = 1;
        [Min(0.01f)] public float Weight = 1f;
        [Tooltip("A neighbour region's enemy: only ever the Elite fight's guest.")]
        public bool Guest;
    }

    /// <summary>One region of the campaign map: its look, the enemies, bosses and hazards its generated fights use.</summary>
    [CreateAssetMenu(fileName = "Region", menuName = "Hold the Hill/World Map/Region")]
    public class RegionData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public Color Colour = Color.white;
        [TextArea] public string EnemiesText;
        public string BossName;

        [Header("Generated fights")]
        public List<RosterEntry> Roster = new List<RosterEntry>();
        [Tooltip("Ends wedge 6 on the region's boss hex (the Moon: the Moon Queen).")]
        public GameObject Boss;
        [Tooltip("Ends wedge 6 on every other hex.")]
        public GameObject Champion;
        public string ChampionName;
        [Min(0.1f)] public float ChampionHealthFactor = 4f;
        [Min(0.1f)] public float ChampionScale = 1.4f;
        [Tooltip("Optional: a boss that ends one earlier wedge (the Moon's wedge 3: the Queen Mantis).")]
        public GameObject MidChampion;
        public string MidChampionName;
        [Range(1, 5)] public int MidChampionWedge = 3;
        [Tooltip("From wedge 2 on.")]
        public GameObject FirstHazard;
        public string FirstHazardName;
        [Tooltip("From wedge 4 on.")]
        public GameObject SecondHazard;
        public string SecondHazardName;

        [Header("Before generated fights (kept for old tools; the campaign no longer reads these)")]
        public MapWaveDataSO NormalWaves;
        public MapWaveDataSO BossWaves;
        public string LevelId = "L10_Field";
        [Tooltip("Extra enemy health per step away from the start (0.10 = +10%).")]
        public float HealthPerStep = 0.10f;
        [Tooltip("Extra enemies per step away from the start.")]
        public int ExtraEnemiesPerStep = 1;
        [Tooltip("Multiplier on boss health (the Dunes stand-in boss uses 3).")]
        public float BossHealthFactor = 1f;
    }
}

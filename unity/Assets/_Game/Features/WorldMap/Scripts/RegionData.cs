using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One region of the campaign map: its look, enemies and the waves its hexes play.</summary>
    [CreateAssetMenu(fileName = "Region", menuName = "Hold the Hill/World Map/Region")]
    public class RegionData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public Color Colour = Color.white;
        [TextArea] public string EnemiesText;
        public string BossName;
        public MapWaveDataSO NormalWaves;
        public MapWaveDataSO BossWaves;
        public string LevelId = "L01_Meadow";
        [Tooltip("Extra enemy health per step away from the start (0.10 = +10%).")]
        public float HealthPerStep = 0.10f;
        [Tooltip("Extra enemies per step away from the start.")]
        public int ExtraEnemiesPerStep = 1;
        [Tooltip("Multiplier on boss health (the Dunes stand-in boss uses 3).")]
        public float BossHealthFactor = 1f;
    }
}

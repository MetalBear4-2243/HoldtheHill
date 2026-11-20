using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One small general buff carried by a hex. Percent kinds store whole numbers (3 = 3%).</summary>
    [CreateAssetMenu(fileName = "HexBuff", menuName = "Hold the Hill/World Map/Hex Buff")]
    public class HexBuffData : ScriptableObject
    {
        public HexBuffKind Kind;
        public int Amount;
        public Sprite Icon;
        public string DisplayText;
    }
}

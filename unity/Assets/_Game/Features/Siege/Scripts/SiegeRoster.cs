using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>The eight unit cards of the muster, in card order (number keys 1 to 8).</summary>
    [CreateAssetMenu(fileName = "SiegeRoster", menuName = "Hold the Hill/Siege Roster")]
    public class SiegeRoster : ScriptableObject
    {
        [SerializeField] private List<SiegeUnitData> _units = new List<SiegeUnitData>();

        public IReadOnlyList<SiegeUnitData> Units => _units;

        /// <summary>The cards as the muster rules read them.</summary>
        public List<SiegeMuster.Card> Cards()
        {
            var cards = new List<SiegeMuster.Card>();
            foreach (SiegeUnitData unit in _units)
            {
                cards.Add(unit != null ? new SiegeMuster.Card(unit.Cost, unit.Ants) : new SiegeMuster.Card(int.MaxValue, 1));
            }

            return cards;
        }

#if UNITY_EDITOR
        /// <summary>Builder only: replaces the list.</summary>
        public void SetUnitsForBuilder(List<SiegeUnitData> units)
        {
            _units = units;
        }
#endif
    }
}

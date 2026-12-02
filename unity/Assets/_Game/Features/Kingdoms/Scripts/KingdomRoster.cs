using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Every kingdom's <see cref="KingdomData"/>, in <see cref="KingdomCatalogue"/> order. The kingdom
    /// page and the HUD crest hold a reference to it; there is one, in Features/Kingdoms/Data.
    /// </summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Kingdoms/Kingdom Roster", fileName = "KingdomRoster")]
    public class KingdomRoster : ScriptableObject
    {
        [SerializeField] private List<KingdomData> _kingdoms = new List<KingdomData>();

        public IReadOnlyList<KingdomData> Kingdoms => _kingdoms;

        /// <summary>The kingdom with this id, or null.</summary>
        public KingdomData Find(string id)
        {
            foreach (KingdomData kingdom in _kingdoms)
            {
                if (kingdom != null && kingdom.Id == id)
                {
                    return kingdom;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Builder only: replaces the list.</summary>
        public void SetKingdomsForBuilder(List<KingdomData> kingdoms)
        {
            _kingdoms = kingdoms;
        }
#endif
    }
}

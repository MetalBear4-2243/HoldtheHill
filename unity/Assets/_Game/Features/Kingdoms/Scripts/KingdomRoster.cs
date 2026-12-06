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

        [Tooltip("The plain grey kit: the kingdom page previews it for a kingdom that is still locked. Set by Build UI Kits.")]
        [SerializeField] private KingdomUiKit _plainKit;

        [Tooltip("The plain brown tower art, worn before a kingdom is chosen (Nilly 12-06). Set by Build Tower Art.")]
        [SerializeField] private KingdomTowerArt _plainTowerArt;

        public IReadOnlyList<KingdomData> Kingdoms => _kingdoms;
        public KingdomUiKit PlainKit => _plainKit;
        public KingdomTowerArt PlainTowerArt => _plainTowerArt;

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

        /// <summary>Builder only: the plain brown tower art.</summary>
        public void SetPlainTowerArtForBuilder(KingdomTowerArt art)
        {
            _plainTowerArt = art;
        }
#endif
    }
}

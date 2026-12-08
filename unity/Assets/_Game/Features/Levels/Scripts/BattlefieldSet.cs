using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>Every battlefield of the game, so a fight can pick one for its region. One asset, written by the battlefield builder.</summary>
    [CreateAssetMenu(fileName = "BattlefieldSet", menuName = "Hold the Hill/Battlefield Set")]
    public class BattlefieldSet : ScriptableObject
    {
        [Tooltip("All battlefields, grouped by region in A, B order.")]
        public List<BattlefieldData> Fields = new List<BattlefieldData>();

        /// <summary>The battlefield with this id, or null.</summary>
        public BattlefieldData Find(string id)
        {
            for (int i = 0; i < Fields.Count; i++)
            {
                if (Fields[i] != null && Fields[i].Id == id)
                {
                    return Fields[i];
                }
            }

            return null;
        }

        /// <summary>The region's battlefields in list order. Empty for a region that has none.</summary>
        public List<BattlefieldData> ForRegion(string regionId)
        {
            var result = new List<BattlefieldData>();
            for (int i = 0; i < Fields.Count; i++)
            {
                if (Fields[i] != null && Fields[i].RegionId == regionId)
                {
                    result.Add(Fields[i]);
                }
            }

            return result;
        }

        /// <summary>
        /// The battlefield of a fight: the region's list at <c>(wedge - 1) % count</c> (DESIGN 3.4).
        /// Null for a region that has none.
        /// </summary>
        public BattlefieldData Pick(string regionId, int wedge)
        {
            List<BattlefieldData> fields = ForRegion(regionId);
            if (fields.Count == 0)
            {
                return null;
            }

            int index = ((wedge - 1) % fields.Count + fields.Count) % fields.Count;
            return fields[index];
        }
    }
}

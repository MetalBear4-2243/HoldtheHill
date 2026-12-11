using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Almanac
{
    /// <summary>
    /// Every almanac entry, in the order the panel lists them within each section. Build Almanac
    /// fills it: towers by cost, then enemies, bosses last. The panel references this asset directly.
    /// </summary>
    [CreateAssetMenu(fileName = "AlmanacCatalogue", menuName = "Hold the Hill/Almanac Catalogue")]
    public class AlmanacCatalogue : ScriptableObject
    {
        [SerializeField] private List<AlmanacEntry> _entries = new List<AlmanacEntry>();

        public IReadOnlyList<AlmanacEntry> Entries => _entries;
    }
}

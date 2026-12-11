using System;
using System.Collections.Generic;

namespace HoldTheHill.Core.Stats
{
    /// <summary>
    /// Holds modifiers grouped by source name and applies them to base numbers:
    /// (base + sum Add) x (1 + sum Percent / 100) x product of Multiply.
    /// </summary>
    public class StatBook
    {
        private readonly Dictionary<string, List<StatModifier>> _sources = new Dictionary<string, List<StatModifier>>();

        public event Action Changed;

        /// <summary>Replaces everything the source contributed.</summary>
        public void Set(string source, IEnumerable<StatModifier> mods)
        {
            _sources[source] = new List<StatModifier>(mods);
            Changed?.Invoke();
        }

        public void Remove(string source)
        {
            if (_sources.Remove(source))
                Changed?.Invoke();
        }

        public float Get(StatId stat, float baseValue, string towerId = null)
        {
            return (float)Compute(stat, baseValue, towerId, false);
        }

        /// <summary>
        /// Like <see cref="Get"/>, but only the effects aimed at <paramref name="towerId"/> count; effects on
        /// every tower (a null tower id) are left out.
        /// </summary>
        public float GetForTower(StatId stat, float baseValue, string towerId)
        {
            return (float)Compute(stat, baseValue, towerId, true);
        }

        public int GetInt(StatId stat, int baseValue, string towerId = null)
        {
            double value = Compute(stat, baseValue, towerId, false);
            int result = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            int floor = baseValue > 0 && (stat == StatId.TowerBuildCost || stat == StatId.TowerUpgradeCost) ? 1 : 0;
            return Math.Max(result, floor);
        }

        private double Compute(StatId stat, double baseValue, string towerId, bool towerOnly)
        {
            double add = 0, percent = 0, multiply = 1;
            foreach (var list in _sources.Values)
            {
                foreach (var mod in list)
                {
                    if (mod.Stat != stat) continue;
                    if (mod.TowerId != null && mod.TowerId != towerId) continue;
                    if (towerOnly && mod.TowerId == null) continue;
                    switch (mod.Op)
                    {
                        case ModOp.Add: add += mod.Value; break;
                        case ModOp.Percent: percent += mod.Value; break;
                        case ModOp.Multiply: multiply *= mod.Value; break;
                    }
                }
            }
            return (baseValue + add) * ((100.0 + percent) / 100.0) * multiply;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Core.Stats
{
    /// <summary>The game's one stat book, reachable from anywhere.</summary>
    public static class Stats
    {
        public const string SourceTree = "tree";
        public const string SourceFrenzy = "frenzy";
        public const string SourcePerks = "perks";
        public const string SourceCampaignDamage = "campaign-damage";
        public const string SourceCampaignFireRate = "campaign-fire-rate";

        private static StatBook _book = NewBook();

        public static event Action Changed;

        public static void Set(string source, IEnumerable<StatModifier> mods) => _book.Set(source, mods);

        public static void Remove(string source) => _book.Remove(source);

        /// <summary>
        /// One source that multiplies one stat (Frenzy, the world map's hex buffs). A factor of 1 or
        /// less removes the source.
        /// </summary>
        public static void SetFactor(string source, StatId stat, float factor)
        {
            if (factor > 1f)
            {
                _book.Set(source, new[] { new StatModifier(stat, ModOp.Multiply, factor) });
            }
            else
            {
                _book.Remove(source);
            }
        }

        public static float Get(StatId stat, float baseValue, string towerId = null) => _book.Get(stat, baseValue, towerId);

        public static int GetInt(StatId stat, int baseValue, string towerId = null) => _book.GetInt(stat, baseValue, towerId);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _book = NewBook();
        }

        private static StatBook NewBook()
        {
            var book = new StatBook();
            book.Changed += () => Changed?.Invoke();
            return book;
        }
    }
}

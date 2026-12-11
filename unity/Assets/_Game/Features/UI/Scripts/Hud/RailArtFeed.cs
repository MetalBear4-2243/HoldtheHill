using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Gives the rails their pictures: one icon per enemy or hazard prefab (by prefab name) and one per
    /// icon key (icon_hazard_bird, icon_powerup_royal_jelly). Filled by Build Beta Art; it feeds
    /// <see cref="RailFeed.EnemyIcon"/> and <see cref="RailFeed.IconByKey"/> while it is enabled.
    /// </summary>
    [DisallowMultipleComponent]
    public class RailArtFeed : MonoBehaviour
    {
        /// <summary>An icon for one prefab, found by the prefab's name.</summary>
        [Serializable]
        public struct PrefabIcon
        {
            public string PrefabName;
            public Sprite Icon;
        }

        /// <summary>An icon for one art key.</summary>
        [Serializable]
        public struct KeyIcon
        {
            public string Key;
            public Sprite Icon;
        }

        [SerializeField] private List<PrefabIcon> _prefabIcons = new List<PrefabIcon>();
        [SerializeField] private List<KeyIcon> _keyIcons = new List<KeyIcon>();

        private const string CloneSuffix = "(Clone)";
        private Func<GameObject, Sprite> _byPrefab;
        private Func<string, Sprite> _byKey;

        private void OnEnable()
        {
            _byPrefab = IconFor;
            _byKey = IconFor;
            RailFeed.EnemyIcon = _byPrefab;
            RailFeed.IconByKey = _byKey;
        }

        private void OnDisable()
        {
            if (RailFeed.EnemyIcon == _byPrefab)
            {
                RailFeed.EnemyIcon = null;
            }

            if (RailFeed.IconByKey == _byKey)
            {
                RailFeed.IconByKey = null;
            }
        }

        /// <summary>The icon for a prefab or an instance of it; null when it has none.</summary>
        public Sprite IconFor(GameObject prefab)
        {
            if (prefab == null)
            {
                return null;
            }

            string name = prefab.name;
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name.Substring(0, name.Length - CloneSuffix.Length);
            }

            for (int i = 0; i < _prefabIcons.Count; i++)
            {
                if (string.Equals(_prefabIcons[i].PrefabName, name, StringComparison.Ordinal))
                {
                    return _prefabIcons[i].Icon;
                }
            }

            return null;
        }

        /// <summary>The icon for an art key; null when it has none.</summary>
        public Sprite IconFor(string key)
        {
            for (int i = 0; i < _keyIcons.Count; i++)
            {
                if (string.Equals(_keyIcons[i].Key, key, StringComparison.Ordinal))
                {
                    return _keyIcons[i].Icon;
                }
            }

            return null;
        }
    }
}
